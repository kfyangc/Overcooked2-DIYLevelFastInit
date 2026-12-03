using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace DIYLevelFastInit.ResourceFailures
{
    internal enum PreparationFailureKind
    {
        Unknown,
        MissingCoreFile,
        MissingLevelSetFolder,
        MissingInfoBundle,
        MissingSceneBundle,
        MissingDependencyFile,
        CorruptOrUnreadableBundle,
        MissingBundleAsset,
        CatalogOutOfSync,
        StillPreparing,
        MissingQichiRuntime,
        QichiDependencyFailed,
        UnresolvedReferences,
        SetupConfigFailed
    }

    internal sealed class UnresolvedReferenceReport
    {
        internal readonly Dictionary<string, int> FieldCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        internal readonly List<string> FailedBundles = new List<string>();
        internal readonly List<string> UnloadedBundles = new List<string>();
        internal readonly List<string> MissingCabs = new List<string>();
        internal readonly List<string> LoadedReferencedBundles = new List<string>();
        internal readonly List<string> InstalledSharedBundles = new List<string>();
        internal bool MissingQichiRuntime;
        internal bool WLoaderInstalled;
        internal int DiyCommonCount;
        internal string WaitEndReason;
        internal string SharedStateSummary;

        internal string FormatFieldsForLog()
        {
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, int> pair in FieldCounts)
            {
                if (sb.Length != 0) sb.Append(',');
                sb.Append(pair.Key).Append('=').Append(pair.Value);
            }
            return sb.ToString();
        }

        internal string FormatFields(bool chinese)
        {
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, int> pair in FieldCounts)
            {
                string label = LocalizeFieldName(pair.Key, chinese);
                parts.Add(chinese ? label + "×" + pair.Value : label + " (" + pair.Value + ")");
            }
            return string.Join(chinese ? "、" : ", ", parts.ToArray());
        }

        private static string LocalizeFieldName(string key, bool chinese)
        {
            if (!chinese)
            {
                switch (key)
                {
                    case "recipes": return "recipes";
                    case "includeRecipeMatchLists": return "recipe match lists";
                    case "optionalRecipeMatchListItems": return "optional recipes";
                    case "allIngredients": return "ingredients";
                    case "allCookingSteps": return "cooking steps";
                    case "recipeListSOs": return "phase recipe lists";
                    case "phaseRecipes": return "phase recipes";
                    case "playerConfigs": return "player-count configs";
                    case "scriptedRecipes": return "scripted recipes";
                    case "hordeWaves": return "horde waves";
                    case "hordeEnemies": return "horde enemies";
                    case "hordeRecipes": return "horde recipes";
                    default: return key;
                }
            }
            switch (key)
            {
                case "recipes": return "菜谱";
                case "includeRecipeMatchLists": return "菜谱匹配表";
                case "optionalRecipeMatchListItems": return "可选菜谱";
                case "allIngredients": return "食材";
                case "allCookingSteps": return "烹饪步骤";
                case "recipeListSOs": return "阶段菜谱列表";
                case "phaseRecipes": return "阶段菜谱";
                case "playerConfigs": return "人数配置";
                case "scriptedRecipes": return "固定顺序菜谱";
                case "hordeWaves": return "持久战波次";
                case "hordeEnemies": return "持久战敌人";
                case "hordeRecipes": return "持久战菜谱";
                default: return key;
            }
        }
    }

    /// <summary>Structured player-facing and diagnostic description of a DIY level preparation failure.</summary>
    internal sealed class PreparationFailure
    {
        internal PreparationFailureKind Kind;
        internal string SceneName;
        internal string LevelSetName;
        internal string TargetPath;
        internal string DisplayTarget;
        internal string AssetName;
        internal string TechnicalDetail;
        internal UnresolvedReferenceReport Unresolved;
        internal string LogSummary;

        internal static PreparationFailure MissingCoreFile(string fullPath, string assetName, bool unreadable, string detail)
        {
            string normalized = NormalizePath(fullPath);
            string display = string.IsNullOrEmpty(assetName)
                ? "OC2DIYLevel/common"
                : "OC2DIYLevel/common -> " + assetName;
            string log = unreadable
                ? "core common bundle could not be loaded: \"" + normalized + "\"" + Suffix(detail)
                : string.IsNullOrEmpty(assetName)
                    ? "missing core file: \"" + normalized + "\""
                    : "missing core asset \"" + assetName + "\" in \"" + normalized + "\"";
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.MissingCoreFile,
                SceneName = "__startup_common__",
                TargetPath = normalized,
                DisplayTarget = display,
                AssetName = assetName,
                TechnicalDetail = unreadable ? (string.IsNullOrEmpty(detail) ? "unreadable" : detail) : detail,
                LogSummary = log
            };
        }

        internal static PreparationFailure MissingLevelSetFolder(string scene, string setDir)
        {
            string normalized = NormalizePath(setDir);
            string setName = FolderName(normalized);
            string display = string.IsNullOrEmpty(setName) ? normalized : "levels/" + setName;
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.MissingLevelSetFolder,
                SceneName = scene ?? string.Empty,
                LevelSetName = setName,
                TargetPath = normalized,
                DisplayTarget = display,
                LogSummary = "missing level set folder: \"" + normalized + "\" (scene=" + (scene ?? string.Empty) + ")"
            };
        }

        internal static PreparationFailure MissingInfoBundle(string scene, string setDir)
        {
            string normalized = NormalizePath(setDir);
            string setName = FolderName(normalized);
            string display = string.IsNullOrEmpty(setName) ? normalized + "/info*" : "levels/" + setName + "/info*";
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.MissingInfoBundle,
                SceneName = scene ?? string.Empty,
                LevelSetName = setName,
                TargetPath = normalized,
                DisplayTarget = display,
                LogSummary = "missing info bundle (info*) in \"" + normalized + "\" (scene=" + (scene ?? string.Empty) + ")"
            };
        }

        internal static PreparationFailure MissingSceneBundle(string scene, string setDir, string scenePath)
        {
            string normalized = NormalizePath(scenePath);
            string setName = FolderName(setDir);
            string display = string.IsNullOrEmpty(setName)
                ? normalized
                : "levels/" + setName + "/" + (scene ?? string.Empty);
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.MissingSceneBundle,
                SceneName = scene ?? string.Empty,
                LevelSetName = setName,
                TargetPath = normalized,
                DisplayTarget = display,
                LogSummary = "missing level scene file: \"" + normalized + "\" (set=" + setName + ", scene=" + (scene ?? string.Empty) + ")"
            };
        }

        internal static PreparationFailure MissingDependencyFile(string scene, string filePath)
        {
            string normalized = NormalizePath(filePath);
            string display = ShortenBundlePath(normalized);
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.MissingDependencyFile,
                SceneName = scene ?? string.Empty,
                LevelSetName = ParentFolderName(normalized),
                TargetPath = normalized,
                DisplayTarget = display,
                LogSummary = "missing dependency bundle file: \"" + normalized + "\" (scene=" + (scene ?? string.Empty) + ")"
            };
        }

        internal static PreparationFailure CorruptOrUnreadableBundle(string scene, string filePath, string detail)
        {
            string normalized = NormalizePath(filePath);
            string display = ShortenBundlePath(normalized);
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.CorruptOrUnreadableBundle,
                SceneName = scene ?? string.Empty,
                LevelSetName = ParentFolderName(normalized),
                TargetPath = normalized,
                DisplayTarget = display,
                TechnicalDetail = detail ?? string.Empty,
                LogSummary = "could not load bundle \"" + normalized + "\"" + Suffix(detail)
            };
        }

        internal static PreparationFailure MissingBundleAsset(string scene, string setDir, string bundlePath, string assetName)
        {
            string normalized = NormalizePath(bundlePath);
            string setName = string.IsNullOrEmpty(setDir) ? ParentFolderName(normalized) : FolderName(setDir);
            string display = ShortenBundlePath(normalized);
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.MissingBundleAsset,
                SceneName = scene ?? string.Empty,
                LevelSetName = setName,
                TargetPath = normalized,
                DisplayTarget = display,
                AssetName = assetName ?? string.Empty,
                LogSummary = "missing asset \"" + (assetName ?? string.Empty) + "\" in bundle \"" + normalized + "\" (scene=" + (scene ?? string.Empty) + ")"
            };
        }

        internal static PreparationFailure CatalogOutOfSync(string scene, string detail)
        {
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.CatalogOutOfSync,
                SceneName = scene ?? string.Empty,
                TechnicalDetail = detail ?? string.Empty,
                LogSummary = "level not in current catalog/directory: " + (scene ?? string.Empty) + Suffix(detail)
            };
        }

        internal static PreparationFailure StillPreparing(string scene, bool refreshing)
        {
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.StillPreparing,
                SceneName = scene ?? string.Empty,
                TechnicalDetail = refreshing ? "refreshing" : "preparing",
                LogSummary = refreshing
                    ? "DIY catalog refresh is in progress; retry after it completes"
                    : "DIY info bundles are being prepared; wait for startup to finish"
            };
        }

        internal static PreparationFailure MissingQichiRuntime(string scene)
        {
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.MissingQichiRuntime,
                SceneName = scene ?? string.Empty,
                DisplayTarget = "QichiRuntime / qichi_assets",
                LogSummary = "missing QichiRuntime plugin (qichi_assets required for scene=" + (scene ?? string.Empty) + ")"
            };
        }

        internal static PreparationFailure QichiDependencyFailed(string scene, string detail)
        {
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.QichiDependencyFailed,
                SceneName = scene ?? string.Empty,
                DisplayTarget = "qichi_assets",
                TechnicalDetail = detail ?? string.Empty,
                LogSummary = "Qichi dependency failed (qichi_assets)" + Suffix(detail)
            };
        }

        internal static PreparationFailure UnresolvedReferences(string scene, string setDir, UnresolvedReferenceReport report)
        {
            string setName = FolderName(setDir);
            StringBuilder log = new StringBuilder();
            log.Append("unresolved level references: ").Append(scene ?? string.Empty);
            if (!string.IsNullOrEmpty(setName)) log.Append(" [set=").Append(setName).Append(']');
            log.Append(" (fields: ").Append(report.FormatFieldsForLog());
            if (report.FailedBundles.Count > 0)
                log.Append("; failedBundles=").Append(string.Join(",", report.FailedBundles.ToArray()));
            if (report.UnloadedBundles.Count > 0)
                log.Append("; unloadedBundles=").Append(string.Join(",", report.UnloadedBundles.ToArray()));
            if (report.MissingQichiRuntime)
                log.Append("; missingQichiRuntime=true");
            if (report.MissingCabs.Count > 0)
                log.Append("; missingCABs=").Append(string.Join(",", report.MissingCabs.ToArray()));
            if (report.LoadedReferencedBundles.Count > 0)
                log.Append("; loadedReferencedBundles=").Append(string.Join(",", report.LoadedReferencedBundles.ToArray()));
            log.Append("; wloaderInstalled=").Append(report.WLoaderInstalled);
            log.Append("; diyCommonCount=").Append(report.DiyCommonCount);
            if (!string.IsNullOrEmpty(report.WaitEndReason))
                log.Append("; waitEnd=").Append(report.WaitEndReason);
            if (!string.IsNullOrEmpty(report.SharedStateSummary))
                log.Append("; shared=").Append(report.SharedStateSummary);
            log.Append(')');

            return new PreparationFailure
            {
                Kind = PreparationFailureKind.UnresolvedReferences,
                SceneName = scene ?? string.Empty,
                LevelSetName = setName,
                TargetPath = NormalizePath(setDir),
                Unresolved = report,
                LogSummary = log.ToString()
            };
        }

        internal static PreparationFailure SetupConfigFailed(string scene, string setDir, string failedBundle, string failedAsset, string detail)
        {
            string setName = FolderName(setDir);
            StringBuilder log = new StringBuilder();
            log.Append("level config setup failed: ").Append(scene ?? string.Empty);
            if (!string.IsNullOrEmpty(failedBundle)) log.Append(" bundle=").Append(failedBundle);
            if (!string.IsNullOrEmpty(failedAsset)) log.Append(" asset=").Append(failedAsset);
            if (!string.IsNullOrEmpty(detail)) log.Append(" detail=").Append(detail);
            return new PreparationFailure
            {
                Kind = PreparationFailureKind.SetupConfigFailed,
                SceneName = scene ?? string.Empty,
                LevelSetName = setName,
                DisplayTarget = failedBundle,
                AssetName = failedAsset,
                TechnicalDetail = detail ?? string.Empty,
                LogSummary = log.ToString()
            };
        }

        internal string FormatTitle(bool chinese)
        {
            if (Kind == PreparationFailureKind.MissingCoreFile)
                return chinese ? "DIYLevel 核心文件缺失" : "Missing DIYLevel Core File";
            return chinese ? "资源加载失败" : "Resource Load Failed";
        }

        internal string FormatMessage(bool chinese)
        {
            string scene = string.IsNullOrEmpty(SceneName) ? (chinese ? "未知" : "unknown") : SceneName;
            string setSuffix = string.IsNullOrEmpty(LevelSetName)
                ? string.Empty
                : (chinese ? "（关卡集：" + LevelSetName + "）" : " (set: " + LevelSetName + ")");
            string cnSpace = string.IsNullOrEmpty(setSuffix) ? " " : string.Empty;

            switch (Kind)
            {
                case PreparationFailureKind.MissingCoreFile:
                {
                    bool unreadable = string.IsNullOrEmpty(AssetName) && !string.IsNullOrEmpty(TechnicalDetail);
                    if (chinese)
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine(unreadable
                            ? "DIYLevel 核心资源包损坏或无法读取，自定义关卡无法启用。"
                            : "DIYLevel 核心资源缺失，自定义关卡无法启用。");
                        sb.Append(unreadable ? "问题文件：" : "缺少内容：").AppendLine(DisplayTarget);
                        if (!string.IsNullOrEmpty(TargetPath))
                            sb.Append("完整路径：").AppendLine(TargetPath);
                        sb.Append("请重新完整安装 OC2DIYLevel 插件后重启游戏。");
                        return sb.ToString();
                    }
                    else
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine(unreadable
                            ? "Core DIYLevel bundle could not be loaded; custom levels cannot be enabled."
                            : "Core DIYLevel resource is missing; custom levels cannot be enabled.");
                        sb.Append(unreadable ? "Bundle: " : "Missing: ").AppendLine(DisplayTarget);
                        if (!string.IsNullOrEmpty(TargetPath))
                            sb.Append("Path: ").AppendLine(TargetPath);
                        sb.Append("Reinstall OC2DIYLevel completely and restart the game.");
                        return sb.ToString();
                    }
                }

                case PreparationFailureKind.MissingLevelSetFolder:
                    return chinese
                        ? "自定义关卡 \"" + scene + "\"" + setSuffix + cnSpace + "资源准备失败，已停止加载。\n"
                          + "缺少关卡集目录：" + DisplayTarget + "\n"
                          + "完整路径：" + TargetPath + "\n"
                          + "请点击「刷新关卡列表」，或重新安装该关卡集。"
                        : "Preparing custom level \"" + scene + "\"" + setSuffix + " failed; loading was stopped.\n"
                          + "Missing level set folder: " + DisplayTarget + "\n"
                          + "Path: " + TargetPath + "\n"
                          + "Refresh the level list or reinstall this level set.";

                case PreparationFailureKind.MissingInfoBundle:
                    return chinese
                        ? "自定义关卡 \"" + scene + "\"" + setSuffix + cnSpace + "资源准备失败，已停止加载。\n"
                          + "缺少关卡集信息文件（info*）：" + DisplayTarget + "\n"
                          + "所在目录：" + TargetPath + "\n"
                          + "请检查地图包是否完整解压，或重新安装该关卡集。"
                        : "Preparing custom level \"" + scene + "\"" + setSuffix + " failed; loading was stopped.\n"
                          + "Missing level set info file (info*): " + DisplayTarget + "\n"
                          + "Folder: " + TargetPath + "\n"
                          + "Check that the level pack was extracted completely, or reinstall it.";

                case PreparationFailureKind.MissingSceneBundle:
                    return chinese
                        ? "自定义关卡 \"" + scene + "\"" + setSuffix + cnSpace + "资源准备失败，已停止加载。\n"
                          + "缺少关卡场景文件：" + DisplayTarget + "\n"
                          + "完整路径：" + TargetPath + "\n"
                          + "请重新安装该关卡集，并确认场景文件未被删除或改名。"
                        : "Preparing custom level \"" + scene + "\"" + setSuffix + " failed; loading was stopped.\n"
                          + "Missing level scene file: " + DisplayTarget + "\n"
                          + "Path: " + TargetPath + "\n"
                          + "Reinstall this level set and verify the scene file was not deleted or renamed.";

                case PreparationFailureKind.MissingDependencyFile:
                    return chinese
                        ? "自定义关卡 \"" + scene + "\"" + setSuffix + cnSpace + "资源准备失败，已停止加载。\n"
                          + "缺少依赖资源包文件：" + DisplayTarget + "\n"
                          + "完整路径：" + TargetPath + "\n"
                          + "请重新安装对应的关卡集或前置资源包。"
                        : "Preparing custom level \"" + scene + "\"" + setSuffix + " failed; loading was stopped.\n"
                          + "Missing dependency bundle file: " + DisplayTarget + "\n"
                          + "Path: " + TargetPath + "\n"
                          + "Reinstall the required level set or prerequisite bundle.";

                case PreparationFailureKind.CorruptOrUnreadableBundle:
                {
                    string reason = string.IsNullOrEmpty(TechnicalDetail)
                        ? string.Empty
                        : (chinese ? "（" + TechnicalDetail + "）" : " (" + TechnicalDetail + ")");
                    return chinese
                        ? "自定义关卡 \"" + scene + "\"" + setSuffix + cnSpace + "资源准备失败，已停止加载。\n"
                          + "无法读取资源包文件：" + DisplayTarget + "\n"
                          + "原因：文件可能损坏、不完整或被占用" + reason + "。\n"
                          + "请重新下载并安装该地图包（完整路径见 BepInEx 日志）。"
                        : "Preparing custom level \"" + scene + "\"" + setSuffix + " failed; loading was stopped.\n"
                          + "Could not read bundle file: " + DisplayTarget + "\n"
                          + "Reason: file may be corrupted, incomplete, or locked" + reason + ".\n"
                          + "Re-download and reinstall this level pack (see BepInEx log for full path).";
                }

                case PreparationFailureKind.MissingBundleAsset:
                    return chinese
                        ? "自定义关卡 \"" + scene + "\"" + setSuffix + cnSpace + "资源准备失败，已停止加载。\n"
                          + "资源包内缺少关卡配置：" + DisplayTarget + " -> " + AssetName + "\n"
                          + "请点击「刷新关卡列表」；若仍失败，请重新安装该关卡集。"
                        : "Preparing custom level \"" + scene + "\"" + setSuffix + " failed; loading was stopped.\n"
                          + "Missing level data in bundle: " + DisplayTarget + " -> " + AssetName + "\n"
                          + "Refresh the level list, or reinstall this level set if it persists.";

                case PreparationFailureKind.CatalogOutOfSync:
                    return chinese
                        ? "自定义关卡 \"" + scene + "\" 不在当前关卡目录中，已停止加载。\n"
                          + "请点击「刷新关卡列表」或等待启动扫描完成后重试。"
                        : "Custom level \"" + scene + "\" is not in the current level catalog; loading was stopped.\n"
                          + "Refresh the level list or wait for startup scanning to finish, then try again.";

                case PreparationFailureKind.StillPreparing:
                {
                    bool refreshing = string.Equals(TechnicalDetail, "refreshing", StringComparison.OrdinalIgnoreCase);
                    return chinese
                        ? "自定义关卡 \"" + scene + "\" 暂时无法进入："
                          + (refreshing ? "关卡列表正在刷新中" : "关卡资源包正在初始化优化中") + "。\n"
                          + "请等待右上角进度完成后再重新选择关卡。"
                        : "Custom level \"" + scene + "\" is not ready yet: "
                          + (refreshing ? "catalog refresh is in progress" : "level bundles are still preparing") + ".\n"
                          + "Wait for the corner progress indicator to finish and try again.";
                }

                case PreparationFailureKind.MissingQichiRuntime:
                    return chinese
                        ? "自定义关卡 \"" + scene + "\" 资源准备失败，已停止加载。\n"
                          + "缺少前置运行库：七池地图运行库（QichiRuntime / qichi_assets）\n"
                          + "请按地图说明安装 QichiRuntime 插件后重启游戏。"
                        : "Preparing custom level \"" + scene + "\" failed; loading was stopped.\n"
                          + "Missing prerequisite runtime: QichiRuntime (qichi_assets)\n"
                          + "Install the QichiRuntime plugin required by this map and restart the game.";

                case PreparationFailureKind.QichiDependencyFailed:
                    return chinese
                        ? "自定义关卡 \"" + scene + "\" 资源准备失败，已停止加载。\n"
                          + "七池运行库前置资源（qichi_assets）加载失败。\n"
                          + (string.IsNullOrEmpty(TechnicalDetail) ? string.Empty : "详情：" + TechnicalDetail + "\n")
                          + "请检查 QichiRuntime 版本与 qichi_assets 文件是否完整后重启游戏。"
                        : "Preparing custom level \"" + scene + "\" failed; loading was stopped.\n"
                          + "Failed to load Qichi prerequisite bundle (qichi_assets).\n"
                          + (string.IsNullOrEmpty(TechnicalDetail) ? string.Empty : "Detail: " + TechnicalDetail + "\n")
                          + "Verify your QichiRuntime version and qichi_assets file, then restart.";

                case PreparationFailureKind.UnresolvedReferences:
                    return FormatUnresolvedMessage(scene, setSuffix, chinese);

                case PreparationFailureKind.SetupConfigFailed:
                    return FormatSetupConfigFailedMessage(scene, setSuffix, chinese);

                default:
                    return ModLocalization.PreparationMessage(scene, TechnicalDetail ?? LogSummary);
            }
        }

        private string FormatUnresolvedMessage(string scene, string setSuffix, bool chinese)
        {
            UnresolvedReferenceReport report = Unresolved;
            StringBuilder sb = new StringBuilder();
            if (chinese)
            {
                string cnSpace = string.IsNullOrEmpty(setSuffix) ? " " : string.Empty;
                sb.Append("自定义关卡 \"").Append(scene).Append('"').Append(setSuffix).Append(cnSpace).AppendLine("缺少前置资源，已停止加载。");
                if (report != null && report.FieldCounts.Count > 0)
                    sb.Append("缺失配置项：").AppendLine(report.FormatFields(true));
                if (report != null)
                {
                    bool namedCause = false;
                    if (report.MissingQichiRuntime)
                    {
                        sb.AppendLine("缺少前置运行库：七池地图运行库（QichiRuntime / qichi_assets）。");
                        namedCause = true;
                    }
                    if (report.FailedBundles.Count > 0)
                    {
                        sb.Append("加载失败的共享包：").Append(JoinLimited(report.FailedBundles, 6, true))
                          .AppendLine("（文件可能损坏，请重新安装）。");
                        namedCause = true;
                    }
                    if (report.UnloadedBundles.Count > 0)
                    {
                        string waitHint = report.WaitEndReason == "timeout" ? "等待超时"
                            : report.WaitEndReason == "stall" ? "加载停滞"
                            : "未完成加载";
                        sb.Append("未加载完成的依赖包：").Append(JoinLimited(report.UnloadedBundles, 6, true))
                          .Append("（").Append(waitHint).AppendLine("）。");
                        namedCause = true;
                    }
                    if (report.DiyCommonCount == 0)
                    {
                        sb.AppendLine("未检测到 OC2DIYLevel 共享包（common01 等），请检查 OC2DIYLevel 是否完整安装。");
                        namedCause = true;
                    }
                    if (report.MissingCabs.Count > 0)
                    {
                        sb.Append("有 ").Append(report.MissingCabs.Count).Append(" 个外部资源依赖未在已安装包中找到（")
                          .Append(FormatShortCabs(report.MissingCabs, 2, true)).AppendLine("）。");
                        if (!report.WLoaderInstalled)
                            sb.Append("未检测到 WLoader 共享包（commonW*）：若为 Web 编辑器导出关卡，请安装 OC2DIYLevelRuntimeWLoader；否则请安装所需前置地图包或专用运行库。");
                        else
                            sb.Append("当前已安装共享包：").Append(JoinLimited(report.InstalledSharedBundles, 8, true))
                              .Append("。可能缺少新版 WLoader 共享包、其他前置关卡集或地图专用运行库（完整 CAB 列表见 BepInEx 日志）。");
                        namedCause = true;
                    }
                    if (!namedCause)
                    {
                        if (report.LoadedReferencedBundles.Count > 0)
                        {
                            sb.Append("本关引用的共享包（").Append(JoinLimited(report.LoadedReferencedBundles, 6, true))
                              .Append("）已加载，但缺少对应资源项。通常是共享依赖包或 OC2DIYLevel 版本过旧/不匹配，或存在旧版重复文件覆盖（详见 BepInEx 日志）。");
                        }
                        else
                        {
                            sb.Append("无法解析关卡引用的外部资源，请检查是否缺少前置依赖包或版本不匹配（详见 BepInEx 日志）。");
                        }
                    }
                }
                return sb.ToString().TrimEnd('\r', '\n');
            }
            else
            {
                sb.Append("Custom level \"").Append(scene).Append('"').Append(setSuffix).AppendLine(" is missing prerequisite resources; loading was stopped.");
                if (report != null && report.FieldCounts.Count > 0)
                    sb.Append("Unresolved fields: ").AppendLine(report.FormatFields(false));
                if (report != null)
                {
                    bool namedCause = false;
                    if (report.MissingQichiRuntime)
                    {
                        sb.AppendLine("Missing prerequisite runtime: QichiRuntime (qichi_assets).");
                        namedCause = true;
                    }
                    if (report.FailedBundles.Count > 0)
                    {
                        sb.Append("Shared bundle(s) failed to load: ").Append(JoinLimited(report.FailedBundles, 6, false))
                          .AppendLine(" (file may be corrupted; reinstall).");
                        namedCause = true;
                    }
                    if (report.UnloadedBundles.Count > 0)
                    {
                        string waitHint = report.WaitEndReason == "timeout" ? "timed out"
                            : report.WaitEndReason == "stall" ? "stalled"
                            : "not resident";
                        sb.Append("Dependency bundle(s) not loaded: ").Append(JoinLimited(report.UnloadedBundles, 6, false))
                          .Append(" (").Append(waitHint).AppendLine(").");
                        namedCause = true;
                    }
                    if (report.DiyCommonCount == 0)
                    {
                        sb.AppendLine("No OC2DIYLevel shared packs (common01, etc.) found; check your OC2DIYLevel installation.");
                        namedCause = true;
                    }
                    if (report.MissingCabs.Count > 0)
                    {
                        sb.Append(report.MissingCabs.Count).Append(" external CAB reference(s) not found in installed packs (")
                          .Append(FormatShortCabs(report.MissingCabs, 2, false)).AppendLine(").");
                        if (!report.WLoaderInstalled)
                            sb.Append("WLoader shared packs (commonW*) were not detected: install OC2DIYLevelRuntimeWLoader for web-exported levels, or install the missing prerequisite pack/runtime.");
                        else
                            sb.Append("Installed shared packs: ").Append(JoinLimited(report.InstalledSharedBundles, 8, false))
                              .Append(". You may be missing newer WLoader packs, another level set, or a map-specific runtime (see BepInEx log for full CAB list).");
                        namedCause = true;
                    }
                    if (!namedCause)
                    {
                        if (report.LoadedReferencedBundles.Count > 0)
                        {
                            sb.Append("Referenced shared bundle(s) (").Append(JoinLimited(report.LoadedReferencedBundles, 6, false))
                              .Append(") are loaded, but required assets inside them are missing. Update/reinstall your dependency packs or OC2DIYLevel and check for stale duplicate files (see BepInEx log).");
                        }
                        else
                        {
                            sb.Append("Could not resolve external level references. Check for missing or outdated prerequisite packs (see BepInEx log).");
                        }
                    }
                }
                return sb.ToString().TrimEnd('\r', '\n');
            }
        }

        private string FormatSetupConfigFailedMessage(string scene, string setSuffix, bool chinese)
        {
            StringBuilder sb = new StringBuilder();
            if (chinese)
            {
                string cnSpace = string.IsNullOrEmpty(setSuffix) ? " " : string.Empty;
                sb.Append("自定义关卡 \"").Append(scene).Append('"').Append(setSuffix).Append(cnSpace).AppendLine("生成配置失败，已停止加载。");
                if (!string.IsNullOrEmpty(DisplayTarget))
                    sb.Append("涉及资源包：").AppendLine(DisplayTarget);
                if (!string.IsNullOrEmpty(AssetName))
                    sb.Append("涉及资源：").AppendLine(AssetName);
                if (!string.IsNullOrEmpty(TechnicalDetail))
                    sb.Append("原因：").AppendLine(TechnicalDetail);
                sb.Append("请检查前置依赖包、DLC 资源或地图冲突（详见 BepInEx 日志）。");
                return sb.ToString();
            }
            sb.Append("Building config for custom level \"").Append(scene).Append('"').Append(setSuffix).AppendLine(" failed; loading was stopped.");
            if (!string.IsNullOrEmpty(DisplayTarget))
                sb.Append("Bundle: ").AppendLine(DisplayTarget);
            if (!string.IsNullOrEmpty(AssetName))
                sb.Append("Asset: ").AppendLine(AssetName);
            if (!string.IsNullOrEmpty(TechnicalDetail))
                sb.Append("Reason: ").AppendLine(TechnicalDetail);
            sb.Append("Check prerequisite packs, DLC assets, or map conflicts (see BepInEx log).");
            return sb.ToString();
        }

        internal static string ShortenBundlePath(string path)
        {
            string normalized = NormalizePath(path);
            if (string.IsNullOrEmpty(normalized)) return string.Empty;
            int marker = normalized.IndexOf("/levels/", StringComparison.OrdinalIgnoreCase);
            if (marker >= 0) return normalized.Substring(marker + 1);
            int pluginMarker = normalized.IndexOf("/OC2DIYLevel/", StringComparison.OrdinalIgnoreCase);
            if (pluginMarker >= 0) return normalized.Substring(pluginMarker + 1);
            return normalized;
        }

        internal static string NormalizePath(string path)
        {
            return string.IsNullOrEmpty(path) ? string.Empty : path.Replace('\\', '/');
        }

        private static string FolderName(string dir)
        {
            string normalized = NormalizePath(dir).TrimEnd('/');
            if (string.IsNullOrEmpty(normalized)) return string.Empty;
            int slash = normalized.LastIndexOf('/');
            return slash < 0 ? normalized : normalized.Substring(slash + 1);
        }

        private static string ParentFolderName(string filePath)
        {
            string normalized = NormalizePath(filePath);
            int slash = normalized.LastIndexOf('/');
            if (slash <= 0) return string.Empty;
            return FolderName(normalized.Substring(0, slash));
        }

        private static string JoinLimited(List<string> items, int maxShown, bool chinese)
        {
            if (items == null || items.Count == 0) return chinese ? "无" : "none";
            int count = Math.Min(items.Count, maxShown);
            string[] head = new string[count];
            for (int i = 0; i < count; i++) head[i] = items[i];
            string joined = string.Join(chinese ? "、" : ", ", head);
            if (items.Count > count)
                joined += chinese ? " 等 " + items.Count + " 个" : " (+" + (items.Count - count) + " more)";
            return joined;
        }

        private static string FormatShortCabs(List<string> cabs, int maxShown, bool chinese)
        {
            int count = Math.Min(cabs.Count, maxShown);
            string[] head = new string[count];
            for (int i = 0; i < count; i++)
            {
                string cab = cabs[i] ?? string.Empty;
                head[i] = cab.Length > 14 ? cab.Substring(0, 12) + "..." : cab;
            }
            string joined = string.Join(chinese ? "、" : ", ", head);
            if (cabs.Count > count)
                joined += chinese ? " 等" : ", ...";
            return joined;
        }

        private static string Suffix(string detail)
        {
            return string.IsNullOrEmpty(detail) ? string.Empty : " (" + detail + ")";
        }
    }

    internal sealed class PreparationFailureException : IOException
    {
        internal readonly PreparationFailure Failure;

        internal PreparationFailureException(PreparationFailure failure, Exception inner = null)
            : base(failure == null ? "DIY level preparation failed" : failure.LogSummary, inner)
        {
            Failure = failure;
        }
    }
}
