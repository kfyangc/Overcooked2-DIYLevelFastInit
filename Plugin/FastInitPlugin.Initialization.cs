using System;
using System.Collections.Generic;
using System.IO;
using LevelEditorStub;
using OC2DIYLevel;
using UnityEngine;

namespace DIYLevelFastInit
{
    public partial class FastInitPlugin
    {

        // Harmony prefix: returns false to skip the original Initialize and run ours instead.
        private static bool InitializePrefix()
        {
            if (ResourceFailures.FailureGate.Active) return false;
            if (_started)
            {
                // The original has no idempotence guard: a second ByteLoad would reload
                // all 353 MB again (and duplicate the info entries in levelSetInfos).
                return false;
            }
            _started = true;
            InfoFilesPreparing = true;
            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                string pluginDir = GetDiyPluginDir();
                if (!RunCheapInit(pluginDir))
                {
                    // Same failure conditions as the original (missing common file etc.); allow a retry.
                    _started = false;
                    InfoFilesPreparing = false;
                    return false;
                }
                Log.LogInfo("startup synchronous common setup: " + StartupTimings.Ms(timer.Elapsed.TotalMilliseconds) + " ms");
                GameObject host = new GameObject("DIYLevelFastInitHost");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<FastInitHost>().Run(pluginDir);
            }
            catch (Exception e)
            {
                _started = false;
                if (_infoOptimization == null || _infoOptimization.Done) InfoFilesPreparing = false;
                ResourceFailures.BackgroundHelp.StartupFailed();
                Log.LogError("FastInit init failed (DIY levels unavailable this attempt): " + e);
            }
            return false;
        }

        // Must resolve OC2DIYLevel.dll's own location: GetExecutingAssembly() here would
        // point at this plugin's directory instead.
        internal static string GetDiyPluginDir()
        {
            return Path.GetDirectoryName(typeof(DIYLevelAssetBundleManager).Assembly.Location);
        }

        // The cheap part of the original Initialize: once done, IsInitialized is true and
        // every consumer patch behaves exactly as with the original.
        private static bool RunCheapInit(string pluginDir)
        {
            DIYLevelAssetBundleManager prevInst = FiInstance.GetValue(null) as DIYLevelAssetBundleManager;
            GameObject go = new GameObject("DIYLevelAssetBundleManager");
            UnityEngine.Object.DontDestroyOnLoad(go);
            DIYLevelAssetBundleManager inst = go.AddComponent<DIYLevelAssetBundleManager>();
            if (prevInst != null && prevInst.gameObject != go)
            {
                UnityEngine.Object.Destroy(prevInst.gameObject);
            }
            FiInstance.SetValue(null, inst);

            string commonPath = Path.Combine(pluginDir, "common");
            if (!File.Exists(commonPath))
            {
                Log.LogWarning("missing file: " + commonPath);
                ResourceFailures.PreparationFailureNotice.Report("__startup_common__",
                    ResourceFailures.PreparationFailure.MissingCoreFile(commonPath, null, false, null));
                return false;
            }
            if (DuplicateCommonDialog.IsResident("common"))
            {
                DuplicateCommonDialog.RecordDuplicate("common", commonPath);
            }
            AssetBundle commonBundle = AssetBundle.LoadFromFile(commonPath);
            if (commonBundle == null)
            {
                Log.LogError("failed to load core common bundle: " + commonPath);
                ResourceFailures.PreparationFailureNotice.Report("__startup_common__",
                    ResourceFailures.PreparationFailure.MissingCoreFile(commonPath, null, true, "AssetBundle.LoadFromFile returned null"));
                return false;
            }
            DuplicateCommonDialog.RecordLoaded("common", commonPath);
            Sprite cover = commonBundle.LoadAsset<Sprite>("diylevelcover");
            GameObject sessionPrefab = commonBundle.LoadAsset<GameObject>("DIYLevelGameSession");
            if (cover == null || sessionPrefab == null)
            {
                string missingAsset = cover == null ? "diylevelcover" : "DIYLevelGameSession";
                Log.LogError("missing core asset \"" + missingAsset + "\" in common bundle: " + commonPath);
                ResourceFailures.PreparationFailureNotice.Report("__startup_common__",
                    ResourceFailures.PreparationFailure.MissingCoreFile(commonPath, missingAsset, false, null));
                return false;
            }
            FiCover.SetValue(null, cover);
            FiSessionPrefab.SetValue(null, sessionPrefab);
            LevelConfigFactory.InitializeTemplates(commonBundle);
            if (!LevelConfigFactory.UsesRuntimeTemplates && FiConfigSo.GetValue(null) == null)
            {
                Log.LogError("missing core asset \"LevelConfigTemplateSO\" in common bundle: " + commonPath);
                ResourceFailures.PreparationFailureNotice.Report("__startup_common__",
                    ResourceFailures.PreparationFailure.MissingCoreFile(commonPath, "LevelConfigTemplateSO", false, null));
                return false;
            }
            FiCommonBundle.SetValue(null, commonBundle);

            DIYLevelAssetBundleManager.levelSetInfos = new List<KeyValuePair<string, LevelSetInfoSO>>();

            if (DIYLevelAssetBundleManager.diyDLCFrontendData == null)
            {
                DLCFrontendData data = ScriptableObject.CreateInstance<DLCFrontendData>();
                data.name = "DLC_DIYLevel";
                data.m_NameLocalizationKey = "\"" + I18n.Get(TextKey.MenuMoreLevels) + "\"";
                data.m_DescriptionLocalizationKey = "\"" + I18n.Get(TextKey.DlcDescription) + "\"";
                data.m_PreviewImage = DIYLevelAssetBundleManager.GetCover();
                data.m_DLCID = 15;
                data.m_type = (DLCType)0;
                data.m_IsFreeDLC = true;
                data.m_IsSeasonPassDLC = false;
                DIYLevelAssetBundleManager.diyDLCFrontendData = data;
            }
            return true;
        }
    }
}
