using System;
using System.Collections.Generic;
using System.Globalization;

namespace DIYLevelFastInit
{
    /// <summary>Stable keys for every player-visible localized string.</summary>
    internal enum TextKey
    {
        // Common punctuation, list formatting, and fallbacks
        CommonUnknown,
        CommonNone,
        CommonListSeparator,
        CommonMoreItemsSuffix,
        CommonMoreItemsEllipsis,
        CommonFieldCount,
        CommonParenthetical,
        CommonSetSuffix,

        // Frontend menu and DLC card
        MenuMoreLevels,
        MenuMoreLevelsLoading,
        MenuReloadLevelSets,
        DlcDescription,

        // Top-right HUD progress indicator
        HudLevelPreparing,
        HudLevelPreparingClient,
        HudSharedAssetsCount,
        HudSharedAssetsPercent,
        HudInfoChecking,
        HudInfoCheckingFile,
        HudInfoRestoring,
        HudInfoRestoringFile,
        HudLevelsRefreshing,
        HudLevelsLoading,
        HudCommonOptimizing,
        HudCommonOptimizingFile,
        HudCommonRestoring,
        HudCommonRestoringFile,
        HudPreviewsCaching,

        // Plugin conflict dialogs
        ConflictLegacyTitle,
        ConflictLegacyMessage,
        ConflictStandaloneBlockerTitle,
        ConflictStandaloneBlockerMessage,

        // Duplicate common* warning dialog
        DuplicateCommonTitle,
        DuplicateCommonHeader,
        DuplicateCommonFilesLine,
        DuplicateCommonLoadedByOther,
        DuplicateCommonLoadedFromLine,
        DuplicateCommonDuplicateInLine,
        DuplicateCommonMoreGroups,
        DuplicateCommonFooter,

        // Resource read failure dialog
        FailureTitle,
        FailureHeader,
        FailureLevelSet,
        FailureLevelSuffix,
        FailureMissingBundleLine,
        FailureResourceLine,
        FailureTemplateLine,
        FailureErrorLine,
        FailureUnknownResource,
        FailureUnknownBundle,
        FailureNullRefWithCaller,
        FailureNullRefNoCaller,
        FailureInitFallbackLevel,
        FailureErrBundleLoad,
        FailureErrNullPrereq,
        FailureErrNullTarget,
        FailureErrFileNotFound,
        FailureErrFolderNotFound,

        // Preparation failure dialog
        PrepTitleDefault,
        PrepTitleMissingCore,
        PrepHeader,
        PrepCoreUnreadableHeader,
        PrepCoreMissingHeader,
        PrepCoreBundleLine,
        PrepCoreMissingLine,
        PrepPathLine,
        PrepFolderLine,
        PrepCoreFooter,
        PrepMissingSetFolderBody,
        PrepMissingInfoBundleBody,
        PrepMissingSceneBundleBody,
        PrepMissingDependencyBody,
        PrepCorruptBundleBody,
        PrepMissingAssetBody,
        PrepCatalogOutOfSync,
        PrepStillRefreshing,
        PrepStillPreparing,
        PrepMissingQichiRuntimeBody,
        PrepQichiFailedHeader,
        PrepDetailLine,
        PrepQichiFailedFooter,
        PrepUnresolvedHeader,
        PrepUnresolvedFieldsLine,
        PrepUnresolvedMissingQichi,
        PrepUnresolvedFailedBundles,
        PrepUnresolvedWaitTimeout,
        PrepUnresolvedWaitStall,
        PrepUnresolvedWaitNotResident,
        PrepUnresolvedUnloadedBundles,
        PrepUnresolvedNoDiyCommon,
        PrepUnresolvedMissingCabs,
        PrepUnresolvedNoWLoader,
        PrepUnresolvedInstalledShared,
        PrepUnresolvedLoadedMismatch,
        PrepUnresolvedGeneric,
        PrepSetupConfigHeader,
        PrepSetupConfigBundleLine,
        PrepSetupConfigAssetLine,
        PrepSetupConfigReasonLine,
        PrepSetupConfigFooter,
        PrepRawMissingFileWithPath,
        PrepRawMissingInfo,
        PrepRawMissingFile,
        PrepRawMissingFolder,
        PrepRawUnresolved,
        PrepRawQichi,
        PrepRawNullRef,
        PrepRawDependencyLoad,
        PrepRawCatalogMissing,
        PrepRawStillPreparing,
        PrepRawError,

        // Unresolved reference field names
        FieldRecipes,
        FieldIncludeRecipeMatchLists,
        FieldOptionalRecipes,
        FieldAllIngredients,
        FieldAllCookingSteps,
        FieldRecipeListSOs,
        FieldPhaseRecipes,
        FieldPlayerConfigs,
        FieldScriptedRecipes,
        FieldHordeWaves,
        FieldHordeEnemies,
        FieldHordeRecipes,

        Count
    }

    /// <summary>
    /// Single-file localization store covering all 12 languages supported by Overcooked! 2.
    /// Player-visible text resolves dynamically via Get/Format; diagnostic logs stay English.
    /// </summary>
    internal static class I18n
    {
        internal static readonly SupportedLanguages[] AllLanguages = new[]
        {
            SupportedLanguages.English,
            SupportedLanguages.Chinese,
            SupportedLanguages.ChineseTraditional,
            SupportedLanguages.Japanese,
            SupportedLanguages.Korean,
            SupportedLanguages.French,
            SupportedLanguages.Italian,
            SupportedLanguages.German,
            SupportedLanguages.Spanish,
            SupportedLanguages.Russian,
            SupportedLanguages.Polish,
            SupportedLanguages.Brazilian
        };

        private static readonly string[] EnglishTable = BuildEnglish();
        private static readonly Dictionary<SupportedLanguages, string[]> Tables = BuildAllTables();

        // Optional override for isolated offline tests.
        internal static SupportedLanguages? LanguageOverride { get; set; }

        internal static SupportedLanguages CurrentLanguage
        {
            get
            {
                if (LanguageOverride.HasValue) return LanguageOverride.Value;
                try { return Localization.GetLanguage(); }
                catch { return SupportedLanguages.English; }
            }
        }

        internal static string Get(TextKey key)
        {
            return Get(CurrentLanguage, key);
        }

        internal static string Get(SupportedLanguages language, TextKey key)
        {
            int index = (int)key;
            if (index < 0 || index >= (int)TextKey.Count) return string.Empty;
            string[] table;
            if (Tables.TryGetValue(language, out table))
            {
                string value = table[index];
                if (!string.IsNullOrEmpty(value)) return value;
            }
            return EnglishTable[index] ?? string.Empty;
        }

        internal static string Format(TextKey key, params object[] args)
        {
            return Format(CurrentLanguage, key, args);
        }

        internal static string Format(SupportedLanguages language, TextKey key, params object[] args)
        {
            string pattern = Get(language, key);
            if (args == null || args.Length == 0) return pattern;
            try { return string.Format(CultureInfo.InvariantCulture, pattern, args); }
            catch
            {
                try { return string.Format(CultureInfo.InvariantCulture, Get(SupportedLanguages.English, key), args); }
                catch { return pattern; }
            }
        }

        internal static string[] GetHudOsFontCandidates(SupportedLanguages language)
        {
            switch (language)
            {
                case SupportedLanguages.Chinese:
                    return new[] { "Microsoft YaHei", "SimHei", "Arial" };
                case SupportedLanguages.ChineseTraditional:
                    return new[] { "Microsoft JhengHei", "Microsoft YaHei", "PMingLiU", "Arial" };
                case SupportedLanguages.Japanese:
                    return new[] { "Meiryo", "Yu Gothic UI", "MS Gothic", "Arial" };
                case SupportedLanguages.Korean:
                    return new[] { "Malgun Gothic", "Gulim", "Arial" };
                default:
                    return new[] { "Segoe UI", "Arial", "Tahoma" };
            }
        }

        private static Dictionary<SupportedLanguages, string[]> BuildAllTables()
        {
            return new Dictionary<SupportedLanguages, string[]>
            {
                { SupportedLanguages.English, EnglishTable },
                { SupportedLanguages.Chinese, BuildChinese() },
                { SupportedLanguages.ChineseTraditional, BuildChineseTraditional() },
                { SupportedLanguages.Japanese, BuildJapanese() },
                { SupportedLanguages.Korean, BuildKorean() },
                { SupportedLanguages.French, BuildFrench() },
                { SupportedLanguages.Italian, BuildItalian() },
                { SupportedLanguages.German, BuildGerman() },
                { SupportedLanguages.Spanish, BuildSpanish() },
                { SupportedLanguages.Russian, BuildRussian() },
                { SupportedLanguages.Polish, BuildPolish() },
                { SupportedLanguages.Brazilian, BuildBrazilian() }
            };
        }

        private static string[] NewTable()
        {
            return new string[(int)TextKey.Count];
        }

        private static string[] BuildEnglish()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "unknown";
            t[(int)TextKey.CommonNone] = "none";
            t[(int)TextKey.CommonListSeparator] = ", ";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} more)";
            t[(int)TextKey.CommonMoreItemsEllipsis] = ", ...";
            t[(int)TextKey.CommonFieldCount] = "{0} ({1})";
            t[(int)TextKey.CommonParenthetical] = " ({0})";
            t[(int)TextKey.CommonSetSuffix] = " (set: {0})";

            t[(int)TextKey.MenuMoreLevels] = "More Levels";
            t[(int)TextKey.MenuMoreLevelsLoading] = "More Levels (loading {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Reload level sets";
            t[(int)TextKey.DlcDescription] = "Enjoy extra levels from the community!";

            t[(int)TextKey.HudLevelPreparing] = "DIY level preparing {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY level preparing (client) {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "common asset files {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "common asset files {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY info checking {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY info checking {0}/{1}: {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY info restoring {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY info restoring {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY levels refreshing";
            t[(int)TextKey.HudLevelsLoading] = "DIY levels loading {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY common optimizing {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY common optimizing {0}/{1}: {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY common restoring {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY common restoring {0}/{1}: {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY previews caching {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "Legacy DIYLevel FastInit detected";
            t[(int)TextKey.ConflictLegacyMessage] = "An old DIYLevel FastInit cannot coexist with this version.\nOld DLL path:\n{0}\nExit the game, uninstall the old DLL above, then restart.\nThe new version is disabled for this session to avoid duplicate hooks.";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "Standalone DIYLevel ResourceReadFailureBlocker detected";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker is integrated into DIYLevel FastInit and cannot coexist with the standalone DLL.\nStandalone DLL path:\n{0}\nExit the game, uninstall the standalone DLL above, then restart.\nThe integrated failure handling is disabled for this session to avoid duplicate hooks; the rest of FastInit keeps running.";

            t[(int)TextKey.DuplicateCommonTitle] = "Duplicate common asset bundles detected";
            t[(int)TextKey.DuplicateCommonHeader] = "Duplicate common* asset bundle loads were detected, which may cause missing recipes or assets:";
            t[(int)TextKey.DuplicateCommonFilesLine] = "Duplicates: {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "Loaded by: another plugin";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "Loaded from: {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "Duplicate in: {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...and {0} more duplicate folder pair(s); see BepInEx log.";
            t[(int)TextKey.DuplicateCommonFooter] = "Remove the old or redundant duplicate files and restart the game (see BepInEx log for full paths).";

            t[(int)TextKey.FailureTitle] = "DIYLevel Resource Load Failed";
            t[(int)TextKey.FailureHeader] = "A required DIYLevel resource could not be loaded or used. Check prerequisites and map conflicts.";
            t[(int)TextKey.FailureLevelSet] = "Level set: {0} ({1})";
            t[(int)TextKey.FailureLevelSuffix] = ", level: {0} ({1})";
            t[(int)TextKey.FailureMissingBundleLine] = "Missing/unloaded bundle: {0}";
            t[(int)TextKey.FailureResourceLine] = "Resource: {0}";
            t[(int)TextKey.FailureTemplateLine] = "Template: {0}";
            t[(int)TextKey.FailureErrorLine] = "Error: {0}";
            t[(int)TextKey.FailureUnknownResource] = "unknown resource";
            t[(int)TextKey.FailureUnknownBundle] = "unknown bundle";
            t[(int)TextKey.FailureNullRefWithCaller] = "prerequisite resource reference is null (caller {0}; asset path unavailable)";
            t[(int)TextKey.FailureNullRefNoCaller] = "prerequisite resource reference is null (asset path unavailable)";
            t[(int)TextKey.FailureInitFallbackLevel] = "DIYLevel Initialization";
            t[(int)TextKey.FailureErrBundleLoad] = "Could not load bundle \"{0}\" (missing DLC, prerequisite pack, or map conflict)";
            t[(int)TextKey.FailureErrNullPrereq] = "Referenced prerequisite asset is null (missing dependency pack or version mismatch)";
            t[(int)TextKey.FailureErrNullTarget] = "Target asset is missing or returned null (NullReferenceException)";
            t[(int)TextKey.FailureErrFileNotFound] = "Required file not found ({0})";
            t[(int)TextKey.FailureErrFolderNotFound] = "Required folder not found ({0})";

            t[(int)TextKey.PrepTitleDefault] = "Resource Load Failed";
            t[(int)TextKey.PrepTitleMissingCore] = "Missing DIYLevel Core File";
            t[(int)TextKey.PrepHeader] = "Preparing custom level \"{0}\"{1} failed; loading was stopped.";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "Core DIYLevel bundle could not be loaded; custom levels cannot be enabled.";
            t[(int)TextKey.PrepCoreMissingHeader] = "Core DIYLevel resource is missing; custom levels cannot be enabled.";
            t[(int)TextKey.PrepCoreBundleLine] = "Bundle: {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "Missing: {0}";
            t[(int)TextKey.PrepPathLine] = "Path: {0}";
            t[(int)TextKey.PrepFolderLine] = "Folder: {0}";
            t[(int)TextKey.PrepCoreFooter] = "Reinstall OC2DIYLevel completely and restart the game.";
            t[(int)TextKey.PrepMissingSetFolderBody] = "Missing level set folder: {0}\nPath: {1}\nRefresh the level list or reinstall this level set.";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "Missing level set info file (info*): {0}\nFolder: {1}\nCheck that the level pack was extracted completely, or reinstall it.";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "Missing level scene file: {0}\nPath: {1}\nReinstall this level set and verify the scene file was not deleted or renamed.";
            t[(int)TextKey.PrepMissingDependencyBody] = "Missing dependency bundle file: {0}\nPath: {1}\nReinstall the required level set or prerequisite bundle.";
            t[(int)TextKey.PrepCorruptBundleBody] = "Could not read bundle file: {0}\nReason: file may be corrupted, incomplete, or locked{1}.\nRe-download and reinstall this level pack (see BepInEx log for full path).";
            t[(int)TextKey.PrepMissingAssetBody] = "Missing level data in bundle: {0} -> {1}\nRefresh the level list, or reinstall this level set if it persists.";
            t[(int)TextKey.PrepCatalogOutOfSync] = "Custom level \"{0}\" is not in the current level catalog; loading was stopped.\nRefresh the level list or wait for startup scanning to finish, then try again.";
            t[(int)TextKey.PrepStillRefreshing] = "Custom level \"{0}\" is not ready yet: catalog refresh is in progress.\nWait for the corner progress indicator to finish and try again.";
            t[(int)TextKey.PrepStillPreparing] = "Custom level \"{0}\" is not ready yet: level bundles are still preparing.\nWait for the corner progress indicator to finish and try again.";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "Missing prerequisite runtime: QichiRuntime (qichi_assets)\nInstall the QichiRuntime plugin required by this map and restart the game.";
            t[(int)TextKey.PrepQichiFailedHeader] = "Failed to load Qichi prerequisite bundle (qichi_assets).";
            t[(int)TextKey.PrepDetailLine] = "Detail: {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "Verify your QichiRuntime version and qichi_assets file, then restart.";
            t[(int)TextKey.PrepUnresolvedHeader] = "Custom level \"{0}\"{1} is missing prerequisite resources; loading was stopped.";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "Unresolved fields: {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "Missing prerequisite runtime: QichiRuntime (qichi_assets).";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "Shared bundle(s) failed to load: {0} (file may be corrupted; reinstall).";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "timed out";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "stalled";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "not resident";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "Dependency bundle(s) not loaded: {0} ({1}).";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "No OC2DIYLevel shared packs (common01, etc.) found; check your OC2DIYLevel installation.";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "{0} external CAB reference(s) not found in installed packs ({1}).";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "WLoader shared packs (commonW*) were not detected: install OC2DIYLevelRuntimeWLoader for web-exported levels, or install the missing prerequisite pack/runtime.";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "Installed shared packs: {0}. You may be missing newer WLoader packs, another level set, or a map-specific runtime (see BepInEx log for full CAB list).";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "Referenced shared bundle(s) ({0}) are loaded, but required assets inside them are missing. Update/reinstall your dependency packs or OC2DIYLevel and check for stale duplicate files (see BepInEx log).";
            t[(int)TextKey.PrepUnresolvedGeneric] = "Could not resolve external level references. Check for missing or outdated prerequisite packs (see BepInEx log).";
            t[(int)TextKey.PrepSetupConfigHeader] = "Building config for custom level \"{0}\"{1} failed; loading was stopped.";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "Bundle: {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "Asset: {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "Reason: {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "Check prerequisite packs, DLC assets, or map conflicts (see BepInEx log).";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "Missing file: {0}\nPath: {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "Missing level set info bundle (info*); check the level set folder.";
            t[(int)TextKey.PrepRawMissingFile] = "Missing file: {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "Missing folder: {0}";
            t[(int)TextKey.PrepRawUnresolved] = "Unresolved external level references (missing shared packs common*/commonW*, prerequisite set, or version mismatch; see BepInEx log).\nDetail: {0}";
            t[(int)TextKey.PrepRawQichi] = "Qichi runtime (QichiRuntime / qichi_assets) is missing or failed to load.\nDetail: {0}";
            t[(int)TextKey.PrepRawNullRef] = "A required level asset or prerequisite returned null (NullReferenceException). Check missing dependency packs, DLC assets, or map conflicts (see BepInEx log).";
            t[(int)TextKey.PrepRawDependencyLoad] = "Failed to load level dependency bundle (file may be missing or corrupted): {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "Level is not in the current catalog. Refresh the level list or wait for startup loading to finish.";
            t[(int)TextKey.PrepRawStillPreparing] = "Level bundles are still preparing or refreshing. Wait for the corner progress indicator to finish.";
            t[(int)TextKey.PrepRawError] = "Error: {0}";

            t[(int)TextKey.FieldRecipes] = "recipes";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "recipe match lists";
            t[(int)TextKey.FieldOptionalRecipes] = "optional recipes";
            t[(int)TextKey.FieldAllIngredients] = "ingredients";
            t[(int)TextKey.FieldAllCookingSteps] = "cooking steps";
            t[(int)TextKey.FieldRecipeListSOs] = "phase recipe lists";
            t[(int)TextKey.FieldPhaseRecipes] = "phase recipes";
            t[(int)TextKey.FieldPlayerConfigs] = "player-count configs";
            t[(int)TextKey.FieldScriptedRecipes] = "scripted recipes";
            t[(int)TextKey.FieldHordeWaves] = "horde waves";
            t[(int)TextKey.FieldHordeEnemies] = "horde enemies";
            t[(int)TextKey.FieldHordeRecipes] = "horde recipes";
            return t;
        }

        private static string[] BuildChinese()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "未知";
            t[(int)TextKey.CommonNone] = "无";
            t[(int)TextKey.CommonListSeparator] = "、";
            t[(int)TextKey.CommonMoreItemsSuffix] = "（另有 {0} 个）";
            t[(int)TextKey.CommonMoreItemsEllipsis] = " 等";
            t[(int)TextKey.CommonFieldCount] = "{0}×{1}";
            t[(int)TextKey.CommonParenthetical] = "（{0}）";
            t[(int)TextKey.CommonSetSuffix] = "（关卡集：{0}）";

            t[(int)TextKey.MenuMoreLevels] = "更多关卡";
            t[(int)TextKey.MenuMoreLevelsLoading] = "更多关卡（加载中 {0}/{1}）";
            t[(int)TextKey.MenuReloadLevelSets] = "刷新关卡列表";
            t[(int)TextKey.DlcDescription] = "游玩来自玩家社区的更多关卡！";

            t[(int)TextKey.HudLevelPreparing] = "DIY 关卡准备中 {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY 关卡准备中（客机）{0}";
            t[(int)TextKey.HudSharedAssetsCount] = "共享资源包 {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "共享资源包 {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY 关卡包检查中 {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY 关卡包检查中 {0}/{1}：{2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY 关卡包恢复中 {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY 关卡包恢复中 {0}/{1}：{2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY 关卡列表刷新中";
            t[(int)TextKey.HudLevelsLoading] = "DIY 关卡加载中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY 共享包优化中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY 共享包优化中 {0}/{1}：{2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY 共享包恢复中 {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY 共享包恢复中 {0}/{1}：{2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY 封面缓存中 {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "检测到旧版 DIYLevel 快速载入（启动速度优化）";
            t[(int)TextKey.ConflictLegacyMessage] = "检测到旧版 DIYLevel 快速载入（启动速度优化），不能与新版共存。\n旧版路径：\n{0}\n请退出游戏，卸载上述旧版 DLL 后重启游戏。\n本次启动已停用新版，避免重复安装补丁。";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "检测到独立版 DIYLevel 选档空白修复（ResourceReadFailureBlocker）";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "选档空白修复（ResourceReadFailureBlocker）已集成进 DIYLevel 快速载入（启动速度优化），独立版不能共存。\n独立版路径：\n{0}\n请退出游戏，卸载上述独立版 DLL 后重启游戏。\n本次启动已停用集成的失败拦截功能，避免重复安装补丁；快速载入等其他功能不受影响。";

            t[(int)TextKey.DuplicateCommonTitle] = "检测到重复的 common 资源包";
            t[(int)TextKey.DuplicateCommonHeader] = "检测到以下 common* 资源包存在重复加载，可能导致关卡缺少菜谱或素材：";
            t[(int)TextKey.DuplicateCommonFilesLine] = "重复文件：{0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "已加载来源：其他插件";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "已加载目录：{0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "重复目录：{0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "……另有 {0} 组重复目录，完整列表见 BepInEx 日志。";
            t[(int)TextKey.DuplicateCommonFooter] = "请清理旧版或多余的重复文件后重启游戏（完整路径见 BepInEx 日志）。";

            t[(int)TextKey.FailureTitle] = "DIYLevel 资源读取失败";
            t[(int)TextKey.FailureHeader] = "必需的 DIYLevel 资源加载或使用失败，请检查前置依赖包、DLC 资源或地图冲突。";
            t[(int)TextKey.FailureLevelSet] = "所属关卡集：{0}（{1}）";
            t[(int)TextKey.FailureLevelSuffix] = "，关卡：{0}（{1}）";
            t[(int)TextKey.FailureMissingBundleLine] = "缺失或未加载的资源包：{0}";
            t[(int)TextKey.FailureResourceLine] = "缺失资源：{0}";
            t[(int)TextKey.FailureTemplateLine] = "配置模板：{0}";
            t[(int)TextKey.FailureErrorLine] = "错误原因：{0}";
            t[(int)TextKey.FailureUnknownResource] = "未知资源";
            t[(int)TextKey.FailureUnknownBundle] = "未知资源包";
            t[(int)TextKey.FailureNullRefWithCaller] = "前置资源引用为空（调用方 {0}，无法解析具体资源路径）";
            t[(int)TextKey.FailureNullRefNoCaller] = "前置资源引用为空（无法解析具体资源路径）";
            t[(int)TextKey.FailureInitFallbackLevel] = "DIYLevel 初始化";
            t[(int)TextKey.FailureErrBundleLoad] = "无法加载资源包 \"{0}\"（可能缺少对应 DLC、前置资源包或存在地图冲突）";
            t[(int)TextKey.FailureErrNullPrereq] = "关卡引用的前置资源对象为空（可能缺少依赖包或版本不匹配）";
            t[(int)TextKey.FailureErrNullTarget] = "目标资源缺失或加载返回空值（NullReferenceException）";
            t[(int)TextKey.FailureErrFileNotFound] = "找不到所需文件（{0}）";
            t[(int)TextKey.FailureErrFolderNotFound] = "找不到所需目录（{0}）";

            t[(int)TextKey.PrepTitleDefault] = "资源加载失败";
            t[(int)TextKey.PrepTitleMissingCore] = "DIYLevel 核心文件缺失";
            t[(int)TextKey.PrepHeader] = "自定义关卡 \"{0}\"{1} 资源准备失败，已停止加载。";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "DIYLevel 核心资源包损坏或无法读取，自定义关卡无法启用。";
            t[(int)TextKey.PrepCoreMissingHeader] = "DIYLevel 核心资源缺失，自定义关卡无法启用。";
            t[(int)TextKey.PrepCoreBundleLine] = "问题文件：{0}";
            t[(int)TextKey.PrepCoreMissingLine] = "缺少内容：{0}";
            t[(int)TextKey.PrepPathLine] = "完整路径：{0}";
            t[(int)TextKey.PrepFolderLine] = "所在目录：{0}";
            t[(int)TextKey.PrepCoreFooter] = "请重新完整安装 OC2DIYLevel 插件后重启游戏。";
            t[(int)TextKey.PrepMissingSetFolderBody] = "缺少关卡集目录：{0}\n完整路径：{1}\n请点击「刷新关卡列表」，或重新安装该关卡集。";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "缺少关卡集信息文件（info*）：{0}\n所在目录：{1}\n请检查地图包是否完整解压，或重新安装该关卡集。";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "缺少关卡场景文件：{0}\n完整路径：{1}\n请重新安装该关卡集，并确认场景文件未被删除或改名。";
            t[(int)TextKey.PrepMissingDependencyBody] = "缺少依赖资源包文件：{0}\n完整路径：{1}\n请重新安装对应的关卡集或前置资源包。";
            t[(int)TextKey.PrepCorruptBundleBody] = "无法读取资源包文件：{0}\n原因：文件可能损坏、不完整或被占用{1}。\n请重新下载并安装该地图包（完整路径见 BepInEx 日志）。";
            t[(int)TextKey.PrepMissingAssetBody] = "资源包内缺少关卡配置：{0} -> {1}\n请点击「刷新关卡列表」；若仍失败，请重新安装该关卡集。";
            t[(int)TextKey.PrepCatalogOutOfSync] = "自定义关卡 \"{0}\" 不在当前关卡目录中，已停止加载。\n请点击「刷新关卡列表」或等待启动扫描完成后重试。";
            t[(int)TextKey.PrepStillRefreshing] = "自定义关卡 \"{0}\" 暂时无法进入：关卡列表正在刷新中。\n请等待右上角进度完成后再重新选择关卡。";
            t[(int)TextKey.PrepStillPreparing] = "自定义关卡 \"{0}\" 暂时无法进入：关卡资源包正在初始化优化中。\n请等待右上角进度完成后再重新选择关卡。";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "缺少前置运行库：七池地图运行库（QichiRuntime / qichi_assets）\n请按地图说明安装 QichiRuntime 插件后重启游戏。";
            t[(int)TextKey.PrepQichiFailedHeader] = "七池运行库前置资源（qichi_assets）加载失败。";
            t[(int)TextKey.PrepDetailLine] = "详情：{0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "请检查 QichiRuntime 版本与 qichi_assets 文件是否完整后重启游戏。";
            t[(int)TextKey.PrepUnresolvedHeader] = "自定义关卡 \"{0}\"{1} 缺少前置资源，已停止加载。";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "缺失配置项：{0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "缺少前置运行库：七池地图运行库（QichiRuntime / qichi_assets）。";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "加载失败的共享包：{0}（文件可能损坏，请重新安装）。";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "等待超时";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "加载停滞";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "未完成加载";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "未加载完成的依赖包：{0}（{1}）。";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "未检测到 OC2DIYLevel 共享包（common01 等），请检查 OC2DIYLevel 是否完整安装。";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "有 {0} 个外部资源依赖未在已安装包中找到（{1}）。";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "未检测到 WLoader 共享包（commonW*）：若为 Web 编辑器导出关卡，请安装 OC2DIYLevelRuntimeWLoader；否则请安装所需前置地图包或专用运行库。";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "当前已安装共享包：{0}。可能缺少新版 WLoader 共享包、其他前置关卡集或地图专用运行库（完整 CAB 列表见 BepInEx 日志）。";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "本关引用的共享包（{0}）已加载，但缺少对应资源项。通常是共享依赖包或 OC2DIYLevel 版本过旧/不匹配，或存在旧版重复文件覆盖（详见 BepInEx 日志）。";
            t[(int)TextKey.PrepUnresolvedGeneric] = "无法解析关卡引用的外部资源，请检查是否缺少前置依赖包或版本不匹配（详见 BepInEx 日志）。";
            t[(int)TextKey.PrepSetupConfigHeader] = "自定义关卡 \"{0}\"{1} 生成配置失败，已停止加载。";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "涉及资源包：{0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "涉及资源：{0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "原因：{0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "请检查前置依赖包、DLC 资源或地图冲突（详见 BepInEx 日志）。";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "缺少文件：{0}\n完整路径：{1}";
            t[(int)TextKey.PrepRawMissingInfo] = "缺少关卡集信息文件（info*），请检查该关卡集目录是否完整。";
            t[(int)TextKey.PrepRawMissingFile] = "缺少文件：{0}";
            t[(int)TextKey.PrepRawMissingFolder] = "缺少目录：{0}";
            t[(int)TextKey.PrepRawUnresolved] = "关卡引用的前置资源未能解析（可能缺少共享依赖包 common*/commonW*、前置关卡集或版本不匹配，详见 BepInEx 日志）。\n详情：{0}";
            t[(int)TextKey.PrepRawQichi] = "七池地图运行库（QichiRuntime / qichi_assets）缺失或加载失败，请检查运行库安装。\n详情：{0}";
            t[(int)TextKey.PrepRawNullRef] = "必需的关卡资源或前置依赖返回空值（NullReferenceException），请检查缺少的前置资源包、DLC 资源或地图冲突（详见 BepInEx 日志）。";
            t[(int)TextKey.PrepRawDependencyLoad] = "无法加载关卡依赖资源包（文件可能缺失或损坏）：{0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "关卡不在当前目录中，请点击「刷新关卡列表」或等待启动扫描完成后重试。";
            t[(int)TextKey.PrepRawStillPreparing] = "关卡资源包正在初始化或刷新中，请等待右上角进度完成后重试。";
            t[(int)TextKey.PrepRawError] = "错误原因：{0}";

            t[(int)TextKey.FieldRecipes] = "菜谱";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "菜谱匹配表";
            t[(int)TextKey.FieldOptionalRecipes] = "可选菜谱";
            t[(int)TextKey.FieldAllIngredients] = "食材";
            t[(int)TextKey.FieldAllCookingSteps] = "烹饪步骤";
            t[(int)TextKey.FieldRecipeListSOs] = "阶段菜谱列表";
            t[(int)TextKey.FieldPhaseRecipes] = "阶段菜谱";
            t[(int)TextKey.FieldPlayerConfigs] = "人数配置";
            t[(int)TextKey.FieldScriptedRecipes] = "固定顺序菜谱";
            t[(int)TextKey.FieldHordeWaves] = "持久战波次";
            t[(int)TextKey.FieldHordeEnemies] = "持久战敌人";
            t[(int)TextKey.FieldHordeRecipes] = "持久战菜谱";
            return t;
        }

        private static string[] BuildChineseTraditional()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "未知";
            t[(int)TextKey.CommonNone] = "無";
            t[(int)TextKey.CommonListSeparator] = "、";
            t[(int)TextKey.CommonMoreItemsSuffix] = "（另有 {0} 個）";
            t[(int)TextKey.CommonMoreItemsEllipsis] = " 等";
            t[(int)TextKey.CommonFieldCount] = "{0}×{1}";
            t[(int)TextKey.CommonParenthetical] = "（{0}）";
            t[(int)TextKey.CommonSetSuffix] = "（關卡集：{0}）";

            t[(int)TextKey.MenuMoreLevels] = "更多關卡";
            t[(int)TextKey.MenuMoreLevelsLoading] = "更多關卡（載入中 {0}/{1}）";
            t[(int)TextKey.MenuReloadLevelSets] = "重新整理關卡清單";
            t[(int)TextKey.DlcDescription] = "遊玩來自玩家社群的更多關卡！";

            t[(int)TextKey.HudLevelPreparing] = "DIY 關卡準備中 {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY 關卡準備中（客機）{0}";
            t[(int)TextKey.HudSharedAssetsCount] = "共享資源包 {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "共享資源包 {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY 關卡包檢查中 {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY 關卡包檢查中 {0}/{1}：{2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY 關卡包還原中 {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY 關卡包還原中 {0}/{1}：{2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY 關卡清單重新整理中";
            t[(int)TextKey.HudLevelsLoading] = "DIY 關卡載入中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY 共享包最佳化中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY 共享包最佳化中 {0}/{1}：{2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY 共享包還原中 {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY 共享包還原中 {0}/{1}：{2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY 封面快取中 {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "偵測到舊版 DIYLevel 快速載入";
            t[(int)TextKey.ConflictLegacyMessage] = "偵測到舊版 DIYLevel 快速載入，無法與新版共存。\n舊版路徑：\n{0}\n請結束遊戲、移除上述舊版 DLL 後重新啟動。\n本次啟動已停用新版，避免重複安裝補丁。";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "偵測到獨立版 DIYLevel ResourceReadFailureBlocker";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker 已整合進 DIYLevel 快速載入，無法與獨立版共存。\n獨立版路徑：\n{0}\n請結束遊戲、移除上述獨立版 DLL 後重新啟動。\n本次啟動已停用內建失敗攔截功能，其餘功能不受影響。";

            t[(int)TextKey.DuplicateCommonTitle] = "偵測到重複的 common 資源包";
            t[(int)TextKey.DuplicateCommonHeader] = "偵測到以下 common* 資源包重複載入，可能導致關卡缺少食譜或素材：";
            t[(int)TextKey.DuplicateCommonFilesLine] = "重複檔案：{0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "已載入來源：其他外掛";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "已載入目錄：{0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "重複目錄：{0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "……另有 {0} 組重複目錄，完整清單請見 BepInEx 日誌。";
            t[(int)TextKey.DuplicateCommonFooter] = "請清理舊版或多餘的重複檔案後重新啟動遊戲（完整路徑請見 BepInEx 日誌）。";

            t[(int)TextKey.FailureTitle] = "DIYLevel 資源讀取失敗";
            t[(int)TextKey.FailureHeader] = "必需的 DIYLevel 資源載入或使用失敗，請檢查前置相依套件、DLC 資源或地圖衝突。";
            t[(int)TextKey.FailureLevelSet] = "所屬關卡集：{0}（{1}）";
            t[(int)TextKey.FailureLevelSuffix] = "，關卡：{0}（{1}）";
            t[(int)TextKey.FailureMissingBundleLine] = "缺少或未載入的資源包：{0}";
            t[(int)TextKey.FailureResourceLine] = "缺少資源：{0}";
            t[(int)TextKey.FailureTemplateLine] = "設定範本：{0}";
            t[(int)TextKey.FailureErrorLine] = "錯誤原因：{0}";
            t[(int)TextKey.FailureUnknownResource] = "未知資源";
            t[(int)TextKey.FailureUnknownBundle] = "未知資源包";
            t[(int)TextKey.FailureNullRefWithCaller] = "前置資源參照為空（呼叫端 {0}，無法解析實際資源路徑）";
            t[(int)TextKey.FailureNullRefNoCaller] = "前置資源參照為空（無法解析實際資源路徑）";
            t[(int)TextKey.FailureInitFallbackLevel] = "DIYLevel 初始化";
            t[(int)TextKey.FailureErrBundleLoad] = "無法載入資源包 \"{0}\"（可能缺少對應 DLC、前置資源包或存在地圖衝突）";
            t[(int)TextKey.FailureErrNullPrereq] = "關卡參照的前置資源物件為空（可能缺少相依套件或版本不相符）";
            t[(int)TextKey.FailureErrNullTarget] = "目標資源缺失或載入傳回空值（NullReferenceException）";
            t[(int)TextKey.FailureErrFileNotFound] = "找不到所需檔案（{0}）";
            t[(int)TextKey.FailureErrFolderNotFound] = "找不到所需目錄（{0}）";

            t[(int)TextKey.PrepTitleDefault] = "資源載入失敗";
            t[(int)TextKey.PrepTitleMissingCore] = "DIYLevel 核心檔案缺失";
            t[(int)TextKey.PrepHeader] = "自訂關卡 \"{0}\"{1} 資源準備失敗，已停止載入。";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "DIYLevel 核心資源包損毀或無法讀取，無法啟用自訂關卡。";
            t[(int)TextKey.PrepCoreMissingHeader] = "DIYLevel 核心資源缺失，無法啟用自訂關卡。";
            t[(int)TextKey.PrepCoreBundleLine] = "問題檔案：{0}";
            t[(int)TextKey.PrepCoreMissingLine] = "缺少項目：{0}";
            t[(int)TextKey.PrepPathLine] = "完整路徑：{0}";
            t[(int)TextKey.PrepFolderLine] = "所在目錄：{0}";
            t[(int)TextKey.PrepCoreFooter] = "請重新完整安裝 OC2DIYLevel 外掛後重新啟動遊戲。";
            t[(int)TextKey.PrepMissingSetFolderBody] = "缺少關卡集目錄：{0}\n完整路徑：{1}\n請點擊「重新整理關卡清單」，或重新安裝該關卡集。";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "缺少關卡集資訊檔（info*）：{0}\n所在目錄：{1}\n請確認地圖包已完整解壓縮，或重新安裝該關卡集。";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "缺少關卡場景檔：{0}\n完整路徑：{1}\n請重新安裝該關卡集，並確認場景檔未被刪除或改名。";
            t[(int)TextKey.PrepMissingDependencyBody] = "缺少相依資源包檔案：{0}\n完整路徑：{1}\n請重新安裝對應的關卡集或前置資源包。";
            t[(int)TextKey.PrepCorruptBundleBody] = "無法讀取資源包檔案：{0}\n原因：檔案可能損毀、不完整或正被佔用{1}。\n請重新下載並安裝該地圖包（完整路徑請見 BepInEx 日誌）。";
            t[(int)TextKey.PrepMissingAssetBody] = "資源包內缺少關卡設定：{0} -> {1}\n請點擊「重新整理關卡清單」；若仍失敗，請重新安裝該關卡集。";
            t[(int)TextKey.PrepCatalogOutOfSync] = "自訂關卡 \"{0}\" 不在目前關卡目錄中，已停止載入。\n請點擊「重新整理關卡清單」或等待啟動掃描完成後重試。";
            t[(int)TextKey.PrepStillRefreshing] = "自訂關卡 \"{0}\" 暫時無法進入：關卡清單正在重新整理中。\n請等待右上角進度完成後再重新選擇關卡。";
            t[(int)TextKey.PrepStillPreparing] = "自訂關卡 \"{0}\" 暫時無法進入：關卡資源包正在初始化最佳化中。\n請等待右上角進度完成後再重新選擇關卡。";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "缺少前置執行階段：七池地圖執行階段（QichiRuntime / qichi_assets）\n請依地圖說明安裝 QichiRuntime 外掛後重新啟動遊戲。";
            t[(int)TextKey.PrepQichiFailedHeader] = "七池執行階段前置資源（qichi_assets）載入失敗。";
            t[(int)TextKey.PrepDetailLine] = "詳情：{0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "請確認 QichiRuntime 版本與 qichi_assets 檔案是否完整後重新啟動。";
            t[(int)TextKey.PrepUnresolvedHeader] = "自訂關卡 \"{0}\"{1} 缺少前置資源，已停止載入。";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "缺失設定欄位：{0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "缺少前置執行階段：七池地圖執行階段（QichiRuntime / qichi_assets）。";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "載入失敗的共享包：{0}（檔案可能損毀，請重新安裝）。";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "等待逾時";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "載入停滯";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "尚未完成載入";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "未載入完成的相依包：{0}（{1}）。";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "未偵測到 OC2DIYLevel 共享包（common01 等），請確認 OC2DIYLevel 是否完整安裝。";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "有 {0} 個外部資源相依項目未在已安裝套件中找到（{1}）。";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "未偵測到 WLoader 共享包（commonW*）：若為 Web 編輯器匯出關卡，請安裝 OC2DIYLevelRuntimeWLoader；否則請安裝所需前置地圖包或專用執行階段。";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "目前已安裝共享包：{0}。可能缺少新版 WLoader 共享包、其他前置關卡集或地圖專用執行階段（完整 CAB 清單請見 BepInEx 日誌）。";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "本關參照的共享包（{0}）已載入，但缺少對應資源項。通常是共享相依包或 OC2DIYLevel 版本過舊／不相符，或存在舊版重複檔案覆蓋（詳見 BepInEx 日誌）。";
            t[(int)TextKey.PrepUnresolvedGeneric] = "無法解析關卡參照的外部資源，請檢查是否缺少前置相依包或版本不相符（詳見 BepInEx 日誌）。";
            t[(int)TextKey.PrepSetupConfigHeader] = "自訂關卡 \"{0}\"{1} 產生設定失敗，已停止載入。";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "涉及資源包：{0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "涉及資源：{0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "原因：{0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "請檢查前置相依包、DLC 資源或地圖衝突（詳見 BepInEx 日誌）。";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "缺少檔案：{0}\n完整路徑：{1}";
            t[(int)TextKey.PrepRawMissingInfo] = "缺少關卡集資訊檔（info*），請檢查該關卡集目錄是否完整。";
            t[(int)TextKey.PrepRawMissingFile] = "缺少檔案：{0}";
            t[(int)TextKey.PrepRawMissingFolder] = "缺少目錄：{0}";
            t[(int)TextKey.PrepRawUnresolved] = "關卡參照的前置資源無法解析（可能缺少共享相依包 common*/commonW*、前置關卡集或版本不相符，詳見 BepInEx 日誌）。\n詳情：{0}";
            t[(int)TextKey.PrepRawQichi] = "七池地圖執行階段（QichiRuntime / qichi_assets）缺失或載入失敗，請檢查安裝。\n詳情：{0}";
            t[(int)TextKey.PrepRawNullRef] = "必需的關卡資源或前置相依傳回空值（NullReferenceException），請檢查缺少的前置資源包、DLC 資源或地圖衝突（詳見 BepInEx 日誌）。";
            t[(int)TextKey.PrepRawDependencyLoad] = "無法載入關卡相依資源包（檔案可能缺失或損毀）：{0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "關卡不在目前目錄中，請點擊「重新整理關卡清單」或等待啟動掃描完成後重試。";
            t[(int)TextKey.PrepRawStillPreparing] = "關卡資源包正在初始化或重新整理中，請等待右上角進度完成後重試。";
            t[(int)TextKey.PrepRawError] = "錯誤原因：{0}";

            t[(int)TextKey.FieldRecipes] = "食譜";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "食譜配對表";
            t[(int)TextKey.FieldOptionalRecipes] = "可選食譜";
            t[(int)TextKey.FieldAllIngredients] = "食材";
            t[(int)TextKey.FieldAllCookingSteps] = "烹飪步驟";
            t[(int)TextKey.FieldRecipeListSOs] = "階段食譜清單";
            t[(int)TextKey.FieldPhaseRecipes] = "階段食譜";
            t[(int)TextKey.FieldPlayerConfigs] = "人數設定";
            t[(int)TextKey.FieldScriptedRecipes] = "固定順序食譜";
            t[(int)TextKey.FieldHordeWaves] = "持久戰波次";
            t[(int)TextKey.FieldHordeEnemies] = "持久戰敵人";
            t[(int)TextKey.FieldHordeRecipes] = "持久戰食譜";
            return t;
        }

        private static string[] BuildJapanese()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "不明";
            t[(int)TextKey.CommonNone] = "なし";
            t[(int)TextKey.CommonListSeparator] = "、";
            t[(int)TextKey.CommonMoreItemsSuffix] = "（他 {0} 件）";
            t[(int)TextKey.CommonMoreItemsEllipsis] = " など";
            t[(int)TextKey.CommonFieldCount] = "{0}×{1}";
            t[(int)TextKey.CommonParenthetical] = "（{0}）";
            t[(int)TextKey.CommonSetSuffix] = "（セット: {0}）";

            t[(int)TextKey.MenuMoreLevels] = "追加ステージ";
            t[(int)TextKey.MenuMoreLevelsLoading] = "追加ステージ（読み込み中 {0}/{1}）";
            t[(int)TextKey.MenuReloadLevelSets] = "ステージ一覧を再読み込み";
            t[(int)TextKey.DlcDescription] = "コミュニティ制作の追加ステージを楽しもう！";

            t[(int)TextKey.HudLevelPreparing] = "DIY ステージ準備中 {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY ステージ準備中（クライアント）{0}";
            t[(int)TextKey.HudSharedAssetsCount] = "共有アセット {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "共有アセット {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY バンドル確認中 {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY バンドル確認中 {0}/{1}: {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY バンドル復元中 {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY バンドル復元中 {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY ステージ一覧を更新中";
            t[(int)TextKey.HudLevelsLoading] = "DIY ステージ読み込み中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY 共有バンドル最適化中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY 共有バンドル最適化中 {0}/{1}: {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY 共有バンドル復元中 {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY 共有バンドル復元中 {0}/{1}: {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY プレビューキャッシュ中 {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "旧版 DIYLevel FastInit を検出";
            t[(int)TextKey.ConflictLegacyMessage] = "旧版の DIYLevel FastInit はこのバージョンと共存できません。\n旧版 DLL パス:\n{0}\nゲームを終了し、上記の旧版 DLL を削除してから再起動してください。\n重複パッチを避けるため、今回の起動では新版を無効にしました。";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "単体版 ResourceReadFailureBlocker を検出";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker は DIYLevel FastInit に統合済みのため、単体版 DLL と共存できません。\n単体版 DLL パス:\n{0}\nゲームを終了し、上記の単体版 DLL を削除してから再起動してください。\n今回の起動では統合版のエラー処理のみ無効化し、他の機能は通常どおり動作します。";

            t[(int)TextKey.DuplicateCommonTitle] = "重複する common バンドルを検出";
            t[(int)TextKey.DuplicateCommonHeader] = "以下の common* バンドルが重複読み込みされており、レシピやアセットが欠落する可能性があります:";
            t[(int)TextKey.DuplicateCommonFilesLine] = "重複ファイル: {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "読み込み元: 他のプラグイン";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "読み込み元フォルダ: {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "重複フォルダ: {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...他 {0} 組の重複フォルダがあります（詳細は BepInEx ログを参照）。";
            t[(int)TextKey.DuplicateCommonFooter] = "古いファイルや不要な重複ファイルを削除して再起動してください（完全なパスは BepInEx ログを参照）。";

            t[(int)TextKey.FailureTitle] = "DIYLevel リソース読み込み失敗";
            t[(int)TextKey.FailureHeader] = "必須の DIYLevel リソースを読み込めないか使用できませんでした。前提パックやマップの競合を確認してください。";
            t[(int)TextKey.FailureLevelSet] = "ステージセット: {0}（{1}）";
            t[(int)TextKey.FailureLevelSuffix] = "、ステージ: {0}（{1}）";
            t[(int)TextKey.FailureMissingBundleLine] = "不足・未読み込みバンドル: {0}";
            t[(int)TextKey.FailureResourceLine] = "リソース: {0}";
            t[(int)TextKey.FailureTemplateLine] = "テンプレート: {0}";
            t[(int)TextKey.FailureErrorLine] = "エラー: {0}";
            t[(int)TextKey.FailureUnknownResource] = "不明なリソース";
            t[(int)TextKey.FailureUnknownBundle] = "不明なバンドル";
            t[(int)TextKey.FailureNullRefWithCaller] = "前提リソース参照が null です（呼び出し元 {0}、アセットパス不明）";
            t[(int)TextKey.FailureNullRefNoCaller] = "前提リソース参照が null です（アセットパス不明）";
            t[(int)TextKey.FailureInitFallbackLevel] = "DIYLevel 初期化";
            t[(int)TextKey.FailureErrBundleLoad] = "バンドル \"{0}\" を読み込めませんでした（DLC 不足、前提パック不足、またはマップ競合の可能性）";
            t[(int)TextKey.FailureErrNullPrereq] = "参照先の前提アセットが null です（依存パック不足またはバージョン不一致）";
            t[(int)TextKey.FailureErrNullTarget] = "対象アセットが不足しているか null を返しました（NullReferenceException）";
            t[(int)TextKey.FailureErrFileNotFound] = "必要なファイルが見つかりません（{0}）";
            t[(int)TextKey.FailureErrFolderNotFound] = "必要なフォルダが見つかりません（{0}）";

            t[(int)TextKey.PrepTitleDefault] = "リソース読み込み失敗";
            t[(int)TextKey.PrepTitleMissingCore] = "DIYLevel コアファイル不足";
            t[(int)TextKey.PrepHeader] = "カスタムステージ \"{0}\"{1} の準備に失敗し、読み込みを中止しました。";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "DIYLevel コアバンドルを読み込めませんでした。カスタムステージを有効にできません。";
            t[(int)TextKey.PrepCoreMissingHeader] = "DIYLevel コアリソースが見つかりません。カスタムステージを有効にできません。";
            t[(int)TextKey.PrepCoreBundleLine] = "バンドル: {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "不足項目: {0}";
            t[(int)TextKey.PrepPathLine] = "パス: {0}";
            t[(int)TextKey.PrepFolderLine] = "フォルダ: {0}";
            t[(int)TextKey.PrepCoreFooter] = "OC2DIYLevel を完全に再インストールしてからゲームを再起動してください。";
            t[(int)TextKey.PrepMissingSetFolderBody] = "ステージセットフォルダが見つかりません: {0}\nパス: {1}\n一覧を再読み込みするか、このセットを再インストールしてください。";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "ステージセット情報ファイル（info*）が見つかりません: {0}\nフォルダ: {1}\nアーカイブが完全に展開されているか確認するか、再インストールしてください。";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "ステージのシーンファイルが見つかりません: {0}\nパス: {1}\nセットを再インストールし、シーンファイルが削除・改名されていないか確認してください。";
            t[(int)TextKey.PrepMissingDependencyBody] = "依存バンドルファイルが見つかりません: {0}\nパス: {1}\n必要なステージセットまたは前提バンドルを再インストールしてください。";
            t[(int)TextKey.PrepCorruptBundleBody] = "バンドルファイルを読み込めません: {0}\n理由: ファイルが破損・不完全または使用中の可能性があります{1}。\nこのマップパックを再ダウンロードして再インストールしてください（詳細は BepInEx ログを参照）。";
            t[(int)TextKey.PrepMissingAssetBody] = "バンドル内にステージデータがありません: {0} -> {1}\n一覧を再読み込みしても解消しない場合は、セットを再インストールしてください。";
            t[(int)TextKey.PrepCatalogOutOfSync] = "カスタムステージ \"{0}\" は現在のカタログにありません。読み込みを中止しました。\n一覧を再読み込みするか、起動スキャンの完了を待ってから再試行してください。";
            t[(int)TextKey.PrepStillRefreshing] = "カスタムステージ \"{0}\" はまだ準備中です: カタログを更新しています。\n右上の進捗表示が完了してから再度お試しください。";
            t[(int)TextKey.PrepStillPreparing] = "カスタムステージ \"{0}\" はまだ準備中です: バンドルを初期化・最適化しています。\n右上の進捗表示が完了してから再度お試しください。";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "前提ランタイム不足: QichiRuntime（qichi_assets）\nこのマップに必要な QichiRuntime プラグインをインストールして再起動してください。";
            t[(int)TextKey.PrepQichiFailedHeader] = "Qichi 前提バンドル（qichi_assets）の読み込みに失敗しました。";
            t[(int)TextKey.PrepDetailLine] = "詳細: {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "QichiRuntime のバージョンと qichi_assets ファイルを確認して再起動してください。";
            t[(int)TextKey.PrepUnresolvedHeader] = "カスタムステージ \"{0}\"{1} に前提リソースが不足しているため、読み込みを中止しました。";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "未解決フィールド: {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "前提ランタイム不足: QichiRuntime（qichi_assets）。";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "読み込みに失敗した共有バンドル: {0}（破損の可能性があるため再インストールしてください）。";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "タイムアウト";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "読み込み停滞";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "未完了";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "未読み込みの依存バンドル: {0}（{1}）。";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "OC2DIYLevel 共有パック（common01 など）が見つかりません。OC2DIYLevel のインストールを確認してください。";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "{0} 件の外部 CAB 参照が導入済みパックに見つかりません（{1}）。";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "WLoader 共有パック（commonW*）が未検出です。Web 出力ステージには OC2DIYLevelRuntimeWLoader を導入し、その他の場合は前提パック・ランタイムを導入してください。";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "導入済み共有パック: {0}。新しい WLoader パック、別の前提セット、または専用ランタイムが不足している可能性があります（全 CAB 一覧は BepInEx ログを参照）。";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "参照先の共有バンドル（{0}）は読み込み済みですが必要なアセットがありません。依存パックや OC2DIYLevel の更新・再インストール、古い重複ファイルの有無を確認してください（BepInEx ログ参照）。";
            t[(int)TextKey.PrepUnresolvedGeneric] = "外部ステージ参照を解決できませんでした。不足または古い前提パックがないか確認してください（BepInEx ログ参照）。";
            t[(int)TextKey.PrepSetupConfigHeader] = "カスタムステージ \"{0}\"{1} の設定構築に失敗し、読み込みを中止しました。";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "バンドル: {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "アセット: {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "理由: {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "前提パック、DLC アセット、またはマップ競合を確認してください（BepInEx ログ参照）。";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "不足ファイル: {0}\nパス: {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "ステージセット情報バンドル（info*）が不足しています。セットフォルダを確認してください。";
            t[(int)TextKey.PrepRawMissingFile] = "不足ファイル: {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "不足フォルダ: {0}";
            t[(int)TextKey.PrepRawUnresolved] = "外部ステージ参照を解決できませんでした（common*/commonW*・前提セット不足またはバージョン不一致。BepInEx ログ参照）。\n詳細: {0}";
            t[(int)TextKey.PrepRawQichi] = "Qichi ランタイム（QichiRuntime / qichi_assets）が不足しているか読み込みに失敗しました。\n詳細: {0}";
            t[(int)TextKey.PrepRawNullRef] = "必須のステージアセットまたは前提リソースが null を返しました（NullReferenceException）。依存パック、DLC、マップ競合を確認してください（BepInEx ログ参照）。";
            t[(int)TextKey.PrepRawDependencyLoad] = "依存バンドルの読み込みに失敗しました（不足または破損の可能性）: {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "現在のカタログにステージがありません。一覧を再読み込みするか起動完了をお待ちください。";
            t[(int)TextKey.PrepRawStillPreparing] = "バンドルを準備中または更新中です。右上の進捗完了後にお試しください。";
            t[(int)TextKey.PrepRawError] = "エラー: {0}";

            t[(int)TextKey.FieldRecipes] = "レシピ";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "レシピ照合リスト";
            t[(int)TextKey.FieldOptionalRecipes] = "追加レシピ";
            t[(int)TextKey.FieldAllIngredients] = "食材";
            t[(int)TextKey.FieldAllCookingSteps] = "調理手順";
            t[(int)TextKey.FieldRecipeListSOs] = "フェーズレシピ一覧";
            t[(int)TextKey.FieldPhaseRecipes] = "フェーズレシピ";
            t[(int)TextKey.FieldPlayerConfigs] = "人数別設定";
            t[(int)TextKey.FieldScriptedRecipes] = "固定順レシピ";
            t[(int)TextKey.FieldHordeWaves] = "ホードウェーブ";
            t[(int)TextKey.FieldHordeEnemies] = "ホードの敵";
            t[(int)TextKey.FieldHordeRecipes] = "ホードレシピ";
            return t;
        }

        private static string[] BuildKorean()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "알 수 없음";
            t[(int)TextKey.CommonNone] = "없음";
            t[(int)TextKey.CommonListSeparator] = ", ";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (외 {0}개)";
            t[(int)TextKey.CommonMoreItemsEllipsis] = " 등";
            t[(int)TextKey.CommonFieldCount] = "{0} ({1})";
            t[(int)TextKey.CommonParenthetical] = " ({0})";
            t[(int)TextKey.CommonSetSuffix] = " (세트: {0})";

            t[(int)TextKey.MenuMoreLevels] = "추가 레벨";
            t[(int)TextKey.MenuMoreLevelsLoading] = "추가 레벨 (로딩 중 {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "레벨 목록 새로고침";
            t[(int)TextKey.DlcDescription] = "커뮤니티가 만든 추가 레벨을 즐겨보세요!";

            t[(int)TextKey.HudLevelPreparing] = "DIY 레벨 준비 중 {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY 레벨 준비 중 (클라이언트) {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "공유 에셋 {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "공유 에셋 {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY 번들 확인 중 {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY 번들 확인 중 {0}/{1}: {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY 번들 복원 중 {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY 번들 복원 중 {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY 레벨 새로고침 중";
            t[(int)TextKey.HudLevelsLoading] = "DIY 레벨 로딩 중 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY 공유 번들 최적화 중 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY 공유 번들 최적화 중 {0}/{1}: {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY 공유 번들 복원 중 {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY 공유 번들 복원 중 {0}/{1}: {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY 미리보기 캐시 중 {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "구버전 DIYLevel FastInit 감지됨";
            t[(int)TextKey.ConflictLegacyMessage] = "구버전 DIYLevel FastInit은 현재 버전과 함께 사용할 수 없습니다.\n구버전 DLL 경로:\n{0}\n게임을 종료하고 위 구버전 DLL을 제거한 뒤 다시 시작하세요.\n중복 후킹을 막기 위해 이번 실행에서는 신버전이 비활성화되었습니다.";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "독립형 ResourceReadFailureBlocker 감지됨";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker는 DIYLevel FastInit에 통합되어 독립형 DLL과 함께 사용할 수 없습니다.\n독립형 DLL 경로:\n{0}\n게임을 종료하고 위 독립형 DLL을 제거한 뒤 다시 시작하세요.\n이번 실행에서는 내장 오류 차단만 비활성화되며 나머지 기능은 정상 동작합니다.";

            t[(int)TextKey.DuplicateCommonTitle] = "중복된 common 번들 감지됨";
            t[(int)TextKey.DuplicateCommonHeader] = "다음 common* 번들이 중복 로드되어 레시피나 에셋이 누락될 수 있습니다:";
            t[(int)TextKey.DuplicateCommonFilesLine] = "중복 파일: {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "로드 출처: 다른 플러그인";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "로드된 폴더: {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "중복 폴더: {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...외 {0}개 중복 폴더 쌍이 더 있습니다(BepInEx 로그 참조).";
            t[(int)TextKey.DuplicateCommonFooter] = "오래되거나 불필요한 중복 파일을 제거하고 게임을 재시작하세요(전체 경로는 BepInEx 로그 참조).";

            t[(int)TextKey.FailureTitle] = "DIYLevel 리소스 로드 실패";
            t[(int)TextKey.FailureHeader] = "필수 DIYLevel 리소스를 로드하거나 사용할 수 없습니다. 사전 요구 팩과 맵 충돌을 확인하세요.";
            t[(int)TextKey.FailureLevelSet] = "레벨 세트: {0} ({1})";
            t[(int)TextKey.FailureLevelSuffix] = ", 레벨: {0} ({1})";
            t[(int)TextKey.FailureMissingBundleLine] = "누락/미로드 번들: {0}";
            t[(int)TextKey.FailureResourceLine] = "리소스: {0}";
            t[(int)TextKey.FailureTemplateLine] = "템플릿: {0}";
            t[(int)TextKey.FailureErrorLine] = "오류: {0}";
            t[(int)TextKey.FailureUnknownResource] = "알 수 없는 리소스";
            t[(int)TextKey.FailureUnknownBundle] = "알 수 없는 번들";
            t[(int)TextKey.FailureNullRefWithCaller] = "사전 요구 리소스 참조가 null입니다(호출자 {0}, 에셋 경로 확인 불가)";
            t[(int)TextKey.FailureNullRefNoCaller] = "사전 요구 리소스 참조가 null입니다(에셋 경로 확인 불가)";
            t[(int)TextKey.FailureInitFallbackLevel] = "DIYLevel 초기화";
            t[(int)TextKey.FailureErrBundleLoad] = "번들 \"{0}\"을(를) 로드할 수 없습니다(DLC/필수 팩 누락 또는 맵 충돌 가능)";
            t[(int)TextKey.FailureErrNullPrereq] = "참조된 사전 요구 에셋이 null입니다(의존 팩 누락 또는 버전 불일치)";
            t[(int)TextKey.FailureErrNullTarget] = "대상 에셋이 누락되었거나 null을 반환했습니다(NullReferenceException)";
            t[(int)TextKey.FailureErrFileNotFound] = "필수 파일을 찾을 수 없습니다({0})";
            t[(int)TextKey.FailureErrFolderNotFound] = "필수 폴더를 찾을 수 없습니다({0})";

            t[(int)TextKey.PrepTitleDefault] = "리소스 로드 실패";
            t[(int)TextKey.PrepTitleMissingCore] = "DIYLevel 핵심 파일 누락";
            t[(int)TextKey.PrepHeader] = "커스텀 레벨 \"{0}\"{1} 준비에 실패하여 로드가 중단되었습니다.";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "DIYLevel 핵심 번들을 읽을 수 없어 커스텀 레벨을 활성화할 수 없습니다.";
            t[(int)TextKey.PrepCoreMissingHeader] = "DIYLevel 핵심 리소스가 누락되어 커스텀 레벨을 활성화할 수 없습니다.";
            t[(int)TextKey.PrepCoreBundleLine] = "번들: {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "누락 항목: {0}";
            t[(int)TextKey.PrepPathLine] = "경로: {0}";
            t[(int)TextKey.PrepFolderLine] = "폴더: {0}";
            t[(int)TextKey.PrepCoreFooter] = "OC2DIYLevel 플러그인을 완전히 재설치한 뒤 게임을 재시작하세요.";
            t[(int)TextKey.PrepMissingSetFolderBody] = "레벨 세트 폴더가 없습니다: {0}\n경로: {1}\n레벨 목록을 새로고침하거나 해당 세트를 재설치하세요.";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "레벨 세트 정보 파일(info*)이 없습니다: {0}\n폴더: {1}\n압축이 완전히 풀렸는지 확인하거나 세트를 재설치하세요.";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "레벨 씬 파일이 없습니다: {0}\n경로: {1}\n세트를 재설치하고 씬 파일이 삭제되거나 변경되지 않았는지 확인하세요.";
            t[(int)TextKey.PrepMissingDependencyBody] = "의존 번들 파일이 없습니다: {0}\n경로: {1}\n필요한 레벨 세트나 사전 요구 번들을 재설치하세요.";
            t[(int)TextKey.PrepCorruptBundleBody] = "번들 파일을 읽을 수 없습니다: {0}\n원인: 파일이 손상되었거나 불완전하거나 사용 중일 수 있습니다{1}.\n이 맵 팩을 다시 다운로드해 재설치하세요(전체 경로는 BepInEx 로그 참조).";
            t[(int)TextKey.PrepMissingAssetBody] = "번들에 레벨 데이터가 없습니다: {0} -> {1}\n목록을 새로고침하고 문제가 계속되면 세트를 재설치하세요.";
            t[(int)TextKey.PrepCatalogOutOfSync] = "커스텀 레벨 \"{0}\"이(가) 현재 목록에 없어 로드가 중단되었습니다.\n레벨 목록을 새로고침하거나 시작 스캔이 끝난 뒤 다시 시도하세요.";
            t[(int)TextKey.PrepStillRefreshing] = "커스텀 레벨 \"{0}\"에 아직 입장할 수 없습니다: 목록을 새로고침하는 중입니다.\n우측 상단 진행 표시가 끝난 뒤 다시 시도하세요.";
            t[(int)TextKey.PrepStillPreparing] = "커스텀 레벨 \"{0}\"에 아직 입장할 수 없습니다: 번들을 준비·최적화하는 중입니다.\n우측 상단 진행 표시가 끝난 뒤 다시 시도하세요.";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "필수 런타임 누락: QichiRuntime (qichi_assets)\n이 맵에 필요한 QichiRuntime 플러그인을 설치하고 게임을 재시작하세요.";
            t[(int)TextKey.PrepQichiFailedHeader] = "Qichi 필수 번들(qichi_assets) 로드에 실패했습니다.";
            t[(int)TextKey.PrepDetailLine] = "세부 정보: {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "QichiRuntime 버전과 qichi_assets 파일을 확인한 뒤 재시작하세요.";
            t[(int)TextKey.PrepUnresolvedHeader] = "커스텀 레벨 \"{0}\"{1}에 필수 리소스가 부족하여 로드가 중단되었습니다.";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "미해결 필드: {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "필수 런타임 누락: QichiRuntime (qichi_assets).";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "로드 실패한 공유 번들: {0} (파일 손상 가능, 재설치 필요).";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "시간 초과";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "진행 정체";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "미로드";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "로드되지 않은 의존 번들: {0} ({1}).";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "OC2DIYLevel 공유 팩(common01 등)을 찾을 수 없습니다. OC2DIYLevel 설치를 확인하세요.";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "설치된 팩에서 {0}개의 외부 CAB 참조를 찾을 수 없습니다({1}).";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "WLoader 공유 팩(commonW*)이 감지되지 않았습니다. 웹 내보내기 레벨은 OC2DIYLevelRuntimeWLoader를 설치하고, 그 외에는 필요한 선행 팩이나 런타임을 설치하세요.";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "설치된 공유 팩: {0}. 최신 WLoader 팩, 다른 선행 레벨 세트 또는 전용 런타임이 누락되었을 수 있습니다(전체 CAB 목록은 BepInEx 로그 참조).";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "참조된 공유 번들({0})은 로드되었지만 필요한 에셋이 없습니다. 의존 팩이나 OC2DIYLevel을 업데이트/재설치하고 오래된 중복 파일이 없는지 확인하세요(BepInEx 로그 참조).";
            t[(int)TextKey.PrepUnresolvedGeneric] = "외부 레벨 참조를 확인할 수 없습니다. 누락되거나 오래된 사전 요구 팩이 있는지 확인하세요(BepInEx 로그 참조).";
            t[(int)TextKey.PrepSetupConfigHeader] = "커스텀 레벨 \"{0}\"{1} 설정 생성에 실패하여 로드가 중단되었습니다.";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "번들: {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "에셋: {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "원인: {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "사전 요구 팩, DLC 에셋 또는 맵 충돌을 확인하세요(BepInEx 로그 참조).";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "누락된 파일: {0}\n경로: {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "레벨 세트 정보 번들(info*)이 누락되었습니다. 세트 폴더를 확인하세요.";
            t[(int)TextKey.PrepRawMissingFile] = "누락된 파일: {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "누락된 폴더: {0}";
            t[(int)TextKey.PrepRawUnresolved] = "외부 레벨 참조를 해결하지 못했습니다(common*/commonW*·선행 세트 누락 또는 버전 불일치, BepInEx 로그 참조).\n세부 정보: {0}";
            t[(int)TextKey.PrepRawQichi] = "Qichi 런타임(QichiRuntime / qichi_assets)이 누락되었거나 로드에 실패했습니다.\n세부 정보: {0}";
            t[(int)TextKey.PrepRawNullRef] = "필수 레벨 에셋 또는 사전 요구 항목이 null을 반환했습니다(NullReferenceException). 의존 팩, DLC 또는 맵 충돌을 확인하세요(BepInEx 로그 참조).";
            t[(int)TextKey.PrepRawDependencyLoad] = "레벨 의존 번들을 로드하지 못했습니다(누락 또는 손상 가능): {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "현재 카탈로그에 레벨이 없습니다. 목록을 새로고침하거나 시작 로딩 완료 후 다시 시도하세요.";
            t[(int)TextKey.PrepRawStillPreparing] = "레벨 번들을 준비하거나 새로고침하는 중입니다. 우측 상단 진행 완료 후 다시 시도하세요.";
            t[(int)TextKey.PrepRawError] = "오류: {0}";

            t[(int)TextKey.FieldRecipes] = "레시피";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "레시피 매칭 목록";
            t[(int)TextKey.FieldOptionalRecipes] = "선택 레시피";
            t[(int)TextKey.FieldAllIngredients] = "재료";
            t[(int)TextKey.FieldAllCookingSteps] = "조리 단계";
            t[(int)TextKey.FieldRecipeListSOs] = "단계별 레시피 목록";
            t[(int)TextKey.FieldPhaseRecipes] = "단계 레시피";
            t[(int)TextKey.FieldPlayerConfigs] = "인원별 설정";
            t[(int)TextKey.FieldScriptedRecipes] = "고정 순서 레시피";
            t[(int)TextKey.FieldHordeWaves] = "호드 웨이브";
            t[(int)TextKey.FieldHordeEnemies] = "호드 적";
            t[(int)TextKey.FieldHordeRecipes] = "호드 레시피";
            return t;
        }

        private static string[] BuildFrench()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "inconnu";
            t[(int)TextKey.CommonNone] = "aucun";
            t[(int)TextKey.CommonListSeparator] = ", ";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} autres)";
            t[(int)TextKey.CommonMoreItemsEllipsis] = ", ...";
            t[(int)TextKey.CommonFieldCount] = "{0} ({1})";
            t[(int)TextKey.CommonParenthetical] = " ({0})";
            t[(int)TextKey.CommonSetSuffix] = " (pack : {0})";

            t[(int)TextKey.MenuMoreLevels] = "Plus de niveaux";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Plus de niveaux (chargement {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Recharger les packs de niveaux";
            t[(int)TextKey.DlcDescription] = "Profitez de niveaux créés par la communauté !";

            t[(int)TextKey.HudLevelPreparing] = "DIY préparation du niveau {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY préparation (client) {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "packs communs {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "packs communs {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY vérification {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY vérification {0}/{1} : {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY restauration {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY restauration {0}/{1} : {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY actualisation des niveaux";
            t[(int)TextKey.HudLevelsLoading] = "DIY chargement des niveaux {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY optimisation common {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY optimisation common {0}/{1} : {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY restauration common {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY restauration common {0}/{1} : {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY cache des aperçus {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "Ancienne version de DIYLevel FastInit détectée";
            t[(int)TextKey.ConflictLegacyMessage] = "Une ancienne version de DIYLevel FastInit ne peut pas coexister avec celle-ci.\nChemin de l'ancienne DLL :\n{0}\nQuittez le jeu, supprimez cette ancienne DLL, puis redémarrez.\nLa nouvelle version est désactivée pour cette session afin d'éviter des patchs en double.";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "ResourceReadFailureBlocker autonome détecté";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker est intégré dans DIYLevel FastInit et ne peut pas coexister avec la DLL autonome.\nChemin de la DLL autonome :\n{0}\nQuittez le jeu, supprimez cette DLL, puis redémarrez.\nLa gestion intégrée des erreurs est désactivée pour cette session ; le reste de FastInit continue de fonctionner.";

            t[(int)TextKey.DuplicateCommonTitle] = "Packs common en double détectés";
            t[(int)TextKey.DuplicateCommonHeader] = "Des chargements en double de packs common* ont été détectés, ce qui peut causer des recettes ou ressources manquantes :";
            t[(int)TextKey.DuplicateCommonFilesLine] = "Doublons : {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "Chargé par : un autre plugin";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "Chargé depuis : {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "Doublon dans : {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...et {0} autre(s) paire(s) de dossiers en double (voir le journal BepInEx).";
            t[(int)TextKey.DuplicateCommonFooter] = "Supprimez les fichiers anciens ou en double et redémarrez le jeu (chemins complets dans le journal BepInEx).";

            t[(int)TextKey.FailureTitle] = "Échec du chargement d'une ressource DIYLevel";
            t[(int)TextKey.FailureHeader] = "Une ressource DIYLevel requise n'a pas pu être chargée ou utilisée. Vérifiez les prérequis et les conflits de cartes.";
            t[(int)TextKey.FailureLevelSet] = "Pack : {0} ({1})";
            t[(int)TextKey.FailureLevelSuffix] = ", niveau : {0} ({1})";
            t[(int)TextKey.FailureMissingBundleLine] = "Pack manquant/non chargé : {0}";
            t[(int)TextKey.FailureResourceLine] = "Ressource : {0}";
            t[(int)TextKey.FailureTemplateLine] = "Modèle : {0}";
            t[(int)TextKey.FailureErrorLine] = "Erreur : {0}";
            t[(int)TextKey.FailureUnknownResource] = "ressource inconnue";
            t[(int)TextKey.FailureUnknownBundle] = "pack inconnu";
            t[(int)TextKey.FailureNullRefWithCaller] = "référence de ressource prérequise nulle (appelant {0} ; chemin indisponible)";
            t[(int)TextKey.FailureNullRefNoCaller] = "référence de ressource prérequise nulle (chemin indisponible)";
            t[(int)TextKey.FailureInitFallbackLevel] = "Initialisation DIYLevel";
            t[(int)TextKey.FailureErrBundleLoad] = "Impossible de charger le pack \"{0}\" (DLC manquant, pack prérequis absent ou conflit)";
            t[(int)TextKey.FailureErrNullPrereq] = "Une ressource prérequise référencée est nulle (dépendance manquante ou version incompatible)";
            t[(int)TextKey.FailureErrNullTarget] = "La ressource cible est absente ou nulle (NullReferenceException)";
            t[(int)TextKey.FailureErrFileNotFound] = "Fichier requis introuvable ({0})";
            t[(int)TextKey.FailureErrFolderNotFound] = "Dossier requis introuvable ({0})";

            t[(int)TextKey.PrepTitleDefault] = "Échec du chargement des ressources";
            t[(int)TextKey.PrepTitleMissingCore] = "Fichier principal DIYLevel manquant";
            t[(int)TextKey.PrepHeader] = "Échec de la préparation du niveau \"{0}\"{1} ; le chargement a été arrêté.";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "Le pack principal DIYLevel n'a pas pu être chargé ; les niveaux personnalisés sont désactivés.";
            t[(int)TextKey.PrepCoreMissingHeader] = "Une ressource principale DIYLevel est manquante ; les niveaux personnalisés sont désactivés.";
            t[(int)TextKey.PrepCoreBundleLine] = "Pack : {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "Manquant : {0}";
            t[(int)TextKey.PrepPathLine] = "Chemin : {0}";
            t[(int)TextKey.PrepFolderLine] = "Dossier : {0}";
            t[(int)TextKey.PrepCoreFooter] = "Réinstallez complètement OC2DIYLevel et redémarrez le jeu.";
            t[(int)TextKey.PrepMissingSetFolderBody] = "Dossier du pack manquant : {0}\nChemin : {1}\nRechargez la liste des niveaux ou réinstallez ce pack.";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "Fichier d'info du pack (info*) manquant : {0}\nDossier : {1}\nVérifiez l'extraction complète ou réinstallez ce pack.";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "Fichier de scène du niveau manquant : {0}\nChemin : {1}\nRéinstallez ce pack et vérifiez que le fichier n'a pas été supprimé ou renommé.";
            t[(int)TextKey.PrepMissingDependencyBody] = "Fichier de dépendance manquant : {0}\nChemin : {1}\nRéinstallez le pack requis ou la dépendance.";
            t[(int)TextKey.PrepCorruptBundleBody] = "Impossible de lire le pack : {0}\nRaison : fichier corrompu, incomplet ou verrouillé{1}.\nRetéléchargez et réinstallez ce pack (chemin complet dans le journal BepInEx).";
            t[(int)TextKey.PrepMissingAssetBody] = "Données de niveau manquantes dans le pack : {0} -> {1}\nRechargez la liste ou réinstallez ce pack si le problème persiste.";
            t[(int)TextKey.PrepCatalogOutOfSync] = "Le niveau \"{0}\" ne figure pas dans le catalogue actuel ; chargement arrêté.\nRechargez la liste ou attendez la fin de l'analyse initiale.";
            t[(int)TextKey.PrepStillRefreshing] = "Le niveau \"{0}\" n'est pas encore prêt : actualisation du catalogue en cours.\nAttendez la fin de la progression dans le coin et réessayez.";
            t[(int)TextKey.PrepStillPreparing] = "Le niveau \"{0}\" n'est pas encore prêt : préparation des packs en cours.\nAttendez la fin de la progression dans le coin et réessayez.";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "Runtime requis manquant : QichiRuntime (qichi_assets)\nInstallez le plugin QichiRuntime requis par cette carte et redémarrez.";
            t[(int)TextKey.PrepQichiFailedHeader] = "Échec du chargement du pack Qichi requis (qichi_assets).";
            t[(int)TextKey.PrepDetailLine] = "Détail : {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "Vérifiez la version de QichiRuntime et le fichier qichi_assets, puis redémarrez.";
            t[(int)TextKey.PrepUnresolvedHeader] = "Il manque des ressources prérequises au niveau \"{0}\"{1} ; chargement arrêté.";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "Champs non résolus : {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "Runtime requis manquant : QichiRuntime (qichi_assets).";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "Échec de chargement de pack(s) partagé(s) : {0} (fichier peut-être corrompu ; réinstallez).";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "délai dépassé";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "bloqué";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "non chargé";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "Pack(s) de dépendance non chargé(s) : {0} ({1}).";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "Aucun pack partagé OC2DIYLevel (common01, etc.) détecté ; vérifiez l'installation d'OC2DIYLevel.";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "{0} référence(s) CAB externe(s) introuvable(s) dans les packs installés ({1}).";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "Packs partagés WLoader (commonW*) non détectés : installez OC2DIYLevelRuntimeWLoader pour les niveaux web, ou le pack/runtime requis.";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "Packs partagés installés : {0}. Il manque peut-être des packs WLoader plus récents, un autre pack ou un runtime dédié (voir le journal BepInEx).";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "Les packs partagés ({0}) sont chargés mais des ressources requises manquent. Mettez à jour/réinstallez vos packs ou OC2DIYLevel et supprimez les doublons (voir BepInEx).";
            t[(int)TextKey.PrepUnresolvedGeneric] = "Impossible de résoudre les références externes du niveau. Vérifiez les packs prérequis manquants ou obsolètes (voir BepInEx).";
            t[(int)TextKey.PrepSetupConfigHeader] = "Échec de la configuration du niveau \"{0}\"{1} ; chargement arrêté.";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "Pack : {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "Ressource : {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "Raison : {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "Vérifiez les packs prérequis, les DLC ou les conflits de cartes (voir le journal BepInEx).";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "Fichier manquant : {0}\nChemin : {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "Fichier info* du pack manquant ; vérifiez le dossier du pack.";
            t[(int)TextKey.PrepRawMissingFile] = "Fichier manquant : {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "Dossier manquant : {0}";
            t[(int)TextKey.PrepRawUnresolved] = "Références externes non résolues (packs common*/commonW*, pack prérequis ou version incompatible ; voir BepInEx).\nDétail : {0}";
            t[(int)TextKey.PrepRawQichi] = "QichiRuntime / qichi_assets manquant ou impossible à charger.\nDétail : {0}";
            t[(int)TextKey.PrepRawNullRef] = "Une ressource requise est nulle (NullReferenceException). Vérifiez les dépendances, DLC ou conflits (voir BepInEx).";
            t[(int)TextKey.PrepRawDependencyLoad] = "Échec du chargement d'une dépendance (fichier manquant ou corrompu) : {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "Niveau absent du catalogue actuel. Rechargez la liste ou attendez la fin du chargement initial.";
            t[(int)TextKey.PrepRawStillPreparing] = "Les packs sont encore en préparation ou actualisation. Attendez la fin de l'indicateur dans le coin.";
            t[(int)TextKey.PrepRawError] = "Erreur : {0}";

            t[(int)TextKey.FieldRecipes] = "recettes";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "listes de recettes";
            t[(int)TextKey.FieldOptionalRecipes] = "recettes optionnelles";
            t[(int)TextKey.FieldAllIngredients] = "ingrédients";
            t[(int)TextKey.FieldAllCookingSteps] = "étapes de cuisson";
            t[(int)TextKey.FieldRecipeListSOs] = "listes de phases";
            t[(int)TextKey.FieldPhaseRecipes] = "recettes de phase";
            t[(int)TextKey.FieldPlayerConfigs] = "configs joueurs";
            t[(int)TextKey.FieldScriptedRecipes] = "recettes scriptées";
            t[(int)TextKey.FieldHordeWaves] = "vagues Horde";
            t[(int)TextKey.FieldHordeEnemies] = "ennemis Horde";
            t[(int)TextKey.FieldHordeRecipes] = "recettes Horde";
            return t;
        }

        private static string[] BuildItalian()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "sconosciuto";
            t[(int)TextKey.CommonNone] = "nessuno";
            t[(int)TextKey.CommonListSeparator] = ", ";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} altri)";
            t[(int)TextKey.CommonMoreItemsEllipsis] = ", ...";
            t[(int)TextKey.CommonFieldCount] = "{0} ({1})";
            t[(int)TextKey.CommonParenthetical] = " ({0})";
            t[(int)TextKey.CommonSetSuffix] = " (set: {0})";

            t[(int)TextKey.MenuMoreLevels] = "Altri livelli";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Altri livelli (caricamento {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Ricarica set di livelli";
            t[(int)TextKey.DlcDescription] = "Divertiti con livelli extra creati dalla community!";

            t[(int)TextKey.HudLevelPreparing] = "DIY preparazione livello {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY preparazione (client) {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "pacchetti comuni {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "pacchetti comuni {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY controllo {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY controllo {0}/{1}: {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY ripristino {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY ripristino {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY aggiornamento livelli";
            t[(int)TextKey.HudLevelsLoading] = "DIY caricamento livelli {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY ottimizzazione common {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY ottimizzazione common {0}/{1}: {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY ripristino common {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY ripristino common {0}/{1}: {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY cache anteprime {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "Rilevata vecchia versione di DIYLevel FastInit";
            t[(int)TextKey.ConflictLegacyMessage] = "Una vecchia versione di DIYLevel FastInit non può coesistere con questa.\nPercorso vecchia DLL:\n{0}\nChiudi il gioco, rimuovi la vecchia DLL e riavvia.\nLa nuova versione è disattivata per questa sessione per evitare patch duplicate.";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "Rilevato ResourceReadFailureBlocker autonomo";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker è integrato in DIYLevel FastInit e non può coesistere con la DLL autonoma.\nPercorso DLL autonoma:\n{0}\nChiudi il gioco, rimuovi questa DLL e riavvia.\nLa gestione errori integrata è disattivata per questa sessione; il resto di FastInit resta attivo.";

            t[(int)TextKey.DuplicateCommonTitle] = "Rilevati pacchetti common duplicati";
            t[(int)TextKey.DuplicateCommonHeader] = "Sono stati rilevati pacchetti common* caricati due volte, il che può causare ricette o risorse mancanti:";
            t[(int)TextKey.DuplicateCommonFilesLine] = "Duplicati: {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "Caricato da: un altro plugin";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "Caricato da: {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "Duplicato in: {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...e altre {0} coppie di cartelle duplicate (vedi log BepInEx).";
            t[(int)TextKey.DuplicateCommonFooter] = "Rimuovi i file vecchi o duplicati e riavvia il gioco (percorsi completi nel log BepInEx).";

            t[(int)TextKey.FailureTitle] = "Errore di caricamento risorsa DIYLevel";
            t[(int)TextKey.FailureHeader] = "Impossibile caricare o usare una risorsa DIYLevel richiesta. Controlla prerequisiti e conflitti di mappe.";
            t[(int)TextKey.FailureLevelSet] = "Set: {0} ({1})";
            t[(int)TextKey.FailureLevelSuffix] = ", livello: {0} ({1})";
            t[(int)TextKey.FailureMissingBundleLine] = "Pacchetto mancante/non caricato: {0}";
            t[(int)TextKey.FailureResourceLine] = "Risorsa: {0}";
            t[(int)TextKey.FailureTemplateLine] = "Modello: {0}";
            t[(int)TextKey.FailureErrorLine] = "Errore: {0}";
            t[(int)TextKey.FailureUnknownResource] = "risorsa sconosciuta";
            t[(int)TextKey.FailureUnknownBundle] = "pacchetto sconosciuto";
            t[(int)TextKey.FailureNullRefWithCaller] = "riferimento a risorsa prerequisita nullo (chiamante {0}; percorso non disponibile)";
            t[(int)TextKey.FailureNullRefNoCaller] = "riferimento a risorsa prerequisita nullo (percorso non disponibile)";
            t[(int)TextKey.FailureInitFallbackLevel] = "Inizializzazione DIYLevel";
            t[(int)TextKey.FailureErrBundleLoad] = "Impossibile caricare il pacchetto \"{0}\" (DLC mancante, prerequisito assente o conflitto)";
            t[(int)TextKey.FailureErrNullPrereq] = "Risorsa prerequisita referenziata nulla (dipendenza mancante o versione incompatibile)";
            t[(int)TextKey.FailureErrNullTarget] = "Risorsa di destinazione mancante o nulla (NullReferenceException)";
            t[(int)TextKey.FailureErrFileNotFound] = "File richiesto non trovato ({0})";
            t[(int)TextKey.FailureErrFolderNotFound] = "Cartella richiesta non trovata ({0})";

            t[(int)TextKey.PrepTitleDefault] = "Errore di caricamento risorse";
            t[(int)TextKey.PrepTitleMissingCore] = "File principale DIYLevel mancante";
            t[(int)TextKey.PrepHeader] = "Preparazione del livello \"{0}\"{1} non riuscita; caricamento interrotto.";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "Impossibile leggere il pacchetto principale DIYLevel; i livelli personalizzati non possono essere attivati.";
            t[(int)TextKey.PrepCoreMissingHeader] = "Risorsa principale DIYLevel mancante; i livelli personalizzati non possono essere attivati.";
            t[(int)TextKey.PrepCoreBundleLine] = "Pacchetto: {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "Mancante: {0}";
            t[(int)TextKey.PrepPathLine] = "Percorso: {0}";
            t[(int)TextKey.PrepFolderLine] = "Cartella: {0}";
            t[(int)TextKey.PrepCoreFooter] = "Reinstalla completamente OC2DIYLevel e riavvia il gioco.";
            t[(int)TextKey.PrepMissingSetFolderBody] = "Cartella del set mancante: {0}\nPercorso: {1}\nRicarica l'elenco dei livelli o reinstalla questo set.";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "File info del set (info*) mancante: {0}\nCartella: {1}\nVerifica l'estrazione completa o reinstalla questo set.";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "File scena del livello mancante: {0}\nPercorso: {1}\nReinstalla il set e verifica che il file non sia stato eliminato o rinominato.";
            t[(int)TextKey.PrepMissingDependencyBody] = "File di dipendenza mancante: {0}\nPercorso: {1}\nReinstalla il set richiesto o il pacchetto prerequisito.";
            t[(int)TextKey.PrepCorruptBundleBody] = "Impossibile leggere il pacchetto: {0}\nMotivo: file danneggiato, incompleto o bloccato{1}.\nScarica e reinstalla il pacchetto (percorso completo nel log BepInEx).";
            t[(int)TextKey.PrepMissingAssetBody] = "Dati del livello mancanti nel pacchetto: {0} -> {1}\nRicarica l'elenco o reinstalla il set se il problema persiste.";
            t[(int)TextKey.PrepCatalogOutOfSync] = "Il livello \"{0}\" non è presente nel catalogo attuale; caricamento interrotto.\nRicarica l'elenco o attendi la fine della scansione iniziale.";
            t[(int)TextKey.PrepStillRefreshing] = "Il livello \"{0}\" non è ancora pronto: aggiornamento catalogo in corso.\nAttendi il completamento dell'indicatore nell'angolo e riprova.";
            t[(int)TextKey.PrepStillPreparing] = "Il livello \"{0}\" non è ancora pronto: preparazione dei pacchetti in corso.\nAttendi il completamento dell'indicatore nell'angolo e riprova.";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "Runtime richiesto mancante: QichiRuntime (qichi_assets)\nInstalla il plugin QichiRuntime richiesto da questa mappa e riavvia.";
            t[(int)TextKey.PrepQichiFailedHeader] = "Caricamento del pacchetto Qichi richiesto (qichi_assets) non riuscito.";
            t[(int)TextKey.PrepDetailLine] = "Dettaglio: {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "Verifica la versione di QichiRuntime e il file qichi_assets, poi riavvia.";
            t[(int)TextKey.PrepUnresolvedHeader] = "Al livello \"{0}\"{1} mancano risorse prerequisito; caricamento interrotto.";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "Campi non risolti: {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "Runtime richiesto mancante: QichiRuntime (qichi_assets).";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "Pacchetti condivisi non caricati: {0} (file forse danneggiato; reinstalla).";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "timeout";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "bloccato";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "non caricato";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "Pacchetti di dipendenza non caricati: {0} ({1}).";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "Nessun pacchetto condiviso OC2DIYLevel (common01, ecc.) trovato; verifica l'installazione di OC2DIYLevel.";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "{0} riferimenti CAB esterni non trovati nei pacchetti installati ({1}).";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "Pacchetti condivisi WLoader (commonW*) non rilevati: installa OC2DIYLevelRuntimeWLoader per livelli web, oppure il pacchetto/runtime mancante.";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "Pacchetti condivisi installati: {0}. Potrebbero mancare pacchetti WLoader più recenti, un altro set o un runtime dedicato (vedi log BepInEx).";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "I pacchetti condivisi ({0}) sono caricati ma mancano risorse richieste. Aggiorna/reinstalla i pacchetti o OC2DIYLevel e rimuovi duplicati (vedi BepInEx).";
            t[(int)TextKey.PrepUnresolvedGeneric] = "Impossibile risolvere i riferimenti esterni del livello. Controlla pacchetti prerequisiti mancanti o obsoleti (vedi BepInEx).";
            t[(int)TextKey.PrepSetupConfigHeader] = "Creazione configurazione per il livello \"{0}\"{1} non riuscita; caricamento interrotto.";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "Pacchetto: {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "Risorsa: {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "Motivo: {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "Controlla pacchetti prerequisiti, DLC o conflitti di mappe (vedi log BepInEx).";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "File mancante: {0}\nPercorso: {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "Pacchetto info* del set mancante; controlla la cartella del set.";
            t[(int)TextKey.PrepRawMissingFile] = "File mancante: {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "Cartella mancante: {0}";
            t[(int)TextKey.PrepRawUnresolved] = "Riferimenti esterni non risolti (pacchetti common*/commonW*, set prerequisito o versione non corrispondente; vedi BepInEx).\nDettaglio: {0}";
            t[(int)TextKey.PrepRawQichi] = "QichiRuntime / qichi_assets mancante o impossibile da caricare.\nDettaglio: {0}";
            t[(int)TextKey.PrepRawNullRef] = "Una risorsa richiesta ha restituito null (NullReferenceException). Controlla dipendenze, DLC o conflitti (vedi BepInEx).";
            t[(int)TextKey.PrepRawDependencyLoad] = "Impossibile caricare la dipendenza del livello (mancante o danneggiata): {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "Livello assente dal catalogo attuale. Ricarica l'elenco o attendi la fine del caricamento iniziale.";
            t[(int)TextKey.PrepRawStillPreparing] = "I pacchetti del livello sono in preparazione o aggiornamento. Attendi l'indicatore nell'angolo.";
            t[(int)TextKey.PrepRawError] = "Errore: {0}";

            t[(int)TextKey.FieldRecipes] = "ricette";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "liste di ricette";
            t[(int)TextKey.FieldOptionalRecipes] = "ricette opzionali";
            t[(int)TextKey.FieldAllIngredients] = "ingredienti";
            t[(int)TextKey.FieldAllCookingSteps] = "fasi di cottura";
            t[(int)TextKey.FieldRecipeListSOs] = "liste fasi";
            t[(int)TextKey.FieldPhaseRecipes] = "ricette di fase";
            t[(int)TextKey.FieldPlayerConfigs] = "config giocatori";
            t[(int)TextKey.FieldScriptedRecipes] = "ricette scriptate";
            t[(int)TextKey.FieldHordeWaves] = "ondate Orda";
            t[(int)TextKey.FieldHordeEnemies] = "nemici Orda";
            t[(int)TextKey.FieldHordeRecipes] = "ricette Orda";
            return t;
        }

        private static string[] BuildGerman()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "unbekannt";
            t[(int)TextKey.CommonNone] = "keine";
            t[(int)TextKey.CommonListSeparator] = ", ";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} weitere)";
            t[(int)TextKey.CommonMoreItemsEllipsis] = ", ...";
            t[(int)TextKey.CommonFieldCount] = "{0} ({1})";
            t[(int)TextKey.CommonParenthetical] = " ({0})";
            t[(int)TextKey.CommonSetSuffix] = " (Set: {0})";

            t[(int)TextKey.MenuMoreLevels] = "Mehr Level";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Mehr Level (lädt {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Level-Sets neu laden";
            t[(int)TextKey.DlcDescription] = "Spiele zusätzliche Level aus der Community!";

            t[(int)TextKey.HudLevelPreparing] = "DIY Level wird vorbereitet {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY Level wird vorbereitet (Client) {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "gemeinsame Pakete {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "gemeinsame Pakete {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY Pakete prüfen {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY Pakete prüfen {0}/{1}: {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY Pakete wiederherstellen {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY Pakete wiederherstellen {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY Level aktualisieren";
            t[(int)TextKey.HudLevelsLoading] = "DIY Level laden {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY Common optimieren {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY Common optimieren {0}/{1}: {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY Common wiederherstellen {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY Common wiederherstellen {0}/{1}: {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY Vorschauen cachen {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "Alte Version von DIYLevel FastInit erkannt";
            t[(int)TextKey.ConflictLegacyMessage] = "Eine alte DIYLevel-FastInit-Version kann nicht neben dieser laufen.\nPfad der alten DLL:\n{0}\nBeende das Spiel, entferne diese alte DLL und starte neu.\nDie neue Version bleibt für diese Sitzung deaktiviert, um doppelte Hooks zu vermeiden.";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "Eigenständiges ResourceReadFailureBlocker erkannt";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker ist in DIYLevel FastInit integriert und nicht mit der eigenständigen DLL kompatibel.\nPfad der eigenständigen DLL:\n{0}\nBeende das Spiel, entferne diese DLL und starte neu.\nDie integrierte Fehlerbehandlung ist für diese Sitzung deaktiviert; der Rest von FastInit läuft weiter.";

            t[(int)TextKey.DuplicateCommonTitle] = "Doppelte common-Pakete erkannt";
            t[(int)TextKey.DuplicateCommonHeader] = "Folgende common*-Pakete wurden doppelt geladen, was zu fehlenden Rezepten oder Assets führen kann:";
            t[(int)TextKey.DuplicateCommonFilesLine] = "Duplikate: {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "Geladen von: anderem Plugin";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "Geladen aus: {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "Duplikat in: {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...und {0} weitere doppelte Ordnerpaare (siehe BepInEx-Log).";
            t[(int)TextKey.DuplicateCommonFooter] = "Entferne alte oder doppelte Dateien und starte das Spiel neu (vollständige Pfade im BepInEx-Log).";

            t[(int)TextKey.FailureTitle] = "DIYLevel-Ressourcenfehler";
            t[(int)TextKey.FailureHeader] = "Eine erforderliche DIYLevel-Ressource konnte nicht geladen oder verwendet werden. Prüfe Abhängigkeiten und Kartenkonflikte.";
            t[(int)TextKey.FailureLevelSet] = "Level-Set: {0} ({1})";
            t[(int)TextKey.FailureLevelSuffix] = ", Level: {0} ({1})";
            t[(int)TextKey.FailureMissingBundleLine] = "Fehlendes/ungeladenes Paket: {0}";
            t[(int)TextKey.FailureResourceLine] = "Ressource: {0}";
            t[(int)TextKey.FailureTemplateLine] = "Vorlage: {0}";
            t[(int)TextKey.FailureErrorLine] = "Fehler: {0}";
            t[(int)TextKey.FailureUnknownResource] = "unbekannte Ressource";
            t[(int)TextKey.FailureUnknownBundle] = "unbekanntes Paket";
            t[(int)TextKey.FailureNullRefWithCaller] = "erforderliche Ressourcenreferenz ist null (Aufrufer {0}; Pfad nicht verfügbar)";
            t[(int)TextKey.FailureNullRefNoCaller] = "erforderliche Ressourcenreferenz ist null (Pfad nicht verfügbar)";
            t[(int)TextKey.FailureInitFallbackLevel] = "DIYLevel-Initialisierung";
            t[(int)TextKey.FailureErrBundleLoad] = "Paket \"{0}\" konnte nicht geladen werden (fehlendes DLC, Abhängigkeit oder Konflikt)";
            t[(int)TextKey.FailureErrNullPrereq] = "Referenzierte Abhängigkeit ist null (fehlendes Paket oder Versionskonflikt)";
            t[(int)TextKey.FailureErrNullTarget] = "Ziel-Asset fehlt oder ist null (NullReferenceException)";
            t[(int)TextKey.FailureErrFileNotFound] = "Erforderliche Datei nicht gefunden ({0})";
            t[(int)TextKey.FailureErrFolderNotFound] = "Erforderlicher Ordner nicht gefunden ({0})";

            t[(int)TextKey.PrepTitleDefault] = "Ressourcenladefehler";
            t[(int)TextKey.PrepTitleMissingCore] = "DIYLevel-Kerndatei fehlt";
            t[(int)TextKey.PrepHeader] = "Vorbereitung von Level \"{0}\"{1} fehlgeschlagen; Laden gestoppt.";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "DIYLevel-Kernpaket konnte nicht geladen werden; benutzerdefinierte Level sind nicht verfügbar.";
            t[(int)TextKey.PrepCoreMissingHeader] = "DIYLevel-Kernressource fehlt; benutzerdefinierte Level sind nicht verfügbar.";
            t[(int)TextKey.PrepCoreBundleLine] = "Paket: {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "Fehlend: {0}";
            t[(int)TextKey.PrepPathLine] = "Pfad: {0}";
            t[(int)TextKey.PrepFolderLine] = "Ordner: {0}";
            t[(int)TextKey.PrepCoreFooter] = "Installiere OC2DIYLevel vollständig neu und starte das Spiel neu.";
            t[(int)TextKey.PrepMissingSetFolderBody] = "Level-Set-Ordner fehlt: {0}\nPfad: {1}\nLade die Levelliste neu oder installiere dieses Set neu.";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "Level-Set-Infodatei (info*) fehlt: {0}\nOrdner: {1}\nPrüfe, ob das Paket vollständig entpackt wurde, oder installiere es neu.";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "Level-Szenendatei fehlt: {0}\nPfad: {1}\nInstalliere das Set neu und prüfe, ob die Szenendatei gelöscht oder umbenannt wurde.";
            t[(int)TextKey.PrepMissingDependencyBody] = "Abhängigkeitspaket fehlt: {0}\nPfad: {1}\nInstalliere das benötigte Level-Set oder Abhängigkeitspaket neu.";
            t[(int)TextKey.PrepCorruptBundleBody] = "Paketdatei nicht lesbar: {0}\nGrund: Datei beschädigt, unvollständig oder gesperrt{1}.\nLade das Paket erneut herunter und installiere es neu (Pfad im BepInEx-Log).";
            t[(int)TextKey.PrepMissingAssetBody] = "Leveldaten im Paket fehlen: {0} -> {1}\nLade die Liste neu oder installiere das Set bei anhaltendem Fehler neu.";
            t[(int)TextKey.PrepCatalogOutOfSync] = "Level \"{0}\" ist nicht im aktuellen Katalog; Laden gestoppt.\nLade die Liste neu oder warte das Ende des Start-Scans ab.";
            t[(int)TextKey.PrepStillRefreshing] = "Level \"{0}\" ist noch nicht bereit: Katalog wird aktualisiert.\nWarte, bis die Fortschrittsanzeige in der Ecke fertig ist.";
            t[(int)TextKey.PrepStillPreparing] = "Level \"{0}\" ist noch nicht bereit: Pakete werden noch vorbereitet.\nWarte, bis die Fortschrittsanzeige in der Ecke fertig ist.";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "Erforderliche Runtime fehlt: QichiRuntime (qichi_assets)\nInstalliere das von dieser Karte benötigte QichiRuntime-Plugin und starte neu.";
            t[(int)TextKey.PrepQichiFailedHeader] = "Laden des Qichi-Pakets (qichi_assets) fehlgeschlagen.";
            t[(int)TextKey.PrepDetailLine] = "Detail: {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "Prüfe QichiRuntime-Version und qichi_assets-Datei und starte neu.";
            t[(int)TextKey.PrepUnresolvedHeader] = "Level \"{0}\"{1} fehlen erforderliche Ressourcen; Laden gestoppt.";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "Ungelöste Felder: {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "Erforderliche Runtime fehlt: QichiRuntime (qichi_assets).";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "Fehlgeschlagene gemeinsame Pakete: {0} (Datei evtl. beschädigt; neu installieren).";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "Zeitüberschreitung";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "Stillstand";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "nicht geladen";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "Nicht geladene Abhängigkeitspakete: {0} ({1}).";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "Keine OC2DIYLevel-Common-Pakete (common01 usw.) gefunden; prüfe die OC2DIYLevel-Installation.";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "{0} externe CAB-Referenz(en) in installierten Paketen nicht gefunden ({1}).";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "Keine WLoader-Pakete (commonW*) erkannt: Installiere OC2DIYLevelRuntimeWLoader für Web-Level oder das fehlende Paket/Runtime.";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "Installierte gemeinsame Pakete: {0}. Evtl. fehlen neuere WLoader-Pakete, ein anderes Set oder eine Karten-Runtime (CAB-Liste im BepInEx-Log).";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "Referenzierte Pakete ({0}) sind geladen, aber benötigte Assets fehlen. Aktualisiere/reinstalliere Pakete oder OC2DIYLevel und entferne Duplikate (siehe BepInEx-Log).";
            t[(int)TextKey.PrepUnresolvedGeneric] = "Externe Level-Referenzen konnten nicht aufgelöst werden. Prüfe fehlende oder veraltete Pakete (siehe BepInEx-Log).";
            t[(int)TextKey.PrepSetupConfigHeader] = "Konfiguration für Level \"{0}\"{1} fehlgeschlagen; Laden gestoppt.";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "Paket: {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "Asset: {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "Grund: {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "Prüfe Abhängigkeitspakete, DLC-Assets oder Kartenkonflikte (siehe BepInEx-Log).";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "Fehlende Datei: {0}\nPfad: {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "Level-Set-Infopaket (info*) fehlt; prüfe den Set-Ordner.";
            t[(int)TextKey.PrepRawMissingFile] = "Fehlende Datei: {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "Fehlender Ordner: {0}";
            t[(int)TextKey.PrepRawUnresolved] = "Ungelöste externe Referenzen (common*/commonW*, fehlendes Set oder Versionskonflikt; siehe BepInEx-Log).\nDetail: {0}";
            t[(int)TextKey.PrepRawQichi] = "QichiRuntime / qichi_assets fehlt oder konnte nicht geladen werden.\nDetail: {0}";
            t[(int)TextKey.PrepRawNullRef] = "Erforderliches Asset war null (NullReferenceException). Prüfe Abhängigkeiten, DLCs oder Konflikte (siehe BepInEx-Log).";
            t[(int)TextKey.PrepRawDependencyLoad] = "Abhängigkeitspaket konnte nicht geladen werden (fehlend oder beschädigt): {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "Level ist nicht im aktuellen Katalog. Lade die Liste neu oder warte auf das Startladen.";
            t[(int)TextKey.PrepRawStillPreparing] = "Pakete werden noch vorbereitet oder aktualisiert. Warte auf die Fortschrittsanzeige.";
            t[(int)TextKey.PrepRawError] = "Fehler: {0}";

            t[(int)TextKey.FieldRecipes] = "Rezepte";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "Rezept-Zuordnungen";
            t[(int)TextKey.FieldOptionalRecipes] = "optionale Rezepte";
            t[(int)TextKey.FieldAllIngredients] = "Zutaten";
            t[(int)TextKey.FieldAllCookingSteps] = "Kochschritte";
            t[(int)TextKey.FieldRecipeListSOs] = "Phasen-Rezeptlisten";
            t[(int)TextKey.FieldPhaseRecipes] = "Phasen-Rezepte";
            t[(int)TextKey.FieldPlayerConfigs] = "Spieler-Konfigs";
            t[(int)TextKey.FieldScriptedRecipes] = "geskriptete Rezepte";
            t[(int)TextKey.FieldHordeWaves] = "Horde-Wellen";
            t[(int)TextKey.FieldHordeEnemies] = "Horde-Gegner";
            t[(int)TextKey.FieldHordeRecipes] = "Horde-Rezepte";
            return t;
        }

        private static string[] BuildSpanish()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "desconocido";
            t[(int)TextKey.CommonNone] = "ninguno";
            t[(int)TextKey.CommonListSeparator] = ", ";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} más)";
            t[(int)TextKey.CommonMoreItemsEllipsis] = ", ...";
            t[(int)TextKey.CommonFieldCount] = "{0} ({1})";
            t[(int)TextKey.CommonParenthetical] = " ({0})";
            t[(int)TextKey.CommonSetSuffix] = " (paquete: {0})";

            t[(int)TextKey.MenuMoreLevels] = "Más niveles";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Más niveles (cargando {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Recargar paquetes de niveles";
            t[(int)TextKey.DlcDescription] = "¡Disfruta de niveles extra de la comunidad!";

            t[(int)TextKey.HudLevelPreparing] = "DIY preparando nivel {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY preparando (cliente) {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "paquetes comunes {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "paquetes comunes {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY comprobando {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY comprobando {0}/{1}: {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY restaurando {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY restaurando {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY actualizando niveles";
            t[(int)TextKey.HudLevelsLoading] = "DIY cargando niveles {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY optimizando common {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY optimizando common {0}/{1}: {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY restaurando common {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY restaurando common {0}/{1}: {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY caché de vistas previas {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "Detectada versión antigua de DIYLevel FastInit";
            t[(int)TextKey.ConflictLegacyMessage] = "Una versión antigua de DIYLevel FastInit no puede coexistir con esta.\nRuta de la DLL antigua:\n{0}\nCierra el juego, desinstala esa DLL antigua y reinicia.\nLa nueva versión queda desactivada en esta sesión para evitar parches duplicados.";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "Detectado ResourceReadFailureBlocker independiente";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker ya está integrado en DIYLevel FastInit y no puede coexistir con la DLL independiente.\nRuta de la DLL independiente:\n{0}\nCierra el juego, elimina esa DLL y reinicia.\nEl bloqueo integrado se desactiva en esta sesión; el resto de FastInit sigue funcionando.";

            t[(int)TextKey.DuplicateCommonTitle] = "Detectados paquetes common duplicados";
            t[(int)TextKey.DuplicateCommonHeader] = "Se detectaron cargas duplicadas de paquetes common*, lo que puede causar recetas o recursos faltantes:";
            t[(int)TextKey.DuplicateCommonFilesLine] = "Duplicados: {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "Cargado por: otro complemento";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "Cargado desde: {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "Duplicado en: {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...y {0} par(es) de carpetas duplicadas más (ver registro de BepInEx).";
            t[(int)TextKey.DuplicateCommonFooter] = "Elimina los archivos antiguos o duplicados y reinicia el juego (rutas completas en el registro de BepInEx).";

            t[(int)TextKey.FailureTitle] = "Error al cargar recurso de DIYLevel";
            t[(int)TextKey.FailureHeader] = "No se pudo cargar o usar un recurso requerido de DIYLevel. Comprueba requisitos y conflictos de mapas.";
            t[(int)TextKey.FailureLevelSet] = "Paquete: {0} ({1})";
            t[(int)TextKey.FailureLevelSuffix] = ", nivel: {0} ({1})";
            t[(int)TextKey.FailureMissingBundleLine] = "Paquete faltante/no cargado: {0}";
            t[(int)TextKey.FailureResourceLine] = "Recurso: {0}";
            t[(int)TextKey.FailureTemplateLine] = "Plantilla: {0}";
            t[(int)TextKey.FailureErrorLine] = "Error: {0}";
            t[(int)TextKey.FailureUnknownResource] = "recurso desconocido";
            t[(int)TextKey.FailureUnknownBundle] = "paquete desconocido";
            t[(int)TextKey.FailureNullRefWithCaller] = "referencia de recurso requisito nula (llamante {0}; ruta no disponible)";
            t[(int)TextKey.FailureNullRefNoCaller] = "referencia de recurso requisito nula (ruta no disponible)";
            t[(int)TextKey.FailureInitFallbackLevel] = "Inicialización de DIYLevel";
            t[(int)TextKey.FailureErrBundleLoad] = "No se pudo cargar el paquete \"{0}\" (falta DLC, paquete requisito o conflicto)";
            t[(int)TextKey.FailureErrNullPrereq] = "El recurso requisito referenciado es nulo (falta dependencia o versión incompatible)";
            t[(int)TextKey.FailureErrNullTarget] = "Falta el recurso o devolvió nulo (NullReferenceException)";
            t[(int)TextKey.FailureErrFileNotFound] = "No se encontró el archivo requerido ({0})";
            t[(int)TextKey.FailureErrFolderNotFound] = "No se encontró la carpeta requerida ({0})";

            t[(int)TextKey.PrepTitleDefault] = "Error de carga de recursos";
            t[(int)TextKey.PrepTitleMissingCore] = "Falta archivo principal de DIYLevel";
            t[(int)TextKey.PrepHeader] = "Error al preparar el nivel \"{0}\"{1}; se detuvo la carga.";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "No se pudo cargar el paquete principal de DIYLevel; no se pueden activar los niveles personalizados.";
            t[(int)TextKey.PrepCoreMissingHeader] = "Falta un recurso principal de DIYLevel; no se pueden activar los niveles personalizados.";
            t[(int)TextKey.PrepCoreBundleLine] = "Paquete: {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "Faltante: {0}";
            t[(int)TextKey.PrepPathLine] = "Ruta: {0}";
            t[(int)TextKey.PrepFolderLine] = "Carpeta: {0}";
            t[(int)TextKey.PrepCoreFooter] = "Reinstala OC2DIYLevel por completo y reinicia el juego.";
            t[(int)TextKey.PrepMissingSetFolderBody] = "Falta la carpeta del paquete: {0}\nRuta: {1}\nRecarga la lista de niveles o reinstala este paquete.";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "Falta el archivo info del paquete (info*): {0}\nCarpeta: {1}\nComprueba que se extrajo por completo o reinstálalo.";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "Falta el archivo de escena del nivel: {0}\nRuta: {1}\nReinstala este paquete y comprueba que no se borró ni renombró.";
            t[(int)TextKey.PrepMissingDependencyBody] = "Falta un paquete de dependencia: {0}\nRuta: {1}\nReinstala el paquete de niveles o dependencia requerida.";
            t[(int)TextKey.PrepCorruptBundleBody] = "No se pudo leer el archivo del paquete: {0}\nMotivo: archivo dañado, incompleto o bloqueado{1}.\nVuelve a descargar y reinstalar este paquete (ruta completa en BepInEx).";
            t[(int)TextKey.PrepMissingAssetBody] = "Faltan datos del nivel en el paquete: {0} -> {1}\nRecarga la lista o reinstala este paquete si persiste.";
            t[(int)TextKey.PrepCatalogOutOfSync] = "El nivel \"{0}\" no está en el catálogo actual; se detuvo la carga.\nRecarga la lista o espera a que termine el escaneo inicial.";
            t[(int)TextKey.PrepStillRefreshing] = "El nivel \"{0}\" aún no está listo: el catálogo se está actualizando.\nEspera a que termine el indicador de la esquina y reintenta.";
            t[(int)TextKey.PrepStillPreparing] = "El nivel \"{0}\" aún no está listo: los paquetes aún se están preparando.\nEspera a que termine el indicador de la esquina y reintenta.";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "Falta entorno de ejecución requerido: QichiRuntime (qichi_assets)\nInstala el complemento QichiRuntime requerido por este mapa y reinicia.";
            t[(int)TextKey.PrepQichiFailedHeader] = "Error al cargar el paquete requerido de Qichi (qichi_assets).";
            t[(int)TextKey.PrepDetailLine] = "Detalle: {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "Comprueba la versión de QichiRuntime y el archivo qichi_assets y reinicia.";
            t[(int)TextKey.PrepUnresolvedHeader] = "Al nivel \"{0}\"{1} le faltan recursos requisito; se detuvo la carga.";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "Campos sin resolver: {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "Falta entorno de ejecución requerido: QichiRuntime (qichi_assets).";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "Error al cargar paquete(s) compartido(s): {0} (archivo posiblemente dañado; reinstala).";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "tiempo agotado";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "detenido";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "no cargado";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "Paquete(s) de dependencia no cargado(s): {0} ({1}).";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "No se encontraron paquetes compartidos de OC2DIYLevel (common01, etc.); comprueba tu instalación de OC2DIYLevel.";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "{0} referencia(s) CAB externa(s) no encontrada(s) en los paquetes instalados ({1}).";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "No se detectaron paquetes WLoader (commonW*): instala OC2DIYLevelRuntimeWLoader para niveles web, o el paquete/runtime faltante.";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "Paquetes compartidos instalados: {0}. Pueden faltar paquetes WLoader más recientes, otro paquete o un runtime dedicado (ver registro BepInEx).";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "Los paquetes compartidos ({0}) están cargados pero faltan recursos requeridos. Actualiza/reinstala tus paquetes o OC2DIYLevel y revisa duplicados (ver BepInEx).";
            t[(int)TextKey.PrepUnresolvedGeneric] = "No se pudieron resolver las referencias externas del nivel. Comprueba paquetes requisito faltantes o desactualizados (ver BepInEx).";
            t[(int)TextKey.PrepSetupConfigHeader] = "Error al crear la configuración del nivel \"{0}\"{1}; se detuvo la carga.";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "Paquete: {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "Recurso: {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "Motivo: {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "Comprueba paquetes requisito, DLC o conflictos de mapas (ver registro BepInEx).";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "Archivo faltante: {0}\nRuta: {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "Falta el paquete info* del conjunto; comprueba la carpeta del paquete.";
            t[(int)TextKey.PrepRawMissingFile] = "Archivo faltante: {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "Carpeta faltante: {0}";
            t[(int)TextKey.PrepRawUnresolved] = "Referencias externas sin resolver (paquetes common*/commonW*, paquete requisito o versión incompatible; ver BepInEx).\nDetalle: {0}";
            t[(int)TextKey.PrepRawQichi] = "QichiRuntime / qichi_assets falta o falló al cargar.\nDetalle: {0}";
            t[(int)TextKey.PrepRawNullRef] = "Un recurso requerido devolvió nulo (NullReferenceException). Comprueba dependencias, DLC o conflictos (ver BepInEx).";
            t[(int)TextKey.PrepRawDependencyLoad] = "No se pudo cargar el paquete de dependencia (faltante o dañado): {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "El nivel no está en el catálogo actual. Recarga la lista o espera a que finalice la carga inicial.";
            t[(int)TextKey.PrepRawStillPreparing] = "Los paquetes aún se están preparando o actualizando. Espera a que termine el indicador de la esquina.";
            t[(int)TextKey.PrepRawError] = "Error: {0}";

            t[(int)TextKey.FieldRecipes] = "recetas";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "listas de recetas";
            t[(int)TextKey.FieldOptionalRecipes] = "recetas opcionales";
            t[(int)TextKey.FieldAllIngredients] = "ingredientes";
            t[(int)TextKey.FieldAllCookingSteps] = "pasos de cocina";
            t[(int)TextKey.FieldRecipeListSOs] = "listas de fase";
            t[(int)TextKey.FieldPhaseRecipes] = "recetas de fase";
            t[(int)TextKey.FieldPlayerConfigs] = "configs de jugadores";
            t[(int)TextKey.FieldScriptedRecipes] = "recetas con guion";
            t[(int)TextKey.FieldHordeWaves] = "oleadas Horda";
            t[(int)TextKey.FieldHordeEnemies] = "enemigos Horda";
            t[(int)TextKey.FieldHordeRecipes] = "recetas Horda";
            return t;
        }

        private static string[] BuildRussian()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "неизвестно";
            t[(int)TextKey.CommonNone] = "нет";
            t[(int)TextKey.CommonListSeparator] = ", ";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (и ещё {0})";
            t[(int)TextKey.CommonMoreItemsEllipsis] = ", ...";
            t[(int)TextKey.CommonFieldCount] = "{0} ({1})";
            t[(int)TextKey.CommonParenthetical] = " ({0})";
            t[(int)TextKey.CommonSetSuffix] = " (набор: {0})";

            t[(int)TextKey.MenuMoreLevels] = "Больше уровней";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Больше уровней (загрузка {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Обновить список уровней";
            t[(int)TextKey.DlcDescription] = "Играйте в дополнительные уровни от сообщества!";

            t[(int)TextKey.HudLevelPreparing] = "DIY подготовка уровня {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY подготовка (клиент) {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "общие пакеты {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "общие пакеты {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY проверка {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY проверка {0}/{1}: {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY восстановление {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY восстановление {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY обновление уровней";
            t[(int)TextKey.HudLevelsLoading] = "DIY загрузка уровней {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY оптимизация common {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY оптимизация common {0}/{1}: {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY восстановление common {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY восстановление common {0}/{1}: {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY кэш обложек {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "Обнаружена старая версия DIYLevel FastInit";
            t[(int)TextKey.ConflictLegacyMessage] = "Старая версия DIYLevel FastInit несовместима с текущей.\nПуть к старой DLL:\n{0}\nЗакройте игру, удалите указанную DLL и перезапустите игру.\nНовая версия отключена на этот запуск во избежание дублирования патчей.";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "Обнаружен отдельный ResourceReadFailureBlocker";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker уже встроен в DIYLevel FastInit и несовместим с отдельной DLL.\nПуть к отдельной DLL:\n{0}\nЗакройте игру, удалите эту DLL и перезапустите игру.\nВстроенная обработка ошибок отключена на этот запуск; остальные функции FastInit работают.";

            t[(int)TextKey.DuplicateCommonTitle] = "Обнаружены дубликаты пакетов common";
            t[(int)TextKey.DuplicateCommonHeader] = "Обнаружена повторная загрузка пакетов common*, что может привести к пропаже рецептов или ресурсов:";
            t[(int)TextKey.DuplicateCommonFilesLine] = "Дубликаты: {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "Загружено: другим плагином";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "Загружено из: {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "Дубликат в: {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...и ещё {0} пар(ы) папок с дубликатами (см. лог BepInEx).";
            t[(int)TextKey.DuplicateCommonFooter] = "Удалите старые или лишние копии и перезапустите игру (полные пути в логе BepInEx).";

            t[(int)TextKey.FailureTitle] = "Ошибка загрузки ресурса DIYLevel";
            t[(int)TextKey.FailureHeader] = "Не удалось загрузить или использовать обязательный ресурс DIYLevel. Проверьте зависимости и конфликты карт.";
            t[(int)TextKey.FailureLevelSet] = "Набор: {0} ({1})";
            t[(int)TextKey.FailureLevelSuffix] = ", уровень: {0} ({1})";
            t[(int)TextKey.FailureMissingBundleLine] = "Отсутствует/не загружен пакет: {0}";
            t[(int)TextKey.FailureResourceLine] = "Ресурс: {0}";
            t[(int)TextKey.FailureTemplateLine] = "Шаблон: {0}";
            t[(int)TextKey.FailureErrorLine] = "Ошибка: {0}";
            t[(int)TextKey.FailureUnknownResource] = "неизвестный ресурс";
            t[(int)TextKey.FailureUnknownBundle] = "неизвестный пакет";
            t[(int)TextKey.FailureNullRefWithCaller] = "ссылка на обязательный ресурс равна null (вызов {0}; путь недоступен)";
            t[(int)TextKey.FailureNullRefNoCaller] = "ссылка на обязательный ресурс равна null (путь недоступен)";
            t[(int)TextKey.FailureInitFallbackLevel] = "Инициализация DIYLevel";
            t[(int)TextKey.FailureErrBundleLoad] = "Не удалось загрузить пакет \"{0}\" (отсутствует DLC, зависимость или конфликт карт)";
            t[(int)TextKey.FailureErrNullPrereq] = "Упомянутый ресурс-зависимость равен null (отсутствует пакет или несовпадение версий)";
            t[(int)TextKey.FailureErrNullTarget] = "Целевой ресурс отсутствует или вернул null (NullReferenceException)";
            t[(int)TextKey.FailureErrFileNotFound] = "Не найден необходимый файл ({0})";
            t[(int)TextKey.FailureErrFolderNotFound] = "Не найдена необходимая папка ({0})";

            t[(int)TextKey.PrepTitleDefault] = "Ошибка загрузки ресурсов";
            t[(int)TextKey.PrepTitleMissingCore] = "Отсутствует основной файл DIYLevel";
            t[(int)TextKey.PrepHeader] = "Не удалось подготовить уровень \"{0}\"{1}; загрузка остановлена.";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "Не удалось прочитать основной пакет DIYLevel; пользовательские уровни недоступны.";
            t[(int)TextKey.PrepCoreMissingHeader] = "Отсутствует основной ресурс DIYLevel; пользовательские уровни недоступны.";
            t[(int)TextKey.PrepCoreBundleLine] = "Пакет: {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "Отсутствует: {0}";
            t[(int)TextKey.PrepPathLine] = "Путь: {0}";
            t[(int)TextKey.PrepFolderLine] = "Папка: {0}";
            t[(int)TextKey.PrepCoreFooter] = "Полностью переустановите OC2DIYLevel и перезапустите игру.";
            t[(int)TextKey.PrepMissingSetFolderBody] = "Отсутствует папка набора: {0}\nПуть: {1}\nОбновите список уровней или переустановите этот набор.";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "Отсутствует файл информации набора (info*): {0}\nПапка: {1}\nПроверьте распаковку архива или переустановите набор.";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "Отсутствует файл сцены уровня: {0}\nПуть: {1}\nПереустановите набор и убедитесь, что файл сцены не удалён и не переименован.";
            t[(int)TextKey.PrepMissingDependencyBody] = "Отсутствует файл пакета зависимостей: {0}\nПуть: {1}\nПереустановите нужный набор или пакет зависимостей.";
            t[(int)TextKey.PrepCorruptBundleBody] = "Не удалось прочитать файл пакета: {0}\nПричина: файл повреждён, неполный или занят{1}.\nСкачайте и переустановите этот набор (полный путь в логе BepInEx).";
            t[(int)TextKey.PrepMissingAssetBody] = "В пакете отсутствуют данные уровня: {0} -> {1}\nОбновите список или переустановите набор, если ошибка повторится.";
            t[(int)TextKey.PrepCatalogOutOfSync] = "Уровень \"{0}\" отсутствует в текущем каталоге; загрузка остановлена.\nОбновите список уровней или дождитесь окончания начального сканирования.";
            t[(int)TextKey.PrepStillRefreshing] = "Уровень \"{0}\" ещё не готов: идёт обновление каталога.\nДождитесь завершения индикатора в углу и повторите попытку.";
            t[(int)TextKey.PrepStillPreparing] = "Уровень \"{0}\" ещё не готов: идёт подготовка пакетов.\nДождитесь завершения индикатора в углу и повторите попытку.";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "Отсутствует обязательный модуль: QichiRuntime (qichi_assets)\nУстановите плагин QichiRuntime, требуемый этой картой, и перезапустите игру.";
            t[(int)TextKey.PrepQichiFailedHeader] = "Не удалось загрузить пакет Qichi (qichi_assets).";
            t[(int)TextKey.PrepDetailLine] = "Подробности: {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "Проверьте версию QichiRuntime и файл qichi_assets, затем перезапустите игру.";
            t[(int)TextKey.PrepUnresolvedHeader] = "Уровню \"{0}\"{1} не хватает обязательных ресурсов; загрузка остановлена.";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "Неразрешённые поля: {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "Отсутствует обязательный модуль: QichiRuntime (qichi_assets).";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "Ошибка загрузки общих пакетов: {0} (файл может быть повреждён; переустановите).";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "тайм-аут";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "зависание";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "не загружен";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "Не загружены пакеты зависимостей: {0} ({1}).";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "Не найдены общие пакеты OC2DIYLevel (common01 и др.); проверьте установку OC2DIYLevel.";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "{0} внешних ссылок CAB не найдены в установленных пакетах ({1}).";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "Пакеты WLoader (commonW*) не обнаружены: установите OC2DIYLevelRuntimeWLoader для веб-уровней или недостающий пакет/модуль.";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "Установленные общие пакеты: {0}. Возможно, не хватает новых пакетов WLoader, другого набора или спецмодуля (список CAB в логе BepInEx).";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "Упомянутые общие пакеты ({0}) загружены, но нужных ассетов в них нет. Обновите/переустановите пакеты или OC2DIYLevel и проверьте дубликаты (см. BepInEx).";
            t[(int)TextKey.PrepUnresolvedGeneric] = "Не удалось разрешить внешние ссылки уровня. Проверьте недостающие или устаревшие пакеты (см. BepInEx).";
            t[(int)TextKey.PrepSetupConfigHeader] = "Не удалось создать конфигурацию уровня \"{0}\"{1}; загрузка остановлена.";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "Пакет: {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "Ресурс: {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "Причина: {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "Проверьте пакеты зависимостей, DLC или конфликты карт (см. лог BepInEx).";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "Отсутствует файл: {0}\nПуть: {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "Отсутствует пакет info* набора; проверьте папку набора.";
            t[(int)TextKey.PrepRawMissingFile] = "Отсутствует файл: {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "Отсутствует папка: {0}";
            t[(int)TextKey.PrepRawUnresolved] = "Неразрешённые внешние ссылки уровня (пакеты common*/commonW*, набор зависимостей или несовпадение версий; см. BepInEx).\nПодробности: {0}";
            t[(int)TextKey.PrepRawQichi] = "QichiRuntime / qichi_assets отсутствует или не загрузился.\nПодробности: {0}";
            t[(int)TextKey.PrepRawNullRef] = "Обязательный ресурс уровня вернул null (NullReferenceException). Проверьте зависимости, DLC или конфликты (см. BepInEx).";
            t[(int)TextKey.PrepRawDependencyLoad] = "Не удалось загрузить пакет зависимостей (отсутствует или повреждён): {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "Уровень отсутствует в каталоге. Обновите список или дождитесь завершения запуска.";
            t[(int)TextKey.PrepRawStillPreparing] = "Пакеты уровней ещё подготавливаются или обновляются. Дождитесь индикатора в углу.";
            t[(int)TextKey.PrepRawError] = "Ошибка: {0}";

            t[(int)TextKey.FieldRecipes] = "рецепты";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "списки рецептов";
            t[(int)TextKey.FieldOptionalRecipes] = "доп. рецепты";
            t[(int)TextKey.FieldAllIngredients] = "ингредиенты";
            t[(int)TextKey.FieldAllCookingSteps] = "этапы готовки";
            t[(int)TextKey.FieldRecipeListSOs] = "списки фаз";
            t[(int)TextKey.FieldPhaseRecipes] = "рецепты фаз";
            t[(int)TextKey.FieldPlayerConfigs] = "конфиги игроков";
            t[(int)TextKey.FieldScriptedRecipes] = "скриптовые рецепты";
            t[(int)TextKey.FieldHordeWaves] = "волны Орды";
            t[(int)TextKey.FieldHordeEnemies] = "враги Орды";
            t[(int)TextKey.FieldHordeRecipes] = "рецепты Орды";
            return t;
        }

        private static string[] BuildPolish()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "nieznany";
            t[(int)TextKey.CommonNone] = "brak";
            t[(int)TextKey.CommonListSeparator] = ", ";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} więcej)";
            t[(int)TextKey.CommonMoreItemsEllipsis] = ", ...";
            t[(int)TextKey.CommonFieldCount] = "{0} ({1})";
            t[(int)TextKey.CommonParenthetical] = " ({0})";
            t[(int)TextKey.CommonSetSuffix] = " (zestaw: {0})";

            t[(int)TextKey.MenuMoreLevels] = "Więcej poziomów";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Więcej poziomów (ładowanie {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Odśwież listę poziomów";
            t[(int)TextKey.DlcDescription] = "Graj w dodatkowe poziomy od społeczności!";

            t[(int)TextKey.HudLevelPreparing] = "DIY przygotowanie poziomu {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY przygotowanie (klient) {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "wspólne pakiety {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "wspólne pakiety {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY sprawdzanie {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY sprawdzanie {0}/{1}: {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY przywracanie {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY przywracanie {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY odświeżanie poziomów";
            t[(int)TextKey.HudLevelsLoading] = "DIY ładowanie poziomów {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY optymalizacja common {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY optymalizacja common {0}/{1}: {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY przywracanie common {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY przywracanie common {0}/{1}: {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY buforowanie podglądów {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "Wykryto starą wersję DIYLevel FastInit";
            t[(int)TextKey.ConflictLegacyMessage] = "Stara wersja DIYLevel FastInit nie może współistnieć z obecną.\nŚcieżka starej DLL:\n{0}\nZamknij grę, usuń powyższą DLL i uruchom ponownie.\nNowa wersja została wyłączona w tej sesji, aby uniknąć podwójnych łatek.";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "Wykryto samodzielny ResourceReadFailureBlocker";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker jest wbudowany w DIYLevel FastInit i nie może działać z samodzielną DLL.\nŚcieżka samodzielnej DLL:\n{0}\nZamknij grę, usuń tę DLL i uruchom ponownie.\nWbudowana obsługa błędów jest wyłączona w tej sesji; reszta FastInit działa normalnie.";

            t[(int)TextKey.DuplicateCommonTitle] = "Wykryto duplikaty pakietów common";
            t[(int)TextKey.DuplicateCommonHeader] = "Wykryto podwójne ładowanie pakietów common*, co może powodować brak przepisów lub zasobów:";
            t[(int)TextKey.DuplicateCommonFilesLine] = "Duplikaty: {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "Załadowane przez: inną wtyczkę";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "Załadowane z: {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "Duplikat w: {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...oraz {0} kolejnych par folderów z duplikatami (zobacz log BepInEx).";
            t[(int)TextKey.DuplicateCommonFooter] = "Usuń stare lub zbędne duplikaty i uruchom grę ponownie (pełne ścieżki w logu BepInEx).";

            t[(int)TextKey.FailureTitle] = "Błąd ładowania zasobu DIYLevel";
            t[(int)TextKey.FailureHeader] = "Nie udało się załadować lub użyć wymaganego zasobu DIYLevel. Sprawdź wymagania i konflikty map.";
            t[(int)TextKey.FailureLevelSet] = "Zestaw: {0} ({1})";
            t[(int)TextKey.FailureLevelSuffix] = ", poziom: {0} ({1})";
            t[(int)TextKey.FailureMissingBundleLine] = "Brakujący/niezaładowany pakiet: {0}";
            t[(int)TextKey.FailureResourceLine] = "Zasób: {0}";
            t[(int)TextKey.FailureTemplateLine] = "Szablon: {0}";
            t[(int)TextKey.FailureErrorLine] = "Błąd: {0}";
            t[(int)TextKey.FailureUnknownResource] = "nieznany zasób";
            t[(int)TextKey.FailureUnknownBundle] = "nieznany pakiet";
            t[(int)TextKey.FailureNullRefWithCaller] = "referencja wymaganego zasobu ma wartość null (wywołanie {0}; brak ścieżki)";
            t[(int)TextKey.FailureNullRefNoCaller] = "referencja wymaganego zasobu ma wartość null (brak ścieżki)";
            t[(int)TextKey.FailureInitFallbackLevel] = "Inicjalizacja DIYLevel";
            t[(int)TextKey.FailureErrBundleLoad] = "Nie można załadować pakietu \"{0}\" (brak DLC, zależności lub konflikt map)";
            t[(int)TextKey.FailureErrNullPrereq] = "Wymagany zasób ma wartość null (brak pakietu zależności lub niezgodność wersji)";
            t[(int)TextKey.FailureErrNullTarget] = "Docelowy zasób nie istnieje lub zwrócił null (NullReferenceException)";
            t[(int)TextKey.FailureErrFileNotFound] = "Nie znaleziono wymaganego pliku ({0})";
            t[(int)TextKey.FailureErrFolderNotFound] = "Nie znaleziono wymaganego folderu ({0})";

            t[(int)TextKey.PrepTitleDefault] = "Błąd ładowania zasobów";
            t[(int)TextKey.PrepTitleMissingCore] = "Brak głównego pliku DIYLevel";
            t[(int)TextKey.PrepHeader] = "Nie udało się przygotować poziomu \"{0}\"{1}; ładowanie zatrzymane.";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "Nie udało się załadować głównego pakietu DIYLevel; poziomy niestandardowe są niedostępne.";
            t[(int)TextKey.PrepCoreMissingHeader] = "Brak głównego zasobu DIYLevel; poziomy niestandardowe są niedostępne.";
            t[(int)TextKey.PrepCoreBundleLine] = "Pakiet: {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "Brakuje: {0}";
            t[(int)TextKey.PrepPathLine] = "Ścieżka: {0}";
            t[(int)TextKey.PrepFolderLine] = "Folder: {0}";
            t[(int)TextKey.PrepCoreFooter] = "Zainstaluj ponownie cały OC2DIYLevel i uruchom grę ponownie.";
            t[(int)TextKey.PrepMissingSetFolderBody] = "Brak folderu zestawu: {0}\nŚcieżka: {1}\nOdśwież listę poziomów lub zainstaluj ten zestaw ponownie.";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "Brak pliku info zestawu (info*): {0}\nFolder: {1}\nSprawdź pełne wypakowanie lub zainstaluj zestaw ponownie.";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "Brak pliku sceny poziomu: {0}\nŚcieżka: {1}\nZainstaluj zestaw ponownie i sprawdź, czy plik nie został usunięty lub zmieniony.";
            t[(int)TextKey.PrepMissingDependencyBody] = "Brak pliku pakietu zależności: {0}\nŚcieżka: {1}\nZainstaluj ponownie wymagany zestaw lub pakiet zależności.";
            t[(int)TextKey.PrepCorruptBundleBody] = "Nie można odczytać pakietu: {0}\nPowód: plik uszkodzony, niekompletny lub zablokowany{1}.\nPobierz i zainstaluj zestaw ponownie (pełna ścieżka w logu BepInEx).";
            t[(int)TextKey.PrepMissingAssetBody] = "Brak danych poziomu w pakiecie: {0} -> {1}\nOdśwież listę lub zainstaluj zestaw ponownie, jeśli problem nie ustąpi.";
            t[(int)TextKey.PrepCatalogOutOfSync] = "Poziom \"{0}\" nie znajduje się w bieżącym katalogu; ładowanie zatrzymane.\nOdśwież listę lub poczekaj na zakończenie skanowania startowego.";
            t[(int)TextKey.PrepStillRefreshing] = "Poziom \"{0}\" nie jest jeszcze gotowy: trwa odświeżanie katalogu.\nPoczekaj, aż wskaźnik w rogu zakończy pracę, i spróbuj ponownie.";
            t[(int)TextKey.PrepStillPreparing] = "Poziom \"{0}\" nie jest jeszcze gotowy: trwa przygotowywanie pakietów.\nPoczekaj, aż wskaźnik w rogu zakończy pracę, i spróbuj ponownie.";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "Brak wymaganego środowiska: QichiRuntime (qichi_assets)\nZainstaluj wtyczkę QichiRuntime wymaganą przez tę mapę i uruchom ponownie.";
            t[(int)TextKey.PrepQichiFailedHeader] = "Nie udało się załadować pakietu Qichi (qichi_assets).";
            t[(int)TextKey.PrepDetailLine] = "Szczegóły: {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "Sprawdź wersję QichiRuntime oraz plik qichi_assets i uruchom grę ponownie.";
            t[(int)TextKey.PrepUnresolvedHeader] = "Poziom \"{0}\"{1} nie ma wymaganych zasobów; ładowanie zatrzymane.";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "Nierozwiązane pola: {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "Brak wymaganego środowiska: QichiRuntime (qichi_assets).";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "Błąd ładowania wspólnych pakietów: {0} (plik może być uszkodzony; zainstaluj ponownie).";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "przekroczono czas";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "zastój";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "niezaładowany";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "Niezaładowane pakiety zależności: {0} ({1}).";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "Nie znaleziono wspólnych pakietów OC2DIYLevel (common01 itd.); sprawdź instalację OC2DIYLevel.";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "Nie znaleziono {0} zewnętrznych odwołań CAB w zainstalowanych pakietach ({1}).";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "Nie wykryto pakietów WLoader (commonW*): zainstaluj OC2DIYLevelRuntimeWLoader dla poziomów webowych lub brakujący pakiet/środowisko.";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "Zainstalowane wspólne pakiety: {0}. Może brakować nowszych pakietów WLoader, innego zestawu lub dedykowanego środowiska (lista CAB w logu BepInEx).";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "Wspólne pakiety ({0}) są załadowane, lecz brakuje wymaganych zasobów. Zaktualizuj/reinstaluj pakiety lub OC2DIYLevel i usuń duplikaty (zobacz BepInEx).";
            t[(int)TextKey.PrepUnresolvedGeneric] = "Nie można rozwiązać zewnętrznych odwołań poziomu. Sprawdź brakujące lub nieaktualne pakiety (zobacz BepInEx).";
            t[(int)TextKey.PrepSetupConfigHeader] = "Tworzenie konfiguracji dla poziomu \"{0}\"{1} nie powiodło się; ładowanie zatrzymane.";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "Pakiet: {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "Zasób: {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "Powód: {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "Sprawdź pakiety zależności, DLC lub konflikty map (zobacz log BepInEx).";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "Brak pliku: {0}\nŚcieżka: {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "Brak pakietu info* zestawu; sprawdź folder zestawu.";
            t[(int)TextKey.PrepRawMissingFile] = "Brak pliku: {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "Brak folderu: {0}";
            t[(int)TextKey.PrepRawUnresolved] = "Nierozwiązane zewnętrzne odwołania (common*/commonW*, brak zestawu lub niezgodność wersji; zobacz BepInEx).\nSzczegóły: {0}";
            t[(int)TextKey.PrepRawQichi] = "QichiRuntime / qichi_assets brakuje lub nie udało się załadować.\nSzczegóły: {0}";
            t[(int)TextKey.PrepRawNullRef] = "Wymagany zasób zwrócił null (NullReferenceException). Sprawdź zależności, DLC lub konflikty (zobacz BepInEx).";
            t[(int)TextKey.PrepRawDependencyLoad] = "Nie udało się załadować pakietu zależności (brak lub uszkodzenie): {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "Brak poziomu w bieżącym katalogu. Odśwież listę lub poczekaj na koniec ładowania startowego.";
            t[(int)TextKey.PrepRawStillPreparing] = "Pakiety poziomów są przygotowywane lub odświeżane. Poczekaj na wskaźnik w rogu.";
            t[(int)TextKey.PrepRawError] = "Błąd: {0}";

            t[(int)TextKey.FieldRecipes] = "przepisy";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "listy dopasowań";
            t[(int)TextKey.FieldOptionalRecipes] = "przepisy opcjonalne";
            t[(int)TextKey.FieldAllIngredients] = "składniki";
            t[(int)TextKey.FieldAllCookingSteps] = "etapy gotowania";
            t[(int)TextKey.FieldRecipeListSOs] = "listy faz";
            t[(int)TextKey.FieldPhaseRecipes] = "przepisy faz";
            t[(int)TextKey.FieldPlayerConfigs] = "konfiguracje graczy";
            t[(int)TextKey.FieldScriptedRecipes] = "przepisy skryptowe";
            t[(int)TextKey.FieldHordeWaves] = "fale Hordy";
            t[(int)TextKey.FieldHordeEnemies] = "wrogowie Hordy";
            t[(int)TextKey.FieldHordeRecipes] = "przepisy Hordy";
            return t;
        }

        private static string[] BuildBrazilian()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "desconhecido";
            t[(int)TextKey.CommonNone] = "nenhum";
            t[(int)TextKey.CommonListSeparator] = ", ";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} mais)";
            t[(int)TextKey.CommonMoreItemsEllipsis] = ", ...";
            t[(int)TextKey.CommonFieldCount] = "{0} ({1})";
            t[(int)TextKey.CommonParenthetical] = " ({0})";
            t[(int)TextKey.CommonSetSuffix] = " (pacote: {0})";

            t[(int)TextKey.MenuMoreLevels] = "Mais fases";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Mais fases (carregando {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Recarregar pacotes de fases";
            t[(int)TextKey.DlcDescription] = "Curta fases extras criadas pela comunidade!";

            t[(int)TextKey.HudLevelPreparing] = "DIY preparando fase {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "DIY preparando (cliente) {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "pacotes comuns {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "pacotes comuns {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY verificando {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY verificando {0}/{1}: {2}";
            t[(int)TextKey.HudInfoRestoring] = "DIY restaurando {0}/{1}";
            t[(int)TextKey.HudInfoRestoringFile] = "DIY restaurando {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY atualizando fases";
            t[(int)TextKey.HudLevelsLoading] = "DIY carregando fases {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "DIY otimizando common {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "DIY otimizando common {0}/{1}: {2}";
            t[(int)TextKey.HudCommonRestoring] = "DIY restaurando common {0}/{1}";
            t[(int)TextKey.HudCommonRestoringFile] = "DIY restaurando common {0}/{1}: {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY cache de capas {0}/{1}";

            t[(int)TextKey.ConflictLegacyTitle] = "Versão antiga do DIYLevel FastInit detectada";
            t[(int)TextKey.ConflictLegacyMessage] = "Uma versão antiga do DIYLevel FastInit não pode coexistir com esta.\nCaminho da DLL antiga:\n{0}\nFeche o jogo, remova essa DLL antiga e reinicie.\nA nova versão foi desativada nesta sessão para evitar patches duplicados.";
            t[(int)TextKey.ConflictStandaloneBlockerTitle] = "ResourceReadFailureBlocker avulso detectado";
            t[(int)TextKey.ConflictStandaloneBlockerMessage] = "ResourceReadFailureBlocker já está integrado ao DIYLevel FastInit e não pode coexistir com a DLL avulsa.\nCaminho da DLL avulsa:\n{0}\nFeche o jogo, remova essa DLL e reinicie.\nO bloqueio integrado foi desativado nesta sessão; o restante do FastInit segue ativo.";

            t[(int)TextKey.DuplicateCommonTitle] = "Pacotes common duplicados detectados";
            t[(int)TextKey.DuplicateCommonHeader] = "Foram detectados pacotes common* carregados em duplicidade, o que pode causar falta de receitas ou recursos:";
            t[(int)TextKey.DuplicateCommonFilesLine] = "Duplicatas: {0}";
            t[(int)TextKey.DuplicateCommonLoadedByOther] = "Carregado por: outro plugin";
            t[(int)TextKey.DuplicateCommonLoadedFromLine] = "Carregado de: {0}";
            t[(int)TextKey.DuplicateCommonDuplicateInLine] = "Duplicata em: {0}";
            t[(int)TextKey.DuplicateCommonMoreGroups] = "...e mais {0} par(es) de pastas duplicadas (veja o log do BepInEx).";
            t[(int)TextKey.DuplicateCommonFooter] = "Remova os arquivos antigos ou duplicados e reinicie o jogo (caminhos completos no log do BepInEx).";

            t[(int)TextKey.FailureTitle] = "Falha ao carregar recurso do DIYLevel";
            t[(int)TextKey.FailureHeader] = "Um recurso obrigatório do DIYLevel não pôde ser carregado ou usado. Verifique pré-requisitos e conflitos de mapas.";
            t[(int)TextKey.FailureLevelSet] = "Pacote: {0} ({1})";
            t[(int)TextKey.FailureLevelSuffix] = ", fase: {0} ({1})";
            t[(int)TextKey.FailureMissingBundleLine] = "Pacote ausente/não carregado: {0}";
            t[(int)TextKey.FailureResourceLine] = "Recurso: {0}";
            t[(int)TextKey.FailureTemplateLine] = "Modelo: {0}";
            t[(int)TextKey.FailureErrorLine] = "Erro: {0}";
            t[(int)TextKey.FailureUnknownResource] = "recurso desconhecido";
            t[(int)TextKey.FailureUnknownBundle] = "pacote desconhecido";
            t[(int)TextKey.FailureNullRefWithCaller] = "referência de recurso pré-requisito nula (chamador {0}; caminho indisponível)";
            t[(int)TextKey.FailureNullRefNoCaller] = "referência de recurso pré-requisito nula (caminho indisponível)";
            t[(int)TextKey.FailureInitFallbackLevel] = "Inicialização do DIYLevel";
            t[(int)TextKey.FailureErrBundleLoad] = "Não foi possível carregar o pacote \"{0}\" (DLC ausente, pré-requisito ausente ou conflito)";
            t[(int)TextKey.FailureErrNullPrereq] = "Recurso pré-requisito referenciado é nulo (dependência ausente ou incompatibilidade de versão)";
            t[(int)TextKey.FailureErrNullTarget] = "Recurso alvo ausente ou retornou nulo (NullReferenceException)";
            t[(int)TextKey.FailureErrFileNotFound] = "Arquivo obrigatório não encontrado ({0})";
            t[(int)TextKey.FailureErrFolderNotFound] = "Pasta obrigatória não encontrada ({0})";

            t[(int)TextKey.PrepTitleDefault] = "Falha ao carregar recursos";
            t[(int)TextKey.PrepTitleMissingCore] = "Arquivo principal do DIYLevel ausente";
            t[(int)TextKey.PrepHeader] = "Falha ao preparar a fase \"{0}\"{1}; carregamento interrompido.";
            t[(int)TextKey.PrepCoreUnreadableHeader] = "Não foi possível ler o pacote principal do DIYLevel; as fases personalizadas não podem ser ativadas.";
            t[(int)TextKey.PrepCoreMissingHeader] = "Recurso principal do DIYLevel ausente; as fases personalizadas não podem ser ativadas.";
            t[(int)TextKey.PrepCoreBundleLine] = "Pacote: {0}";
            t[(int)TextKey.PrepCoreMissingLine] = "Ausente: {0}";
            t[(int)TextKey.PrepPathLine] = "Caminho: {0}";
            t[(int)TextKey.PrepFolderLine] = "Pasta: {0}";
            t[(int)TextKey.PrepCoreFooter] = "Reinstale o OC2DIYLevel por completo e reinicie o jogo.";
            t[(int)TextKey.PrepMissingSetFolderBody] = "Pasta do pacote ausente: {0}\nCaminho: {1}\nRecarregue a lista de fases ou reinstale este pacote.";
            t[(int)TextKey.PrepMissingInfoBundleBody] = "Arquivo info do pacote (info*) ausente: {0}\nPasta: {1}\nVerifique se foi extraído por completo ou reinstale o pacote.";
            t[(int)TextKey.PrepMissingSceneBundleBody] = "Arquivo de cena da fase ausente: {0}\nCaminho: {1}\nReinstale o pacote e confirme que o arquivo não foi apagado ou renomeado.";
            t[(int)TextKey.PrepMissingDependencyBody] = "Arquivo de dependência ausente: {0}\nCaminho: {1}\nReinstale o pacote de fases ou dependência necessária.";
            t[(int)TextKey.PrepCorruptBundleBody] = "Não foi possível ler o pacote: {0}\nMotivo: arquivo corrompido, incompleto ou em uso{1}.\nBaixe e reinstale este pacote (caminho completo no log do BepInEx).";
            t[(int)TextKey.PrepMissingAssetBody] = "Dados da fase ausentes no pacote: {0} -> {1}\nRecarregue a lista ou reinstale o pacote se o erro continuar.";
            t[(int)TextKey.PrepCatalogOutOfSync] = "A fase \"{0}\" não está no catálogo atual; carregamento interrompido.\nRecarregue a lista ou aguarde o fim da varredura inicial.";
            t[(int)TextKey.PrepStillRefreshing] = "A fase \"{0}\" ainda não está pronta: atualização do catálogo em andamento.\nAguarde o indicador no canto terminar e tente novamente.";
            t[(int)TextKey.PrepStillPreparing] = "A fase \"{0}\" ainda não está pronta: pacotes ainda estão sendo preparados.\nAguarde o indicador no canto terminar e tente novamente.";
            t[(int)TextKey.PrepMissingQichiRuntimeBody] = "Runtime obrigatório ausente: QichiRuntime (qichi_assets)\nInstale o plugin QichiRuntime exigido por este mapa e reinicie.";
            t[(int)TextKey.PrepQichiFailedHeader] = "Falha ao carregar o pacote obrigatório do Qichi (qichi_assets).";
            t[(int)TextKey.PrepDetailLine] = "Detalhe: {0}";
            t[(int)TextKey.PrepQichiFailedFooter] = "Verifique a versão do QichiRuntime e o arquivo qichi_assets e reinicie.";
            t[(int)TextKey.PrepUnresolvedHeader] = "A fase \"{0}\"{1} está sem recursos pré-requisitos; carregamento interrompido.";
            t[(int)TextKey.PrepUnresolvedFieldsLine] = "Campos não resolvidos: {0}";
            t[(int)TextKey.PrepUnresolvedMissingQichi] = "Runtime obrigatório ausente: QichiRuntime (qichi_assets).";
            t[(int)TextKey.PrepUnresolvedFailedBundles] = "Falha ao carregar pacote(s) compartilhado(s): {0} (arquivo pode estar corrompido; reinstale).";
            t[(int)TextKey.PrepUnresolvedWaitTimeout] = "tempo esgotado";
            t[(int)TextKey.PrepUnresolvedWaitStall] = "travado";
            t[(int)TextKey.PrepUnresolvedWaitNotResident] = "não carregado";
            t[(int)TextKey.PrepUnresolvedUnloadedBundles] = "Pacote(s) de dependência não carregado(s): {0} ({1}).";
            t[(int)TextKey.PrepUnresolvedNoDiyCommon] = "Nenhum pacote compartilhado do OC2DIYLevel (common01, etc.) encontrado; verifique a instalação do OC2DIYLevel.";
            t[(int)TextKey.PrepUnresolvedMissingCabs] = "{0} referência(s) CAB externa(s) não encontrada(s) nos pacotes instalados ({1}).";
            t[(int)TextKey.PrepUnresolvedNoWLoader] = "Pacotes WLoader (commonW*) não detectados: instale o OC2DIYLevelRuntimeWLoader para fases web, ou o pacote/runtime ausente.";
            t[(int)TextKey.PrepUnresolvedInstalledShared] = "Pacotes compartilhados instalados: {0}. Podem faltar pacotes WLoader mais novos, outro pacote ou runtime dedicado (veja o log do BepInEx).";
            t[(int)TextKey.PrepUnresolvedLoadedMismatch] = "Os pacotes compartilhados ({0}) estão carregados, mas faltam recursos necessários. Atualize/reinstale seus pacotes ou OC2DIYLevel e remova duplicatas (veja o BepInEx).";
            t[(int)TextKey.PrepUnresolvedGeneric] = "Não foi possível resolver referências externas da fase. Verifique pacotes pré-requisitos ausentes ou desatualizados (veja o BepInEx).";
            t[(int)TextKey.PrepSetupConfigHeader] = "Falha ao montar configuração da fase \"{0}\"{1}; carregamento interrompido.";
            t[(int)TextKey.PrepSetupConfigBundleLine] = "Pacote: {0}";
            t[(int)TextKey.PrepSetupConfigAssetLine] = "Recurso: {0}";
            t[(int)TextKey.PrepSetupConfigReasonLine] = "Motivo: {0}";
            t[(int)TextKey.PrepSetupConfigFooter] = "Verifique pacotes pré-requisitos, DLCs ou conflitos de mapas (veja o log do BepInEx).";
            t[(int)TextKey.PrepRawMissingFileWithPath] = "Arquivo ausente: {0}\nCaminho: {1}";
            t[(int)TextKey.PrepRawMissingInfo] = "Pacote info* do conjunto ausente; verifique a pasta do pacote.";
            t[(int)TextKey.PrepRawMissingFile] = "Arquivo ausente: {0}";
            t[(int)TextKey.PrepRawMissingFolder] = "Pasta ausente: {0}";
            t[(int)TextKey.PrepRawUnresolved] = "Referências externas não resolvidas (pacotes common*/commonW*, pacote pré-requisito ou versão incompatível; veja o BepInEx).\nDetalhe: {0}";
            t[(int)TextKey.PrepRawQichi] = "QichiRuntime / qichi_assets ausente ou falhou ao carregar.\nDetalhe: {0}";
            t[(int)TextKey.PrepRawNullRef] = "Um recurso obrigatório retornou nulo (NullReferenceException). Verifique dependências, DLCs ou conflitos (veja o BepInEx).";
            t[(int)TextKey.PrepRawDependencyLoad] = "Falha ao carregar pacote de dependência (ausente ou corrompido): {0}";
            t[(int)TextKey.PrepRawCatalogMissing] = "A fase não está no catálogo atual. Recarregue a lista ou aguarde o carregamento inicial.";
            t[(int)TextKey.PrepRawStillPreparing] = "Os pacotes estão sendo preparados ou atualizados. Aguarde o indicador no canto terminar.";
            t[(int)TextKey.PrepRawError] = "Erro: {0}";

            t[(int)TextKey.FieldRecipes] = "receitas";
            t[(int)TextKey.FieldIncludeRecipeMatchLists] = "listas de receitas";
            t[(int)TextKey.FieldOptionalRecipes] = "receitas opcionais";
            t[(int)TextKey.FieldAllIngredients] = "ingredientes";
            t[(int)TextKey.FieldAllCookingSteps] = "etapas de preparo";
            t[(int)TextKey.FieldRecipeListSOs] = "listas de fase";
            t[(int)TextKey.FieldPhaseRecipes] = "receitas de fase";
            t[(int)TextKey.FieldPlayerConfigs] = "configs de jogadores";
            t[(int)TextKey.FieldScriptedRecipes] = "receitas roteirizadas";
            t[(int)TextKey.FieldHordeWaves] = "ondas Horda";
            t[(int)TextKey.FieldHordeEnemies] = "inimigos Horda";
            t[(int)TextKey.FieldHordeRecipes] = "receitas Horda";
            return t;
        }
    }
}
