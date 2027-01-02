using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace DIYLevelFastInit
{
    /// <summary>One private pipe pair and a unique executable for each conversion batch.</summary>
    internal sealed class ConverterProcess
    {
        private const string Resource = "DIYLevelConverter.exe";
        private volatile bool cancelled;
        private StreamWriter input;

        internal void Cancel()
        {
            cancelled = true;
            CloseInput();
        }

        private void CloseInput()
        {
            var writer = Interlocked.Exchange(ref input, null);
            if (writer == null) return;
            try { writer.Close(); } catch (IOException) { }
        }

        internal void Run(string cache, List<string> paths, long budget, Action<string> log,
            Action<string> current, Action<string, InfoBundleOptimizer.Result, long, long> settle)
        {
            Directory.CreateDirectory(cache);
            string exe = Path.Combine(cache, "DIYLevelConverter-" + Guid.NewGuid().ToString("N") + ".exe");
            bool created = false;
            try
            {
                using (var resource = typeof(ConverterProcess).Assembly.GetManifestResourceStream(Resource))
                {
                    if (resource == null) throw new IOException("Missing embedded " + Resource);
                    using (var file = new FileStream(exe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        created = true;
                        var bytes = new byte[16384];
                        int count;
                        while ((count = resource.Read(bytes, 0, bytes.Length)) > 0) file.Write(bytes, 0, count);
                    }
                }
                if (cancelled) return;
                using (var process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo(exe)
                    {
                        UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
                        WorkingDirectory = cache, RedirectStandardInput = true, RedirectStandardOutput = true
                    };
                    if (!process.Start()) throw new IOException("Cannot start " + Resource);
                    try
                    {
                        var output = process.StandardOutput;
                        var writer = process.StandardInput;
                        if (output.ReadLine() != ConversionProtocol.Hello) throw new IOException("Invalid x64 handshake");
                        log("x64 converter PID " + process.Id + ", files=" + paths.Count + ", budget=" + (budget == 0 ? "auto" : budget.ToString()));
                        writer.WriteLine(ConversionProtocol.Hello);
                        writer.WriteLine(budget);
                        writer.WriteLine(paths.Count);
                        foreach (var path in paths)
                        {
                            if (cancelled) return;
                            writer.WriteLine(ConversionProtocol.Encode(path));
                        }
                        writer.Flush();
                        Interlocked.Exchange(ref input, writer);
                        if (cancelled) CloseInput();
                        string line;
                        while ((line = output.ReadLine()) != null)
                        {
                            if (line.StartsWith("L ", StringComparison.Ordinal)) log(ConversionProtocol.Decode(line.Substring(2)));
                            else if (line.StartsWith("C ", StringComparison.Ordinal)) current(ConversionProtocol.Decode(line.Substring(2)));
                            else
                            {
                                var parts = line.Split(' ');
                                if (parts.Length != 5 || parts[0] != "F") throw new IOException("Invalid conversion report");
                                int index = int.Parse(parts[1]);
                                int code = int.Parse(parts[2]);
                                if (index < 0 || index >= paths.Count || !Enum.IsDefined(typeof(InfoBundleOptimizer.Result), code))
                                    throw new IOException("Unknown conversion result");
                                settle(paths[index], (InfoBundleOptimizer.Result)code, long.Parse(parts[3]), long.Parse(parts[4]));
                            }
                        }
                    }
                    finally
                    {
                        CloseInput();
                        process.StandardInput.Close();
                        process.StandardOutput.Close();
                        process.WaitForExit();
                    }
                    if (process.ExitCode != 0) throw new IOException("Converter exited with " + process.ExitCode);
                }
            }
            finally
            {
                if (created)
                {
                    try { File.Delete(exe); }
                    catch (Exception e) { log("Cannot remove " + exe + ": " + e.Message); }
                }
            }
        }
    }
}
