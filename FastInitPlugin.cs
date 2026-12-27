using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using OC2DIYLevel;
using UnityEngine;

namespace DIYLevelFastInit
{
    /// <summary>
    /// Keeps a lightweight DIY level catalog, loading info resources and building
    /// configurations only for the selected level. Retains async discovery and hot sync.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInProcess("Overcooked2.exe")]
    [BepInDependency("dev.gua.overcooked.diylevel")]
    [BepInDependency(PluginConflictDialog.LegacyGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(PluginConflictDialog.StandaloneBlockerGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public partial class FastInitPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "oc2.diylevel.fastinit";
        public const string PluginName = "DIYLevel 快速载入 / DIYLevel 启动速度优化 / DIYLevel FastInit";
        public const string PluginVersion = "1.10.3";

        internal static ManualLogSource Log;

        private static bool _started;
        private bool _patchesReady;

        private static readonly FieldInfo FiCommonBundle = AccessTools.Field(typeof(DIYLevelAssetBundleManager), "commonBundle");
        private static readonly FieldInfo FiCover = AccessTools.Field(typeof(DIYLevelAssetBundleManager), "diyLevelCover");
        private static readonly FieldInfo FiSessionPrefab = AccessTools.Field(typeof(DIYLevelAssetBundleManager), "diyLevelGameSessionPrefab");
        internal static readonly FieldInfo FiConfigSo = AccessTools.Field(typeof(DIYLevelAssetBundleManager), "configTemplateSO");
        private static readonly FieldInfo FiInstance = AccessTools.Field(typeof(DIYLevelAssetBundleManager), "Instance");
        private static readonly FieldInfo FiSetMenu = AccessTools.Field(typeof(DIYLevelEntryUI), "levelSetSelectionMenu");
        private static readonly MethodInfo MiAddSetButton = AccessTools.Method(typeof(DIYLevelEntryUI), "AddLevelSetButton");

        private static int _builtCount;

        internal static bool Loading;
        internal static bool Syncing;
        internal static bool QuietDirectoryRefresh;
        internal static int TotalSets;

        internal static FastInitPlugin Instance;

        internal static readonly Dictionary<string, SetSnapshot> Snapshots =
            new Dictionary<string, SetSnapshot>(StringComparer.OrdinalIgnoreCase);

        private static GUIStyle _progressStyle;
        internal static bool InfoFilesPreparing;
        // Directory of the set whose startup conversion batch is running; null between
        // batches. Refresh batches span several changed sets and keep the global gate.
        internal static string PreparingSetDirectory;
        internal static bool OptimizeInfoFilesOnStartup = true;
        private static InfoBundleOptimizationBatch _infoOptimization;
        internal static string InfoOptimizationProgress;
        // realtimeSinceStartup when the active conversion batch started; the corner
        // label debounces on it so quick per-set checks don't flicker.
        internal static float InfoOptimizationStartedRealtime;
        // Files completed before the active batch / files in the whole progress scope.
        // Startup accumulates across per-set batches; a refresh resets both per batch.
        internal static int InfoOptimizationDone;
        internal static int InfoOptimizationTotal;
        // Web loader shared dependency takeover (WLoaderInterop).
        internal static bool TakeOverWLoaderBundles = true;
        private static CatalogMetadataRequest _catalogRead;
        private LevelDirectoryPoller _directoryPoller;
        private LevelDirectorySnapshot _notifiedDirectory;
        private LevelDirectorySnapshot _observedDirectory;
        private bool _directoryChanged, _directoryScanFailed, _scanWarningShown, _destroying, _refreshRetry;
        private float _nextAutomaticSync;
        private ResourceFailures.ResourceFailureBlocker _resourceFailureBlocker;
        private PluginConflictDialog _legacyConflict;
        // Standalone blocker present: FastInit core keeps running, only the integrated
        // failure hooks stay disabled while the uninstall dialog is pending.
        private PluginConflictDialog _blockerConflict;
        internal static StartupCatalogScan _startupScan;
        internal static CatalogMetadataPool _catalogPool;
        // Convert LZMA-compressed shared common* / commonW* bundles to 128 KiB LZ4HC
        // in place before loading them so Unity reads only referenced chunks on demand.
        internal static bool OptimizeSharedCommonBundlesOnStartup = true;
        private static Font _progressOsFont;
        private static SupportedLanguages? _progressFontLanguage;

        private void Awake()
        {
            Log = Logger;
            _legacyConflict = PluginConflictDialog.DetectLegacyFastInit();
            if (_legacyConflict != null) return;
            Instance = this;
            MethodInfo original = AccessTools.Method(typeof(DIYLevelAssetBundleManager), "Initialize");
            if (original == null)
            {
                ResourceFailures.BackgroundHelp.Later(TextKey.HelpOff);
                Log.LogError("DIYLevelAssetBundleManager.Initialize not found; FastInit inactive (original behavior kept).");
                return;
            }
            Harmony harmony = new Harmony(PluginGuid);
            try
            {
                LevelConfigFactory.Validate();
                harmony.Patch(original, prefix: new HarmonyMethod(typeof(FastInitPlugin), nameof(InitializePrefix)));
                // The original builds the level-set button list only when the menu is first
                // created (if (menu != null) return), so sets that finish loading later never
                // show up; re-sync the buttons after every AddUI call.
                MethodInfo addUi = AccessTools.Method(typeof(DIYLevelEntryUI), "AddUI");
                if (addUi != null && FiSetMenu != null && MiAddSetButton != null)
                {
                    harmony.Patch(addUi, postfix: new HarmonyMethod(typeof(FastInitPlugin), nameof(HealLevelSetButtons)));
                }
                else
                {
                    Log.LogWarning("AddUI heal patch not applied (member missing): menu may need re-entry to show late-loaded sets");
                }
                harmony.Patch(AccessTools.Method(typeof(DIYLevelAssetBundleManager), "SetupSceneDirectoryData"),
                    prefix: new HarmonyMethod(typeof(FastInitPlugin), nameof(SetupDirectoryPrefix)));
                OnDemandResources.Install(harmony);
                DuplicateCommonDialog.Install(harmony);
                DirtyPlateStackDestroyFix.Install(harmony);
                WashingStationCountEvents.Install(harmony);
                Log.LogInfo("dirty stack destruction and sink count events ready: host count preserved; original serializers unchanged.");
                _patchesReady = true;
                ResourceFailures.BackgroundHelp.WatchConnection(true);
                ConfigureBundleCache();
                WLoaderInterop.TryInstall();
                _blockerConflict = PluginConflictDialog.DetectStandaloneBlocker();
                if (_blockerConflict == null)
                    _resourceFailureBlocker = ResourceFailures.ResourceFailureBlocker.Create();
                Log.LogInfo("DIYLevel FastInit ready: lightweight catalog, on-demand level resources.");
            }
            catch (Exception e)
            {
                harmony.UnpatchSelf();
                // Without the loading pipeline nobody loads the suppressed bundles.
                WLoaderInterop.Release("FastInit hooks could not be installed");
                ResourceFailures.BackgroundHelp.Later(TextKey.HelpOff);
                Log.LogError("FastInit hooks could not be installed; original DIY loader retained: " + e);
            }
        }

        private void Start()
        {
            if (!_patchesReady) return;
            try { OnDemandResources.InstallPreviewHooks(new Harmony(PluginGuid)); }
            catch (Exception e) { Log.LogWarning("thumbnail adapter unavailable: " + e); }
        }

        private void OnDestroy()
        {
            DisposeProgressFont();
            if (_legacyConflict != null) return;
            _destroying = true;
            if (_patchesReady)
            {
                ResourceFailures.BackgroundHelp.WatchConnection(false);
                WashingStationCountEvents.Uninstall();
                DirtyPlateStackDestroyFix.Uninstall();
            }
            if (_directoryPoller != null) _directoryPoller.Dispose();
            if (_resourceFailureBlocker != null) _resourceFailureBlocker.Dispose();
            if (_infoOptimization != null) _infoOptimization.Dispose();
            WLoaderInterop.Shutdown();
            if (_catalogRead != null) _catalogRead.Dispose();
            if (_catalogPool != null) _catalogPool.Dispose();
            if (_startupScan != null) _startupScan.Dispose();
            OnDemandResources.ShutdownPreviews();
            OnDemandResources.ResetSaveSelection();
            ClientLoadGate.Cancel("plugin shutdown");
            OnDemandResources.CancelServerPreparation("plugin shutdown");
            OnDemandResources.RestoreEntryPriority("plugin shutdown");
            ResourceFailures.BackgroundHelp.Reset();
            DuplicateCommonDialog.ResetForShutdown();
            BundleFileCache.Shutdown();
        }
    }
}
