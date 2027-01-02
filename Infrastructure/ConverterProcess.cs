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
        internal bool SafeToRetry { get; private set; } = true;
        private volatile bool cancelled;
        private StreamWriter input;
        private string stage = "launch";
        private int reports;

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

        private bool Handshake(Process process, StreamReader output, StreamWriter writer, List<string> paths, long budget)
        {
            var gate = new object();
            bool ready = false, expired = false;
            // The child cannot start file work while this timer is armed.
            using (var timeout = new Timer(_ =>
            {
                lock (gate)
                {
                    if (ready) return;
                    expired = true;
                    try { process.Kill(); } catch (Exception) { }
                }
            }, null, 15000, Timeout.Infinite))
            {
                try
                {
                    stage = "hello";
                    if (output.ReadLine() != ConversionProtocol.Hello) throw new IOException("Invalid x64 handshake");
                    if (cancelled) return false;
                    stage = "send";
                    writer.WriteLine(ConversionProtocol.Hello);
                    writer.WriteLine(budget);
                    writer.WriteLine(paths.Count);
                    foreach (var path in paths)
                    {
                        if (cancelled) return false;
                        writer.WriteLine(ConversionProtocol.Encode(path));
                    }
                    writer.Flush();
                    stage = "ack";
                    string reply = output.ReadLine();
                    if (reply != ConversionProtocol.Ready + paths.Count)
                    {
                        if (reply != null && reply.StartsWith("L ", StringComparison.Ordinal))
                            throw new IOException(ConversionProtocol.Decode(reply.Substring(2)));
                        throw new IOException("Missing or invalid batch acknowledgement");
                    }
                }
                finally
                {
                    lock (gate)
                    {
                        ready = true;
                        if (expired) stage = "handshake-timeout";
                    }
                }
            }
            if (expired) throw new TimeoutException("Converter handshake expired");
            return !cancelled;
        }

        internal void Run(string cache, List<string> paths, long budget, Action<string> log,
            Action<string> current, Action<string, InfoBundleOptimizer.Result, long, long> settle)
        {
            using (var launch = new ConverterLaunch(log))
            {
                var process = new Process();
                StreamWriter writer = null;
                StreamReader output = null;
                bool started = false;
                int? exit = null;
                try
                {
                    process.StartInfo = launch.Prepare(cache);
                    if (cancelled) return;
                    if (!process.Start()) throw new IOException("Cannot start converter");
                    started = true;
                    SafeToRetry = false;
                    output = process.StandardOutput;
                    writer = process.StandardInput;
                    if (!Handshake(process, output, writer, paths, budget)) return;
                    stage = "start";
                    writer.WriteLine(ConversionProtocol.Start);
                    writer.Flush();
                    Interlocked.Exchange(ref input, writer);
                    writer = null;
                    if (cancelled) CloseInput();
                    log("x64 converter PID " + process.Id + ", files=" + paths.Count + ", budget=" + (budget == 0 ? "auto" : budget.ToString()));
                    stage = "reports";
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
                            reports++;
                        }
                    }
                    if (!cancelled && reports != paths.Count) throw new IOException("Incomplete conversion reports");
                    stage = "exit";
                }
                finally
                {
                    // A broken pipe during cleanup must not replace the original exception.
                    Cleanup("stdin", () => { if (writer != null) writer.Close(); else CloseInput(); }, log);
                    Cleanup("stdout", () => { if (output != null) output.Close(); }, log);
                    if (started)
                    {
                        Cleanup("wait", () =>
                        {
                            if (!process.WaitForExit(15000)) return;
                            SafeToRetry = true;
                            exit = process.ExitCode;
                        }, log);
                    }
                    Cleanup("dispose", process.Dispose, log);
                    log("Converter stage=" + stage + ", exit=" + (exit.HasValue ? exit.Value.ToString() : "unknown")
                        + ", reports=" + reports + "/" + paths.Count + ", cancelled=" + cancelled);
                }
                if (exit != 0) throw new IOException("Converter did not exit successfully");
            }
        }

        private static void Cleanup(string operation, Action action, Action<string> log)
        {
            try { action(); }
            catch (Exception error) { log("Converter cleanup " + operation + ": " + error.Message); }
        }
    }
}
