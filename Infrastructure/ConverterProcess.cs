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
        internal bool Dispatched { get; private set; }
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
            using (var launch = new ConverterLaunch(log))
            using (var process = new Process())
            {
                process.StartInfo = launch.Prepare(cache);
                if (cancelled) return;
                if (!process.Start()) throw new IOException("Cannot start converter");
                try
                {
                    var output = process.StandardOutput;
                    var writer = process.StandardInput;
                    // A stalled host has no file names until the handshake completes.
                    var gate = new object();
                    bool ready = false;
                    using (var timeout = new Timer(_ =>
                    {
                        lock (gate)
                            if (!ready) try { process.Kill(); } catch (Exception) { }
                    }, null, 15000, Timeout.Infinite))
                    {
                        if (output.ReadLine() != ConversionProtocol.Hello) throw new IOException("Invalid x64 handshake");
                        lock (gate) ready = true;
                    }
                    if (cancelled) return;
                    Dispatched = true;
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
    }
}
