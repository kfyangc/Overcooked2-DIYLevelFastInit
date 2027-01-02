using System;
using System.IO;
using System.Linq;
using System.Text;
using DIYLevelFastInit;
using DIYLevelFastInit.BundleCodecs;

namespace CacheProbe
{
    internal static partial class Entry
    {
        private static string Cab(string folder, char id, char dependency)
        {
            var target = "CAB-" + new string(dependency, 32);
            var data = new byte[256];
            data[11] = 17;
            data[14] = 1;
            Encoding.ASCII.GetBytes("archive:/" + target + "/" + target + "\0").CopyTo(data, 20);
            return Bundle(Path.Combine("sets", folder), "info_" + folder, data, data.Length, 0, "CAB-" + new string(id, 32));
        }

        private static void Isolation()
        {
            var root = Path.Combine(_root, "sets");
            var a = Cab("a", 'a', 'b');
            var b = Cab("b", 'b', 'c');
            var c = Cab("c", 'c', 'c');
            var d = Lzma(Path.Combine("sets", "d"), "info_d");
            string damaged = Path.Combine(root, "c", "s_bad");
            File.WriteAllText(damaged, "UnityFS\0broken");
            File.WriteAllText(Path.Combine(root, "c", "metadata.json"), "{}");
            var plan = new BundlePlan();
            plan.Discover(root);
            using (var batch = new InfoBundleOptimizationBatch(plan.Files.ToArray()))
            {
                Wait(batch);
                while (batch.TryDequeueSettled(out var path, out var result)) plan.Settle(path, result);
            }
            Check(UnityFsRepacker.IsHighCompression(d), "unrelated LZMA set converted");
            Check(plan.Failures.Count == 1 && plan.Failures.ContainsKey(Path.GetDirectoryName(c)), "one bad scene excludes its cached set");
            foreach (var file in new[] { a, b, c }) plan.Graph.Index(file, false);
            Check(plan.Graph.Dependencies(a, null).SequenceEqual(new[] { c, b }), "transitive CAB dependencies, cycle-safe");
            plan.Finish();
            Check(plan.Allowed().SequenceEqual(new[] { Path.GetDirectoryName(d) }), "only failed set and dependents excluded");
            Check(File.ReadAllText(damaged) == "UnityFS\0broken", "bad original retained");
            File.Delete(damaged);
            var notes = Path.Combine(root, "a", "notes.txt");
            File.WriteAllText(notes, "notes");
            var locked = new BundlePlan();
            using (File.Open(notes, FileMode.Open, FileAccess.Read, FileShare.None))
            using (File.Open(b, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                locked.Discover(root);
                Check(!locked.CanRetry(), "persistent lock does not cause a rescan loop");
            }
            Check(locked.CanRetry(), "unlocking info requests a rescan without a timestamp change");
            Check(!plan.CanRetry(), "a damaged scene does not trigger access retries");
            Check(locked.Allowed().Contains(Path.GetDirectoryName(a)) && locked.Files.Contains(a),
                "locked documentation does not exclude a valid set");
            Check(!locked.Allowed().Contains(Path.GetDirectoryName(b)), "locked info is still excluded");
            var retry = new BundlePlan();
            retry.Discover(root);
            foreach (var file in retry.Files) retry.Settle(file, InfoBundleOptimizer.Result.FastLayout);
            retry.Finish();
            Check(retry.Allowed().SequenceEqual(Directory.GetDirectories(root)), "repair restores original directory order");
            var interrupted = new BundlePlan();
            interrupted.Discover(root);
            interrupted.Settle(a, InfoBundleOptimizer.Result.Replaced);
            interrupted.Finish();
            Check(interrupted.Allowed().SequenceEqual(new[] { Path.GetDirectoryName(a) }), "unsettled files fail closed");
        }

        private static int Audit(string root)
        {
            var plan = new BundlePlan();
            plan.Discover(root);
            int errors = 0, lzma = 0;
            foreach (var file in plan.Files)
            {
                var kind = UnityFsRepacker.Classify(file);
                if (kind == UnityFsRepacker.SourceKind.NeedsConversion) lzma++;
                plan.Settle(file, kind == UnityFsRepacker.SourceKind.Unsupported ?
                    InfoBundleOptimizer.Result.Unsupported : InfoBundleOptimizer.Result.FastLayout);
                try { plan.Graph.Index(file, false); }
                catch (Exception e)
                {
                    if (++errors <= 3) Console.WriteLine(file + ": " + e.Message);
                }
            }
            plan.Finish();
            foreach (var error in plan.Failures) Console.WriteLine(error);
            Console.WriteLine($"sets={plan.Allowed().Length} files={plan.Files.Count} LZMA={lzma} CAB errors={errors} excluded={plan.Failures.Count}");
            return errors + plan.Failures.Count == 0 ? 0 : 1;
        }
    }
}
