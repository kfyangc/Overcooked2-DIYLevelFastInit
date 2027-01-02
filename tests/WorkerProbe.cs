using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;

namespace CacheProbe
{
    /// <summary>Exercise the actual plugin's embedded worker from CLR or game Mono without loading Unity.</summary>
    internal static partial class Entry
    {
        const int MiB = 1048576;
        const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        static string _root;
        static Type type;
        static long budget = 6144L * MiB;

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }

        static Dictionary<string, string> Run(string cache, bool worker, params string[] files)
        {
            type.GetField("CacheDirectory", Flags).SetValue(null, cache);
            type.GetField("MemoryBudgetBytes", Flags).SetValue(null, budget);
            var logs = new List<string>();
            var results = new Dictionary<string, string>();
            using (var batch = (IDisposable)Activator.CreateInstance(type, Flags, null, new object[] { files }, null))
            {
                type.GetMethod("Start", Flags).Invoke(batch, null);
                var timer = Stopwatch.StartNew();
                while (!(bool)type.GetProperty("Done", Flags).GetValue(batch, null))
                {
                    Check(timer.Elapsed.TotalSeconds < 60, "Worker timeout");
                    Thread.Sleep(20);
                }
                type.GetMethod("Drain", Flags).Invoke(batch, new object[] { new Action<string>(logs.Add) });
                foreach (var line in logs) Console.WriteLine(line);
                Check(!logs.Exists(line => line.Contains("invalid original record retained")), "False recovery warning");
                Check(logs.Exists(line => line.Contains("x64 converter PID") && line.Contains(budget == 0 ? "budget=auto" : "6442450944")) == worker, "Unexpected worker handshake");
                if (worker && budget == 0)
                    Check(logs.Exists(line => line.StartsWith("automatic conversion budget: ")), "Missing worker budget sample");
                var args = new object[] { null, null };
                while ((bool)type.GetMethod("TryDequeueSettled", Flags).Invoke(batch, args))
                    results.Add((string)args[0], args[1].ToString());
                var stamps = (Array)type.GetProperty("PreparedFiles", Flags).GetValue(batch, null);
                int success = 0;
                foreach (var result in results.Values)
                    if (result != "Failed" && result != "Unsupported") success++;
                Check(stamps.Length == success, "Unexpected stamp count");
                foreach (var stamp in stamps)
                {
                    Type t = stamp.GetType();
                    var file = new FileInfo((string)t.GetField("Path", Flags).GetValue(stamp));
                    Check((long)t.GetField("Length", Flags).GetValue(stamp) == file.Length, "Length mismatch");
                    Check((long)t.GetField("Modified", Flags).GetValue(stamp) == file.LastWriteTimeUtc.Ticks, "Stamp mismatch");
                }
            }
            return results;
        }

        static void CheckCancellation(string cache)
        {
            var files = new string[16];
            for (int i = 0; i < files.Length; i++) files[i] = Lzma("cancel", "s_cancel_" + i);
            type.GetField("CacheDirectory", Flags).SetValue(null, cache);
            var logs = new List<string>();
            var batch = (IDisposable)Activator.CreateInstance(type, Flags, null, new object[] { files }, null);
            var timer = Stopwatch.StartNew();
            try
            {
                type.GetMethod("Start", Flags).Invoke(batch, null);
                while (!logs.Exists(line => line.Contains("x64 converter PID")))
                {
                    Check(timer.Elapsed.TotalSeconds < 10, "No worker to cancel");
                    type.GetMethod("Drain", Flags).Invoke(batch, new object[] { new Action<string>(logs.Add) });
                    Thread.Sleep(1);
                }
            }
            finally { batch.Dispose(); }
            while (!(bool)type.GetProperty("Done", Flags).GetValue(batch, null))
            {
                Check(timer.Elapsed.TotalSeconds < 60, "Worker did not stop after cancellation");
                Thread.Sleep(10);
            }
            var classify = type.Assembly.GetType("DIYLevelFastInit.BundleCodecs.UnityFsRepacker").GetMethod("Classify", Flags);
            foreach (var path in files)
            {
                var kind = classify.Invoke(null, new object[] { path }).ToString();
                Check(kind == "NeedsConversion" || kind == "AlreadyHighCompression", "Invalid file after cancellation");
            }
        }

        public static int Main(string[] args)
        {
            bool unix = Path.DirectorySeparatorChar == '/';
            Check(unix || IntPtr.Size == 4, "Expected 32-bit Windows host");
            type = Assembly.Load(File.ReadAllBytes(unix ? Environment.GetEnvironmentVariable("FASTINIT_DLL") : args[0])).GetType("DIYLevelFastInit.ConversionBatch", true);
            _root = Path.Combine(Path.GetTempPath(), "worker-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            try
            {
                var cache = Path.Combine(_root, "测试 cache");
                var info = Lzma("厨房 A", "info_test");
                var shared = Lzma("shared", "common01");
                var raw = Bundle("厨房 B", "s_test", new byte[32768], 32768, 0);
                var broken = Bundle("坏图", "info_bad", new byte[12], 128, 1);
                var first = Run(cache, true, info, shared, raw, broken, info);
                Check(first.Count == 4 && first[info] == "Replaced" && first[shared] == "Replaced", "Conversion failed");
                Check(first[raw] == "FastLayout" && (first[broken] == "Failed" || first[broken] == "Unsupported"), "Isolation failed");
                // A leftover lock alone should not restart the converter.
                var locks = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(info), ".diylevel-fastinit"));
                File.WriteAllBytes(Path.Combine(locks.FullName, "replace.lock"), new byte[0]);
                var warm = Run(cache, false, info, shared, raw);
                Check(warm[info] == "AlreadyOptimized" && warm[shared] == "AlreadyOptimized", "Warm batch");
                var pending = Lzma("pending", "info_new");
                var failed = Run(raw, false, pending, info);
                Check(failed[pending] == "Replaced" && failed[info] == "AlreadyOptimized", "Launch failure must fall back to in-process conversion");
                budget = 0;
                pending = Lzma("pending", "info_auto");
                Check(Run(cache, true, pending)[pending] == "Replaced", "Auto budget conversion failed");
                var siblings = new string[64];
                for (int i = 0; i < siblings.Length; i++) siblings[i] = Lzma("siblings", "s_test_" + i);
                var parallel = Run(cache, true, siblings);
                foreach (string file in siblings) Check(parallel[file] == "Replaced", "Concurrent cleanup failed: " + file);
                Check(Directory.GetFiles(Path.Combine(_root, "siblings"), "*.record", SearchOption.AllDirectories).Length == 0,
                    "Concurrent cleanup left recovery records behind");
                Console.WriteLine("PASS 64 same-directory replacements without leftover records");
                CheckCancellation(cache);
                Check(Directory.GetFiles(cache).Length == 0, "Worker file retained");
                Console.WriteLine("PASS converter host, embedded x64 converter, warm bypass, unicode, stamps, isolated failure, cleanup");
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
            finally { Directory.Delete(_root, true); }
        }
    }
}
