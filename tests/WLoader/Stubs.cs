using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace BepInEx
{
    static class Paths { public static string PluginPath => AppContext.BaseDirectory; }
}

namespace HarmonyLib
{
    class HarmonyMethod { public HarmonyMethod(Type type, string name) { } }
    class Harmony
    {
        public static bool Patched;
        public Harmony(string id) { }
        public void Patch(MethodInfo method, HarmonyMethod prefix) => Patched = true;
        public void UnpatchSelf() => Patched = false;
    }
}

namespace UnityEngine
{
    static class Time { public static float realtimeSinceStartup => 0; }
    class AssetBundleCreateRequest
    {
        public bool isDone => true;
        public float progress => 1;
        public AssetBundle assetBundle;
    }

    class AssetBundle
    {
        public string name;
        public static readonly List<AssetBundle> Loaded = new();
        public static IEnumerable<AssetBundle> GetAllLoadedAssetBundles() => Loaded;
        public static AssetBundle LoadFromFile(string path) => throw new NotSupportedException();
        public static AssetBundleCreateRequest LoadFromFileAsync(string path)
        {
            var bundle = new AssetBundle { name = Path.GetFileName(path) };
            Loaded.Add(bundle);
            return new AssetBundleCreateRequest { assetBundle = bundle };
        }
    }
}

namespace DIYLevelFastInit
{
    static class FastInitHost
    {
        public static List<FileInfo> SafeGetFiles(DirectoryInfo dir, string pattern) => new(dir.GetFiles(pattern));
        public static DirectoryInfo[] SafeGetDirs(string path) => new DirectoryInfo(path).GetDirectories();
    }

    class FastInitPlugin
    {
        public static bool TakeOverWLoaderBundles => true;
        public static bool OptimizeSharedCommonBundlesOnStartup { get; set; }
        public static string PluginGuid => "test";
        public static FastInitPlugin Log { get; } = new();
        public void LogInfo(string message) => Console.WriteLine(message);
        public void LogDebug(string message) { }
        public void LogWarning(string message) => throw new Exception(message);
        public void LogError(string message) => throw new Exception(message);
    }

    static class DuplicateCommonDialog
    {
        public static void RecordLoaded(string name, string path) { }
        public static void RecordDuplicate(params string[] args) => throw new Exception("Unexpected duplicate");
        public static bool TryGetPendingLoad(string name, out UnityEngine.AssetBundleCreateRequest request, out string path)
        {
            request = null;
            path = null;
            return false;
        }
    }

    enum TextKey { HudCommonOptimizing, HudCommonOptimizingFile }
    static class I18n { public static string Format(params object[] args) => ""; }
    static class InfoBundleOptimizer { public enum Result { Replaced } }
    class InfoBundleOptimizationBatch
    {
        private readonly Queue<string> pending;
        public static bool AllowCompletion;
        public int Completed => Total - pending.Count;
        public int Total { get; }
        public bool Done => pending.Count == 0;
        public string Current => null;
        public InfoBundleOptimizationBatch(IEnumerable<string> paths)
        {
            pending = new Queue<string>(paths);
            Total = pending.Count;
        }
        public void Start() { }
        public void Dispose() { }
        public void Drain(Action<string> info) { }
        public bool TryDequeueSettled(out string path, out InfoBundleOptimizer.Result result)
        {
            result = InfoBundleOptimizer.Result.Replaced;
            path = AllowCompletion && pending.Count > 0 ? pending.Dequeue() : null;
            return path != null;
        }
    }
}
