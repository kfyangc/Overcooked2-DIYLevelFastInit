using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using DIYLevelFastInit.BundleCodecs;

namespace DIYLevelFastInit
{
    /// <summary>Retry unreported work only when the converter cannot still write files.</summary>
    internal sealed class ConversionBatch : IDisposable
    {
        internal sealed class PreparedFile
        {
            internal string Path;
            internal long Length, Modified;
        }

        internal static long MemoryBudgetBytes;
        internal static string CacheDirectory;
        private readonly string[] paths;
        private readonly object sync = new object();
        private readonly Queue<string> logs = new Queue<string>();
        private readonly List<PreparedFile> prepared = new List<PreparedFile>();
        private readonly Queue<KeyValuePair<string, InfoBundleOptimizer.Result>> results =
            new Queue<KeyValuePair<string, InfoBundleOptimizer.Result>>();
        private readonly HashSet<string> settled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly ConverterProcess child = new ConverterProcess();
        private volatile bool done, cancelled;
        private volatile string current;

        internal ConversionBatch(string[] files)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var unique = new List<string>();
            foreach (var file in files)
            {
                var full = Path.GetFullPath(file);
                if (seen.Add(full)) unique.Add(full);
            }
            paths = unique.ToArray();
        }

        internal bool Done { get { return done; } }
        internal int Total { get { return paths.Length; } }
        internal int Completed { get { lock (sync) return settled.Count; } }
        internal string Current { get { return current; } }
        internal PreparedFile[] PreparedFiles { get { lock (sync) return prepared.ToArray(); } }

        internal void Start()
        {
            new Thread(Run) { IsBackground = true, Priority = ThreadPriority.BelowNormal,
                Name = "DIY conversion coordinator" }.Start();
        }

        private void Run()
        {
            try
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
                var pending = new List<string>();
                var recovery = new Dictionary<string, bool>(StringComparer.Ordinal);
                foreach (var path in paths)
                {
                    if (cancelled) return;
                    current = Path.GetFileName(path);
                    try
                    {
                        var file = new FileInfo(path);
                        long length = file.Length, modified = file.LastWriteTimeUtc.Ticks;
                        var kind = UnityFsRepacker.Classify(path);
                        bool needsRecovery;
                        if (!recovery.TryGetValue(file.DirectoryName, out needsRecovery))
                        {
                            string directory = Path.Combine(file.DirectoryName, ".diylevel-fastinit");
                            needsRecovery = Directory.Exists(directory) && Directory.GetFiles(directory, "original-*.record").Length != 0;
                            recovery.Add(file.DirectoryName, needsRecovery);
                        }
                        if (kind == UnityFsRepacker.SourceKind.NeedsConversion || needsRecovery)
                            pending.Add(path);
                        else if (kind == UnityFsRepacker.SourceKind.Unsupported)
                            Settle(path, InfoBundleOptimizer.Result.Unsupported, 0, 0);
                        else
                            Settle(path, kind == UnityFsRepacker.SourceKind.FastLayout
                                ? InfoBundleOptimizer.Result.FastLayout : InfoBundleOptimizer.Result.AlreadyOptimized,
                                length, modified);
                    }
                    catch (Exception e)
                    {
                        Log("Cannot inspect " + path + ": " + e.Message);
                        Settle(path, InfoBundleOptimizer.Result.Failed, 0, 0);
                    }
                }
                if (pending.Count != 0 && !cancelled)
                {
                    try { child.Run(CacheDirectory, pending, MemoryBudgetBytes, Log, name => current = name, Settle); }
                    catch (Exception error)
                    {
                        if (!child.SafeToRetry || cancelled) throw;
                        pending.RemoveAll(settled.Contains);
                        Log("Converter unavailable, remaining files=" + pending.Count + ": " + error);
                        if (pending.Count > 0 && !cancelled) ConvertLocally(pending.ToArray());
                    }
                }
            }
            catch (Exception e) { Log("x64 converter failed: " + e); }
            finally
            {
                foreach (var path in paths)
                    if (!settled.Contains(path)) Settle(path, InfoBundleOptimizer.Result.Failed, 0, 0);
                current = null;
                done = true;
            }
        }

        private void ConvertLocally(string[] files)
        {
            const long limit = 800L * 1048576;
            long budget = MemoryBudgetBytes == 0 ? limit : Math.Min(limit, MemoryBudgetBytes);
            using (var batch = new InfoBundleOptimizationBatch(files, budget, Math.Max(1, Environment.ProcessorCount - 1)))
            {
                if (cancelled) return;
                batch.Start();
                try
                {
                    while (true)
                    {
                        bool complete = batch.Done;
                        batch.Drain(Log, null);
                        InfoBundleOptimizationBatch.SettledFile file;
                        while (batch.TryDequeueSettled(out file))
                            Settle(file.Path, file.Result, file.Length, file.Modified);
                        if (complete || cancelled) return;
                        current = batch.Current;
                        Thread.Sleep(40);
                    }
                }
                finally
                {
                    batch.Dispose();
                    batch.WaitUntilDone();
                }
            }
        }

        private void Settle(string path, InfoBundleOptimizer.Result result, long length, long modified)
        {
            lock (sync)
            {
                if (!settled.Add(path)) throw new IOException("Duplicate conversion result");
                if (result != InfoBundleOptimizer.Result.Unsupported && result != InfoBundleOptimizer.Result.Failed)
                    prepared.Add(new PreparedFile { Path = path, Length = length, Modified = modified });
                results.Enqueue(new KeyValuePair<string, InfoBundleOptimizer.Result>(path, result));
            }
        }

        internal bool TryDequeueSettled(out string path, out InfoBundleOptimizer.Result result)
        {
            lock (sync)
            {
                if (results.Count != 0)
                {
                    var item = results.Dequeue();
                    path = item.Key;
                    result = item.Value;
                    return true;
                }
            }
            path = null;
            result = InfoBundleOptimizer.Result.Failed;
            return false;
        }

        private void Log(string text) { lock (sync) logs.Enqueue(text); }

        internal void Drain(Action<string> info)
        {
            string[] messages;
            lock (sync) { messages = logs.ToArray(); logs.Clear(); }
            foreach (var message in messages) info(message);
        }

        public void Dispose()
        {
            cancelled = true;
            child.Cancel();
        }
    }
}
