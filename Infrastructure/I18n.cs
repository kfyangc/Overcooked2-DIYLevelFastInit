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
        CommonMoreItemsSuffix,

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
        HudLevelsRefreshing,
        HudLevelsLoading,
        HudCommonOptimizing,
        HudCommonOptimizingFile,
        HudPreviewsCaching,

        // Player help and controls
        HelpLevel,
        HelpPlugin,
        HelpConflict,
        HelpDuplicate,
        HelpList,
        HelpWait,
        HelpOpen,
        HelpRefresh,
        HelpInstructions,
        HelpCopied,
        HelpCopyFailed,
        HelpOpenFailed,
        HelpHost,
        HelpGuest,
        HelpLocal,
        HelpPlayers,
        HelpGuestCheck,
        HelpHostCheck,

        // Installation
        HelpLegacy,
        HelpStandalone,
        HelpMoveOld,
        HelpMoveStandalone,
        HelpDuplicates,
        HelpUnknownCopy,
        HelpCheckCopies,
        HelpCoreMissing,
        HelpCoreUnreadable,
        HelpCoreContent,
        HelpRepairCore,
        HelpCheckCore,

        // Map files and list
        HelpNoSet,
        HelpNoInfo,
        HelpUnpack,
        HelpNoScene,
        HelpRepairMap,
        HelpNoFile,
        HelpRead,
        HelpAccess,
        HelpReadFix,
        HelpNoData,
        HelpNotListed,
        HelpRefreshFix,
        HelpPreparing,
        HelpRefreshing,

        // Required content
        HelpQichiMissing,
        HelpQichiVersion,
        HelpQichiRead,
        HelpQichiInstall,
        HelpSlow,
        HelpStalled,
        HelpPending,
        HelpWaitFix,
        HelpNoCommon,
        HelpRequired,
        HelpMatch,
        HelpPacks,
        HelpWeb,
        HelpRecipes,
        HelpFood,
        HelpCounts,
        HelpHorde,
        HelpSetup,
        HelpOther,

        // Save selection and fallback
        HelpSave,
        HelpSaveFix,
        HelpRetry,
        HelpUnknown,

        // Menu and loading status
        HelpInstall,
        HelpStale,
        HelpMenu,
        HelpBusy,
        HelpListError,
        HelpSkipped,
        HelpOptimizing,
        HelpRecover,
        HelpPreserve,
        HelpOff,
        HelpStartup,
        HelpUnavailable,
        HelpLoading,
        HelpNoPreview,
        HelpRejoin,
        HelpFeedback,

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

        internal static string MapName(string name, string chinese)
        {
            SupportedLanguages language = CurrentLanguage;
            bool useChinese = language == SupportedLanguages.Chinese || language == SupportedLanguages.ChineseTraditional;
            return (useChinese || string.IsNullOrEmpty(name)) && !string.IsNullOrEmpty(chinese) ? chinese : name;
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
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} more)";

            t[(int)TextKey.MenuMoreLevels] = "More Levels";
            t[(int)TextKey.MenuMoreLevelsLoading] = "More Levels (loading {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Reload level sets";
            t[(int)TextKey.DlcDescription] = "Enjoy extra levels from the community!";

            t[(int)TextKey.HudLevelPreparing] = "DIY level preparing {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "Joining the host {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "Map files {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "Map files {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY info checking {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY info checking {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY levels refreshing";
            t[(int)TextKey.HudLevelsLoading] = "DIY levels loading {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "Preparing shared maps {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Preparing shared maps {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY previews caching {0}/{1}";

            t[(int)TextKey.HelpLevel] = "Can't open this level";
            t[(int)TextKey.HelpPlugin] = "Custom levels unavailable";
            t[(int)TextKey.HelpConflict] = "Duplicate plug-ins";
            t[(int)TextKey.HelpDuplicate] = "Duplicate files";
            t[(int)TextKey.HelpList] = "Level list not updated";
            t[(int)TextKey.HelpWait] = "Still loading";
            t[(int)TextKey.HelpOpen] = "Open folder";
            t[(int)TextKey.HelpRefresh] = "Refresh";
            t[(int)TextKey.HelpInstructions] = "Install guide";
            t[(int)TextKey.HelpCopied] = "Help details copied. Paste to share.";
            t[(int)TextKey.HelpCopyFailed] = "Could not copy. Take a screenshot for help.";
            t[(int)TextKey.HelpOpenFailed] = "Cannot open folder. Check the installation guide.";
            t[(int)TextKey.HelpHost] = "Host";
            t[(int)TextKey.HelpGuest] = "Guest";
            t[(int)TextKey.HelpLocal] = "Local";
            t[(int)TextKey.HelpPlayers] = "Players • {0}";
            t[(int)TextKey.HelpGuestCheck] = "Check the map version with the host, then rejoin.";
            t[(int)TextKey.HelpHostCheck] = "Compare map versions with everyone, then select the level again.";

            t[(int)TextKey.HelpLegacy] = "Two versions of FastInit are installed. The new one is off.";
            t[(int)TextKey.HelpStandalone] = "FastInit includes the save screen fix. Other speedups still work.";
            t[(int)TextKey.HelpMoveOld] = "Quit the game. Move only the older plug-in shown below to the desktop, then restart.";
            t[(int)TextKey.HelpMoveStandalone] = "Quit the game. Move the separate save screen fix shown below to the desktop, then restart.";
            t[(int)TextKey.HelpDuplicates] = "Two locations contain the same file name. Recipes may be affected.";
            t[(int)TextKey.HelpUnknownCopy] = "The other copy could not be located.";
            t[(int)TextKey.HelpCheckCopies] = "Check for two installations. If unsure, send the list to the pack provider before removing anything.";
            t[(int)TextKey.HelpCoreMissing] = "The main OC2DIYLevel file “common” was not found.";
            t[(int)TextKey.HelpCoreUnreadable] = "The main OC2DIYLevel file “common” could not be opened.";
            t[(int)TextKey.HelpCoreContent] = "Some core OC2DIYLevel content is missing.";
            t[(int)TextKey.HelpRepairCore] = "Quit and reinstall the full OC2DIYLevel package, then restart. Keep your maps and saves.";
            t[(int)TextKey.HelpCheckCore] = "Compare the OC2DIYLevel folder with the original package. Reinstall only if files are missing.";

            t[(int)TextKey.HelpNoSet] = "The map folder was not found.";
            t[(int)TextKey.HelpNoInfo] = "The map pack’s level list file was not found.";
            t[(int)TextKey.HelpUnpack] = "Check for a nested folder. Files starting with “info” should be directly in the map folder. If missing, extract the entire pack again.";
            t[(int)TextKey.HelpNoScene] = "The map file for this level was not found.";
            t[(int)TextKey.HelpRepairMap] = "Quit and extract this entire map pack again. Keep the original file names, then restart.";
            t[(int)TextKey.HelpNoFile] = "A required file was not found.";
            t[(int)TextKey.HelpRead] = "A required file could not be opened.";
            t[(int)TextKey.HelpAccess] = "The game cannot access a folder or file.";
            t[(int)TextKey.HelpReadFix] = "Wait for copying and extraction to finish, then restart. If it persists, check the installation folder and version.";
            t[(int)TextKey.HelpNoData] = "The map pack has no playable data for this level.";
            t[(int)TextKey.HelpNotListed] = "This level is not on the current list.";
            t[(int)TextKey.HelpRefreshFix] = "In “{0}”, choose “{1}” at the top and select again. If missing, check that the whole pack was extracted.";
            t[(int)TextKey.HelpPreparing] = "Wait for the map to appear, then select it once.";
            t[(int)TextKey.HelpRefreshing] = "Updating the list. Select again when refresh is available.";

            t[(int)TextKey.HelpQichiMissing] = "This level needs the Qichi plug-in. The game could not find it.";
            t[(int)TextKey.HelpQichiVersion] = "The installed Qichi plug-in is incompatible.";
            t[(int)TextKey.HelpQichiRead] = "The Qichi background could not be loaded.";
            t[(int)TextKey.HelpQichiInstall] = "Install or enable the required QichiRuntime version with qichi_assets as described by the author, then restart.";
            t[(int)TextKey.HelpSlow] = "The map took too long to load.";
            t[(int)TextKey.HelpStalled] = "Map loading stopped progressing.";
            t[(int)TextKey.HelpPending] = "Some content is still loading.";
            t[(int)TextKey.HelpWaitFix] = "Return to the list and try once loading finishes. If it stalls again, send a screenshot to the maintainer.";
            t[(int)TextKey.HelpNoCommon] = "Could not find the maps’ shared OC2DIYLevel files.";
            t[(int)TextKey.HelpRequired] = "Some content needed by this level could not be found.";
            t[(int)TextKey.HelpMatch] = "Files opened, but some level content is missing.";
            t[(int)TextKey.HelpPacks] = "Check the required map packs and plug-in versions in the map instructions. If they match, send the details to the map author.";
            t[(int)TextKey.HelpWeb] = "Check the map instructions. Install OC2DIYLevelRuntimeWLoader only if required. If unsure, ask the map author.";
            t[(int)TextKey.HelpRecipes] = "Recipes or the order sequence are incomplete.";
            t[(int)TextKey.HelpFood] = "Ingredients or cooking steps are incomplete.";
            t[(int)TextKey.HelpCounts] = "Settings for one or more player counts are missing.";
            t[(int)TextKey.HelpHorde] = "Horde enemies, waves or recipes are incomplete.";
            t[(int)TextKey.HelpSetup] = "Could not load this level’s settings.";
            t[(int)TextKey.HelpOther] = "Try another level in this pack. For one level, ask the map author. For several packs, contact the plug-in maintainer.";

            t[(int)TextKey.HelpSave] = "Level data could not be read during save selection.";
            t[(int)TextKey.HelpSaveFix] = "Press OK and try again once the save window closes. Keep your saves. If it persists, contact the map author.";
            t[(int)TextKey.HelpRetry] = "Try again, then try another level in the same pack. Send the results and details to the author.";
            t[(int)TextKey.HelpUnknown] = "The level could not open. The cause is unclear.";

            t[(int)TextKey.HelpInstall] = "Quit. Extract each map pack into its own folder under levels. Install the plug-ins and versions listed by the author, then restart.";
            t[(int)TextKey.HelpStale] = "Still using the previous map list. Check the version after restarting.";
            t[(int)TextKey.HelpMenu] = "Reopen More Levels to see the updated list.";
            t[(int)TextKey.HelpBusy] = "Finish the current action, then refresh from the main menu.";
            t[(int)TextKey.HelpListError] = "List update failed. Finish copying the maps and refresh. If it fails again, restart.";
            t[(int)TextKey.HelpSkipped] = "These map packs could not be listed.";
            t[(int)TextKey.HelpOptimizing] = "Preparing map files. Please wait.";
            t[(int)TextKey.HelpRecover] = "Map recovery not confirmed";
            t[(int)TextKey.HelpPreserve] = "Keep the map and its backups. Do not overwrite them. Send the details to the maintainer and try another map for now.";
            t[(int)TextKey.HelpOff] = "FastInit is off. Play as usual and check plug-in versions later.";
            t[(int)TextKey.HelpStartup] = "Restart once. If “{0}” still won't open, check the OC2DIYLevel installation.";
            t[(int)TextKey.HelpUnavailable] = "Details unavailable. If the level won't open, take a screenshot for help.";
            t[(int)TextKey.HelpLoading] = "Still loading. No need to click again.";
            t[(int)TextKey.HelpNoPreview] = "No preview. You can still select the level.";
            t[(int)TextKey.HelpRejoin] = "Disconnected. Please rejoin the lobby.";
            t[(int)TextKey.HelpFeedback] = "If graphics or recipes looked wrong, send the level name and a screenshot to the author.";
            return t;
        }

        private static string[] BuildChinese()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "未知";
            t[(int)TextKey.CommonMoreItemsSuffix] = "（另有 {0} 个）";

            t[(int)TextKey.MenuMoreLevels] = "更多关卡";
            t[(int)TextKey.MenuMoreLevelsLoading] = "更多关卡（加载中 {0}/{1}）";
            t[(int)TextKey.MenuReloadLevelSets] = "刷新关卡列表";
            t[(int)TextKey.DlcDescription] = "游玩来自玩家社区的更多关卡！";

            t[(int)TextKey.HudLevelPreparing] = "DIY 关卡准备中 {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "正在加入房主的关卡 {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "地图素材 {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "地图素材 {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY 关卡包检查中 {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY 关卡包检查中 {0}/{1}：{2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY 关卡列表刷新中";
            t[(int)TextKey.HudLevelsLoading] = "DIY 关卡加载中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "正在准备通用地图素材 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "正在准备通用地图素材 {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY 封面缓存中 {0}/{1}";

            t[(int)TextKey.HelpLevel] = "无法进入这关";
            t[(int)TextKey.HelpPlugin] = "自定义关卡暂不可用";
            t[(int)TextKey.HelpConflict] = "插件装重复了";
            t[(int)TextKey.HelpDuplicate] = "发现同名文件";
            t[(int)TextKey.HelpList] = "关卡列表未更新";
            t[(int)TextKey.HelpWait] = "地图还在准备";
            t[(int)TextKey.HelpOpen] = "打开文件夹";
            t[(int)TextKey.HelpRefresh] = "刷新列表";
            t[(int)TextKey.HelpInstructions] = "安装说明";
            t[(int)TextKey.HelpCopied] = "求助信息已复制，可直接粘贴。";
            t[(int)TextKey.HelpCopyFailed] = "复制失败，请截图求助。";
            t[(int)TextKey.HelpOpenFailed] = "打不开文件夹，请按安装说明查找。";
            t[(int)TextKey.HelpHost] = "房主";
            t[(int)TextKey.HelpGuest] = "加入房间的玩家";
            t[(int)TextKey.HelpLocal] = "本地游玩";
            t[(int)TextKey.HelpPlayers] = "{0} 人";
            t[(int)TextKey.HelpGuestCheck] = "请和房主核对地图版本，补齐后重新加入。";
            t[(int)TextKey.HelpHostCheck] = "请大家核对地图版本，再由你重新选关。";

            t[(int)TextKey.HelpLegacy] = "装了两个版本的快速载入，本次新版未启用。";
            t[(int)TextKey.HelpStandalone] = "快速载入已包含选档修复，其他加速功能仍可用。";
            t[(int)TextKey.HelpMoveOld] = "退出游戏，只把下方标出的旧插件移到桌面备份，再重开游戏。";
            t[(int)TextKey.HelpMoveStandalone] = "退出游戏，把下方的独立选档修复移到桌面备份，再重开游戏。";
            t[(int)TextKey.HelpDuplicates] = "两处都有同名素材，可能影响菜谱。";
            t[(int)TextKey.HelpUnknownCopy] = "另一份文件的位置还不确定。";
            t[(int)TextKey.HelpCheckCopies] = "先核对是否装了两套插件。不确定就把清单发给安装包提供者，别直接删文件。";
            t[(int)TextKey.HelpCoreMissing] = "找不到 OC2DIYLevel 的基础文件 common。";
            t[(int)TextKey.HelpCoreUnreadable] = "无法打开 OC2DIYLevel 的基础文件 common。";
            t[(int)TextKey.HelpCoreContent] = "OC2DIYLevel 的基础内容不完整。";
            t[(int)TextKey.HelpRepairCore] = "退出游戏，完整解压同一版本的 OC2DIYLevel 主插件，再重开游戏。保留地图和存档。";
            t[(int)TextKey.HelpCheckCore] = "对照原安装包检查 OC2DIYLevel 文件夹。确认少了文件，再退出游戏补装主插件。";

            t[(int)TextKey.HelpNoSet] = "找不到这张地图的文件夹。";
            t[(int)TextKey.HelpNoInfo] = "找不到地图包的关卡列表文件。";
            t[(int)TextKey.HelpUnpack] = "检查是否多套了一层文件夹。打开地图包应直接看到以 info 开头的文件。找不到就重新完整解压。";
            t[(int)TextKey.HelpNoScene] = "找不到这关的地图文件。";
            t[(int)TextKey.HelpRepairMap] = "退出游戏，重新完整解压这个地图包，保留原文件名，再重开游戏。";
            t[(int)TextKey.HelpNoFile] = "游戏没有找到需要的文件。";
            t[(int)TextKey.HelpRead] = "游戏打不开需要的文件。";
            t[(int)TextKey.HelpAccess] = "游戏无法访问文件夹或文件。";
            t[(int)TextKey.HelpReadFix] = "等复制和解压结束后再重开游戏。仍失败就核对安装位置和版本。";
            t[(int)TextKey.HelpNoData] = "地图包里没找到这关的玩法信息。";
            t[(int)TextKey.HelpNotListed] = "当前列表里找不到这关。";
            t[(int)TextKey.HelpRefreshFix] = "回到「{0}」，点第一项「{1}」后重选。仍找不到就检查地图是否完整解压。";
            t[(int)TextKey.HelpPreparing] = "等地图出现在列表后再选，不用重复点击。";
            t[(int)TextKey.HelpRefreshing] = "正在更新列表，等刷新按钮恢复后再选。";

            t[(int)TextKey.HelpQichiMissing] = "这关需要七池地图插件，游戏没有找到它。";
            t[(int)TextKey.HelpQichiVersion] = "已找到七池地图插件，但当前版本无法配合使用。";
            t[(int)TextKey.HelpQichiRead] = "七池地图的背景文件打不开。";
            t[(int)TextKey.HelpQichiInstall] = "按地图说明安装或启用指定版本的 QichiRuntime，连同 qichi_assets 一起解压，再重开游戏。";
            t[(int)TextKey.HelpSlow] = "这次等待时间太长，地图还没准备好。";
            t[(int)TextKey.HelpStalled] = "地图加载进度一直没有变化。";
            t[(int)TextKey.HelpPending] = "部分内容还没准备好。";
            t[(int)TextKey.HelpWaitFix] = "回到列表，等加载完成再选一次。仍卡在同一处请把进度截图发给维护者。";
            t[(int)TextKey.HelpNoCommon] = "没找到主插件随附的地图素材。";
            t[(int)TextKey.HelpRequired] = "这关需要的部分内容没找到。";
            t[(int)TextKey.HelpMatch] = "文件已打开，但这关需要的内容不完整。";
            t[(int)TextKey.HelpPacks] = "对照地图说明，核对必装地图和插件的版本。都装齐了就把求助信息发给地图作者。";
            t[(int)TextKey.HelpWeb] = "先看地图说明。只有作者要求时才补装 OC2DIYLevelRuntimeWLoader。无法确认就问地图作者。";
            t[(int)TextKey.HelpRecipes] = "这关的菜谱或出餐顺序没读全。";
            t[(int)TextKey.HelpFood] = "这关的食材或做菜步骤没读全。";
            t[(int)TextKey.HelpCounts] = "这关给不同人数准备的玩法设置不完整。";
            t[(int)TextKey.HelpHorde] = "这关的敌人、波次或菜谱没读全。";
            t[(int)TextKey.HelpSetup] = "没能读到这关的玩法设置。";
            t[(int)TextKey.HelpOther] = "试试同包另一关。只影响这关请联系地图作者，多个地图包都失败请联系插件维护者。";

            t[(int)TextKey.HelpSave] = "选档时没能读全关卡内容。";
            t[(int)TextKey.HelpSaveFix] = "按确定，等选档窗口关闭后再选一次。无需删除存档。仍失败请联系地图作者。";
            t[(int)TextKey.HelpRetry] = "重选一次。仍失败时，试同包另一关，把结果和求助信息发给作者。";
            t[(int)TextKey.HelpUnknown] = "这次没能打开关卡，暂时没查到原因。";

            t[(int)TextKey.HelpInstall] = "退出游戏。把地图包完整解压到 levels 下，每个地图包一个文件夹。插件按作者指定的版本和位置安装，再重开游戏。";
            t[(int)TextKey.HelpStale] = "仍在用旧列表。请重开游戏后核对地图版本。";
            t[(int)TextKey.HelpMenu] = "请重新打开「更多关卡」查看更新后的列表。";
            t[(int)TextKey.HelpBusy] = "当前操作结束后，回到主菜单再刷新。";
            t[(int)TextKey.HelpListError] = "列表没能更新。等地图复制完成再刷新，仍失败请重开游戏。";
            t[(int)TextKey.HelpSkipped] = "以下地图包没能加入列表。";
            t[(int)TextKey.HelpOptimizing] = "正在准备地图文件，请稍等。";
            t[(int)TextKey.HelpRecover] = "未能确认地图文件已恢复";
            t[(int)TextKey.HelpPreserve] = "先别覆盖或删除地图和备份。请把求助信息发给插件维护者，暂时换其他地图玩。";
            t[(int)TextKey.HelpOff] = "快速载入未启用。可先照常玩，稍后核对插件版本。";
            t[(int)TextKey.HelpStartup] = "重开游戏一次。若仍打不开「{0}」，请核对 OC2DIYLevel 是否安装完整。";
            t[(int)TextKey.HelpUnavailable] = "详细错误提示暂不可用。若进不了关，请截图求助。";
            t[(int)TextKey.HelpLoading] = "还在加载，不用重复点击。";
            t[(int)TextKey.HelpNoPreview] = "暂无预览图，可以直接选关。";
            t[(int)TextKey.HelpRejoin] = "联机已断开，请重新加入房间。";
            t[(int)TextKey.HelpFeedback] = "若这局画面或菜谱异常，请把关卡名和截图发给作者。";
            return t;
        }

        private static string[] BuildChineseTraditional()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "未知";
            t[(int)TextKey.CommonMoreItemsSuffix] = "（另有 {0} 個）";

            t[(int)TextKey.MenuMoreLevels] = "更多關卡";
            t[(int)TextKey.MenuMoreLevelsLoading] = "更多關卡（載入中 {0}/{1}）";
            t[(int)TextKey.MenuReloadLevelSets] = "重新整理關卡清單";
            t[(int)TextKey.DlcDescription] = "遊玩來自玩家社群的更多關卡！";

            t[(int)TextKey.HudLevelPreparing] = "DIY 關卡準備中 {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "正在加入房主的關卡 {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "地圖素材 {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "地圖素材 {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY 關卡包檢查中 {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY 關卡包檢查中 {0}/{1}：{2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY 關卡清單重新整理中";
            t[(int)TextKey.HudLevelsLoading] = "DIY 關卡載入中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "正在準備共用地圖素材 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "正在準備共用地圖素材 {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY 封面快取中 {0}/{1}";

            t[(int)TextKey.HelpLevel] = "無法進入這一關";
            t[(int)TextKey.HelpPlugin] = "自訂關卡暫時無法使用";
            t[(int)TextKey.HelpConflict] = "重複安裝了插件";
            t[(int)TextKey.HelpDuplicate] = "發現同名檔案";
            t[(int)TextKey.HelpList] = "關卡清單未更新";
            t[(int)TextKey.HelpWait] = "地圖準備中";
            t[(int)TextKey.HelpOpen] = "開啟資料夾";
            t[(int)TextKey.HelpRefresh] = "重新整理";
            t[(int)TextKey.HelpInstructions] = "安裝說明";
            t[(int)TextKey.HelpCopied] = "已複製求助資訊，可直接貼上。";
            t[(int)TextKey.HelpCopyFailed] = "複製失敗，請截圖求助。";
            t[(int)TextKey.HelpOpenFailed] = "無法開啟資料夾，請參閱安裝說明。";
            t[(int)TextKey.HelpHost] = "房主";
            t[(int)TextKey.HelpGuest] = "加入房間的玩家";
            t[(int)TextKey.HelpLocal] = "本機遊玩";
            t[(int)TextKey.HelpPlayers] = "{0} 人";
            t[(int)TextKey.HelpGuestCheck] = "請與房主核對地圖版本，補齊後重新加入。";
            t[(int)TextKey.HelpHostCheck] = "請大家核對地圖版本，再由你重新選關。";

            t[(int)TextKey.HelpLegacy] = "快速載入裝了兩個版本，這次未啟用新版。";
            t[(int)TextKey.HelpStandalone] = "快速載入已包含選擇存檔修復，其他加速功能仍可用。";
            t[(int)TextKey.HelpMoveOld] = "退出遊戲，只把下方標示的舊插件移到桌面備份，再重開遊戲。";
            t[(int)TextKey.HelpMoveStandalone] = "退出遊戲，把下方的獨立存檔選擇修復插件移到桌面備份，再重開遊戲。";
            t[(int)TextKey.HelpDuplicates] = "兩處都有同名素材，可能影響食譜。";
            t[(int)TextKey.HelpUnknownCopy] = "另一份檔案的位置還不確定。";
            t[(int)TextKey.HelpCheckCopies] = "先確認是否裝了兩套插件。不確定就把清單傳給安裝包提供者，別直接刪除檔案。";
            t[(int)TextKey.HelpCoreMissing] = "找不到 OC2DIYLevel 的基礎檔案 common。";
            t[(int)TextKey.HelpCoreUnreadable] = "無法開啟 OC2DIYLevel 的基礎檔案 common。";
            t[(int)TextKey.HelpCoreContent] = "OC2DIYLevel 的基礎內容不完整。";
            t[(int)TextKey.HelpRepairCore] = "退出遊戲，完整解壓縮同一版本的 OC2DIYLevel 主插件，再重開遊戲。保留地圖和存檔。";
            t[(int)TextKey.HelpCheckCore] = "對照原安裝包檢查 OC2DIYLevel 資料夾。確認缺少檔案後，再退出遊戲補裝主插件。";

            t[(int)TextKey.HelpNoSet] = "找不到這張地圖的資料夾。";
            t[(int)TextKey.HelpNoInfo] = "找不到地圖包的關卡清單檔案。";
            t[(int)TextKey.HelpUnpack] = "檢查是否多包了一層資料夾。開啟地圖包應直接看到以 info 開頭的檔案。找不到就重新完整解壓縮。";
            t[(int)TextKey.HelpNoScene] = "找不到這關的地圖檔案。";
            t[(int)TextKey.HelpRepairMap] = "退出遊戲，重新完整解壓縮這個地圖包，保留原檔名，再重開遊戲。";
            t[(int)TextKey.HelpNoFile] = "遊戲找不到需要的檔案。";
            t[(int)TextKey.HelpRead] = "遊戲無法開啟需要的檔案。";
            t[(int)TextKey.HelpAccess] = "遊戲無法存取資料夾或檔案。";
            t[(int)TextKey.HelpReadFix] = "等複製和解壓縮結束後再重開遊戲。仍失敗請核對安裝位置和版本。";
            t[(int)TextKey.HelpNoData] = "地圖包裡找不到這關的玩法資訊。";
            t[(int)TextKey.HelpNotListed] = "目前的清單裡找不到這關。";
            t[(int)TextKey.HelpRefreshFix] = "回到「{0}」，點第一項「{1}」後重選。仍找不到就檢查地圖是否完整解壓縮。";
            t[(int)TextKey.HelpPreparing] = "等地圖出現在清單後再選，不用重複點擊。";
            t[(int)TextKey.HelpRefreshing] = "正在更新清單，等重新整理按鈕恢復後再選。";

            t[(int)TextKey.HelpQichiMissing] = "這關需要七池地圖插件，遊戲沒有找到它。";
            t[(int)TextKey.HelpQichiVersion] = "已找到七池地圖插件，但目前版本無法配合使用。";
            t[(int)TextKey.HelpQichiRead] = "無法開啟七池地圖的背景檔案。";
            t[(int)TextKey.HelpQichiInstall] = "按地圖說明安裝或啟用指定版本的 QichiRuntime，連同 qichi_assets 一起解壓縮，再重開遊戲。";
            t[(int)TextKey.HelpSlow] = "這次等待時間太長，地圖還沒準備好。";
            t[(int)TextKey.HelpStalled] = "地圖載入進度一直沒有變化。";
            t[(int)TextKey.HelpPending] = "部分內容還在準備。";
            t[(int)TextKey.HelpWaitFix] = "回到清單，等載入完成再選一次。若仍卡在同一處，請把進度截圖傳給維護者。";
            t[(int)TextKey.HelpNoCommon] = "找不到主插件附帶的地圖素材。";
            t[(int)TextKey.HelpRequired] = "找不到這關需要的部分內容。";
            t[(int)TextKey.HelpMatch] = "檔案已開啟，但這關需要的內容不完整。";
            t[(int)TextKey.HelpPacks] = "對照地圖說明，核對必裝地圖與插件的版本。都已裝齊就把求助資訊傳給地圖作者。";
            t[(int)TextKey.HelpWeb] = "先看地圖說明。只有作者要求時才補裝 OC2DIYLevelRuntimeWLoader。無法確認就問作者。";
            t[(int)TextKey.HelpRecipes] = "這關的食譜或出餐順序沒讀取完整。";
            t[(int)TextKey.HelpFood] = "這關的食材或烹飪步驟沒讀取完整。";
            t[(int)TextKey.HelpCounts] = "這關為不同人數準備的玩法設定不完整。";
            t[(int)TextKey.HelpHorde] = "這關的敵人、波次或食譜沒讀取完整。";
            t[(int)TextKey.HelpSetup] = "無法讀取這關的玩法設定。";
            t[(int)TextKey.HelpOther] = "試試同一地圖包的另一關。只有這關有問題請找地圖作者，多個地圖包都失敗請找插件維護者。";

            t[(int)TextKey.HelpSave] = "選擇存檔時沒能讀取完整的關卡內容。";
            t[(int)TextKey.HelpSaveFix] = "按確定，等選擇存檔的視窗關閉後再選一次。無需刪除存檔。仍失敗請聯絡地圖作者。";
            t[(int)TextKey.HelpRetry] = "重選一次。仍失敗時，試同一地圖包的另一關，把結果和求助資訊傳給作者。";
            t[(int)TextKey.HelpUnknown] = "這次沒能開啟關卡，暫時沒查到原因。";

            t[(int)TextKey.HelpInstall] = "退出遊戲。將地圖包完整解壓縮到 levels 下，每包一個資料夾。按作者指定的版本與位置安裝插件，再重開遊戲。";
            t[(int)TextKey.HelpStale] = "仍在使用舊清單。請重開遊戲後核對地圖版本。";
            t[(int)TextKey.HelpMenu] = "請重新開啟「更多關卡」查看更新後的清單。";
            t[(int)TextKey.HelpBusy] = "目前操作結束後，回到主選單再重新整理。";
            t[(int)TextKey.HelpListError] = "清單更新失敗。等地圖複製完成再重新整理，仍失敗請重開遊戲。";
            t[(int)TextKey.HelpSkipped] = "以下地圖包未能加入清單。";
            t[(int)TextKey.HelpOptimizing] = "正在準備地圖檔案，請稍候。";
            t[(int)TextKey.HelpRecover] = "未能確認地圖檔案已還原";
            t[(int)TextKey.HelpPreserve] = "請勿覆蓋或刪除地圖與備份。請把求助資訊傳給插件維護者，暫時選其他地圖。";
            t[(int)TextKey.HelpOff] = "快速載入未啟用。可先照常遊玩，稍後核對插件版本。";
            t[(int)TextKey.HelpStartup] = "重開遊戲一次。若仍無法開啟「{0}」，請確認 OC2DIYLevel 已完整安裝。";
            t[(int)TextKey.HelpUnavailable] = "詳細錯誤提示暫時無法使用。若進不了關卡，請截圖求助。";
            t[(int)TextKey.HelpLoading] = "還在載入，不用重複點擊。";
            t[(int)TextKey.HelpNoPreview] = "暫無預覽圖，可直接選關。";
            t[(int)TextKey.HelpRejoin] = "連線已中斷，請重新加入房間。";
            t[(int)TextKey.HelpFeedback] = "若這局畫面或食譜異常，請把關卡名稱和截圖傳給作者。";
            return t;
        }

        private static string[] BuildJapanese()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "不明";
            t[(int)TextKey.CommonMoreItemsSuffix] = "（他 {0} 件）";

            t[(int)TextKey.MenuMoreLevels] = "追加ステージ";
            t[(int)TextKey.MenuMoreLevelsLoading] = "追加ステージ（読み込み中 {0}/{1}）";
            t[(int)TextKey.MenuReloadLevelSets] = "ステージ一覧を再読み込み";
            t[(int)TextKey.DlcDescription] = "コミュニティ制作の追加ステージを楽しもう！";

            t[(int)TextKey.HudLevelPreparing] = "DIY ステージ準備中 {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "ホストのステージに参加中 {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "マップ素材 {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "マップ素材 {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY バンドル確認中 {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY バンドル確認中 {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY ステージ一覧を更新中";
            t[(int)TextKey.HudLevelsLoading] = "DIY ステージ読み込み中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "共通のマップ素材を準備中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "共通のマップ素材を準備中 {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY プレビューキャッシュ中 {0}/{1}";

            t[(int)TextKey.HelpLevel] = "このステージを開けません";
            t[(int)TextKey.HelpPlugin] = "カスタムステージが使えません";
            t[(int)TextKey.HelpConflict] = "プラグインが重複しています";
            t[(int)TextKey.HelpDuplicate] = "同じ名前のファイルがあります";
            t[(int)TextKey.HelpList] = "ステージ一覧を更新できません";
            t[(int)TextKey.HelpWait] = "準備中";
            t[(int)TextKey.HelpOpen] = "フォルダーを開く";
            t[(int)TextKey.HelpRefresh] = "更新";
            t[(int)TextKey.HelpInstructions] = "導入方法";
            t[(int)TextKey.HelpCopied] = "相談用の情報をコピーしました。貼り付けて使えます。";
            t[(int)TextKey.HelpCopyFailed] = "コピーできません。画面を撮影して相談してください。";
            t[(int)TextKey.HelpOpenFailed] = "フォルダーを開けません。導入手順を確認してください。";
            t[(int)TextKey.HelpHost] = "ホスト";
            t[(int)TextKey.HelpGuest] = "ゲスト";
            t[(int)TextKey.HelpLocal] = "ローカル";
            t[(int)TextKey.HelpPlayers] = "プレイヤー {0} 人";
            t[(int)TextKey.HelpGuestCheck] = "ホストとマップのバージョンを合わせて再参加してください。";
            t[(int)TextKey.HelpHostCheck] = "全員のマップのバージョンを確認してから選び直してください。";

            t[(int)TextKey.HelpLegacy] = "FastInit が2つあります。今回は新版が無効です。";
            t[(int)TextKey.HelpStandalone] = "セーブ選択の修正は FastInit に含まれます。高速化は有効です。";
            t[(int)TextKey.HelpMoveOld] = "ゲームを終了し、下記の旧版だけをデスクトップに移してから再起動してください。";
            t[(int)TextKey.HelpMoveStandalone] = "ゲームを終了し、下記の単体のセーブ選択修正をデスクトップに移して再起動してください。";
            t[(int)TextKey.HelpDuplicates] = "同名の素材が2か所にあり、レシピに影響する場合があります。";
            t[(int)TextKey.HelpUnknownCopy] = "もう一方の場所は不明です。";
            t[(int)TextKey.HelpCheckCopies] = "二重に導入していないか確認してください。不明なら削除せず配布元に一覧を送ってください。";
            t[(int)TextKey.HelpCoreMissing] = "OC2DIYLevel の基本ファイル common が見つかりません。";
            t[(int)TextKey.HelpCoreUnreadable] = "OC2DIYLevel の基本ファイル common を開けません。";
            t[(int)TextKey.HelpCoreContent] = "OC2DIYLevel の基本データが不足しています。";
            t[(int)TextKey.HelpRepairCore] = "ゲームを終了し、OC2DIYLevel 一式を入れ直して再起動してください。マップとセーブは残してください。";
            t[(int)TextKey.HelpCheckCore] = "OC2DIYLevel フォルダーを配布内容と比較してください。足りない場合だけ入れ直してください。";

            t[(int)TextKey.HelpNoSet] = "マップのフォルダーが見つかりません。";
            t[(int)TextKey.HelpNoInfo] = "マップのステージ一覧が見つかりません。";
            t[(int)TextKey.HelpUnpack] = "フォルダーが二重になっていないか確認してください。直下に info で始まるファイルがなければ一式を展開し直してください。";
            t[(int)TextKey.HelpNoScene] = "ステージのマップファイルが見つかりません。";
            t[(int)TextKey.HelpRepairMap] = "ゲームを終了し、ファイル名を変えずにマップ一式を展開し直して再起動してください。";
            t[(int)TextKey.HelpNoFile] = "必要なファイルが見つかりません。";
            t[(int)TextKey.HelpRead] = "必要なファイルを開けません。";
            t[(int)TextKey.HelpAccess] = "ファイルまたはフォルダーにアクセスできません。";
            t[(int)TextKey.HelpReadFix] = "コピーと展開が終わったら再起動してください。直らない場合は導入先とバージョンを確認してください。";
            t[(int)TextKey.HelpNoData] = "マップ内にこのステージの設定がありません。";
            t[(int)TextKey.HelpNotListed] = "一覧にこのステージがありません。";
            t[(int)TextKey.HelpRefreshFix] = "「{0}」の先頭の「{1}」で更新し、選び直してください。見つからなければ展開先を確認してください。";
            t[(int)TextKey.HelpPreparing] = "マップが一覧に出てから一度選択してください。";
            t[(int)TextKey.HelpRefreshing] = "更新中です。更新ボタンが使えるようになったら選び直してください。";

            t[(int)TextKey.HelpQichiMissing] = "必要な七池マップ用プラグインが見つかりません。";
            t[(int)TextKey.HelpQichiVersion] = "七池プラグインのバージョンが合いません。";
            t[(int)TextKey.HelpQichiRead] = "七池の背景を読み込めません。";
            t[(int)TextKey.HelpQichiInstall] = "作者指定の QichiRuntime を qichi_assets と一緒に展開し、有効にしてから再起動してください。";
            t[(int)TextKey.HelpSlow] = "マップの読み込みに時間がかかりすぎています。";
            t[(int)TextKey.HelpStalled] = "マップの読み込みが進んでいません。";
            t[(int)TextKey.HelpPending] = "一部のデータを読み込み中です。";
            t[(int)TextKey.HelpWaitFix] = "一覧に戻り、読み込み後に選び直してください。また止まったら画面の写真を開発者に送ってください。";
            t[(int)TextKey.HelpNoCommon] = "OC2DIYLevel 付属のマップ素材が見つかりません。";
            t[(int)TextKey.HelpRequired] = "必要なデータの一部が見つかりません。";
            t[(int)TextKey.HelpMatch] = "ファイルは開きましたが、ステージのデータが不足しています。";
            t[(int)TextKey.HelpPacks] = "マップの説明で必要なパックとプラグインのバージョンを確認してください。一致していたら作者に情報を送ってください。";
            t[(int)TextKey.HelpWeb] = "マップの説明に指定がある場合のみ OC2DIYLevelRuntimeWLoader を導入してください。不明なら作者に確認してください。";
            t[(int)TextKey.HelpRecipes] = "レシピや注文順のデータが不足しています。";
            t[(int)TextKey.HelpFood] = "食材や調理手順のデータが不足しています。";
            t[(int)TextKey.HelpCounts] = "人数別の設定が不足しています。";
            t[(int)TextKey.HelpHorde] = "敵やウェーブ、レシピのデータが不足しています。";
            t[(int)TextKey.HelpSetup] = "ステージ設定を読み込めません。";
            t[(int)TextKey.HelpOther] = "同じパックの別のステージを試してください。このステージだけなら作者に、複数のパックならプラグイン開発者に相談してください。";

            t[(int)TextKey.HelpSave] = "セーブ選択時にステージを読み込めませんでした。";
            t[(int)TextKey.HelpSaveFix] = "OK を押し、選択画面が閉じたら再度お試しください。セーブは消さず、直らなければ作者に相談してください。";
            t[(int)TextKey.HelpRetry] = "再度試し、失敗したら同じパックの別のステージも試して結果と情報を作者に送ってください。";
            t[(int)TextKey.HelpUnknown] = "ステージを開けません。原因は不明です。";

            t[(int)TextKey.HelpInstall] = "ゲームを終了し、levels 内にパックごとにフォルダーを作って展開してください。作者指定のプラグインを指定の場所に入れ、再起動します。";
            t[(int)TextKey.HelpStale] = "以前の一覧を使用中です。再起動後にマップのバージョンを確認してください。";
            t[(int)TextKey.HelpMenu] = "ステージ一覧を開き直して確認してください。";
            t[(int)TextKey.HelpBusy] = "操作を終えてメインメニューから更新してください。";
            t[(int)TextKey.HelpListError] = "更新できません。マップのコピー後に更新し、直らなければ再起動してください。";
            t[(int)TextKey.HelpSkipped] = "次のマップパックを一覧に追加できませんでした。";
            t[(int)TextKey.HelpOptimizing] = "マップファイルを準備中です。";
            t[(int)TextKey.HelpRecover] = "マップの復元を確認できません";
            t[(int)TextKey.HelpPreserve] = "マップとバックアップを上書き・削除せず、開発者に情報を送ってください。それまでは別のマップをお試しください。";
            t[(int)TextKey.HelpOff] = "FastInit が無効です。通常通り遊べます。後でバージョンをご確認ください。";
            t[(int)TextKey.HelpStartup] = "再起動しても「{0}」が開かない場合は OC2DIYLevel の導入状況を確認してください。";
            t[(int)TextKey.HelpUnavailable] = "詳細を表示できません。遊べない場合は画面を撮影して相談してください。";
            t[(int)TextKey.HelpLoading] = "読み込み中です。連打は不要です。";
            t[(int)TextKey.HelpNoPreview] = "画像がなくても選択できます。";
            t[(int)TextKey.HelpRejoin] = "切断されました。再参加してください。";
            t[(int)TextKey.HelpFeedback] = "表示やレシピに問題があればステージ名と画面の写真を作者に送ってください。";
            return t;
        }

        private static string[] BuildKorean()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "알 수 없음";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (외 {0}개)";

            t[(int)TextKey.MenuMoreLevels] = "추가 레벨";
            t[(int)TextKey.MenuMoreLevelsLoading] = "추가 레벨 (로딩 중 {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "레벨 목록 새로고침";
            t[(int)TextKey.DlcDescription] = "커뮤니티가 만든 추가 레벨을 즐겨보세요!";

            t[(int)TextKey.HudLevelPreparing] = "DIY 레벨 준비 중 {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "방장 스테이지에 참가 중 {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "맵 파일 {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "맵 파일 {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY 번들 확인 중 {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY 번들 확인 중 {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY 레벨 새로고침 중";
            t[(int)TextKey.HudLevelsLoading] = "DIY 레벨 로딩 중 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "공용 맵 파일 준비 중 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "공용 맵 파일 준비 중 {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY 미리보기 캐시 중 {0}/{1}";

            t[(int)TextKey.HelpLevel] = "이 스테이지를 열 수 없습니다";
            t[(int)TextKey.HelpPlugin] = "사용자 스테이지를 사용할 수 없습니다";
            t[(int)TextKey.HelpConflict] = "플러그인 중복 설치";
            t[(int)TextKey.HelpDuplicate] = "이름이 같은 파일 발견";
            t[(int)TextKey.HelpList] = "스테이지 목록 갱신 실패";
            t[(int)TextKey.HelpWait] = "준비 중";
            t[(int)TextKey.HelpOpen] = "폴더 열기";
            t[(int)TextKey.HelpRefresh] = "새로 고침";
            t[(int)TextKey.HelpInstructions] = "설치 안내";
            t[(int)TextKey.HelpCopied] = "도움 요청 정보가 복사되었습니다. 붙여넣어 공유하세요.";
            t[(int)TextKey.HelpCopyFailed] = "복사하지 못했습니다. 화면을 캡처해 문의하세요.";
            t[(int)TextKey.HelpOpenFailed] = "폴더를 열 수 없습니다. 설치 안내를 확인하세요.";
            t[(int)TextKey.HelpHost] = "방장";
            t[(int)TextKey.HelpGuest] = "참가자";
            t[(int)TextKey.HelpLocal] = "로컬";
            t[(int)TextKey.HelpPlayers] = "{0}명";
            t[(int)TextKey.HelpGuestCheck] = "방장과 맵 버전을 맞춘 뒤 다시 참가하세요.";
            t[(int)TextKey.HelpHostCheck] = "모두 같은 맵 버전인지 확인한 뒤 다시 선택하세요.";

            t[(int)TextKey.HelpLegacy] = "FastInit이 두 개 설치되어 새 버전이 비활성화됐습니다.";
            t[(int)TextKey.HelpStandalone] = "저장 선택 화면 수정 기능은 FastInit에 포함되어 있습니다. 로딩 가속은 계속 작동합니다.";
            t[(int)TextKey.HelpMoveOld] = "게임을 끄고 아래 표시된 구버전만 바탕 화면으로 옮긴 뒤 게임을 다시 시작하세요.";
            t[(int)TextKey.HelpMoveStandalone] = "게임을 끄고 아래의 별도 저장 선택 수정 플러그인을 바탕 화면으로 옮긴 뒤 다시 시작하세요.";
            t[(int)TextKey.HelpDuplicates] = "두 곳에 이름이 같은 파일이 있어 레시피에 영향을 줄 수 있습니다.";
            t[(int)TextKey.HelpUnknownCopy] = "다른 파일의 위치를 찾지 못했습니다.";
            t[(int)TextKey.HelpCheckCopies] = "두 번 설치했는지 확인하세요. 확실하지 않으면 삭제하지 말고 배포자에게 목록을 보내세요.";
            t[(int)TextKey.HelpCoreMissing] = "OC2DIYLevel의 기본 파일 common을 찾지 못했습니다.";
            t[(int)TextKey.HelpCoreUnreadable] = "OC2DIYLevel의 기본 파일 common을 열 수 없습니다.";
            t[(int)TextKey.HelpCoreContent] = "OC2DIYLevel의 기본 데이터가 부족합니다.";
            t[(int)TextKey.HelpRepairCore] = "맵과 저장 파일을 보존하세요. 게임을 끄고 OC2DIYLevel 전체를 다시 설치한 뒤 시작하세요.";
            t[(int)TextKey.HelpCheckCore] = "OC2DIYLevel 폴더를 원본 패키지와 비교하고 빠진 파일이 있을 때만 다시 설치하세요.";

            t[(int)TextKey.HelpNoSet] = "맵 폴더를 찾지 못했습니다.";
            t[(int)TextKey.HelpNoInfo] = "맵 팩의 스테이지 목록 파일을 찾지 못했습니다.";
            t[(int)TextKey.HelpUnpack] = "폴더가 이중으로 생겼는지 확인하세요. 맵 폴더 바로 아래 info로 시작하는 파일이 없다면 전체를 다시 압축 해제하세요.";
            t[(int)TextKey.HelpNoScene] = "스테이지 맵 파일을 찾지 못했습니다.";
            t[(int)TextKey.HelpRepairMap] = "게임을 끄고 파일명을 바꾸지 말고 맵 팩 전체를 다시 압축 해제한 뒤 게임을 시작하세요.";
            t[(int)TextKey.HelpNoFile] = "필요한 파일을 찾지 못했습니다.";
            t[(int)TextKey.HelpRead] = "필요한 파일을 열 수 없습니다.";
            t[(int)TextKey.HelpAccess] = "폴더나 파일에 접근할 수 없습니다.";
            t[(int)TextKey.HelpReadFix] = "복사와 압축 해제가 끝나면 게임을 다시 시작하세요. 계속 실패하면 설치 위치와 버전을 확인하세요.";
            t[(int)TextKey.HelpNoData] = "맵 팩에 이 스테이지의 설정이 없습니다.";
            t[(int)TextKey.HelpNotListed] = "목록에 이 스테이지가 없습니다.";
            t[(int)TextKey.HelpRefreshFix] = "‘{0}’ 맨 위에서 ‘{1}’을 누르고 다시 선택하세요. 여전히 없다면 압축을 모두 풀었는지 확인하세요.";
            t[(int)TextKey.HelpPreparing] = "목록에 맵이 나타나면 한 번 선택하세요.";
            t[(int)TextKey.HelpRefreshing] = "목록 갱신 중입니다. 새로 고침이 가능할 때 다시 선택하세요.";

            t[(int)TextKey.HelpQichiMissing] = "필요한 Qichi 맵 플러그인을 찾지 못했습니다.";
            t[(int)TextKey.HelpQichiVersion] = "현재 Qichi 플러그인 버전과 호환되지 않습니다.";
            t[(int)TextKey.HelpQichiRead] = "Qichi 배경 파일을 열 수 없습니다.";
            t[(int)TextKey.HelpQichiInstall] = "제작자가 지정한 QichiRuntime과 qichi_assets를 함께 압축 해제하고 활성화한 뒤 다시 시작하세요.";
            t[(int)TextKey.HelpSlow] = "맵 로딩이 너무 오래 걸렸습니다.";
            t[(int)TextKey.HelpStalled] = "맵 로딩이 진행되지 않습니다.";
            t[(int)TextKey.HelpPending] = "일부 콘텐츠를 불러오는 중입니다.";
            t[(int)TextKey.HelpWaitFix] = "목록에서 로딩 완료 후 다시 선택하세요. 또 멈추면 진행 화면을 캡처해 개발자에게 보내세요.";
            t[(int)TextKey.HelpNoCommon] = "OC2DIYLevel에 포함된 맵 파일을 찾지 못했습니다.";
            t[(int)TextKey.HelpRequired] = "이 스테이지에 필요한 일부 콘텐츠가 없습니다.";
            t[(int)TextKey.HelpMatch] = "파일은 열렸지만 스테이지 콘텐츠가 불완전합니다.";
            t[(int)TextKey.HelpPacks] = "맵 설명에서 필수 맵 팩과 플러그인 버전을 확인하세요. 일치하면 제작자에게 정보를 보내세요.";
            t[(int)TextKey.HelpWeb] = "제작자가 요구한 경우에만 OC2DIYLevelRuntimeWLoader를 설치하세요. 확실하지 않으면 제작자에게 문의하세요.";
            t[(int)TextKey.HelpRecipes] = "레시피 또는 주문 순서가 불완전합니다.";
            t[(int)TextKey.HelpFood] = "재료 또는 조리 단계가 불완전합니다.";
            t[(int)TextKey.HelpCounts] = "인원수별 설정이 불완전합니다.";
            t[(int)TextKey.HelpHorde] = "적, 웨이브 또는 레시피가 불완전합니다.";
            t[(int)TextKey.HelpSetup] = "스테이지 설정을 불러올 수 없습니다.";
            t[(int)TextKey.HelpOther] = "같은 팩의 다른 스테이지를 시도하세요. 한 곳만 실패하면 제작자에게, 여러 팩이면 플러그인 개발자에게 문의하세요.";

            t[(int)TextKey.HelpSave] = "저장 선택 중 스테이지를 불러오지 못했습니다.";
            t[(int)TextKey.HelpSaveFix] = "확인을 누르고 창이 닫히면 다시 선택하세요. 저장 파일은 지우지 마세요. 계속 실패하면 제작자에게 문의하세요.";
            t[(int)TextKey.HelpRetry] = "다시 시도한 뒤 같은 팩의 다른 스테이지를 확인하고 결과와 정보를 제작자에게 보내세요.";
            t[(int)TextKey.HelpUnknown] = "스테이지를 열 수 없습니다. 원인은 아직 알 수 없습니다.";

            t[(int)TextKey.HelpInstall] = "게임을 끄고 levels 아래 팩별로 폴더를 만들어 압축을 푸세요. 안내된 버전과 위치에 플러그인을 설치하고 다시 시작하세요.";
            t[(int)TextKey.HelpStale] = "이전 목록을 사용 중입니다. 다시 시작하고 맵 버전을 확인하세요.";
            t[(int)TextKey.HelpMenu] = "스테이지 목록을 다시 열어 확인하세요.";
            t[(int)TextKey.HelpBusy] = "현재 작업을 마친 뒤 메인 메뉴에서 새로 고치세요.";
            t[(int)TextKey.HelpListError] = "갱신 실패. 맵 복사가 끝나면 새로 고치세요. 계속 실패하면 게임을 다시 시작하세요.";
            t[(int)TextKey.HelpSkipped] = "목록에 추가하지 못한 맵 팩입니다.";
            t[(int)TextKey.HelpOptimizing] = "맵 파일을 준비 중입니다.";
            t[(int)TextKey.HelpRecover] = "맵 복원을 확인하지 못했습니다";
            t[(int)TextKey.HelpPreserve] = "맵과 백업을 덮어쓰거나 지우지 마세요. 개발자에게 정보를 보내고 당분간 다른 맵을 이용하세요.";
            t[(int)TextKey.HelpOff] = "FastInit이 꺼져 있습니다. 그대로 플레이하고 나중에 버전을 확인하세요.";
            t[(int)TextKey.HelpStartup] = "게임을 다시 시작하세요. ‘{0}’이 열리지 않으면 OC2DIYLevel 설치를 확인하세요.";
            t[(int)TextKey.HelpUnavailable] = "자세한 오류 표시가 꺼져 있습니다. 입장할 수 없다면 화면을 캡처해 문의하세요.";
            t[(int)TextKey.HelpLoading] = "로딩 중입니다. 다시 누르지 마세요.";
            t[(int)TextKey.HelpNoPreview] = "이미지가 없어도 선택할 수 있습니다.";
            t[(int)TextKey.HelpRejoin] = "연결이 끊겼습니다. 방에 다시 참가하세요.";
            t[(int)TextKey.HelpFeedback] = "화면이나 레시피에 문제가 있었다면 스테이지 이름과 화면 캡처를 제작자에게 보내세요.";
            return t;
        }

        private static string[] BuildFrench()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "inconnu";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} autres)";

            t[(int)TextKey.MenuMoreLevels] = "Plus de niveaux";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Plus de niveaux (chargement {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Recharger les packs de niveaux";
            t[(int)TextKey.DlcDescription] = "Profitez de niveaux créés par la communauté !";

            t[(int)TextKey.HudLevelPreparing] = "DIY préparation du niveau {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "Connexion à l’hôte {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "Fichiers de carte {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "Fichiers de carte {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY vérification {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY vérification {0}/{1} : {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY actualisation des niveaux";
            t[(int)TextKey.HudLevelsLoading] = "DIY chargement des niveaux {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "Préparation des cartes {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Préparation des cartes {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY cache des aperçus {0}/{1}";

            t[(int)TextKey.HelpLevel] = "Niveau inaccessible";
            t[(int)TextKey.HelpPlugin] = "Niveaux personnalisés indisponibles";
            t[(int)TextKey.HelpConflict] = "Extensions en double";
            t[(int)TextKey.HelpDuplicate] = "Fichiers de même nom";
            t[(int)TextKey.HelpList] = "Liste non actualisée";
            t[(int)TextKey.HelpWait] = "Chargement en cours";
            t[(int)TextKey.HelpOpen] = "Ouvrir le dossier";
            t[(int)TextKey.HelpRefresh] = "Actualiser";
            t[(int)TextKey.HelpInstructions] = "Installation";
            t[(int)TextKey.HelpCopied] = "Infos copiées. Collez-les pour demander de l’aide.";
            t[(int)TextKey.HelpCopyFailed] = "Copie impossible. Faites une capture d’écran.";
            t[(int)TextKey.HelpOpenFailed] = "Dossier inaccessible. Consultez les instructions.";
            t[(int)TextKey.HelpHost] = "Hôte";
            t[(int)TextKey.HelpGuest] = "Invité";
            t[(int)TextKey.HelpLocal] = "Partie locale";
            t[(int)TextKey.HelpPlayers] = "Joueurs • {0}";
            t[(int)TextKey.HelpGuestCheck] = "Vérifiez la version de la carte avec l’hôte puis rejoignez la partie.";
            t[(int)TextKey.HelpHostCheck] = "Comparez les versions de la carte puis resélectionnez le niveau.";

            t[(int)TextKey.HelpLegacy] = "Deux versions de FastInit sont installées. La nouvelle est inactive.";
            t[(int)TextKey.HelpStandalone] = "FastInit inclut déjà le correctif de sélection de sauvegarde. L’accélération reste active.";
            t[(int)TextKey.HelpMoveOld] = "Quittez le jeu. Déplacez uniquement l’ancienne extension indiquée sur le bureau puis relancez le jeu.";
            t[(int)TextKey.HelpMoveStandalone] = "Quittez le jeu. Déplacez le correctif de sauvegarde séparé indiqué sur le bureau puis relancez le jeu.";
            t[(int)TextKey.HelpDuplicates] = "Deux fichiers portent le même nom. Des recettes peuvent manquer.";
            t[(int)TextKey.HelpUnknownCopy] = "L’autre exemplaire n’a pas pu être localisé.";
            t[(int)TextKey.HelpCheckCopies] = "Vérifiez si le pack est installé deux fois. En cas de doute, envoyez la liste au distributeur avant toute suppression.";
            t[(int)TextKey.HelpCoreMissing] = "Le fichier de base common d’OC2DIYLevel est introuvable.";
            t[(int)TextKey.HelpCoreUnreadable] = "Impossible d’ouvrir le fichier common d’OC2DIYLevel.";
            t[(int)TextKey.HelpCoreContent] = "L’installation d’OC2DIYLevel est incomplète.";
            t[(int)TextKey.HelpRepairCore] = "Quittez le jeu, réinstallez tout le pack OC2DIYLevel et relancez. Gardez les cartes et sauvegardes.";
            t[(int)TextKey.HelpCheckCore] = "Comparez le dossier OC2DIYLevel au pack d’origine. Réinstallez seulement s’il manque des fichiers.";

            t[(int)TextKey.HelpNoSet] = "Dossier de la carte introuvable.";
            t[(int)TextKey.HelpNoInfo] = "Fichier de liste du pack introuvable.";
            t[(int)TextKey.HelpUnpack] = "Vérifiez si un dossier supplémentaire a été créé. Les fichiers commençant par info doivent être à la racine du pack. Sinon, décompressez tout le pack à nouveau.";
            t[(int)TextKey.HelpNoScene] = "Fichier de la carte introuvable.";
            t[(int)TextKey.HelpRepairMap] = "Quittez, décompressez à nouveau le pack entier sans renommer les fichiers puis relancez.";
            t[(int)TextKey.HelpNoFile] = "Un fichier requis est introuvable.";
            t[(int)TextKey.HelpRead] = "Impossible d’ouvrir un fichier requis.";
            t[(int)TextKey.HelpAccess] = "Accès au fichier ou au dossier impossible.";
            t[(int)TextKey.HelpReadFix] = "Attendez la fin de la copie et de l’extraction puis relancez. Si besoin, vérifiez le dossier et la version.";
            t[(int)TextKey.HelpNoData] = "Les données de ce niveau manquent dans le pack.";
            t[(int)TextKey.HelpNotListed] = "Ce niveau ne figure pas dans la liste.";
            t[(int)TextKey.HelpRefreshFix] = "Dans « {0} », choisissez « {1} » en haut et réessayez. Si le niveau manque, vérifiez l’extraction du pack.";
            t[(int)TextKey.HelpPreparing] = "Sélectionnez la carte une fois quand elle apparaît.";
            t[(int)TextKey.HelpRefreshing] = "Actualisation en cours. Réessayez quand le bouton redevient disponible.";

            t[(int)TextKey.HelpQichiMissing] = "L’extension Qichi requise est introuvable.";
            t[(int)TextKey.HelpQichiVersion] = "La version de Qichi installée est incompatible.";
            t[(int)TextKey.HelpQichiRead] = "Le décor de Qichi n’a pas pu être chargé.";
            t[(int)TextKey.HelpQichiInstall] = "Installez ou activez la version de QichiRuntime recommandée avec qichi_assets puis relancez.";
            t[(int)TextKey.HelpSlow] = "La carte a mis trop de temps à charger.";
            t[(int)TextKey.HelpStalled] = "Le chargement de la carte ne progresse plus.";
            t[(int)TextKey.HelpPending] = "Des éléments sont encore en cours de chargement.";
            t[(int)TextKey.HelpWaitFix] = "Revenez à la liste et réessayez après le chargement. Si le blocage persiste, envoyez une capture au développeur.";
            t[(int)TextKey.HelpNoCommon] = "Les fichiers partagés d’OC2DIYLevel sont introuvables.";
            t[(int)TextKey.HelpRequired] = "Des éléments nécessaires au niveau sont introuvables.";
            t[(int)TextKey.HelpMatch] = "Fichiers ouverts, mais données du niveau incomplètes.";
            t[(int)TextKey.HelpPacks] = "Vérifiez les packs requis et les versions des extensions dans les instructions. Si tout concorde, envoyez les infos à l’auteur.";
            t[(int)TextKey.HelpWeb] = "N’installez OC2DIYLevelRuntimeWLoader que si la carte le demande. En cas de doute, demandez à l’auteur.";
            t[(int)TextKey.HelpRecipes] = "Recettes ou ordre des commandes incomplets.";
            t[(int)TextKey.HelpFood] = "Ingrédients ou étapes de cuisine incomplets.";
            t[(int)TextKey.HelpCounts] = "Certains réglages selon le nombre de joueurs manquent.";
            t[(int)TextKey.HelpHorde] = "Ennemis, vagues ou recettes de la horde incomplets.";
            t[(int)TextKey.HelpSetup] = "Impossible de lire les réglages du niveau.";
            t[(int)TextKey.HelpOther] = "Essayez un autre niveau du pack. Si un seul échoue, contactez l’auteur. Si plusieurs packs échouent, contactez le développeur.";

            t[(int)TextKey.HelpSave] = "Lecture du niveau impossible lors du choix de sauvegarde.";
            t[(int)TextKey.HelpSaveFix] = "Appuyez sur OK, attendez la fermeture et réessayez. Gardez vos sauvegardes. Si besoin, contactez l’auteur.";
            t[(int)TextKey.HelpRetry] = "Réessayez puis testez un autre niveau du pack. Envoyez les résultats et les infos à l’auteur.";
            t[(int)TextKey.HelpUnknown] = "Impossible d’ouvrir le niveau. Cause inconnue.";

            t[(int)TextKey.HelpInstall] = "Quittez. Décompressez chaque pack dans son propre dossier sous levels. Installez les versions et extensions aux emplacements indiqués puis relancez.";
            t[(int)TextKey.HelpStale] = "Ancienne liste conservée. Vérifiez la version de la carte après le redémarrage.";
            t[(int)TextKey.HelpMenu] = "Rouvrez la liste des niveaux pour voir les changements.";
            t[(int)TextKey.HelpBusy] = "Terminez l’action puis actualisez depuis le menu principal.";
            t[(int)TextKey.HelpListError] = "Échec de l’actualisation. Réessayez après la copie des cartes. Si besoin, relancez.";
            t[(int)TextKey.HelpSkipped] = "Packs absents de la liste";
            t[(int)TextKey.HelpOptimizing] = "Préparation des cartes. Veuillez patienter.";
            t[(int)TextKey.HelpRecover] = "Restauration non confirmée";
            t[(int)TextKey.HelpPreserve] = "Gardez la carte et ses sauvegardes sans les écraser. Envoyez les infos au développeur et jouez sur une autre carte.";
            t[(int)TextKey.HelpOff] = "FastInit est inactif. Vous pouvez jouer et vérifier les versions plus tard.";
            t[(int)TextKey.HelpStartup] = "Relancez. Si « {0} » reste inaccessible, vérifiez l’installation d’OC2DIYLevel.";
            t[(int)TextKey.HelpUnavailable] = "Détails indisponibles. En cas de blocage, faites une capture d’écran.";
            t[(int)TextKey.HelpLoading] = "Chargement en cours. Inutile de recliquer.";
            t[(int)TextKey.HelpNoPreview] = "Sans aperçu. Sélection possible.";
            t[(int)TextKey.HelpRejoin] = "Connexion perdue. Rejoignez le salon.";
            t[(int)TextKey.HelpFeedback] = "Si l’affichage ou les recettes posent problème, envoyez le nom du niveau et une capture à l’auteur.";
            return t;
        }

        private static string[] BuildItalian()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "sconosciuto";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} altri)";

            t[(int)TextKey.MenuMoreLevels] = "Altri livelli";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Altri livelli (caricamento {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Ricarica set di livelli";
            t[(int)TextKey.DlcDescription] = "Divertiti con livelli extra creati dalla community!";

            t[(int)TextKey.HudLevelPreparing] = "DIY preparazione livello {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "Connessione all’host {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "File della mappa {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "File della mappa {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY controllo {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY controllo {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY aggiornamento livelli";
            t[(int)TextKey.HudLevelsLoading] = "DIY caricamento livelli {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "Preparazione delle mappe {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Preparazione delle mappe {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY cache anteprime {0}/{1}";

            t[(int)TextKey.HelpLevel] = "Livello non disponibile";
            t[(int)TextKey.HelpPlugin] = "Livelli personalizzati non disponibili";
            t[(int)TextKey.HelpConflict] = "Plugin duplicati";
            t[(int)TextKey.HelpDuplicate] = "File con lo stesso nome";
            t[(int)TextKey.HelpList] = "Elenco non aggiornato";
            t[(int)TextKey.HelpWait] = "Caricamento";
            t[(int)TextKey.HelpOpen] = "Apri cartella";
            t[(int)TextKey.HelpRefresh] = "Aggiorna";
            t[(int)TextKey.HelpInstructions] = "Installazione";
            t[(int)TextKey.HelpCopied] = "Dati copiati. Incollali per chiedere aiuto.";
            t[(int)TextKey.HelpCopyFailed] = "Copia non riuscita. Fai uno screenshot.";
            t[(int)TextKey.HelpOpenFailed] = "Impossibile aprire la cartella. Controlla le istruzioni.";
            t[(int)TextKey.HelpHost] = "Host";
            t[(int)TextKey.HelpGuest] = "Ospite";
            t[(int)TextKey.HelpLocal] = "Partita locale";
            t[(int)TextKey.HelpPlayers] = "Giocatori • {0}";
            t[(int)TextKey.HelpGuestCheck] = "Confronta la versione della mappa con l’host e rientra.";
            t[(int)TextKey.HelpHostCheck] = "Controllate le versioni della mappa, poi seleziona di nuovo il livello.";

            t[(int)TextKey.HelpLegacy] = "Ci sono due versioni di FastInit. La nuova è disattivata.";
            t[(int)TextKey.HelpStandalone] = "FastInit include già la correzione della selezione salvataggi. Il caricamento rapido è attivo.";
            t[(int)TextKey.HelpMoveOld] = "Esci dal gioco, sposta sul desktop solo il vecchio plugin indicato e riavvia.";
            t[(int)TextKey.HelpMoveStandalone] = "Esci dal gioco, sposta sul desktop la correzione salvataggi separata indicata e riavvia.";
            t[(int)TextKey.HelpDuplicates] = "Due file hanno lo stesso nome. Potrebbero mancare ricette.";
            t[(int)TextKey.HelpUnknownCopy] = "Impossibile individuare l’altra copia.";
            t[(int)TextKey.HelpCheckCopies] = "Controlla se hai due installazioni. In caso di dubbi invia l’elenco al distributore prima di eliminare file.";
            t[(int)TextKey.HelpCoreMissing] = "File di base common di OC2DIYLevel non trovato.";
            t[(int)TextKey.HelpCoreUnreadable] = "Impossibile aprire il file common di OC2DIYLevel.";
            t[(int)TextKey.HelpCoreContent] = "OC2DIYLevel è incompleto.";
            t[(int)TextKey.HelpRepairCore] = "Esci, reinstalla l’intero pacchetto OC2DIYLevel e riavvia. Conserva mappe e salvataggi.";
            t[(int)TextKey.HelpCheckCore] = "Confronta la cartella OC2DIYLevel con il pacchetto originale. Reinstalla solo se mancano file.";

            t[(int)TextKey.HelpNoSet] = "Cartella della mappa non trovata.";
            t[(int)TextKey.HelpNoInfo] = "File con l’elenco dei livelli non trovato.";
            t[(int)TextKey.HelpUnpack] = "Controlla che non ci sia una sottocartella in più. I file che iniziano con info devono trovarsi nella cartella principale della mappa. Se mancano, estrai tutto di nuovo.";
            t[(int)TextKey.HelpNoScene] = "File della mappa non trovato.";
            t[(int)TextKey.HelpRepairMap] = "Esci, estrai di nuovo tutto il pacchetto senza rinominare i file e riavvia.";
            t[(int)TextKey.HelpNoFile] = "File necessario non trovato.";
            t[(int)TextKey.HelpRead] = "Impossibile aprire un file necessario.";
            t[(int)TextKey.HelpAccess] = "Impossibile accedere a un file o una cartella.";
            t[(int)TextKey.HelpReadFix] = "Attendi la fine della copia e dell’estrazione e riavvia. Se il problema persiste, controlla cartella e versione.";
            t[(int)TextKey.HelpNoData] = "Il pacchetto non contiene i dati di questo livello.";
            t[(int)TextKey.HelpNotListed] = "Questo livello non è in elenco.";
            t[(int)TextKey.HelpRefreshFix] = "In «{0}» scegli «{1}» in alto e riprova. Se il livello manca, controlla l’estrazione.";
            t[(int)TextKey.HelpPreparing] = "Seleziona la mappa una volta quando appare nell’elenco.";
            t[(int)TextKey.HelpRefreshing] = "Aggiornamento in corso. Riprova quando il pulsante torna disponibile.";

            t[(int)TextKey.HelpQichiMissing] = "Plugin Qichi richiesto non trovato.";
            t[(int)TextKey.HelpQichiVersion] = "La versione di Qichi installata è incompatibile.";
            t[(int)TextKey.HelpQichiRead] = "Impossibile caricare lo sfondo di Qichi.";
            t[(int)TextKey.HelpQichiInstall] = "Installa o attiva la versione richiesta di QichiRuntime con qichi_assets secondo le istruzioni e riavvia.";
            t[(int)TextKey.HelpSlow] = "Il caricamento della mappa ha richiesto troppo tempo.";
            t[(int)TextKey.HelpStalled] = "Il caricamento della mappa è bloccato.";
            t[(int)TextKey.HelpPending] = "Alcuni contenuti sono ancora in caricamento.";
            t[(int)TextKey.HelpWaitFix] = "Torna all’elenco e riprova a caricamento finito. Se si blocca ancora, invia uno screenshot allo sviluppatore.";
            t[(int)TextKey.HelpNoCommon] = "File condivisi di OC2DIYLevel non trovati.";
            t[(int)TextKey.HelpRequired] = "Mancano contenuti richiesti dal livello.";
            t[(int)TextKey.HelpMatch] = "File aperti, ma dati del livello incompleti.";
            t[(int)TextKey.HelpPacks] = "Controlla pacchetti e versioni dei plugin nelle istruzioni. Se corrispondono, invia le informazioni all’autore.";
            t[(int)TextKey.HelpWeb] = "Installa OC2DIYLevelRuntimeWLoader solo se le istruzioni lo richiedono. In caso di dubbi chiedi all’autore.";
            t[(int)TextKey.HelpRecipes] = "Ricette o sequenza degli ordini incomplete.";
            t[(int)TextKey.HelpFood] = "Ingredienti o fasi di cottura incompleti.";
            t[(int)TextKey.HelpCounts] = "Mancano impostazioni per alcuni numeri di giocatori.";
            t[(int)TextKey.HelpHorde] = "Nemici, ondate o ricette dell’orda incompleti.";
            t[(int)TextKey.HelpSetup] = "Impossibile leggere le impostazioni del livello.";
            t[(int)TextKey.HelpOther] = "Prova un altro livello del pacchetto. Per un solo livello contatta l’autore, per più pacchetti lo sviluppatore del plugin.";

            t[(int)TextKey.HelpSave] = "Impossibile leggere il livello durante la scelta del salvataggio.";
            t[(int)TextKey.HelpSaveFix] = "Premi OK e riprova dopo la chiusura della finestra. Conserva i salvataggi. Se necessario contatta l’autore.";
            t[(int)TextKey.HelpRetry] = "Riprova, poi prova un altro livello del pacchetto. Invia risultati e informazioni all’autore.";
            t[(int)TextKey.HelpUnknown] = "Impossibile aprire il livello. Causa sconosciuta.";

            t[(int)TextKey.HelpInstall] = "Esci. Estrai ogni pacchetto in una cartella separata sotto levels. Installa le versioni dei plugin nei percorsi indicati e riavvia.";
            t[(int)TextKey.HelpStale] = "È ancora in uso l’elenco precedente. Riavvia e verifica la versione della mappa.";
            t[(int)TextKey.HelpMenu] = "Riapri l’elenco dei livelli per vedere le modifiche.";
            t[(int)TextKey.HelpBusy] = "Termina l’operazione e aggiorna dal menu principale.";
            t[(int)TextKey.HelpListError] = "Elenco non aggiornato. Riprova dopo la copia. Se necessario riavvia.";
            t[(int)TextKey.HelpSkipped] = "Pacchetti non aggiunti all’elenco";
            t[(int)TextKey.HelpOptimizing] = "Preparazione delle mappe. Attendi.";
            t[(int)TextKey.HelpRecover] = "Ripristino non confermato";
            t[(int)TextKey.HelpPreserve] = "Non sovrascrivere la mappa o le copie di sicurezza. Invia le informazioni allo sviluppatore e scegli un’altra mappa.";
            t[(int)TextKey.HelpOff] = "FastInit è disattivato. Puoi giocare e controllare le versioni più tardi.";
            t[(int)TextKey.HelpStartup] = "Riavvia. Se «{0}» non si apre, verifica l’installazione di OC2DIYLevel.";
            t[(int)TextKey.HelpUnavailable] = "Dettagli non disponibili. Se non riesci a entrare, fai uno screenshot.";
            t[(int)TextKey.HelpLoading] = "Caricamento in corso. Non occorre premere di nuovo.";
            t[(int)TextKey.HelpNoPreview] = "Puoi scegliere anche senza anteprima.";
            t[(int)TextKey.HelpRejoin] = "Disconnessione. Rientra nella stanza.";
            t[(int)TextKey.HelpFeedback] = "In caso di problemi grafici o di ricette, invia nome del livello e screenshot all’autore.";
            return t;
        }

        private static string[] BuildGerman()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "unbekannt";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} weitere)";

            t[(int)TextKey.MenuMoreLevels] = "Mehr Level";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Mehr Level (lädt {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Level-Sets neu laden";
            t[(int)TextKey.DlcDescription] = "Spiele zusätzliche Level aus der Community!";

            t[(int)TextKey.HudLevelPreparing] = "DIY Level wird vorbereitet {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "Beitritt zum Gastgeber {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "Kartendateien {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "Kartendateien {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY Pakete prüfen {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY Pakete prüfen {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY Level aktualisieren";
            t[(int)TextKey.HudLevelsLoading] = "DIY Level laden {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "Kartendaten vorbereiten {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Kartendaten vorbereiten {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY Vorschauen cachen {0}/{1}";

            t[(int)TextKey.HelpLevel] = "Level nicht verfügbar";
            t[(int)TextKey.HelpPlugin] = "Eigene Level nicht verfügbar";
            t[(int)TextKey.HelpConflict] = "Doppelte Plug-ins";
            t[(int)TextKey.HelpDuplicate] = "Gleiche Dateinamen";
            t[(int)TextKey.HelpList] = "Liste nicht aktualisiert";
            t[(int)TextKey.HelpWait] = "Wird geladen";
            t[(int)TextKey.HelpOpen] = "Ordner öffnen";
            t[(int)TextKey.HelpRefresh] = "Aktualisieren";
            t[(int)TextKey.HelpInstructions] = "Anleitung";
            t[(int)TextKey.HelpCopied] = "Hilfeinfos kopiert. Zum Teilen einfügen.";
            t[(int)TextKey.HelpCopyFailed] = "Kopieren fehlgeschlagen. Mach bitte einen Screenshot.";
            t[(int)TextKey.HelpOpenFailed] = "Ordner lässt sich nicht öffnen. Sieh in der Anleitung nach.";
            t[(int)TextKey.HelpHost] = "Gastgeber";
            t[(int)TextKey.HelpGuest] = "Gast";
            t[(int)TextKey.HelpLocal] = "Lokales Spiel";
            t[(int)TextKey.HelpPlayers] = "Spieler • {0}";
            t[(int)TextKey.HelpGuestCheck] = "Vergleiche die Kartenversion mit dem Gastgeber und tritt erneut bei.";
            t[(int)TextKey.HelpHostCheck] = "Vergleicht alle Kartenversionen und wähle dann das Level erneut.";

            t[(int)TextKey.HelpLegacy] = "FastInit ist doppelt installiert. Die neue Version ist aus.";
            t[(int)TextKey.HelpStandalone] = "FastInit enthält die Korrektur für die Spielstandauswahl. Das schnelle Laden bleibt aktiv.";
            t[(int)TextKey.HelpMoveOld] = "Beende das Spiel. Verschiebe nur das unten genannte alte Plug-in auf den Desktop und starte neu.";
            t[(int)TextKey.HelpMoveStandalone] = "Beende das Spiel. Verschiebe die separate Korrektur für die Spielstandauswahl auf den Desktop und starte neu.";
            t[(int)TextKey.HelpDuplicates] = "Gleichnamige Dateien an zwei Orten können Rezepte beeinträchtigen.";
            t[(int)TextKey.HelpUnknownCopy] = "Der Ort der anderen Kopie ist unbekannt.";
            t[(int)TextKey.HelpCheckCopies] = "Prüfe, ob du das Paket doppelt installiert hast. Im Zweifel schicke die Liste an den Anbieter, bevor du Dateien löschst.";
            t[(int)TextKey.HelpCoreMissing] = "Die Basisdatei common von OC2DIYLevel fehlt.";
            t[(int)TextKey.HelpCoreUnreadable] = "Die Datei common von OC2DIYLevel lässt sich nicht öffnen.";
            t[(int)TextKey.HelpCoreContent] = "OC2DIYLevel ist unvollständig.";
            t[(int)TextKey.HelpRepairCore] = "Beende das Spiel, installiere das ganze OC2DIYLevel-Paket neu und starte erneut. Behalte Karten und Spielstände.";
            t[(int)TextKey.HelpCheckCore] = "Vergleiche den OC2DIYLevel-Ordner mit dem Originalpaket. Installiere es nur neu, falls Dateien fehlen.";

            t[(int)TextKey.HelpNoSet] = "Kartenordner nicht gefunden.";
            t[(int)TextKey.HelpNoInfo] = "Die Levelliste des Kartenpakets fehlt.";
            t[(int)TextKey.HelpUnpack] = "Prüfe, ob es einen Unterordner zu viel gibt. Dateien mit info am Anfang gehören direkt in den Kartenordner. Fehlen sie, entpacke das ganze Paket erneut.";
            t[(int)TextKey.HelpNoScene] = "Die Kartendatei des Levels fehlt.";
            t[(int)TextKey.HelpRepairMap] = "Beende das Spiel und entpacke das ganze Paket erneut. Behalte die Dateinamen und starte neu.";
            t[(int)TextKey.HelpNoFile] = "Eine benötigte Datei wurde nicht gefunden.";
            t[(int)TextKey.HelpRead] = "Eine benötigte Datei lässt sich nicht öffnen.";
            t[(int)TextKey.HelpAccess] = "Kein Zugriff auf eine Datei oder einen Ordner.";
            t[(int)TextKey.HelpReadFix] = "Starte nach dem Kopieren und Entpacken neu. Prüfe bei weiteren Fehlern Ordner und Version.";
            t[(int)TextKey.HelpNoData] = "Die Einstellungen für dieses Level fehlen im Paket.";
            t[(int)TextKey.HelpNotListed] = "Dieses Level fehlt in der Liste.";
            t[(int)TextKey.HelpRefreshFix] = "Wähle unter „{0}“ oben „{1}“ und versuche es erneut. Fehlt das Level noch, prüfe das entpackte Paket.";
            t[(int)TextKey.HelpPreparing] = "Wähle die Karte einmal aus, sobald sie erscheint.";
            t[(int)TextKey.HelpRefreshing] = "Liste wird aktualisiert. Warte, bis die Schaltfläche wieder verfügbar ist.";

            t[(int)TextKey.HelpQichiMissing] = "Das benötigte Qichi-Plug-in wurde nicht gefunden.";
            t[(int)TextKey.HelpQichiVersion] = "Die installierte Qichi-Version ist inkompatibel.";
            t[(int)TextKey.HelpQichiRead] = "Der Qichi-Hintergrund konnte nicht geladen werden.";
            t[(int)TextKey.HelpQichiInstall] = "Installiere oder aktiviere QichiRuntime in der angegebenen Version mit qichi_assets und starte neu.";
            t[(int)TextKey.HelpSlow] = "Das Laden der Karte dauerte zu lange.";
            t[(int)TextKey.HelpStalled] = "Das Laden der Karte stockt.";
            t[(int)TextKey.HelpPending] = "Einige Inhalte werden noch geladen.";
            t[(int)TextKey.HelpWaitFix] = "Gehe zur Liste zurück und versuche es nach dem Laden erneut. Bleibt es hängen, sende einen Screenshot an den Entwickler.";
            t[(int)TextKey.HelpNoCommon] = "Gemeinsame Kartendateien von OC2DIYLevel fehlen.";
            t[(int)TextKey.HelpRequired] = "Einige benötigte Inhalte fehlen.";
            t[(int)TextKey.HelpMatch] = "Dateien geöffnet, aber Leveldaten unvollständig.";
            t[(int)TextKey.HelpPacks] = "Prüfe die benötigten Pakete und Plug-in-Versionen in der Kartenanleitung. Stimmen sie, sende die Infos an den Autor.";
            t[(int)TextKey.HelpWeb] = "Installiere OC2DIYLevelRuntimeWLoader nur, wenn die Anleitung es verlangt. Frage im Zweifel den Autor.";
            t[(int)TextKey.HelpRecipes] = "Rezepte oder Bestellfolge sind unvollständig.";
            t[(int)TextKey.HelpFood] = "Zutaten oder Kochschritte fehlen.";
            t[(int)TextKey.HelpCounts] = "Einstellungen für bestimmte Spielerzahlen fehlen.";
            t[(int)TextKey.HelpHorde] = "Gegner, Wellen oder Rezepte im Hordenmodus fehlen.";
            t[(int)TextKey.HelpSetup] = "Leveleinstellungen konnten nicht gelesen werden.";
            t[(int)TextKey.HelpOther] = "Probiere ein anderes Level im Paket. Bei einem Level frage den Kartenautor, bei mehreren Paketen den Plug-in-Entwickler.";

            t[(int)TextKey.HelpSave] = "Leveldaten bei der Spielstandauswahl nicht lesbar.";
            t[(int)TextKey.HelpSaveFix] = "Drücke OK und versuche es nach dem Schließen erneut. Behalte deine Spielstände. Bei Bedarf frage den Autor.";
            t[(int)TextKey.HelpRetry] = "Versuche es erneut und teste ein anderes Level im Paket. Sende Ergebnis und Infos an den Autor.";
            t[(int)TextKey.HelpUnknown] = "Level lässt sich nicht öffnen. Ursache unklar.";

            t[(int)TextKey.HelpInstall] = "Beende das Spiel. Entpacke jedes Paket in einen eigenen Ordner unter levels. Installiere die angegebenen Plug-in-Versionen am vorgesehenen Ort und starte neu.";
            t[(int)TextKey.HelpStale] = "Alte Liste weiterhin in Gebrauch. Prüfe die Kartenversion nach dem Neustart.";
            t[(int)TextKey.HelpMenu] = "Öffne die Levelliste erneut, um Änderungen zu sehen.";
            t[(int)TextKey.HelpBusy] = "Schließe den Vorgang ab und aktualisiere im Hauptmenü.";
            t[(int)TextKey.HelpListError] = "Aktualisierung fehlgeschlagen. Nach dem Kopieren erneut versuchen, bei Bedarf neu starten.";
            t[(int)TextKey.HelpSkipped] = "Diese Kartenpakete fehlen in der Liste";
            t[(int)TextKey.HelpOptimizing] = "Karten werden vorbereitet. Bitte warten.";
            t[(int)TextKey.HelpRecover] = "Wiederherstellung unbestätigt";
            t[(int)TextKey.HelpPreserve] = "Karte und Sicherungen nicht überschreiben oder löschen. Sende die Infos an den Entwickler und spiele vorerst eine andere Karte.";
            t[(int)TextKey.HelpOff] = "FastInit ist aus. Du kannst weiterspielen und die Versionen später prüfen.";
            t[(int)TextKey.HelpStartup] = "Starte neu. Lässt sich „{0}“ nicht öffnen, prüfe die Installation von OC2DIYLevel.";
            t[(int)TextKey.HelpUnavailable] = "Details fehlen. Falls du nicht starten kannst, mache einen Screenshot.";
            t[(int)TextKey.HelpLoading] = "Lädt noch. Nicht erneut drücken.";
            t[(int)TextKey.HelpNoPreview] = "Auch ohne Vorschau auswählbar.";
            t[(int)TextKey.HelpRejoin] = "Verbindung verloren. Tritt der Lobby erneut bei.";
            t[(int)TextKey.HelpFeedback] = "Bei Grafik- oder Rezeptfehlern sende Levelnamen und Screenshot an den Autor.";
            return t;
        }

        private static string[] BuildSpanish()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "desconocido";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} más)";

            t[(int)TextKey.MenuMoreLevels] = "Más niveles";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Más niveles (cargando {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Recargar paquetes de niveles";
            t[(int)TextKey.DlcDescription] = "¡Disfruta de niveles extra de la comunidad!";

            t[(int)TextKey.HudLevelPreparing] = "DIY preparando nivel {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "Uniéndose al anfitrión {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "Archivos del mapa {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "Archivos del mapa {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY comprobando {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY comprobando {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY actualizando niveles";
            t[(int)TextKey.HudLevelsLoading] = "DIY cargando niveles {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "Preparando mapas {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Preparando mapas {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY caché de vistas previas {0}/{1}";

            t[(int)TextKey.HelpLevel] = "No se puede abrir el nivel";
            t[(int)TextKey.HelpPlugin] = "Niveles personalizados no disponibles";
            t[(int)TextKey.HelpConflict] = "Complementos duplicados";
            t[(int)TextKey.HelpDuplicate] = "Archivos con el mismo nombre";
            t[(int)TextKey.HelpList] = "Lista sin actualizar";
            t[(int)TextKey.HelpWait] = "Cargando";
            t[(int)TextKey.HelpOpen] = "Abrir carpeta";
            t[(int)TextKey.HelpRefresh] = "Actualizar";
            t[(int)TextKey.HelpInstructions] = "Instalación";
            t[(int)TextKey.HelpCopied] = "Datos copiados. Pégalos para pedir ayuda.";
            t[(int)TextKey.HelpCopyFailed] = "No se pudieron copiar los datos. Haz una captura.";
            t[(int)TextKey.HelpOpenFailed] = "No se puede abrir la carpeta. Consulta las instrucciones.";
            t[(int)TextKey.HelpHost] = "Anfitrión";
            t[(int)TextKey.HelpGuest] = "Invitado";
            t[(int)TextKey.HelpLocal] = "Partida local";
            t[(int)TextKey.HelpPlayers] = "Jugadores • {0}";
            t[(int)TextKey.HelpGuestCheck] = "Comprueba la versión del mapa con el anfitrión y vuelve a entrar.";
            t[(int)TextKey.HelpHostCheck] = "Comparad las versiones del mapa y vuelve a elegir el nivel.";

            t[(int)TextKey.HelpLegacy] = "Hay dos versiones de FastInit. La nueva está desactivada.";
            t[(int)TextKey.HelpStandalone] = "FastInit ya incluye la corrección de selección de partida. La carga rápida sigue activa.";
            t[(int)TextKey.HelpMoveOld] = "Cierra el juego. Mueve solo el complemento antiguo indicado al escritorio y reinicia el juego.";
            t[(int)TextKey.HelpMoveStandalone] = "Cierra el juego. Mueve la corrección independiente de selección de partida al escritorio y reinicia.";
            t[(int)TextKey.HelpDuplicates] = "Hay dos archivos con el mismo nombre. Puede que falten recetas.";
            t[(int)TextKey.HelpUnknownCopy] = "No se ha podido localizar la otra copia.";
            t[(int)TextKey.HelpCheckCopies] = "Comprueba si hay dos instalaciones. Si tienes dudas, envía la lista al distribuidor antes de borrar archivos.";
            t[(int)TextKey.HelpCoreMissing] = "No se encuentra el archivo básico common de OC2DIYLevel.";
            t[(int)TextKey.HelpCoreUnreadable] = "No se puede abrir el archivo common de OC2DIYLevel.";
            t[(int)TextKey.HelpCoreContent] = "La instalación de OC2DIYLevel está incompleta.";
            t[(int)TextKey.HelpRepairCore] = "Cierra el juego, reinstala el paquete completo de OC2DIYLevel y vuelve a abrirlo. Conserva mapas y partidas.";
            t[(int)TextKey.HelpCheckCore] = "Compara la carpeta OC2DIYLevel con el paquete original. Reinstala solo si faltan archivos.";

            t[(int)TextKey.HelpNoSet] = "No se encuentra la carpeta del mapa.";
            t[(int)TextKey.HelpNoInfo] = "No se encuentra la lista de niveles del paquete.";
            t[(int)TextKey.HelpUnpack] = "Comprueba si sobra una subcarpeta. Los archivos que empiezan por info deben estar directamente en la carpeta del mapa. Si faltan, extrae todo de nuevo.";
            t[(int)TextKey.HelpNoScene] = "No se encuentra el archivo del nivel.";
            t[(int)TextKey.HelpRepairMap] = "Cierra el juego, extrae todo el paquete de nuevo sin cambiar los nombres y reinicia.";
            t[(int)TextKey.HelpNoFile] = "No se encuentra un archivo necesario.";
            t[(int)TextKey.HelpRead] = "No se puede abrir un archivo necesario.";
            t[(int)TextKey.HelpAccess] = "No se puede acceder a un archivo o carpeta.";
            t[(int)TextKey.HelpReadFix] = "Reinicia cuando termine la copia y extracción. Si persiste, revisa la carpeta y la versión.";
            t[(int)TextKey.HelpNoData] = "Faltan los datos de este nivel en el paquete.";
            t[(int)TextKey.HelpNotListed] = "Este nivel no está en la lista.";
            t[(int)TextKey.HelpRefreshFix] = "En «{0}», pulsa «{1}» arriba y vuelve a elegir. Si no aparece, revisa la extracción del paquete.";
            t[(int)TextKey.HelpPreparing] = "Elige el mapa una vez cuando aparezca en la lista.";
            t[(int)TextKey.HelpRefreshing] = "Actualizando. Vuelve a elegir cuando el botón esté disponible.";

            t[(int)TextKey.HelpQichiMissing] = "No se encuentra el complemento Qichi necesario.";
            t[(int)TextKey.HelpQichiVersion] = "La versión instalada de Qichi es incompatible.";
            t[(int)TextKey.HelpQichiRead] = "No se puede cargar el fondo de Qichi.";
            t[(int)TextKey.HelpQichiInstall] = "Instala o activa la versión indicada de QichiRuntime junto con qichi_assets y reinicia.";
            t[(int)TextKey.HelpSlow] = "La carga del mapa ha tardado demasiado.";
            t[(int)TextKey.HelpStalled] = "La carga del mapa no avanza.";
            t[(int)TextKey.HelpPending] = "Aún se están cargando contenidos.";
            t[(int)TextKey.HelpWaitFix] = "Vuelve a la lista y reintenta tras la carga. Si se bloquea otra vez, envía una captura al desarrollador.";
            t[(int)TextKey.HelpNoCommon] = "No se han encontrado los archivos compartidos de OC2DIYLevel.";
            t[(int)TextKey.HelpRequired] = "Falta parte del contenido necesario para el nivel.";
            t[(int)TextKey.HelpMatch] = "Se abrieron los archivos, pero faltan datos del nivel.";
            t[(int)TextKey.HelpPacks] = "Revisa los paquetes y las versiones requeridas en las instrucciones del mapa. Si coinciden, envía los datos al autor.";
            t[(int)TextKey.HelpWeb] = "Instala OC2DIYLevelRuntimeWLoader solo si el autor lo indica. Si tienes dudas, pregúntale.";
            t[(int)TextKey.HelpRecipes] = "Faltan recetas o datos del orden de pedidos.";
            t[(int)TextKey.HelpFood] = "Faltan ingredientes o pasos de cocina.";
            t[(int)TextKey.HelpCounts] = "Faltan ajustes para algunas cantidades de jugadores.";
            t[(int)TextKey.HelpHorde] = "Faltan enemigos, oleadas o recetas de la horda.";
            t[(int)TextKey.HelpSetup] = "No se pueden leer los ajustes del nivel.";
            t[(int)TextKey.HelpOther] = "Prueba otro nivel del paquete. Si falla uno, consulta al autor. Si fallan varios paquetes, consulta al desarrollador.";

            t[(int)TextKey.HelpSave] = "Error al leer el nivel durante la selección de partida.";
            t[(int)TextKey.HelpSaveFix] = "Pulsa Aceptar y vuelve a intentarlo cuando se cierre la ventana. Conserva tus partidas. Si persiste, consulta al autor.";
            t[(int)TextKey.HelpRetry] = "Reintenta y prueba otro nivel del paquete. Envía los resultados y los datos al autor.";
            t[(int)TextKey.HelpUnknown] = "No se pudo abrir el nivel. Se desconoce la causa.";

            t[(int)TextKey.HelpInstall] = "Cierra el juego. Extrae cada paquete en su propia carpeta dentro de levels. Instala las versiones indicadas en las carpetas del autor y reinicia.";
            t[(int)TextKey.HelpStale] = "Se mantiene la lista anterior. Reinicia y comprueba la versión del mapa.";
            t[(int)TextKey.HelpMenu] = "Vuelve a abrir la lista de niveles para ver los cambios.";
            t[(int)TextKey.HelpBusy] = "Termina la acción y actualiza desde el menú principal.";
            t[(int)TextKey.HelpListError] = "Error al actualizar. Reintenta tras la copia y reinicia si persiste.";
            t[(int)TextKey.HelpSkipped] = "Estos paquetes no se añadieron a la lista";
            t[(int)TextKey.HelpOptimizing] = "Preparando mapas. Espera.";
            t[(int)TextKey.HelpRecover] = "Restauración sin confirmar";
            t[(int)TextKey.HelpPreserve] = "No borres ni sobrescribas el mapa ni sus copias. Envía los datos al desarrollador y elige otro mapa por ahora.";
            t[(int)TextKey.HelpOff] = "FastInit está desactivado. Puedes jugar y revisar las versiones más tarde.";
            t[(int)TextKey.HelpStartup] = "Reinicia. Si «{0}» no se abre, comprueba la instalación de OC2DIYLevel.";
            t[(int)TextKey.HelpUnavailable] = "Detalles no disponibles. Si no puedes entrar, haz una captura.";
            t[(int)TextKey.HelpLoading] = "Cargando. No hace falta volver a pulsar.";
            t[(int)TextKey.HelpNoPreview] = "Puedes elegir sin vista previa.";
            t[(int)TextKey.HelpRejoin] = "Conexión perdida. Vuelve a la sala.";
            t[(int)TextKey.HelpFeedback] = "Si hay errores de imagen o recetas, envía el nombre del nivel y una captura al autor.";
            return t;
        }

        private static string[] BuildRussian()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "неизвестно";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (и ещё {0})";

            t[(int)TextKey.MenuMoreLevels] = "Больше уровней";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Больше уровней (загрузка {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Обновить список уровней";
            t[(int)TextKey.DlcDescription] = "Играйте в дополнительные уровни от сообщества!";

            t[(int)TextKey.HudLevelPreparing] = "DIY подготовка уровня {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "Вход в игру хозяина {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "Файлы карты {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "Файлы карты {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY проверка {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY проверка {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY обновление уровней";
            t[(int)TextKey.HudLevelsLoading] = "DIY загрузка уровней {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "Подготовка данных карт {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Подготовка данных карт {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY кэш обложек {0}/{1}";

            t[(int)TextKey.HelpLevel] = "Не удалось открыть уровень";
            t[(int)TextKey.HelpPlugin] = "Свои уровни недоступны";
            t[(int)TextKey.HelpConflict] = "Дубликаты плагинов";
            t[(int)TextKey.HelpDuplicate] = "Одинаковые имена файлов";
            t[(int)TextKey.HelpList] = "Список не обновлён";
            t[(int)TextKey.HelpWait] = "Идёт загрузка";
            t[(int)TextKey.HelpOpen] = "Открыть папку";
            t[(int)TextKey.HelpRefresh] = "Обновить";
            t[(int)TextKey.HelpInstructions] = "Установка";
            t[(int)TextKey.HelpCopied] = "Сведения скопированы. Вставьте их в сообщение.";
            t[(int)TextKey.HelpCopyFailed] = "Скопировать не удалось. Сделайте снимок экрана.";
            t[(int)TextKey.HelpOpenFailed] = "Не удалось открыть папку. Сверьтесь с инструкцией.";
            t[(int)TextKey.HelpHost] = "Хозяин";
            t[(int)TextKey.HelpGuest] = "Гость";
            t[(int)TextKey.HelpLocal] = "Локальная игра";
            t[(int)TextKey.HelpPlayers] = "Игроков • {0}";
            t[(int)TextKey.HelpGuestCheck] = "Сверьте версию карты с хозяином и войдите снова.";
            t[(int)TextKey.HelpHostCheck] = "Сравните версии карты у всех игроков и снова выберите уровень.";

            t[(int)TextKey.HelpLegacy] = "Установлены две версии FastInit. Новая отключена.";
            t[(int)TextKey.HelpStandalone] = "Исправление выбора сохранений уже входит в FastInit. Ускорение работает.";
            t[(int)TextKey.HelpMoveOld] = "Выйдите из игры. Перенесите на рабочий стол только старый плагин, указанный ниже, и перезапустите игру.";
            t[(int)TextKey.HelpMoveStandalone] = "Выйдите из игры. Перенесите отдельное исправление выбора сохранений на рабочий стол и запустите игру снова.";
            t[(int)TextKey.HelpDuplicates] = "У двух файлов одинаковое имя. Возможны ошибки в рецептах.";
            t[(int)TextKey.HelpUnknownCopy] = "Местоположение второй копии неизвестно.";
            t[(int)TextKey.HelpCheckCopies] = "Проверьте, нет ли двух установок. Если сомневаетесь, ничего не удаляйте и отправьте список автору сборки.";
            t[(int)TextKey.HelpCoreMissing] = "Не найден основной файл common для OC2DIYLevel.";
            t[(int)TextKey.HelpCoreUnreadable] = "Не удалось открыть файл common для OC2DIYLevel.";
            t[(int)TextKey.HelpCoreContent] = "Не хватает части файлов OC2DIYLevel.";
            t[(int)TextKey.HelpRepairCore] = "Выйдите, переустановите полный пакет OC2DIYLevel и перезапустите игру. Сохраните карты и сохранения.";
            t[(int)TextKey.HelpCheckCore] = "Сравните папку OC2DIYLevel с исходным пакетом. Переустановите только при нехватке файлов.";

            t[(int)TextKey.HelpNoSet] = "Папка карты не найдена.";
            t[(int)TextKey.HelpNoInfo] = "Не найден файл со списком уровней набора.";
            t[(int)TextKey.HelpUnpack] = "Проверьте, нет ли лишней вложенной папки. Файлы с именами на info должны лежать прямо в папке карты. Если их нет, распакуйте весь набор заново.";
            t[(int)TextKey.HelpNoScene] = "Не найден файл карты уровня.";
            t[(int)TextKey.HelpRepairMap] = "Выйдите, распакуйте весь набор заново без переименования файлов и перезапустите игру.";
            t[(int)TextKey.HelpNoFile] = "Не найден нужный файл.";
            t[(int)TextKey.HelpRead] = "Не удалось открыть нужный файл.";
            t[(int)TextKey.HelpAccess] = "Нет доступа к файлу или папке.";
            t[(int)TextKey.HelpReadFix] = "Дождитесь окончания копирования и распаковки, затем перезапустите игру. Если не помогло, проверьте папку и версию.";
            t[(int)TextKey.HelpNoData] = "В наборе нет данных этого уровня.";
            t[(int)TextKey.HelpNotListed] = "Этого уровня нет в списке.";
            t[(int)TextKey.HelpRefreshFix] = "В меню «{0}» выберите «{1}» вверху и повторите выбор. Если уровень не появился, проверьте распаковку.";
            t[(int)TextKey.HelpPreparing] = "Выберите карту один раз, когда она появится в списке.";
            t[(int)TextKey.HelpRefreshing] = "Список обновляется. Повторите выбор, когда кнопка станет доступна.";

            t[(int)TextKey.HelpQichiMissing] = "Не найден нужный плагин Qichi.";
            t[(int)TextKey.HelpQichiVersion] = "Установлена несовместимая версия Qichi.";
            t[(int)TextKey.HelpQichiRead] = "Не удалось загрузить фон Qichi.";
            t[(int)TextKey.HelpQichiInstall] = "Установите или включите указанную автором версию QichiRuntime вместе с qichi_assets и перезапустите игру.";
            t[(int)TextKey.HelpSlow] = "Карта загружается слишком долго.";
            t[(int)TextKey.HelpStalled] = "Загрузка карты остановилась.";
            t[(int)TextKey.HelpPending] = "Часть данных ещё загружается.";
            t[(int)TextKey.HelpWaitFix] = "Вернитесь к списку и повторите после загрузки. Если снова зависнет, отправьте снимок экрана разработчику.";
            t[(int)TextKey.HelpNoCommon] = "Не найдены общие файлы карт OC2DIYLevel.";
            t[(int)TextKey.HelpRequired] = "Не найдена часть данных уровня.";
            t[(int)TextKey.HelpMatch] = "Файлы открыты, но данных уровня не хватает.";
            t[(int)TextKey.HelpPacks] = "Сверьте наборы карт и версии плагинов с инструкцией. Если всё совпадает, отправьте сведения автору карты.";
            t[(int)TextKey.HelpWeb] = "Установите OC2DIYLevelRuntimeWLoader только по указанию автора. При сомнениях уточните у него.";
            t[(int)TextKey.HelpRecipes] = "Не хватает рецептов или данных о порядке заказов.";
            t[(int)TextKey.HelpFood] = "Не хватает ингредиентов или этапов готовки.";
            t[(int)TextKey.HelpCounts] = "Нет настроек для некоторых составов игроков.";
            t[(int)TextKey.HelpHorde] = "Не хватает врагов, волн или рецептов орды.";
            t[(int)TextKey.HelpSetup] = "Не удалось прочитать настройки уровня.";
            t[(int)TextKey.HelpOther] = "Попробуйте другой уровень набора. Если ошибка в одном уровне, обратитесь к автору, если в нескольких наборах — к разработчику плагина.";

            t[(int)TextKey.HelpSave] = "Не удалось прочитать уровень при выборе сохранения.";
            t[(int)TextKey.HelpSaveFix] = "Нажмите ОК, дождитесь закрытия окна и повторите выбор. Не удаляйте сохранения. При повторе свяжитесь с автором.";
            t[(int)TextKey.HelpRetry] = "Повторите попытку и проверьте другой уровень набора. Сообщите автору результат и сведения об ошибке.";
            t[(int)TextKey.HelpUnknown] = "Уровень не открылся. Причина пока неизвестна.";

            t[(int)TextKey.HelpInstall] = "Выйдите. Распакуйте каждый набор в отдельную папку внутри levels. Установите указанные версии плагинов по инструкции и перезапустите игру.";
            t[(int)TextKey.HelpStale] = "Используется старый список. После перезапуска проверьте версию карты.";
            t[(int)TextKey.HelpMenu] = "Откройте список уровней заново, чтобы увидеть изменения.";
            t[(int)TextKey.HelpBusy] = "Завершите действие и обновите список в главном меню.";
            t[(int)TextKey.HelpListError] = "Ошибка обновления. Повторите после копирования. Если не помогло, перезапустите игру.";
            t[(int)TextKey.HelpSkipped] = "Эти наборы не попали в список";
            t[(int)TextKey.HelpOptimizing] = "Подготовка файлов карт. Подождите.";
            t[(int)TextKey.HelpRecover] = "Восстановление не подтверждено";
            t[(int)TextKey.HelpPreserve] = "Не удаляйте и не заменяйте карту и её копии. Отправьте сведения разработчику и пока выберите другую карту.";
            t[(int)TextKey.HelpOff] = "FastInit отключён. Можно играть и проверить версии позже.";
            t[(int)TextKey.HelpStartup] = "Перезапустите игру. Если «{0}» не открывается, проверьте установку OC2DIYLevel.";
            t[(int)TextKey.HelpUnavailable] = "Подробности недоступны. Если не удаётся войти, сделайте снимок экрана.";
            t[(int)TextKey.HelpLoading] = "Идёт загрузка. Повторно нажимать не нужно.";
            t[(int)TextKey.HelpNoPreview] = "Можно выбрать без картинки.";
            t[(int)TextKey.HelpRejoin] = "Связь прервана. Войдите в комнату снова.";
            t[(int)TextKey.HelpFeedback] = "При ошибках графики или рецептов отправьте автору название уровня и снимок экрана.";
            return t;
        }

        private static string[] BuildPolish()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "nieznany";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} więcej)";

            t[(int)TextKey.MenuMoreLevels] = "Więcej poziomów";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Więcej poziomów (ładowanie {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Odśwież listę poziomów";
            t[(int)TextKey.DlcDescription] = "Graj w dodatkowe poziomy od społeczności!";

            t[(int)TextKey.HudLevelPreparing] = "DIY przygotowanie poziomu {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "Dołączanie do gospodarza {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "Pliki mapy {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "Pliki mapy {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY sprawdzanie {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY sprawdzanie {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY odświeżanie poziomów";
            t[(int)TextKey.HudLevelsLoading] = "DIY ładowanie poziomów {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "Przygotowywanie map {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Przygotowywanie map {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY buforowanie podglądów {0}/{1}";

            t[(int)TextKey.HelpLevel] = "Nie można otworzyć poziomu";
            t[(int)TextKey.HelpPlugin] = "Poziomy własne są niedostępne";
            t[(int)TextKey.HelpConflict] = "Powielone wtyczki";
            t[(int)TextKey.HelpDuplicate] = "Takie same nazwy plików";
            t[(int)TextKey.HelpList] = "Lista nie została odświeżona";
            t[(int)TextKey.HelpWait] = "Wczytywanie";
            t[(int)TextKey.HelpOpen] = "Otwórz folder";
            t[(int)TextKey.HelpRefresh] = "Odśwież";
            t[(int)TextKey.HelpInstructions] = "Instrukcja";
            t[(int)TextKey.HelpCopied] = "Dane skopiowane. Wklej je, prosząc o pomoc.";
            t[(int)TextKey.HelpCopyFailed] = "Kopiowanie nie powiodło się. Zrób zrzut ekranu.";
            t[(int)TextKey.HelpOpenFailed] = "Nie można otworzyć folderu. Sprawdź instrukcję.";
            t[(int)TextKey.HelpHost] = "Gospodarz";
            t[(int)TextKey.HelpGuest] = "Gość";
            t[(int)TextKey.HelpLocal] = "Gra lokalna";
            t[(int)TextKey.HelpPlayers] = "Gracze • {0}";
            t[(int)TextKey.HelpGuestCheck] = "Porównaj wersję mapy z gospodarzem i dołącz ponownie.";
            t[(int)TextKey.HelpHostCheck] = "Porównajcie wersje mapy i wybierz poziom ponownie.";

            t[(int)TextKey.HelpLegacy] = "Są dwie wersje FastInit. Nowa jest wyłączona.";
            t[(int)TextKey.HelpStandalone] = "FastInit zawiera poprawkę wyboru zapisu. Szybkie wczytywanie nadal działa.";
            t[(int)TextKey.HelpMoveOld] = "Zamknij grę. Przenieś na pulpit tylko wskazaną starą wtyczkę i uruchom grę ponownie.";
            t[(int)TextKey.HelpMoveStandalone] = "Zamknij grę. Przenieś osobną poprawkę wyboru zapisu na pulpit i uruchom grę ponownie.";
            t[(int)TextKey.HelpDuplicates] = "Dwa pliki mają tę samą nazwę. Może to wpływać na przepisy.";
            t[(int)TextKey.HelpUnknownCopy] = "Nie udało się znaleźć drugiej kopii.";
            t[(int)TextKey.HelpCheckCopies] = "Sprawdź, czy pakiet zainstalowano dwa razy. W razie wątpliwości wyślij listę dostawcy przed usunięciem plików.";
            t[(int)TextKey.HelpCoreMissing] = "Nie znaleziono pliku podstawowego common w OC2DIYLevel.";
            t[(int)TextKey.HelpCoreUnreadable] = "Nie można otworzyć pliku common w OC2DIYLevel.";
            t[(int)TextKey.HelpCoreContent] = "Brakuje części pakietu OC2DIYLevel.";
            t[(int)TextKey.HelpRepairCore] = "Zamknij grę, zainstaluj ponownie cały pakiet OC2DIYLevel i uruchom grę. Zachowaj mapy i zapisy.";
            t[(int)TextKey.HelpCheckCore] = "Porównaj folder OC2DIYLevel z oryginalnym pakietem. Zainstaluj ponownie tylko wtedy, gdy brakuje plików.";

            t[(int)TextKey.HelpNoSet] = "Nie znaleziono folderu mapy.";
            t[(int)TextKey.HelpNoInfo] = "Brakuje pliku z listą poziomów.";
            t[(int)TextKey.HelpUnpack] = "Sprawdź, czy nie ma dodatkowego podfolderu. Pliki zaczynające się od info powinny być bezpośrednio w folderze mapy. Jeśli ich brak, wypakuj całość ponownie.";
            t[(int)TextKey.HelpNoScene] = "Nie znaleziono pliku mapy.";
            t[(int)TextKey.HelpRepairMap] = "Zamknij grę, wypakuj cały pakiet ponownie bez zmiany nazw plików i uruchom grę.";
            t[(int)TextKey.HelpNoFile] = "Nie znaleziono potrzebnego pliku.";
            t[(int)TextKey.HelpRead] = "Nie można otworzyć potrzebnego pliku.";
            t[(int)TextKey.HelpAccess] = "Brak dostępu do pliku lub folderu.";
            t[(int)TextKey.HelpReadFix] = "Poczekaj na koniec kopiowania i wypakowywania, potem uruchom grę ponownie. Jeśli to nie pomoże, sprawdź folder i wersję.";
            t[(int)TextKey.HelpNoData] = "Pakiet nie zawiera danych tego poziomu.";
            t[(int)TextKey.HelpNotListed] = "Tego poziomu nie ma na liście.";
            t[(int)TextKey.HelpRefreshFix] = "W „{0}” wybierz u góry „{1}” i spróbuj ponownie. Jeśli brak poziomu, sprawdź, czy wypakowano cały pakiet.";
            t[(int)TextKey.HelpPreparing] = "Wybierz mapę raz, gdy pojawi się na liście.";
            t[(int)TextKey.HelpRefreshing] = "Trwa aktualizacja. Wybierz ponownie, gdy przycisk będzie dostępny.";

            t[(int)TextKey.HelpQichiMissing] = "Nie znaleziono wymaganej wtyczki Qichi.";
            t[(int)TextKey.HelpQichiVersion] = "Zainstalowana wersja Qichi jest niezgodna.";
            t[(int)TextKey.HelpQichiRead] = "Nie udało się wczytać tła Qichi.";
            t[(int)TextKey.HelpQichiInstall] = "Zainstaluj lub włącz wskazaną przez autora wersję QichiRuntime wraz z qichi_assets i uruchom grę ponownie.";
            t[(int)TextKey.HelpSlow] = "Wczytywanie mapy trwało za długo.";
            t[(int)TextKey.HelpStalled] = "Wczytywanie mapy utknęło.";
            t[(int)TextKey.HelpPending] = "Część danych jest nadal wczytywana.";
            t[(int)TextKey.HelpWaitFix] = "Wróć do listy i spróbuj po wczytaniu. Jeśli znów utknie, wyślij zrzut ekranu twórcy wtyczki.";
            t[(int)TextKey.HelpNoCommon] = "Nie znaleziono wspólnych plików map OC2DIYLevel.";
            t[(int)TextKey.HelpRequired] = "Brakuje części danych poziomu.";
            t[(int)TextKey.HelpMatch] = "Pliki otwarto, lecz dane poziomu są niepełne.";
            t[(int)TextKey.HelpPacks] = "Sprawdź wymagane pakiety i wersje wtyczek w opisie mapy. Jeśli są zgodne, wyślij dane autorowi.";
            t[(int)TextKey.HelpWeb] = "Zainstaluj OC2DIYLevelRuntimeWLoader tylko wtedy, gdy wymaga tego autor mapy. W razie wątpliwości zapytaj autora.";
            t[(int)TextKey.HelpRecipes] = "Brakuje przepisów lub kolejności zamówień.";
            t[(int)TextKey.HelpFood] = "Brakuje składników lub etapów gotowania.";
            t[(int)TextKey.HelpCounts] = "Brakuje ustawień dla niektórych liczb graczy.";
            t[(int)TextKey.HelpHorde] = "Brakuje wrogów, fal lub przepisów hordy.";
            t[(int)TextKey.HelpSetup] = "Nie udało się wczytać ustawień poziomu.";
            t[(int)TextKey.HelpOther] = "Sprawdź inny poziom w pakiecie. Jeśli problem dotyczy jednego, napisz do autora. Przy kilku pakietach napisz do twórcy wtyczki.";

            t[(int)TextKey.HelpSave] = "Nie udało się wczytać poziomu przy wyborze zapisu.";
            t[(int)TextKey.HelpSaveFix] = "Naciśnij OK i spróbuj po zamknięciu okna. Nie usuwaj zapisów. Jeśli to nie pomoże, napisz do autora.";
            t[(int)TextKey.HelpRetry] = "Spróbuj ponownie i sprawdź inny poziom z pakietu. Wyślij autorowi wynik i dane.";
            t[(int)TextKey.HelpUnknown] = "Nie udało się otworzyć poziomu. Przyczyna nieznana.";

            t[(int)TextKey.HelpInstall] = "Zamknij grę. Wypakuj każdy pakiet do osobnego folderu w levels. Zainstaluj wskazane wersje wtyczek zgodnie z instrukcją i uruchom grę.";
            t[(int)TextKey.HelpStale] = "Nadal używana jest stara lista. Po ponownym uruchomieniu sprawdź wersję mapy.";
            t[(int)TextKey.HelpMenu] = "Otwórz ponownie listę poziomów, aby zobaczyć zmiany.";
            t[(int)TextKey.HelpBusy] = "Zakończ bieżącą czynność i odśwież z menu głównego.";
            t[(int)TextKey.HelpListError] = "Błąd odświeżania. Spróbuj po kopiowaniu. W razie potrzeby uruchom grę ponownie.";
            t[(int)TextKey.HelpSkipped] = "Tych pakietów nie dodano do listy";
            t[(int)TextKey.HelpOptimizing] = "Przygotowywanie map. Poczekaj.";
            t[(int)TextKey.HelpRecover] = "Nie potwierdzono przywrócenia mapy";
            t[(int)TextKey.HelpPreserve] = "Nie usuwaj ani nie nadpisuj mapy i kopii. Wyślij dane twórcy wtyczki i na razie wybierz inną mapę.";
            t[(int)TextKey.HelpOff] = "FastInit jest wyłączony. Możesz grać i sprawdzić wersje później.";
            t[(int)TextKey.HelpStartup] = "Uruchom grę ponownie. Jeśli „{0}” się nie otwiera, sprawdź instalację OC2DIYLevel.";
            t[(int)TextKey.HelpUnavailable] = "Szczegóły niedostępne. Jeśli nie możesz wejść, zrób zrzut ekranu.";
            t[(int)TextKey.HelpLoading] = "Wczytywanie trwa. Nie naciskaj ponownie.";
            t[(int)TextKey.HelpNoPreview] = "Można wybrać bez podglądu.";
            t[(int)TextKey.HelpRejoin] = "Utracono połączenie. Dołącz do pokoju ponownie.";
            t[(int)TextKey.HelpFeedback] = "Jeśli wystąpiły błędy obrazu lub przepisów, wyślij autorowi nazwę poziomu i zrzut ekranu.";
            return t;
        }

        private static string[] BuildBrazilian()
        {
            string[] t = NewTable();
            t[(int)TextKey.CommonUnknown] = "desconhecido";
            t[(int)TextKey.CommonMoreItemsSuffix] = " (+{0} mais)";

            t[(int)TextKey.MenuMoreLevels] = "Mais fases";
            t[(int)TextKey.MenuMoreLevelsLoading] = "Mais fases (carregando {0}/{1})";
            t[(int)TextKey.MenuReloadLevelSets] = "Recarregar pacotes de fases";
            t[(int)TextKey.DlcDescription] = "Curta fases extras criadas pela comunidade!";

            t[(int)TextKey.HudLevelPreparing] = "DIY preparando fase {0}";
            t[(int)TextKey.HudLevelPreparingClient] = "Entrando na fase do anfitrião {0}";
            t[(int)TextKey.HudSharedAssetsCount] = "Arquivos do mapa {0}/{1}";
            t[(int)TextKey.HudSharedAssetsPercent] = "Arquivos do mapa {0}/{1} {2}%";
            t[(int)TextKey.HudInfoChecking] = "DIY verificando {0}/{1}";
            t[(int)TextKey.HudInfoCheckingFile] = "DIY verificando {0}/{1}: {2}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY atualizando fases";
            t[(int)TextKey.HudLevelsLoading] = "DIY carregando fases {0}/{1}";
            t[(int)TextKey.HudCommonOptimizing] = "Preparando mapas {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Preparando mapas {0}/{1} · {2}";
            t[(int)TextKey.HudPreviewsCaching] = "DIY cache de capas {0}/{1}";

            t[(int)TextKey.HelpLevel] = "Não foi possível abrir a fase";
            t[(int)TextKey.HelpPlugin] = "Fases personalizadas indisponíveis";
            t[(int)TextKey.HelpConflict] = "Plugins duplicados";
            t[(int)TextKey.HelpDuplicate] = "Arquivos com o mesmo nome";
            t[(int)TextKey.HelpList] = "Lista não atualizada";
            t[(int)TextKey.HelpWait] = "Carregando";
            t[(int)TextKey.HelpOpen] = "Abrir pasta";
            t[(int)TextKey.HelpRefresh] = "Atualizar";
            t[(int)TextKey.HelpInstructions] = "Instalação";
            t[(int)TextKey.HelpCopied] = "Dados copiados. Cole para pedir ajuda.";
            t[(int)TextKey.HelpCopyFailed] = "Falha ao copiar. Tire uma captura da tela.";
            t[(int)TextKey.HelpOpenFailed] = "Não foi possível abrir a pasta. Consulte as instruções.";
            t[(int)TextKey.HelpHost] = "Anfitrião";
            t[(int)TextKey.HelpGuest] = "Convidado";
            t[(int)TextKey.HelpLocal] = "Jogo local";
            t[(int)TextKey.HelpPlayers] = "Jogadores • {0}";
            t[(int)TextKey.HelpGuestCheck] = "Confira a versão do mapa com o anfitrião e entre novamente.";
            t[(int)TextKey.HelpHostCheck] = "Comparem as versões do mapa e selecione a fase de novo.";

            t[(int)TextKey.HelpLegacy] = "Há duas versões do FastInit. A nova está desativada.";
            t[(int)TextKey.HelpStandalone] = "O FastInit já inclui a correção da seleção de jogo salvo. A aceleração continua ativa.";
            t[(int)TextKey.HelpMoveOld] = "Feche o jogo. Mova só o plugin antigo indicado para a área de trabalho e reinicie o jogo.";
            t[(int)TextKey.HelpMoveStandalone] = "Feche o jogo. Mova a correção separada da seleção de jogo salvo para a área de trabalho e reinicie.";
            t[(int)TextKey.HelpDuplicates] = "Há dois arquivos com o mesmo nome. Isso pode afetar as receitas.";
            t[(int)TextKey.HelpUnknownCopy] = "Não foi possível localizar a outra cópia.";
            t[(int)TextKey.HelpCheckCopies] = "Verifique se há duas instalações. Na dúvida, envie a lista ao distribuidor antes de apagar qualquer arquivo.";
            t[(int)TextKey.HelpCoreMissing] = "Arquivo básico common do OC2DIYLevel não encontrado.";
            t[(int)TextKey.HelpCoreUnreadable] = "Não foi possível abrir o arquivo common do OC2DIYLevel.";
            t[(int)TextKey.HelpCoreContent] = "O OC2DIYLevel está incompleto.";
            t[(int)TextKey.HelpRepairCore] = "Feche o jogo, reinstale o pacote completo do OC2DIYLevel e reinicie. Mantenha mapas e jogos salvos.";
            t[(int)TextKey.HelpCheckCore] = "Compare a pasta OC2DIYLevel com o pacote original. Reinstale somente se faltarem arquivos.";

            t[(int)TextKey.HelpNoSet] = "Pasta do mapa não encontrada.";
            t[(int)TextKey.HelpNoInfo] = "Arquivo da lista de fases não encontrado.";
            t[(int)TextKey.HelpUnpack] = "Confira se há uma subpasta a mais. Os arquivos que começam com info devem ficar diretamente na pasta do mapa. Se faltarem, extraia tudo outra vez.";
            t[(int)TextKey.HelpNoScene] = "Arquivo do mapa da fase não encontrado.";
            t[(int)TextKey.HelpRepairMap] = "Feche o jogo, extraia o pacote inteiro de novo sem mudar os nomes dos arquivos e reinicie.";
            t[(int)TextKey.HelpNoFile] = "Um arquivo necessário não foi encontrado.";
            t[(int)TextKey.HelpRead] = "Não foi possível abrir um arquivo necessário.";
            t[(int)TextKey.HelpAccess] = "Não foi possível acessar um arquivo ou pasta.";
            t[(int)TextKey.HelpReadFix] = "Espere a cópia e a extração terminarem e reinicie. Se persistir, confira a pasta e a versão.";
            t[(int)TextKey.HelpNoData] = "Faltam dados desta fase no pacote.";
            t[(int)TextKey.HelpNotListed] = "Esta fase não aparece na lista.";
            t[(int)TextKey.HelpRefreshFix] = "Em “{0}”, escolha “{1}” no topo e selecione de novo. Se não aparecer, confira a extração do pacote.";
            t[(int)TextKey.HelpPreparing] = "Selecione o mapa uma vez quando aparecer na lista.";
            t[(int)TextKey.HelpRefreshing] = "Atualizando. Selecione de novo quando o botão estiver disponível.";

            t[(int)TextKey.HelpQichiMissing] = "O plugin Qichi necessário não foi encontrado.";
            t[(int)TextKey.HelpQichiVersion] = "A versão instalada do Qichi é incompatível.";
            t[(int)TextKey.HelpQichiRead] = "Não foi possível carregar o cenário do Qichi.";
            t[(int)TextKey.HelpQichiInstall] = "Instale ou ative a versão indicada do QichiRuntime junto com qichi_assets conforme as instruções e reinicie.";
            t[(int)TextKey.HelpSlow] = "O mapa demorou demais para carregar.";
            t[(int)TextKey.HelpStalled] = "O carregamento do mapa parou de avançar.";
            t[(int)TextKey.HelpPending] = "Parte do conteúdo ainda está carregando.";
            t[(int)TextKey.HelpWaitFix] = "Volte à lista e tente após o carregamento. Se travar de novo, envie uma captura ao desenvolvedor.";
            t[(int)TextKey.HelpNoCommon] = "Os arquivos compartilhados do OC2DIYLevel não foram encontrados.";
            t[(int)TextKey.HelpRequired] = "Falta parte do conteúdo necessário para a fase.";
            t[(int)TextKey.HelpMatch] = "Arquivos abertos, mas faltam dados da fase.";
            t[(int)TextKey.HelpPacks] = "Confira os pacotes e as versões dos plugins nas instruções do mapa. Se estiver tudo certo, envie os dados ao autor.";
            t[(int)TextKey.HelpWeb] = "Instale OC2DIYLevelRuntimeWLoader só se as instruções exigirem. Na dúvida, pergunte ao autor.";
            t[(int)TextKey.HelpRecipes] = "Faltam receitas ou a sequência dos pedidos.";
            t[(int)TextKey.HelpFood] = "Faltam ingredientes ou etapas de preparo.";
            t[(int)TextKey.HelpCounts] = "Faltam ajustes para certas quantidades de jogadores.";
            t[(int)TextKey.HelpHorde] = "Faltam inimigos, ondas ou receitas da horda.";
            t[(int)TextKey.HelpSetup] = "Não foi possível ler as configurações da fase.";
            t[(int)TextKey.HelpOther] = "Teste outra fase do pacote. Se só uma falhar, procure o autor. Se vários pacotes falharem, procure o desenvolvedor do plugin.";

            t[(int)TextKey.HelpSave] = "Falha ao ler a fase na seleção de jogo salvo.";
            t[(int)TextKey.HelpSaveFix] = "Pressione OK e tente após fechar a janela. Não apague jogos salvos. Se persistir, fale com o autor.";
            t[(int)TextKey.HelpRetry] = "Tente de novo e teste outra fase do pacote. Envie os resultados e os dados ao autor.";
            t[(int)TextKey.HelpUnknown] = "Não foi possível abrir a fase. A causa ainda é desconhecida.";

            t[(int)TextKey.HelpInstall] = "Feche o jogo. Extraia cada pacote em uma pasta própria dentro de levels. Instale as versões dos plugins nos locais indicados e reinicie.";
            t[(int)TextKey.HelpStale] = "A lista anterior continua em uso. Reinicie e verifique a versão do mapa.";
            t[(int)TextKey.HelpMenu] = "Abra a lista de fases de novo para ver as mudanças.";
            t[(int)TextKey.HelpBusy] = "Termine a ação e atualize pelo menu principal.";
            t[(int)TextKey.HelpListError] = "Falha ao atualizar. Tente após a cópia. Se necessário, reinicie o jogo.";
            t[(int)TextKey.HelpSkipped] = "Estes pacotes não entraram na lista";
            t[(int)TextKey.HelpOptimizing] = "Preparando mapas. Aguarde.";
            t[(int)TextKey.HelpRecover] = "Restauração não confirmada";
            t[(int)TextKey.HelpPreserve] = "Não apague nem substitua o mapa e as cópias. Envie os dados ao desenvolvedor e escolha outro mapa por enquanto.";
            t[(int)TextKey.HelpOff] = "FastInit desativado. Pode jogar e conferir as versões depois.";
            t[(int)TextKey.HelpStartup] = "Reinicie. Se “{0}” não abrir, confira a instalação do OC2DIYLevel.";
            t[(int)TextKey.HelpUnavailable] = "Detalhes indisponíveis. Se não conseguir entrar, tire uma captura da tela.";
            t[(int)TextKey.HelpLoading] = "Carregando. Não precisa clicar de novo.";
            t[(int)TextKey.HelpNoPreview] = "Pode escolher sem prévia.";
            t[(int)TextKey.HelpRejoin] = "Conexão perdida. Entre na sala de novo.";
            t[(int)TextKey.HelpFeedback] = "Se houver problemas visuais ou nas receitas, envie o nome da fase e uma captura ao autor.";
            return t;
        }
    }
}
