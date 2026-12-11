using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using DIYLevelFastInit;
using LevelEditorStub;
using UnityEngine;

namespace UnityEngine
{
    public class Object { public string name; }
    public class AssetBundleRequest
    {
        public bool isDone, CompleteOnRead, ThrowOnRead;
        public int priority, Reads;
        public Object Value;
        public Object asset
        {
            get
            {
                Reads++;
                if (CompleteOnRead) isDone = true;
                if (ThrowOnRead) throw new IOException("fake asset getter failure");
                return isDone ? Value : null;
            }
        }
    }
    public class AssetBundle : Object
    {
        public string[] Names;
        public bool ThrowNames, AutoComplete = true;
        public int NamesRead, DirectStarts, FullStarts, DirectSync, FullSync;
        public readonly Dictionary<string, Object> Assets = new Dictionary<string, Object>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, int> StartModes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, AssetBundleRequest> Requests = new Dictionary<string, AssetBundleRequest>(StringComparer.OrdinalIgnoreCase);
        public string[] GetAllAssetNames()
        {
            NamesRead++;
            if (ThrowNames) throw new IOException("fake names failure");
            return Names;
        }
        public AssetBundleRequest LoadAssetAsync(string address, Type type)
        {
            if (address == "LevelSetInfo") FullStarts++; else DirectStarts++;
            int mode;
            if (StartModes.TryGetValue(address, out mode))
            {
                if (mode == 1) throw new IOException("fake request startup failure");
                if (mode == 2) return null;
            }
            Object value;
            Assets.TryGetValue(address, out value);
            AssetBundleRequest request = new AssetBundleRequest { isDone = AutoComplete, Value = value };
            Requests[address] = request;
            return request;
        }
        public T LoadAsset<T>(string address) where T : Object
        {
            if (address == "LevelSetInfo") FullSync++; else DirectSync++;
            Object value;
            return Assets.TryGetValue(address, out value) ? value as T : null;
        }
    }
}
namespace LevelEditorStub
{
    public class LevelInfoSO : UnityEngine.Object { public string sceneName; }
    public class LevelSetInfoSO : UnityEngine.Object { public LevelInfoSO[] levelInfos; }
}
namespace OC2DIYLevel
{
    public static class DIYLevelAssetBundleManager
    {
        public static List<KeyValuePair<string, LevelSetInfoSO>> levelSetInfos = new List<KeyValuePair<string, LevelSetInfoSO>>();
    }
}
namespace DIYLevelFastInit
{
    class Box<T> { public T Value; }
    class LogSink
    {
        public void LogInfo(object message) { }
        public void LogWarning(object message) { }
    }
    class FastInitPlugin
    {
        public static bool UseIndividualLevelAssets = true;
        public static LogSink Log = new LogSink();
    }
    static class InfoBundleGraph
    {
        public static HashSet<string> Required(string path, string scene) { return new HashSet<string>(new[] { path }); }
    }
    static class FastInitHost
    {
        public static List<FileInfo> SafeGetFiles(DirectoryInfo dir, string pattern) { return new List<FileInfo>(dir.GetFiles(pattern)); }
        public static IEnumerator WaitOp(AssetBundleRequest request, string name) { while (!request.isDone) yield return null; }
    }
    internal static partial class OnDemandResources
    {
        private sealed class LoadedSet
        {
            internal AssetBundle Bundle;
            internal LevelSetInfoSO Info;
            internal readonly HashSet<string> Required = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            internal readonly Dictionary<string, HashSet<string>> SceneDependencies = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            internal readonly Dictionary<string, LevelInfoSO> LoadedLevels = new Dictionary<string, LevelInfoSO>(StringComparer.OrdinalIgnoreCase);
            internal LevelAssetIndex AssetIndex;
            internal bool AssetNamesRead;
            internal readonly HashSet<string> InvalidAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
        private static readonly Dictionary<string, LoadedSet> Sets = new Dictionary<string, LoadedSet>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, AssetBundle> InfoBundles = new Dictionary<string, AssetBundle>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, AssetBundleRequest> PendingInfos = new Dictionary<string, AssetBundleRequest>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, AssetBundleRequest> PendingLevelInfos = new Dictionary<string, AssetBundleRequest>(StringComparer.OrdinalIgnoreCase);
        private static IEnumerator EnsureInfoAssetAsync(string path, AssetBundle bundle, Box<LevelSetInfoSO> result, int priority)
        {
            AssetBundleRequest request;
            if (!PendingInfos.TryGetValue(path, out request))
            {
                request = bundle.LoadAssetAsync("LevelSetInfo", typeof(LevelSetInfoSO));
                request.priority = priority;
                PendingInfos.Add(path, request);
            }
            try
            {
                yield return FastInitHost.WaitOp(request, "full info");
                result.Value = request.asset as LevelSetInfoSO;
                if (result.Value == null) throw new IOException("Missing full set");
            }
            finally
            {
                AssetBundleRequest other;
                if (request.isDone && PendingInfos.TryGetValue(path, out other) && ReferenceEquals(other, request)) PendingInfos.Remove(path);
            }
        }
        internal static void ResetTest()
        {
            Sets.Clear(); InfoBundles.Clear(); PendingInfos.Clear(); PendingLevelInfos.Clear();
            OC2DIYLevel.DIYLevelAssetBundleManager.levelSetInfos.Clear();
            FastInitPlugin.UseIndividualLevelAssets = true;
        }
        internal static void AddTestSet(string path, AssetBundle bundle, params LevelInfoSO[] metadata)
        {
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, "info_fixture"), "stub");
            InfoBundles.Add(Path.Combine(path, "info_fixture"), bundle);
            OC2DIYLevel.DIYLevelAssetBundleManager.levelSetInfos.Add(new KeyValuePair<string, LevelSetInfoSO>(path,
                new LevelSetInfoSO { levelInfos = metadata }));
        }
        internal static IEnumerator PrepareTest(string path, string scene, Box<LevelInfoSO> box, Func<bool> current)
        { return EnsureLevelInfoAsync(path, scene, box, 10, current); }
        internal static LevelInfoSO SyncTest(string path, string scene)
        {
            string file = Path.Combine(path, "info_fixture");
            return ResolveLevelSynchronously(path, scene, GetLoadedSet(path, InfoBundles[file], file));
        }
        internal static LevelSetInfoSO ReadFullTest(string path)
        { return ReadFullInfoSynchronously(path, InfoBundles[Path.Combine(path, "info_fixture")]); }
        internal static void AddFullPendingTest(string path, AssetBundleRequest request) { PendingInfos.Add(path, request); }
        internal static int PendingCount { get { return PendingLevelInfos.Count; } }
        internal static bool HasFull(string path) { return Sets.ContainsKey(path) && Sets[path].Info != null; }
        internal static int LoadedCount(string path) { return Sets.ContainsKey(path) ? Sets[path].LoadedLevels.Count : 0; }
    }
}
class Runner
{
    private readonly Stack<IEnumerator> _stack = new Stack<IEnumerator>();
    public Runner(IEnumerator routine) { _stack.Push(routine); }
    public bool Step()
    {
        while (_stack.Count != 0)
        {
            IEnumerator top = _stack.Peek();
            if (!top.MoveNext())
            {
                _stack.Pop();
                IDisposable disposable = top as IDisposable;
                if (disposable != null) disposable.Dispose();
                continue;
            }
            IEnumerator child = top.Current as IEnumerator;
            if (child != null) _stack.Push(child);
            else return true;
        }
        return false;
    }
    public void Finish()
    {
        for (int i = 0; i < 50; i++) if (!Step()) return;
        throw new Exception("Unexpected pending native request");
    }
}
class LoaderChecks
{
    private const string A = "assets/data/a/levelinfo_a.asset", B = "assets/data/b/levelinfo_b.asset";
    private static string _root;
    private static AssetBundle _bundle;
    private static LevelInfoSO _a, _b;
    private static int _passed, _failed;
    private static void Assert(bool value, string message) { if (!value) throw new Exception(message); }
    private static void Check(string name, Action test)
    {
        try { Reset(); test(); _passed++; Console.WriteLine("PASS " + name); }
        catch (Exception e) { _failed++; Console.WriteLine("FAIL " + name + ": " + e); }
    }
    private static void Reset()
    {
        OnDemandResources.ResetTest();
        _a = new LevelInfoSO { name = "LevelInfo_a", sceneName = "scene_a" };
        _b = new LevelInfoSO { name = "LevelInfo_b", sceneName = "scene_b" };
        _bundle = new AssetBundle { name = "info_test", Names = new[] { A, B } };
        _bundle.Assets[A] = _a; _bundle.Assets[B] = _b;
        _bundle.Assets["LevelSetInfo"] = new LevelSetInfoSO { levelInfos = new[] { _a, _b } };
        OnDemandResources.AddTestSet(_root, _bundle,
            new LevelInfoSO { name = _a.name, sceneName = _a.sceneName }, new LevelInfoSO { name = _b.name, sceneName = _b.sceneName });
    }
    private static Runner Prepare(string scene, Box<LevelInfoSO> box, Func<bool> current)
    { return new Runner(OnDemandResources.PrepareTest(_root, scene, box, current)); }
    private static LevelInfoSO Load(string scene)
    {
        Box<LevelInfoSO> box = new Box<LevelInfoSO>(); Prepare(scene, box, null).Finish(); return box.Value;
    }
    private static void Fallback(Action alter)
    {
        alter();
        Assert(ReferenceEquals(Load("scene_a"), _a), "fallback returned wrong first level");
        Assert(ReferenceEquals(Load("scene_b"), _b), "fallback returned wrong second level");
        Assert(ReferenceEquals(Load("scene_a"), _a), "resident fallback was not reused");
        Assert(_bundle.FullStarts == 1 && _bundle.FullSync == 0, "fallback started the full set more than once");
        Assert(OnDemandResources.HasFull(_root), "fallback full set not retained by container");
    }
    public static int Main()
    {
        _root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fixture-" + Guid.NewGuid().ToString("N"));
        Check("direct async loads only selected level and reuses resident object", () => {
            Assert(ReferenceEquals(Load("scene_a"), _a) && ReferenceEquals(Load("scene_a"), _a), "wrong direct result");
            Assert(_bundle.DirectStarts == 1 && _bundle.FullStarts == 0 && _bundle.FullSync == 0, "direct path loaded full set/duplicate");
            Assert(_bundle.NamesRead == 1 && !OnDemandResources.HasFull(_root), "index/full set lifetime incorrect");
        });
        Check("second scene loads its own direct asset and reuses index", () => {
            Assert(ReferenceEquals(Load("scene_a"), _a) && ReferenceEquals(Load("scene_b"), _b), "wrong distinct-scene result");
            Assert(_bundle.DirectStarts == 2 && _bundle.FullStarts == 0 && _bundle.NamesRead == 1, "scene/index requests mixed");
        });
        Check("missing address falls back once per container", () => Fallback(() => _bundle.Names = new[] { B }));
        Check("ambiguous address falls back once per container", () => Fallback(() => _bundle.Names = new[] { A, "other/LEVELINFO_A.asset", B }));
        Check("wrong asset type falls back once per container", () => Fallback(() => _bundle.Assets[A] = new UnityEngine.Object()));
        Check("wrong scene falls back once per container", () => Fallback(() => _bundle.Assets[A] = new LevelInfoSO { name = _a.name, sceneName = "different" }));
        Check("wrong metadata name falls back once per container", () => Fallback(() => _bundle.Assets[A] = new LevelInfoSO { name = "different", sceneName = _a.sceneName }));
        Check("null native request startup falls back once", () => Fallback(() => _bundle.StartModes[A] = 2));
        Check("throwing native request startup falls back once", () => Fallback(() => _bundle.StartModes[A] = 1));
        Check("throwing asset index falls back once", () => Fallback(() => _bundle.ThrowNames = true));
        Check("disabled individual loading uses full set without reading index", () => {
            Fallback(() => FastInitPlugin.UseIndividualLevelAssets = false);
            Assert(_bundle.NamesRead == 0 && _bundle.DirectStarts == 0, "disabled option still inspected direct assets");
        });
        Check("throwing native asset getter falls back after completion", () => {
            _bundle.AutoComplete = false; Box<LevelInfoSO> box = new Box<LevelInfoSO>(); Runner work = Prepare("scene_a", box, null);
            Assert(work.Step(), "direct request did not suspend");
            _bundle.Requests[A].ThrowOnRead = true; _bundle.Requests[A].isDone = true; _bundle.AutoComplete = true; work.Finish();
            Assert(ReferenceEquals(box.Value, _a) && _bundle.FullStarts == 1, "getter failure did not fall back");
        });
        Check("same address async consumers join one native request", () => {
            _bundle.AutoComplete = false;
            Box<LevelInfoSO> first = new Box<LevelInfoSO>(), second = new Box<LevelInfoSO>();
            Runner a = Prepare("scene_a", first, null), b = Prepare("scene_a", second, null);
            Assert(a.Step() && b.Step() && _bundle.DirectStarts == 1 && OnDemandResources.PendingCount == 1, "same address request raced");
            _bundle.Requests[A].isDone = true; a.Finish(); b.Finish();
            Assert(ReferenceEquals(first.Value, _a) && ReferenceEquals(second.Value, _a) && OnDemandResources.PendingCount == 0, "joined consumers diverged");
        });
        Check("different scenes retain independent pending asset requests", () => {
            _bundle.AutoComplete = false;
            Box<LevelInfoSO> first = new Box<LevelInfoSO>(), second = new Box<LevelInfoSO>();
            Runner a = Prepare("scene_a", first, null), b = Prepare("scene_b", second, null);
            Assert(a.Step() && b.Step() && _bundle.DirectStarts == 2 && OnDemandResources.PendingCount == 2, "different scenes shared pending asset");
            _bundle.Requests[A].isDone = true; a.Finish(); Assert(second.Value == null && OnDemandResources.PendingCount == 1, "first scene completed second");
            _bundle.Requests[B].isDone = true; b.Finish(); Assert(ReferenceEquals(second.Value, _b), "second scene got first result");
        });
        Check("cancellation drains native before clearing pending and never falls back", () => {
            _bundle.AutoComplete = false; bool live = true; Box<LevelInfoSO> box = new Box<LevelInfoSO>();
            Runner work = Prepare("scene_a", box, () => live); Assert(work.Step(), "direct did not suspend"); live = false;
            for (int i = 0; i < 3; i++) Assert(work.Step() && OnDemandResources.PendingCount == 1 && _bundle.FullStarts == 0, "cancelled native was not drained");
            _bundle.Requests[A].isDone = true; work.Finish();
            Assert(box.Value == null && OnDemandResources.PendingCount == 0 && _bundle.FullStarts == 0 && OnDemandResources.LoadedCount(_root) == 0, "cancelled native continued loading");
        });
        Check("initially cancelled request starts no work", () => {
            Box<LevelInfoSO> box = new Box<LevelInfoSO>(); Prepare("scene_a", box, () => false).Finish();
            Assert(box.Value == null && _bundle.DirectStarts == 0 && _bundle.FullStarts == 0 && _bundle.NamesRead == 0, "cancelled initial request touched assets");
        });
        Check("full fallback pending consumers join a single native request", () => {
            _bundle.Names = new string[0]; _bundle.AutoComplete = false;
            Box<LevelInfoSO> first = new Box<LevelInfoSO>(), second = new Box<LevelInfoSO>();
            Runner a = Prepare("scene_a", first, null), b = Prepare("scene_b", second, null);
            Assert(a.Step() && b.Step() && _bundle.FullStarts == 1, "full set fallback raced");
            _bundle.Requests["LevelSetInfo"].isDone = true; a.Finish(); b.Finish();
            Assert(ReferenceEquals(first.Value, _a) && ReferenceEquals(second.Value, _b), "full set consumers crossed scenes");
        });
        Check("sync caller never falls back while original direct request is unfinished", () => {
            _bundle.AutoComplete = false; Box<LevelInfoSO> box = new Box<LevelInfoSO>(); Runner work = Prepare("scene_a", box, null); Assert(work.Step(), "no pending request");
            try { OnDemandResources.SyncTest(_root, "scene_a"); throw new Exception("unfinished native was accepted"); } catch (IOException) { }
            Assert(_bundle.DirectStarts == 1 && _bundle.DirectSync == 0 && _bundle.FullStarts == 0 && _bundle.FullSync == 0, "unfinished native raced a sync fallback");
            _bundle.Requests[A].isDone = true; Assert(ReferenceEquals(OnDemandResources.SyncTest(_root, "scene_a"), _a), "completed native was not joined"); work.Finish();
        });
        Check("sync asset getter may finish and join original request without duplicate", () => {
            _bundle.AutoComplete = false; Box<LevelInfoSO> box = new Box<LevelInfoSO>(); Runner work = Prepare("scene_a", box, null); Assert(work.Step(), "no pending request");
            _bundle.Requests[A].CompleteOnRead = true;
            Assert(ReferenceEquals(OnDemandResources.SyncTest(_root, "scene_a"), _a), "sync join did not use original asset"); work.Finish();
            Assert(_bundle.DirectStarts == 1 && _bundle.DirectSync == 0 && _bundle.FullSync == 0 && _bundle.FullStarts == 0, "sync join duplicated native work");
        });
        Check("full synchronous reader joins original pending full-set request", () => {
            AssetBundleRequest pending = new AssetBundleRequest { Value = _bundle.Assets["LevelSetInfo"], CompleteOnRead = true };
            OnDemandResources.AddFullPendingTest(_root, pending);
            Assert(ReferenceEquals(OnDemandResources.ReadFullTest(_root), pending.Value) && pending.Reads == 1, "full reader did not join pending asset");
            Assert(_bundle.FullSync == 0 && _bundle.FullStarts == 0, "full reader duplicated pending work");
        });
        Check("full synchronous reader does not race an unfinished pending request", () => {
            OnDemandResources.AddFullPendingTest(_root, new AssetBundleRequest());
            try { OnDemandResources.ReadFullTest(_root); throw new Exception("unfinished full native was accepted"); } catch (IOException) { }
            Assert(_bundle.FullSync == 0 && _bundle.FullStarts == 0, "unfinished full reader raced sync work");
        });
        Check("direct synchronous selection avoids full set", () => {
            Assert(ReferenceEquals(OnDemandResources.SyncTest(_root, "scene_a"), _a), "direct sync got wrong asset");
            Assert(_bundle.DirectSync == 1 && _bundle.FullSync == 0 && _bundle.DirectStarts == 0 && _bundle.FullStarts == 0, "direct sync loaded full set");
        });
        Console.WriteLine("Production level loader checks: " + _passed + " passed, " + _failed + " failed. Unity native operations are fakes.");
        return _failed == 0 ? 0 : 1;
    }
}
