using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace DIYLevelFastInit
{
    /// <summary>Processes one batch from a parent-owned pipe without loading Unity or BepInEx.</summary>
    internal static class Program
    {
        private static void Log(string text) { Console.WriteLine("L " + ConversionProtocol.Encode(text)); }

        private static int Main()
        {
            if (IntPtr.Size != 8) return 2;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            try
            {
                Console.WriteLine(ConversionProtocol.Hello);
                if (Console.ReadLine() != ConversionProtocol.Hello) return 4;
                long budget = long.Parse(Console.ReadLine());
                int count = int.Parse(Console.ReadLine());
                if (count <= 0 || count > 1000000 || budget < 0 || budget > MemoryBudget.FixedCeiling) return 2;
                var paths = new string[count];
                var indices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < count; i++)
                {
                    paths[i] = Path.GetFullPath(ConversionProtocol.Decode(Console.ReadLine()));
                    indices.Add(paths[i], i);
                }
                // No file work until the parent has disarmed its handshake timeout.
                Console.WriteLine(ConversionProtocol.Ready + count);
                if (Console.ReadLine() != ConversionProtocol.Start) return 5;
                var sample = budget == 0 ? MemoryBudget.CreateSampler() : null;
                using (var batch = new InfoBundleOptimizationBatch(paths, budget == 0 ? long.MaxValue : budget,
                    Math.Max(1, Environment.ProcessorCount - 1), sample))
                {
                    // EOF also covers abrupt game shutdown. Never interrupt an atomic replacement.
                    var watcher = new Thread(() =>
                    {
                        try { Console.ReadLine(); }
                        catch (IOException) { }
                        finally { batch.Dispose(); }
                    }) { IsBackground = true };
                    watcher.Start();
                    batch.Start();
                    try
                    {
                        string last = null;
                        while (true)
                        {
                            bool done = batch.Done;
                            batch.Drain(Log, null);
                            InfoBundleOptimizationBatch.SettledFile file;
                            while (batch.TryDequeueSettled(out file))
                            {
                                Console.WriteLine("F {0} {1} {2} {3}", indices[file.Path],
                                    (int)file.Result, file.Length, file.Modified);
                            }
                            if (done) break;
                            string current = batch.Current;
                            if (current != null && current != last)
                                Console.WriteLine("C " + ConversionProtocol.Encode(current));
                            last = current;
                            Thread.Sleep(40);
                        }
                        return batch.Completed == count ? 0 : 3;
                    }
                    finally
                    {
                        batch.Dispose();
                        batch.WaitUntilDone();
                    }
                }
            }
            catch (Exception e)
            {
                try { Log(e.ToString()); } catch (IOException) { }
                return 1;
            }
        }
    }
}
