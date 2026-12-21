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
        public int priority;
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
        public static bool OptimizeSharedCommonBundlesOnStartup => false;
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
    static class ThumbnailCache { public static void Invalidate() { } }
    static class LevelCatalogCache { public static void FlushIndex() { } }
    static class FastFileStamp { public const byte KindFastBundle = 1; }
    namespace BundleCodecs { static class UnityFsRepacker { public static bool NeedsConversion(string path) => false; } }
    class CatalogIndexStore
    {
        public static CatalogIndexStore Default { get; } = new();
        public bool IsDirty => false;
        public void EnsureLoaded(out string warning) => throw new NotSupportedException();
        public void UpsertFastFile(params object[] args) => throw new NotSupportedException();
        public bool TryGetFastFile(string dir, string name, long length, long modified, out byte kind)
            => throw new NotSupportedException();
    }

    static class InfoBundleOptimizer { public enum Result { Replaced } }
    class InfoBundleOptimizationBatch
    {
        public record PreparedFile(string Path, long Length, long Modified);
        public PreparedFile[] PreparedFiles => throw new NotSupportedException();
        public int Completed => 0;
        public int Total => 0;
        public float OverallWorkUnits => 0;
        public bool Done => true;
        public string Current => null;
        public InfoBundleOptimizationBatch(IEnumerable<string> paths) => throw new NotSupportedException();
        public void Start() { }
        public void WaitUntilDone() { }
        public void Dispose() { }
        public void Drain(Action<string> info, Action<string> debug) { }
        public bool TryDequeueSettled(out string path, out InfoBundleOptimizer.Result result)
            => throw new NotSupportedException();
    }
}
