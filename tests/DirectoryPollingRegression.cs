using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using DIYLevelFastInit;


namespace CacheProbe
{
    public static class Entry
    {
        private static int Checks;
        private static LevelDirectorySnapshot Read(string path)
        {
            for (int attempt = 0; ; attempt++)
            {
                try { return LevelDirectorySnapshot.Read(path); }
                catch (IOException)
                {
                    if (attempt >= 50) throw;
                    Thread.Sleep(10);
                }
            }
        }
        private static void Check(bool result, string name)
        {
            Checks++;
            if (!result) throw new Exception(name);
            Console.WriteLine("PASS " + name);
        }
        private static LevelDirectorySnapshot Await(LevelDirectoryPoller poller, int milliseconds)
        {
            Stopwatch time = Stopwatch.StartNew();
            while (time.ElapsedMilliseconds < milliseconds)
            {
                LevelDirectorySnapshot snapshot; string error;
                if (poller.TryTake(out snapshot, out error))
                {
                    if (error != null) throw new Exception(error);
                    return snapshot;
                }
                Thread.Sleep(10);
            }
            throw new Exception("poll deadline exceeded");
        }
        public static int Main(string[] args) { return Run(); }
        public static int Run()
        {
            try
            {
                string root = null;
                if (string.IsNullOrEmpty(root)) root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "files-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(root);
                string set = Path.Combine(root, "set-\u5730\u56fe"), nested = Path.Combine(set, ".diylevel-fastinit");
                Directory.CreateDirectory(set);
                string info = Path.Combine(set, "info_test"), scene = Path.Combine(set, "s_old"), latest = Path.Combine(set, "s_latest");
                File.WriteAllText(info, "metadata"); File.WriteAllText(scene, "scene"); File.WriteAllText(latest, "latest");
                File.SetLastWriteTimeUtc(scene, new DateTime(2020, 1, 1)); File.SetLastWriteTimeUtc(latest, new DateTime(2030, 1, 1));
                LevelDirectorySnapshot baseline = Read(root);
                Check(baseline.Sets.Count == 1, "unicode set discovery");
                Check(baseline.Sets[set].Files.Length == 3, "top-level files enumerated exactly once");
                Check(baseline.SameAs(Read(root)), "unchanged metadata matches");
                File.WriteAllText(Path.Combine(set, "metadata.json"), "{}");
                Check(baseline.SameAs(Read(root)), "native metadata writes do not trigger refresh");
                using (FileStream locked = new FileStream(info, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    Check(baseline.SameAs(Read(root)), "locked payload does not require content reads");
                Directory.CreateDirectory(nested); File.WriteAllText(Path.Combine(nested, "original.bundle"), "backup");
                Check(baseline.SameAs(Read(root)), "recovery subdirectory ignored");
                DateTime before = File.GetLastWriteTimeUtc(scene);
                File.SetLastWriteTimeUtc(scene, before.AddMinutes(1));
                Check(!baseline.SameAs(Read(root)), "scene modification below max mtime detected");
                File.SetLastWriteTimeUtc(scene, before);
                File.WriteAllText(scene, "scene-longer"); File.SetLastWriteTimeUtc(scene, before);
                Check(!baseline.SameAs(Read(root)), "same timestamp length change detected");
                File.WriteAllText(scene, "scene"); File.SetLastWriteTimeUtc(scene, before);
                Check(baseline.SameAs(Read(root)), "reverted metadata matches");
                string renamed = Path.Combine(set, "s_renamed"); File.Move(scene, renamed);
                Check(!baseline.SameAs(Read(root)), "scene rename detected"); File.Move(renamed, scene);
                File.Delete(scene);
                Check(!baseline.SameAs(Read(root)), "non-maximum scene deletion detected");
                File.WriteAllText(scene, "scene"); File.SetLastWriteTimeUtc(scene, before);
                DateTime infoTime = File.GetLastWriteTimeUtc(info);
                File.WriteAllText(info, "METADATA"); File.SetLastWriteTimeUtc(info, infoTime.AddSeconds(1));
                LevelDirectorySnapshot changedInfo = Read(root);
                Check(!LevelDirectorySnapshot.SameInfo(baseline.Sets[set], changedInfo.Sets[set]), "same-length info overwrite detected by UTC ticks");
                Check(!baseline.SameAs(changedInfo), "info overwrite requests refresh");
                baseline.UpdateBundle(info, new FileInfo(info).Length, File.GetLastWriteTimeUtc(info).Ticks);
                Check(baseline.SameAs(changedInfo), "normal conversion stamp does not trigger refresh");
                string empty = Path.Combine(root, "new-empty-set"); Directory.CreateDirectory(empty);
                Check(Read(root).Sets.Count == 2, "empty added directory detected"); Directory.Delete(empty);
                string alternate = Path.Combine(root, "renamed-set"); Directory.Move(set, alternate);
                Check(!changedInfo.SameAs(Read(root)), "set directory rename detected"); Directory.Move(alternate, set);
                using (LevelDirectoryPoller poller = new LevelDirectoryPoller(root))
                {
                    LevelDirectorySnapshot first = Await(poller, 2000);
                    Check(first.SameAs(Read(root)), "initial background scan published");
                    Stopwatch cadence = Stopwatch.StartNew();
                    File.WriteAllText(scene, "polled change");
                    LevelDirectorySnapshot periodic = Await(poller, 15000);
                    Check(cadence.ElapsedMilliseconds >= 4500, "real five-second polling cadence");
                    Check(!first.SameAs(periodic), "periodic scan sees external scene update");
                    Check(Read(root).SameAs(periodic), "periodic result complete");
                    poller.Rescan();
                    Check(Await(poller, 2000).SameAs(periodic), "forced refresh scan without waiting five seconds");
                    poller.Rescan(() => true);
                    var recovered = Await(poller, 2000);
                    Check(recovered.RecoveredFile && recovered.SameAs(periodic), "file access recovery survives unchanged metadata");
                    poller.Rescan(() => false);
                    Check(!Await(poller, 2000).RecoveredFile, "new plan clears the recovery signal");
                    poller.Dispose();
                    Thread worker = (Thread)typeof(LevelDirectoryPoller).GetField("_worker", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(poller);
                    Check(worker.Join(2000), "shutdown wakes and stops worker");
                    poller.Rescan(); poller.Dispose();
                    Check(!worker.IsAlive, "rescan and repeated dispose do not revive worker");
                }
                string errorRoot = Path.Combine(root, "missing-root");
                using (LevelDirectoryPoller poller = new LevelDirectoryPoller(errorRoot))
                {
                    Stopwatch deadline = Stopwatch.StartNew(); bool sawError = false;
                    while (deadline.ElapsedMilliseconds < 2000)
                    {
                        LevelDirectorySnapshot snapshot; string error;
                        if (poller.TryTake(out snapshot, out error)) { sawError = snapshot == null && !string.IsNullOrEmpty(error); break; }
                        Thread.Sleep(10);
                    }
                    Check(sawError, "failed scan distinct from empty catalog");
                    Directory.CreateDirectory(errorRoot); poller.Rescan();
                    Check(Await(poller, 2000).Sets.Count == 0, "successful empty scan supports removing last set");
                }
                Console.WriteLine("PASS " + Checks + " checks; runtime " + Environment.Version);
                return 0;
            }
            catch (Exception error) { Console.WriteLine(error); return 1; }
        }
    }
}
