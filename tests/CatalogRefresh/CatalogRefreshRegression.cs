using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;

namespace UnityEngine
{
    public class GameObject
    {
        public static bool Frontend = true;
        public bool activeInHierarchy;
        public static GameObject Find(string path) { return Frontend ? new GameObject() : null; }
    }
    public static class Object { public static void Destroy(object value) {} }
    public static class Time { public static float realtimeSinceStartup; }
    public static class Resources { public static int Collections; public static object UnloadUnusedAssets() { Collections++; return null; } }
}
public static class LoadingScreenFlow { public static bool IsLoading; }
public class FrontendOptionsMenu { public UnityEngine.GameObject gameObject = new UnityEngine.GameObject(); }
namespace OC2DIYLevel.CustomArcade
{
    public static class CustomArcadeEntryUI
    {
        public static FrontendOptionsMenu customArcadeSettingsMenu;
        public static List<int> selectorOptions = new List<int>();
    }
}
namespace LevelEditorStub { public class LevelSetInfoSO {} }
namespace OC2DIYLevel
{
    public static class PseudoPrefabManager { public static bool isInCustomLevel; }
    public static class DIYLevelAssetBundleManager
    {
        public static bool IsInitialized = true;
        public static List<KeyValuePair<string, LevelEditorStub.LevelSetInfoSO>> levelSetInfos = new List<KeyValuePair<string, LevelEditorStub.LevelSetInfoSO>>();
    }
}
namespace DIYLevelFastInit
{
    internal class Box<T> { public T Value; }
    internal sealed class SetSnapshot
    {
        public string InfoFileName, DirectoryName;
        public DateTime InfoMtimeUtc;
        public long InfoLength;
        public LevelDirectorySnapshot.FileStamp[] Files;
    }
    internal class LogStub
    {
        internal readonly List<string> Lines = new List<string>();
        public void LogInfo(string value) { Lines.Add(value); }
        public void LogWarning(string value) { Lines.Add(value); }
        public void LogError(string value) { Lines.Add(value); }
        public void LogDebug(string value) { Lines.Add(value); }
    }
    internal static partial class OnDemandResources
    {
        internal static bool IsTransitioning, HasDiySaveSelection, CatalogFilesAreIdle = true;
        internal static int Resets;
        internal static Action AfterDrain;
        internal static void ResetFrontend() { Resets++; }
        internal static IEnumerator WaitForPreview() { yield return null; if (AfterDrain != null) AfterDrain(); }
    }
    internal static class FastInitHost
    {
        internal static IEnumerator Guard(IEnumerator source, string name) { return source; }
    }
    internal class InfoBundleOptimizationBatch : IDisposable
    {
        internal class PreparedFile { internal string Path; internal long Length, Modified; }
        internal static bool Fail;
        internal static Action<string[]> Process, AfterProcessing;
        internal static int Starts;
        private readonly string[] _paths;
        internal bool Done;
        internal int Failed, Completed;
        internal int Total { get { return _paths.Length; } }
        internal PreparedFile[] PreparedFiles = new PreparedFile[0];
        internal InfoBundleOptimizationBatch(string[] paths) { _paths = paths; }
        internal void Start()
        {
            Starts++;
            if (Process != null) Process(_paths);
            List<PreparedFile> prepared = new List<PreparedFile>();
            foreach (string path in _paths)
            {
                FileInfo info = new FileInfo(path);
                prepared.Add(new PreparedFile { Path = path, Length = info.Length, Modified = info.LastWriteTimeUtc.Ticks });
            }
            PreparedFiles = prepared.ToArray(); Failed = Fail ? 1 : 0; Completed = Total; Done = true;
            if (AfterProcessing != null) AfterProcessing(_paths);
        }
        public void Dispose() {}
    }
    public partial class FastInitPlugin
    {
        private bool _patchesReady = true, _destroying, _directoryChanged, _directoryScanFailed, _scanWarningShown, _refreshRetry;
        private static bool _started = true;
        private static bool OptimizeInfoFilesOnStartup = true;
        private static bool Loading, Syncing, InfoFilesPreparing;
        private static int TotalSets, _builtCount, InfoOptimizationDone, InfoOptimizationTotal;
        private static float InfoOptimizationStartedRealtime;
        private static bool QuietDirectoryRefresh;
        private LevelDirectorySnapshot _notifiedDirectory;
        private static string InfoOptimizationProgress;
        private static InfoBundleOptimizationBatch _infoOptimization;
        private static readonly Dictionary<string, SetSnapshot> Snapshots = new Dictionary<string, SetSnapshot>(StringComparer.OrdinalIgnoreCase);
        private static FastInitPlugin Instance;
        private static readonly LogStub Log = new LogStub();
        private LevelDirectorySnapshot _observedDirectory;
        private LevelDirectoryPoller _directoryPoller;
        private float _nextAutomaticSync;
        private static string Root;
        private static bool FailLoad, FailSweep;
        private static int Started, Reloaded, Added, Swept, Healed, Assertions;
        private static void WriteBundleStub(string path, string content) { File.WriteAllText(path, "UnityFS\0" + content); }
        private static string GetDiyPluginDir() { return Root; }
        private static void UpdateInfoOptimization(InfoBundleOptimizationBatch batch) {}
        private void StartCoroutine(IEnumerator source) { Started++; Drive(source); }
        private static void Drive(IEnumerator source)
        {
            Stack<IEnumerator> stack = new Stack<IEnumerator>(); stack.Push(source);
            Stopwatch deadline = Stopwatch.StartNew();
            try
            {
                while (stack.Count != 0)
                {
                    if (deadline.ElapsedMilliseconds > 10000) throw new Exception("coroutine timeout");
                    IEnumerator current = stack.Peek();
                    if (!current.MoveNext()) { stack.Pop(); IDisposable d = current as IDisposable; if (d != null) d.Dispose(); continue; }
                    IEnumerator nested = current.Current as IEnumerator;
                    if (nested != null) stack.Push(nested); else Thread.Sleep(1);
                }
            }
            finally { foreach (IEnumerator item in stack) { IDisposable d = item as IDisposable; if (d != null) d.Dispose(); } }
        }
        private static void UnloadSet(string key)
        {
            OC2DIYLevel.DIYLevelAssetBundleManager.levelSetInfos.RemoveAll(delegate(KeyValuePair<string, LevelEditorStub.LevelSetInfoSO> item) { return item.Key == key; });
            Snapshots.Remove(key);
        }
        private static IEnumerator ReloadSetRoutine(DirectoryInfo directory, Box<bool> done)
        {
            Reloaded++; yield return null; if (FailLoad) yield break;
            Snapshots[directory.FullName] = LevelDirectorySnapshot.ReadSet(directory, null); done.Value = true;
        }
        private static IEnumerator LoadSetRoutine(DirectoryInfo directory, Box<bool> done)
        {
            Added++; yield return null; if (FailLoad) yield break;
            OC2DIYLevel.DIYLevelAssetBundleManager.levelSetInfos.Add(new KeyValuePair<string, LevelEditorStub.LevelSetInfoSO>(directory.FullName, new LevelEditorStub.LevelSetInfoSO()));
            Snapshots[directory.FullName] = LevelDirectorySnapshot.ReadSet(directory, null); done.Value = true;
        }
        private static void SweepSetBundles(LevelEditorStub.LevelSetInfoSO set) { Swept++; if (FailSweep) throw new IOException("simulated native sweep failure"); }
        private static void HealLevelSetButtons() { Healed++; }
        private static void FinishLoading() { Loading = false; }
        private static void Check(bool value, string name)
        {
            Assertions++; if (!value) throw new Exception(name); Console.WriteLine("PASS " + name);
        }
        private static FastInitPlugin Setup()
        {
            string parent = null; if (string.IsNullOrEmpty(parent)) parent = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); Root = Path.Combine(parent, "refresh-" + Guid.NewGuid().ToString("N"));
            string set = Path.GetFullPath(Path.Combine(Root, "levels/set")); Directory.CreateDirectory(set);
            WriteBundleStub(Path.Combine(set, "info_test"), "info");
            WriteBundleStub(Path.Combine(set, "s_first"), "scene");
            WriteBundleStub(Path.Combine(set, "s_max"), "max"); File.SetLastWriteTimeUtc(Path.Combine(set, "s_max"), new DateTime(2030, 1, 1));
            Snapshots.Clear(); Snapshots.Add(set, LevelDirectorySnapshot.ReadSet(new DirectoryInfo(set), null));
            OC2DIYLevel.DIYLevelAssetBundleManager.levelSetInfos.Clear();
            OC2DIYLevel.DIYLevelAssetBundleManager.levelSetInfos.Add(new KeyValuePair<string, LevelEditorStub.LevelSetInfoSO>(set, new LevelEditorStub.LevelSetInfoSO()));
            Loading = Syncing = InfoFilesPreparing = false;
            OptimizeInfoFilesOnStartup = true;
            FailLoad = FailSweep = InfoBundleOptimizationBatch.Fail = false;
            InfoBundleOptimizationBatch.Process = InfoBundleOptimizationBatch.AfterProcessing = null;
            InfoBundleOptimizationBatch.Starts = Started = Reloaded = Added = Swept = Healed = OnDemandResources.Resets = UnityEngine.Resources.Collections = 0;
            OnDemandResources.IsTransitioning = OnDemandResources.HasDiySaveSelection = false;
            OnDemandResources.AfterDrain = null; OnDemandResources.CatalogFilesAreIdle = true;
            OC2DIYLevel.PseudoPrefabManager.isInCustomLevel = false; UnityEngine.GameObject.Frontend = true; LoadingScreenFlow.IsLoading = false;
            UnityEngine.Time.realtimeSinceStartup = 0;
            Instance = new FastInitPlugin(); Instance.EnsureDirectoryPolling(); return Instance;
        }
        private void Poll()
        {
            _directoryPoller.Rescan();
            Stopwatch time = Stopwatch.StartNew();
            FieldInfo ready = typeof(LevelDirectoryPoller).GetField("_ready", BindingFlags.NonPublic | BindingFlags.Instance);
            while (!(bool)ready.GetValue(_directoryPoller)) { if (time.ElapsedMilliseconds > 2000) throw new Exception("scan timeout"); Thread.Sleep(1); }
            LateUpdate();
        }
        private static void ChangeScene()
        {
            WriteBundleStub(Path.Combine(Root, "levels/set/s_first"), "scene-change-longer");
        }
        private void Stop() { _directoryPoller.Dispose(); }
        public static int RunChecks()
        {
            try
            {
                FastInitPlugin test = Setup();
                Loading = true;
                TrySyncReload();
                Check(ResourceFailures.HelpDialog.Last == TextKey.HelpRefreshing && Started == 0, "manual refresh explains waiting");
                Loading = false;
                OnDemandResources.HasDiySaveSelection = true;
                TrySyncReload();
                Check(ResourceFailures.HelpDialog.Last == TextKey.HelpBusy && Started == 0, "manual refresh explains save selection guard");
                OnDemandResources.HasDiySaveSelection = false;
                string nested = Directory.CreateDirectory(Path.Combine(Root, "levels/nested/nested")).FullName;
                File.WriteAllText(Path.Combine(nested, "info_pack"), "map");
                Directory.CreateDirectory(Path.Combine(Root, "levels/notes"));
                TrySyncReload();
                Check(ResourceFailures.BackgroundHelp.Missing == 1, "nested extraction detected without flagging ordinary folder");
                test.Stop();
                test = Setup(); test.Poll();
                Check(Started == 0 && OnDemandResources.Resets == 0 && UnityEngine.Resources.Collections == 0, "unchanged poll has no Unity mutation"); test.Stop();
                test = Setup(); ChangeScene(); test.Poll();
                Check(Started == 1 && Swept > 0 && Reloaded == 0 && InfoBundleOptimizationBatch.Starts == 1, "scene-only change swept and converted without info reload");
                Check(!test._refreshRetry && !test._directoryChanged && !Loading && !Syncing, "successful refresh accepts expected baseline and releases flags");
                test.Poll(); Check(Started == 1, "own successful refresh does not loop"); test.Stop();
            test = Setup(); OptimizeInfoFilesOnStartup = false; ChangeScene(); test.Poll();
            Check(Started == 1 && Swept > 0 && InfoBundleOptimizationBatch.Starts == 0 && !test._refreshRetry,
                "disabled level optimization still refreshes without converting"); test.Stop();
                test = Setup(); ChangeScene(); OC2DIYLevel.PseudoPrefabManager.isInCustomLevel = true; test.Poll();
                Check(Started == 0 && test._directoryChanged, "gameplay defers changed directory");
                OC2DIYLevel.PseudoPrefabManager.isInCustomLevel = false; UnityEngine.Time.realtimeSinceStartup = 6; test.LateUpdate();
                Check(Started == 1, "pending gameplay change runs on returning to frontend"); test.Stop();
                test = Setup(); ChangeScene(); OnDemandResources.HasDiySaveSelection = true; test.Poll();
                Check(Started == 0 && test._directoryChanged, "open save dialog defers automatic refresh");
                OnDemandResources.HasDiySaveSelection = false; UnityEngine.Time.realtimeSinceStartup = 6; test.LateUpdate(); Check(Started == 1, "closed save dialog allows pending refresh"); test.Stop();
                test = Setup(); ChangeScene(); OnDemandResources.IsTransitioning = true; test.Poll();
                Check(Started == 0 && test._directoryChanged, "active transition preserves pending change"); test.Stop();
                test = Setup(); ChangeScene(); InfoBundleOptimizationBatch.Fail = true; test.Poll();
                Check(test._refreshRetry && test._directoryChanged, "conversion failure retains retry");
                Check(Snapshots[Path.GetFullPath(Path.Combine(Root, "levels/set"))].Files == null, "failed conversion fingerprint invalidated");
                InfoBundleOptimizationBatch.Fail = false; UnityEngine.Time.realtimeSinceStartup = 6; test.Poll();
                Check(InfoBundleOptimizationBatch.Starts == 2 && !test._refreshRetry, "unchanged failed source retried after five seconds"); test.Stop();
                test = Setup(); string added = Path.Combine(Root, "levels/added"); Directory.CreateDirectory(added); WriteBundleStub(Path.Combine(added, "info_new"), "new");
                FailLoad = true; test.Poll(); Check(test._refreshRetry && Added == 1, "catalog load failure retains retry");
                FailLoad = false; UnityEngine.Time.realtimeSinceStartup = 6; test.Poll(); Check(Added == 2 && !test._refreshRetry, "failed catalog load retries without another file edit"); test.Stop();
                test = Setup(); ChangeScene();
                InfoBundleOptimizationBatch.AfterProcessing = delegate(string[] paths) { WriteBundleStub(Path.Combine(Root, "levels/set/info_test"), "external-new-info-longer"); InfoBundleOptimizationBatch.AfterProcessing = null; };
                test.Poll(); Check(Reloaded == 0, "concurrent unprocessed info stamp not falsely marked consumed");
                UnityEngine.Time.realtimeSinceStartup = 6; test.Poll(); Check(Reloaded == 1, "concurrent info update detected and reloaded by next poll"); test.Stop();
                test = Setup(); ChangeScene();
                InfoBundleOptimizationBatch.Process = delegate(string[] paths) { WriteBundleStub(Path.Combine(Root, "levels/set/info_test"), "converted-info-longer"); InfoBundleOptimizationBatch.Process = null; };
                test.Poll(); Check(Reloaded == 1 && !test._refreshRetry, "converted info stamp reclassifies scene-only diff for info reload");
                test.Poll(); Check(Started == 1, "conversion output stamp prevents self-triggered loop"); test.Stop();
                test = Setup(); ChangeScene(); OnDemandResources.AfterDrain = delegate { UnityEngine.GameObject.Frontend = false; };
                test.Poll(); Check(InfoBundleOptimizationBatch.Starts == 0 && test._refreshRetry, "frontend departure during drain aborts conversion and retains retry"); test.Stop();
                test = Setup();
                foreach (string file in Directory.GetFiles(Path.Combine(Root, "levels/set"))) File.Delete(file);
                Directory.Delete(Path.Combine(Root, "levels/set")); test.Poll();
                Check(OC2DIYLevel.DIYLevelAssetBundleManager.levelSetInfos.Count == 0 && !test._refreshRetry, "complete empty scan removes last catalog set"); test.Stop();
                Console.WriteLine("PASS " + Assertions + " refresh checks"); return 0;
            }
            catch (Exception error) { Console.WriteLine(error); return 1; }
        }
    }
}
namespace CacheProbe { public static class Entry { public static int Main(string[] args) { return Run(); } public static int Run() { return DIYLevelFastInit.FastInitPlugin.RunChecks(); } } }
