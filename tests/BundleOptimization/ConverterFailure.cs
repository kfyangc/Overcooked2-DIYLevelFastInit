using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using DIYLevelFastInit;

namespace DIYLevelFastInit
{
    // Start this test executable as a worker with a scripted pipe failure.
    internal sealed class ConverterLaunch : IDisposable
    {
        internal ConverterLaunch(Action<string> log) { }
        public void Dispose() { }
        internal ProcessStartInfo Prepare(string scenario)
        {
            var start = new ProcessStartInfo(Environment.ProcessPath)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true
            };
            if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet")
                start.ArgumentList.Add(typeof(ConverterLaunch).Assembly.Location);
            start.ArgumentList.Add("--pipe-test");
            start.ArgumentList.Add(scenario);
            return start;
        }
    }
}

namespace CacheProbe
{
    internal static partial class Entry
    {
        private static int FaultWorker(string scenario)
        {
            Console.WriteLine(ConversionProtocol.Hello);
            if (Console.ReadLine() != ConversionProtocol.Hello) return 9;
            if (scenario == "early") return 24;
            Console.ReadLine();
            int count = int.Parse(Console.ReadLine());
            var files = new string[count];
            for (int i = 0; i < count; i++) files[i] = ConversionProtocol.Decode(Console.ReadLine());
            if (scenario == "reject") return 21;
            Console.WriteLine("READY " + count);
            if (Console.ReadLine() != "START") return 10;
            if (scenario == "partial")
            {
                Console.WriteLine("F 0 " + (int)InfoBundleOptimizer.Result.Failed + " 0 0");
                return 22;
            }
            if (scenario == "bad-report")
            {
                using (File.Open(files[0], FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Console.WriteLine("invalid");
                    Thread.Sleep(300);
                }
                return 23;
            }
            return 0;
        }

        private static void ConverterFailures()
        {
            foreach (string scenario in new[] { "early", "reject", "partial", "bad-report", "short" })
            {
                var files = new string[scenario == "early" ? 35 : 2];
                for (int i = 0; i < files.Length; i++) files[i] = Lzma(scenario, "s_" + i);
                ConversionBatch.CacheDirectory = scenario;
                var logs = new List<string>();
                using (var batch = new ConversionBatch(files))
                {
                    var timer = Stopwatch.StartNew();
                    batch.Start();
                    while (!batch.Done && timer.ElapsedMilliseconds < 20000) Thread.Sleep(10);
                    Check(batch.Done, scenario + " stalled");
                    batch.Drain(logs.Add);
                    var results = new Dictionary<string, InfoBundleOptimizer.Result>();
                    while (batch.TryDequeueSettled(out var path, out var result)) results.Add(path, result);
                    Check(results.Count == files.Length, scenario + " lost pending work: " + string.Join(" / ", logs));
                    for (int i = 1; i < files.Length; i++)
                        Check(results[files[i]] == InfoBundleOptimizer.Result.Replaced, scenario + " failed to retry " + i);
                    Check(results[files[0]] == (scenario == "partial" ? InfoBundleOptimizer.Result.Failed :
                        InfoBundleOptimizer.Result.Replaced), scenario + " repeated a completed result or raced the child");
                    string exit = scenario == "early" ? "24" : scenario == "reject" ? "21" :
                        scenario == "partial" ? "22" : scenario == "bad-report" ? "23" : "0";
                    Check(logs.Exists(s => s.Contains("exit=" + exit) && s.Contains("stage=")), scenario + " missing diagnostics");
                    Check(logs.Exists(s => s.Contains("x64 converter PID")) == (scenario != "reject" && scenario != "early"),
                        "premature handshake");
                }
            }
        }
    }
}
