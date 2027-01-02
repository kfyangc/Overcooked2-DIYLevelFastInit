using System;
using System.IO;
using System.Linq;
using DIYLevelFastInit;
using UnityEngine;

internal static class LevelRuntimeLoader
{
    private static int _depLoadState;
    private static bool IsBundleLoaded(string name) => false;

    public static void Main(string[] args)
    {
        string dir = AppContext.BaseDirectory;
        string diyDir = Directory.CreateDirectory(Path.Combine(dir, "OC2DIYLevel")).FullName;
        File.WriteAllText(Path.Combine(diyDir, "common01"), "");
        foreach (string file in new[] { "commonW1", "commonW1.manifest" })
            File.WriteAllText(Path.Combine(dir, file), "");
        // No web markers: the loader stays dormant on a fresh startup.
        _depLoadState = args.Contains("--active") ? 1 : 0;
        FastInitPlugin.OptimizeSharedCommonBundlesOnStartup = args.Contains("--convert");
        WLoaderInterop.TryInstall();
        var load = WLoaderInterop.LoadSharedBundles(diyDir);
        if (FastInitPlugin.OptimizeSharedCommonBundlesOnStartup)
        {
            if (!load.MoveNext() || AssetBundle.Loaded.Count != 0 || WLoaderInterop.AllReady)
                throw new Exception("Shared assets opened before conversion finished.");
            InfoBundleOptimizationBatch.AllowCompletion = true;
        }
        while (load.MoveNext()) { }
        var names = AssetBundle.Loaded.Select(bundle => bundle.name).OrderBy(name => name).ToArray();
        Console.WriteLine($"state={_depLoadState} loaded={string.Join(",", names)}");
        if (!WLoaderInterop.AllReady || !names.SequenceEqual(new[] { "common01", "commonW1" })
            || !HarmonyLib.Harmony.Patched)
            throw new Exception("Expected commonW1 exactly once and takeover to remain active.");
    }
}
