using System;
using BepInEx.Configuration;

namespace DIYLevelFastInit
{
    // Both settings panels discover this type and its public field by name.
    internal sealed class ConfigurationManagerAttributes
    {
        public bool? Browsable;
    }

    public partial class FastInitPlugin
    {
        private void BindLoadingSettings()
        {
            var hidden = new ConfigurationManagerAttributes { Browsable = false };
            OptimizeInfoFilesOnStartup = Config.Bind("Loading", "OptimizeInfoBundlesOnStartup", true,
                new ConfigDescription(
                    "Check all top-level UnityFS bundles in custom level sets, including info*, s_* and custom_recipes, and "
                    + "replace LZMA-compressed files with equivalent LZ4HC files before discovering levels; fast raw/LZ4 layouts "
                    + "are kept as-is. Verified replacements do not retain original files. Restart after changing this option.", null, hidden)).Value;
            OptimizeSharedCommonBundlesOnStartup = Config.Bind("Loading", "OptimizeSharedCommonBundlesOnStartup", true,
                new ConfigDescription(
                    "Check shared dependency bundles (DIYLevel common0* and taken-over WLoader commonW*, excluding synchronous "
                    + "common) and replace LZMA-compressed files with equivalent 128 KiB LZ4HC files in place before loading "
                    + "them, so Unity reads only referenced chunks on demand instead of holding the full ~900 MiB decompressed "
                    + "payload in memory. Verified replacements do not retain original files. Restart after changing this option.", null, hidden)).Value;
            int budgetMiB = Config.Bind("Loading", "ConversionMemoryBudgetMiB", 800,
                new ConfigDescription(
                    "Estimated conversion memory budget (16-2048 MiB). File size, decoder dictionaries and bounded HC buffers "
                    + "determine reservations. Queueing waits for released reservations; CPU workers remain capped at the logical "
                    + "processor count. This is not a process memory limit. Restart after changing this option.", null, hidden)).Value;
            InfoBundleOptimizationBatch.MemoryBudgetBytes = Math.Max(16, Math.Min(2048, budgetMiB)) * 1024L * 1024;
            TakeOverWLoaderBundles = Config.Bind("Loading", "TakeOverWLoaderSharedBundles", true,
                new ConfigDescription(
                    "Load the web loader's commonW* shared dependency bundles with FastInit scheduling instead of its serial "
                    + "background queue, so entering a web-exported level right after startup cannot race them. Restart after "
                    + "changing this option.", null, hidden)).Value;
        }
    }
}
