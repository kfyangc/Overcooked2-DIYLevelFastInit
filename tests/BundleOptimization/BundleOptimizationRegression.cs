using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using DIYLevelFastInit;
using DIYLevelFastInit.BundleCodecs;

namespace DIYLevelFastInit
{
    // Logging is not part of codec/optimizer behavior under test.
    internal static class StartupTimings
    {
        internal static string Ms(double value) { return value.ToString("F1", System.Globalization.CultureInfo.InvariantCulture); }
    }
}

namespace CacheProbe
{
    internal static class Entry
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

        private static void U16(Stream s, long value) { s.WriteByte((byte)(value >> 8)); s.WriteByte((byte)value); }
        private static void U32(Stream s, long value) { U16(s, value >> 16); U16(s, value); }
        private static void U64(Stream s, long value) { U32(s, value >> 32); U32(s, value); }
        private static void Text(Stream s, string value)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(value);
            s.Write(bytes, 0, bytes.Length);
            s.WriteByte(0);
        }

        // UnityFS v6 with one storage block and a single synthetic node. No game data.
        private static string Bundle(string directory, string name, byte[] packed, int plainLength, int compression)
        {
            string parent = Path.Combine(_root, directory);
            Directory.CreateDirectory(parent);
            string path = Path.Combine(parent, name);
            byte[] metadata;
            using (MemoryStream table = new MemoryStream())
            {
                table.Write(new byte[16], 0, 16);
                U32(table, 1);
                U32(table, plainLength); U32(table, packed.Length); U16(table, compression);
                U32(table, 1);
                U64(table, 0); U64(table, plainLength); U32(table, 0); Text(table, "payload");
                metadata = table.ToArray();
            }
            using (FileStream output = File.Create(path))
            {
                Text(output, "UnityFS"); U32(output, 6); Text(output, "5.x.x"); Text(output, "2017.4.8f1");
                long sizeOffset = output.Position;
                U64(output, 0); U32(output, metadata.Length); U32(output, metadata.Length); U32(output, 64);
                output.Write(metadata, 0, metadata.Length);
                output.Write(packed, 0, packed.Length);
                long length = output.Length;
                output.Position = sizeOffset;
                U64(output, length);
            }
            return path;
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

        private static string Lzma(string directory, string name)
        {
            string fixture = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fixtures", "pattern-2mib.lzma.b64");
            return Bundle(directory, name, Convert.FromBase64String(File.ReadAllText(fixture)), 2 * (int)MiB, 1);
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

        public static int Main()
        {
            _checks = 0;
            _root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bundle-fixtures-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            try
            {
                CodecRoundTrip();
                FastLayoutAndIdempotence();
                FailedVerificationRollsBack();
                FailedRecoveryIsReportedOnce();
                BatchBudgetAndFailure();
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
