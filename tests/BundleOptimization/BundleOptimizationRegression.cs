using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using DIYLevelFastInit;
using DIYLevelFastInit.BundleCodecs;

namespace CacheProbe
{
    internal static partial class Entry
    {
        private const long MiB = 1024 * 1024;
        private static string _root;
        private static int _checks;

        private static void Check(bool condition, string description)
        {
            if (!condition) throw new Exception(description);
            _checks++;
        }

        private static byte[] Hash(string path)
        {
            using (FileStream stream = File.OpenRead(path))
            using (SHA256 hash = SHA256.Create())
                return hash.ComputeHash(stream);
        }

        private static bool Same(byte[] left, byte[] right)
        {
            return BitConverter.ToString(left) == BitConverter.ToString(right);
        }

        private static byte[] Pattern(int length)
        {
            byte[] bytes = new byte[length];
            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)i;
            return bytes;
        }

        private static string Raw(string directory, string name)
        {
            byte[] plain = Pattern(UnityFsRepacker.ChunkSize);
            return Bundle(directory, name, plain, plain.Length, 0);
        }

        private static void ExpectException<T>(Action action, string description) where T : Exception
        {
            try { action(); }
            catch (T) { _checks++; return; }
            throw new Exception(description);
        }

        private static void CheckWorkDirectoryClean(string path)
        {
            string work = Path.Combine(Path.GetDirectoryName(path), ".diylevel-fastinit");
            Check(!Directory.Exists(work), "completed conversion did not clean its work directory");
        }

        private static void Wait(InfoBundleOptimizationBatch batch)
        {
            Stopwatch timer = Stopwatch.StartNew();
            batch.Start();
            while (!batch.Done)
            {
                batch.Drain(Console.WriteLine);
                if (timer.ElapsedMilliseconds > 60000) throw new Exception("bundle optimization timed out");
                Thread.Sleep(2);
            }
            batch.Drain(Console.WriteLine);
            Check(batch.ReservedBytes == 0, "batch leaked memory reservation");
        }

        private static void CodecRoundTrip()
        {
            string source = Lzma("codec", "info_source");
            Check(UnityFsRepacker.Classify(source) == UnityFsRepacker.SourceKind.NeedsConversion, "synthetic fixture is LZMA");
            byte[] original = Hash(source);
            string serial = Path.Combine(Path.GetDirectoryName(source), "serial");
            UnityFsRepacker.ConversionResult receipt = UnityFsRepacker.Convert(source, serial, null);
            UnityFsRepacker.ValidateConverted(source, serial, receipt, null);
            Check(receipt.DataLength == 2 * MiB && receipt.BlockCount == 16, "unexpected conversion length or block count");
            using (SHA256 expected = SHA256.Create())
                Check(Same(receipt.DataHash, expected.ComputeHash(Pattern((int)(2 * MiB)))), "decoded fixture differs from independent pattern");
            Check(Same(original, Hash(source)), "codec rewrote source");
            Check(UnityFsRepacker.Classify(serial) == UnityFsRepacker.SourceKind.AlreadyHighCompression, "output is not validated HC");
            string parallel = Path.Combine(Path.GetDirectoryName(source), "parallel");
            UnityFsRepacker.WorkPlan plan = UnityFsRepacker.Plan(source, 800 * MiB, 4);
            Check(plan.Parallel, "large decoded source must use parallel encoding");
            using (BundleWorkScheduler scheduler = new BundleWorkScheduler(4))
            {
                UnityFsRepacker.ConversionResult converted = null;
                BundleWorkScheduler.Job job = scheduler.QueueParallelFile(
                    delegate { converted = UnityFsRepacker.Convert(source, parallel, null, null, scheduler, plan); });
                scheduler.Wait(job, null);
                UnityFsRepacker.ValidateConverted(source, parallel, converted, null);
                Check(scheduler.BlockJobsQueued == converted.BlockCount && scheduler.PeakWorkers <= 4, "parallel CPU/block accounting");
            }
            Check(Same(Hash(serial), Hash(parallel)), "parallel and serial output differ");
            using (FileStream corrupt = new FileStream(parallel, FileMode.Open, FileAccess.ReadWrite))
            {
                corrupt.Position = corrupt.Length - 1;
                int last = corrupt.ReadByte();
                corrupt.Position--;
                corrupt.WriteByte((byte)(last ^ 1));
            }
            ExpectException<IOException>(() => UnityFsRepacker.ValidateConverted(source, parallel, receipt, null), "corrupted output was accepted");
            ExpectException<OperationCanceledException>(() => UnityFsRepacker.Convert(source, parallel + "-cancel", () => true), "cancelled codec ran");
            Check(Same(original, Hash(source)), "cancelled conversion rewrote source");
        }

        private static void FastLayoutAndIdempotence()
        {
            string raw = Raw("raw", "info_raw");
            Check(UnityFsRepacker.Classify(raw) == UnityFsRepacker.SourceKind.FastLayout, "raw layout must not be reconverted on startup");
            string parent = Path.GetDirectoryName(raw);
            DateTime stamp = new DateTime(2020, 2, 3, 4, 5, 6, DateTimeKind.Utc);
            Directory.SetLastWriteTimeUtc(parent, stamp);
            byte[] original = Hash(raw);
            long ticks = File.GetLastWriteTimeUtc(raw).Ticks;
            using (InfoBundleOptimizationBatch batch = new InfoBundleOptimizationBatch(new[] { raw }, 800 * MiB, 2))
            {
                Wait(batch);
                Check(batch.Completed == 1 && batch.Failed == 0 && batch.PreparedFiles.Length == 1, "raw readiness receipt missing");
                Check(batch.BlockJobsQueued == 0, "raw source was reconverted");
            }
            Check(Same(original, Hash(raw)) && File.GetLastWriteTimeUtc(raw).Ticks == ticks, "fast layout was rewritten");
            Check(Directory.GetLastWriteTimeUtc(parent) == stamp, "fast layout changed directory fingerprint");

            string source = Lzma("idempotent", "custom_recipes");
            Check(InfoBundleOptimizer.Optimize(source, null, null) == InfoBundleOptimizer.Result.Replaced, "LZMA optimization failed");
            Check(UnityFsRepacker.IsHighCompression(source), "replacement is not HC");
            string work = Path.Combine(Path.GetDirectoryName(source), ".diylevel-fastinit");
            // Standalone optimization may leave locks. Batch cleanup is checked separately.
            Check(!Directory.Exists(work) || Directory.GetFiles(work, "original-*").Length == 0, "successful optimization retained backup");
            byte[] optimized = Hash(source);
            ticks = File.GetLastWriteTimeUtc(source).Ticks;
            Check(InfoBundleOptimizer.Optimize(source, null, null) == InfoBundleOptimizer.Result.AlreadyOptimized, "HC was not recognized on second startup");
            Check(Same(optimized, Hash(source)) && File.GetLastWriteTimeUtc(source).Ticks == ticks, "idempotent conversion rewrote HC");
        }

        private static void FailedVerificationRollsBack()
        {
            string source = Raw("rollback", "info_test");
            string directory = Path.GetDirectoryName(source);
            string replacement = Path.Combine(directory, "candidate");
            string backup = Path.Combine(directory, "original");
            File.WriteAllText(replacement, "unverified output");
            byte[] original = Hash(source);
            byte[] candidate = Hash(replacement);
            // Supply a wrong output hash at the atomic replacement boundary.
            var commit = typeof(InfoBundleOptimizer).GetMethod("Commit",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            bool accepted = (bool)commit.Invoke(null, new object[] {
                source, replacement, backup, new FileInfo(source).Length, original,
                new FileInfo(replacement).Length, original, directory, null, 0L
            });
            Check(!accepted, "replacement with a mismatched hash was accepted");
            Check(Same(Hash(source), original), "automatic rollback did not restore the source");
            Check(Same(Hash(backup), original), "automatic rollback lost the captured original");
            string[] failed = Directory.GetFiles(directory, "failed-output-*.bundle");
            Check(failed.Length == 1 && Same(Hash(failed[0]), candidate), "failed output was not retained");
        }

        private static void FailedRecoveryIsReportedOnce()
        {
            string source = Raw("failed-recovery", "info_bad");
            string directory = Path.GetDirectoryName(source);
            string replacement = Path.Combine(directory, "absent");
            var commit = typeof(InfoBundleOptimizer).GetMethod("Commit",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            byte[] expected = new byte[32];
            Check(InfoBundleOptimizer.TakeRecoveryWarning() == null, "verified rollback should not alarm players");
            bool accepted = (bool)commit.Invoke(null, new object[] {
                source, replacement, Path.Combine(directory, "no-backup"), new FileInfo(source).Length, expected,
                0L, expected, directory, null, 0L
            });
            string[] warnings = InfoBundleOptimizer.TakeRecoveryWarning();
            Check(!accepted && warnings != null && warnings.Length == 1 && warnings[0] == source,
                "unverified recovery must reach the main thread");
            Check(InfoBundleOptimizer.TakeRecoveryWarning() == null && InfoBundleOptimizer.NeedsRecovery(source),
                "repeat ticks must not replay the same warning");
            Check(InfoBundleOptimizer.Optimize(source, null, null) == InfoBundleOptimizer.Result.Failed,
                "unsafe automatic retry after failed recovery");
        }

        private static void BatchBudgetAndFailure()
        {
            string[] paths = { Lzma("batch1", "info_test"), Lzma("batch2", "s_test"), Lzma("batch3", "custom_recipes") };
            long reserved = UnityFsRepacker.Plan(paths[0], 800 * MiB, 4).ReservationBytes;
            long budget = reserved * 2;
            using (InfoBundleOptimizationBatch batch = new InfoBundleOptimizationBatch(paths, budget, 4))
            {
                Wait(batch);
                Check(batch.Completed == paths.Length && batch.Failed == 0 && batch.PreparedFiles.Length == paths.Length, "batch did not prepare all three file roles");
                Check(batch.PeakReservedBytes <= budget && batch.PeakWorkers <= 4, "batch exceeded configured memory or CPU budget");
                Check(batch.BlockJobsQueued == paths.Length * 16, "large auxiliary/scene/info files must share the parallel pool");
                foreach (string path in paths)
                {
                    Check(UnityFsRepacker.IsHighCompression(path), "batch did not convert source");
                    CheckWorkDirectoryClean(path);
                    Check(Same(Hash(paths[0]), Hash(path)), "batch output differs for equivalent input data");
                }
            }

            string invalid = Path.Combine(_root, "unsupported");
            File.WriteAllText(invalid, "not a UnityFS bundle");
            byte[] invalidHash = Hash(invalid);
            Check(InfoBundleOptimizer.Optimize(invalid, null, null) == InfoBundleOptimizer.Result.Unsupported, "invalid source classified incorrectly");
            Check(Same(invalidHash, Hash(invalid)), "invalid file changed");

            string constrained = Lzma("low-budget", "s_test");
            byte[] original = Hash(constrained);
            using (InfoBundleOptimizationBatch batch = new InfoBundleOptimizationBatch(new[] { constrained }, MiB, 4))
            {
                Wait(batch);
                Check(batch.Completed == 1 && batch.Failed == 1 && batch.PreparedFiles.Length == 0, "unaffordable source was not rejected");
            }
            Check(Same(original, Hash(constrained)), "budget rejection changed original");
            UnityFsRepacker.WorkPlan stale = UnityFsRepacker.Plan(constrained, 800 * MiB, 4);
            File.SetLastWriteTimeUtc(constrained, File.GetLastWriteTimeUtc(constrained).AddSeconds(2));
            long length, ticks;
            Check(InfoBundleOptimizer.Optimize(constrained, null, null, out length, out ticks, null, stale)
                == InfoBundleOptimizer.Result.Failed, "stale plan was accepted");
            Check(Same(original, Hash(constrained)), "stale-plan rejection changed original");
        }

        private static void DynamicBudget()
        {
            Check(MemoryBudget.Calculate(-1) == 800 * MiB, "fallback on unavailable memory counters");
            Check(MemoryBudget.Calculate(0) == 128 * MiB, "low memory floor");
            Check(MemoryBudget.Calculate(2560 * MiB) == 2304 * MiB, "no fixed game reserve");
            Check(MemoryBudget.Calculate(8192 * MiB) / MiB == 7372, "use 90 percent of available RAM");
            Check(MemoryBudget.Calculate(65536 * MiB) / MiB == 58982, "fixed limit does not apply to auto");
            Check(MemoryBudget.Calculate(1000 * MiB, 400 * MiB, 250 * MiB) == 1150 * MiB, "avoid double counting resident work");
            Check(MemoryBudget.Calculate(1000 * MiB, 400 * MiB, 600 * MiB) == 1300 * MiB, "credit capped by reservations");
            Check(MemoryBudget.Calculate(1000 * MiB, 400 * MiB, -MiB) == 900 * MiB, "no negative credit");
            var paths = new[] { Lzma("auto", "info_a"), Lzma("auto", "s_b"), Lzma("auto", "s_c"), Lzma("auto", "s_d") };
            var plan = UnityFsRepacker.Plan(paths[0], long.MaxValue, 2);
            int samples = 0;
            using (var batch = new InfoBundleOptimizationBatch(paths, long.MaxValue, 2, reserved =>
            {
                samples++;
                if (samples == 2) return MiB;
                if (samples == 3) return plan.SerialBytes;
                return long.MaxValue;
            }))
            {
                Wait(batch);
                Check(samples == 4 && batch.MemoryWaits >= 2, "resample at refill, pause under pressure, resume on recovery");
                Check(batch.Completed == 4 && batch.Failed == 0, "budget dip must not interrupt active files");
                Check(batch.BlockJobsQueued == 48, "only the third file should run serially");
            }
            var low = Lzma("auto-low", "info_low");
            byte[] before = Hash(low);
            using (var batch = new InfoBundleOptimizationBatch(new[] { low }, long.MaxValue, 2, reserved => MiB))
            {
                Wait(batch);
                Check(batch.Completed == 1 && batch.Failed == 1 && Same(before, Hash(low)), "no deadlock or overwrite when serial cannot fit");
            }
        }

        public static int Main(string[] args)
        {
            _checks = 0;
            if (args.Length == 2 && args[0] == "--pipe-test") return FaultWorker(args[1]);
            if (args.Length == 2 && args[0] == "--audit") return Audit(args[1]);
            _root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bundle-fixtures-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            try
            {
                CodecRoundTrip();
                Isolation();
                ConverterFailures();
                FastLayoutAndIdempotence();
                FailedVerificationRollsBack();
                FailedRecoveryIsReportedOnce();
                BatchBudgetAndFailure();
                DynamicBudget();
                Console.WriteLine("PASS " + _checks + " synthetic codec, optimizer and scheduler assertions");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
            finally
            {
                Directory.Delete(_root, true);
            }
        }
    }
}
