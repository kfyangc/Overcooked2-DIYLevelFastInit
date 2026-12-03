using System;

namespace DIYLevelFastInit.ResourceFailures
{
    // Complete set of player-visible strings for CN/EN failure dialogs.
    internal sealed class LocalizedText
    {
        internal string Title;
        internal string Header;
        internal string LevelSetPattern; // {0} set directory, {1} level-set path
        internal string LevelPattern;    // {0} level name, {1} level path
        internal string MissingBundleLabel;
        internal string ResourceLabel;
        internal string TemplateLabel;
        internal string ErrorLine;
        internal string UnknownResource;
        internal string UnknownBundle;
        internal string NullReferencePattern;   // {0} caller
        internal string NullReferenceNoCaller;
        internal string UnknownLevel;
        internal string UnknownSet;
        internal string InitFallbackLevel;
        internal string PreparationTitle;
        internal string PreparationMessagePattern; // {0} scene, {1} classified detail line
        internal string PreparationMissingFile;
        internal string PreparationMissingFolder;
        internal string PreparationError;
    }

    // Player-visible text only. Diagnostic log lines stay stable and are not localized.
    //
    // Language rule: Chinese when the game language is Chinese or ChineseTraditional,
    // English for all other game languages. Resolved dynamically from Localization.GetLanguage()
    // so early startup calls or in-game language changes never leave stale text cached.
    internal static class ModLocalization
    {
        private static readonly LocalizedText English = new LocalizedText
        {
            Title = "DIYLevel Resource Load Failed",
            Header = "A required DIYLevel resource could not be loaded or used. Check prerequisites and map conflicts.",
            LevelSetPattern = "Level set: {0} ({1})",
            LevelPattern = ", level: {0} ({1})",
            MissingBundleLabel = "Missing/unloaded bundle: ",
            ResourceLabel = "Resource: ",
            TemplateLabel = "Template: ",
            ErrorLine = "Error: {0}",
            UnknownResource = "unknown resource",
            UnknownBundle = "unknown bundle",
            NullReferencePattern = "prerequisite resource reference is null (caller {0}; asset path unavailable)",
            NullReferenceNoCaller = "prerequisite resource reference is null (asset path unavailable)",
            UnknownLevel = "unknown",
            UnknownSet = "unknown",
            InitFallbackLevel = "DIYLevel Initialization",
            PreparationTitle = "Resource Load Failed",
            PreparationMessagePattern = "Preparing custom level \"{0}\" failed; loading was stopped.\n{1}",
            PreparationMissingFile = "Missing file: ",
            PreparationMissingFolder = "Missing folder: ",
            PreparationError = "Error: "
        };

        private static readonly LocalizedText Chinese = new LocalizedText
        {
            Title = "DIYLevel 资源读取失败",
            Header = "必需的 DIYLevel 资源加载或使用失败，请检查前置依赖包、DLC 资源或地图冲突。",
            LevelSetPattern = "所属关卡集：{0}（{1}）",
            LevelPattern = "，关卡：{0}（{1}）",
            MissingBundleLabel = "缺失或未加载的资源包：",
            ResourceLabel = "缺失资源：",
            TemplateLabel = "配置模板：",
            ErrorLine = "错误原因：{0}",
            UnknownResource = "未知资源",
            UnknownBundle = "未知资源包",
            NullReferencePattern = "前置资源引用为空（调用方 {0}，无法解析具体资源路径）",
            NullReferenceNoCaller = "前置资源引用为空（无法解析具体资源路径）",
            UnknownLevel = "未知",
            UnknownSet = "未知",
            InitFallbackLevel = "DIYLevel 初始化",
            PreparationTitle = "资源加载失败",
            PreparationMessagePattern = "自定义关卡 \"{0}\" 资源准备失败，已停止加载。\n{1}",
            PreparationMissingFile = "缺少文件：",
            PreparationMissingFolder = "缺少目录：",
            PreparationError = "错误原因："
        };

        // Optional override for isolated offline tests.
        internal static SupportedLanguages? LanguageOverride { get; set; }

        internal static bool IsChinese()
        {
            SupportedLanguages language = GetLanguageSafe();
            return language == SupportedLanguages.Chinese || language == SupportedLanguages.ChineseTraditional;
        }

        internal static LocalizedText Current
        {
            get { return For(GetLanguageSafe()); }
        }

        // Kept for compatibility with tests and callers; Current resolves dynamically.
        internal static void Invalidate()
        {
        }

        // Chinese (Simplified/Traditional) uses Chinese; all other game languages use English.
        internal static LocalizedText For(SupportedLanguages language)
        {
            if (language == SupportedLanguages.Chinese || language == SupportedLanguages.ChineseTraditional)
                return Chinese;
            return English;
        }

        private static SupportedLanguages GetLanguageSafe()
        {
            if (LanguageOverride.HasValue) return LanguageOverride.Value;
            try { return Localization.GetLanguage(); }
            catch { return SupportedLanguages.English; }
        }

        // Fallback formatter when a preparation error arrives as raw log text instead of a
        // structured PreparationFailure. Unwraps TargetInvocationException and translates
        // common file/resource exceptions into clear CN/EN text.
        internal static string PreparationMessage(string scene, string reason)
        {
            bool chinese = IsChinese();
            LocalizedText text = chinese ? Chinese : English;
            string safe = UnwrapReasonText(reason ?? string.Empty);
            string detail;

            if (safe.IndexOf("FileNotFoundException", StringComparison.Ordinal) >= 0
                || safe.IndexOf("IsolatedStorageException", StringComparison.Ordinal) >= 0)
            {
                string quoted = ExtractQuotedPath(safe);
                if (!string.IsNullOrEmpty(quoted))
                    detail = text.PreparationMissingFile + PreparationFailure.ShortenBundlePath(quoted)
                        + (chinese ? "\n完整路径：" : "\nPath: ") + PreparationFailure.NormalizePath(quoted);
                else if (safe.IndexOf("Missing info bundle", StringComparison.OrdinalIgnoreCase) >= 0)
                    detail = chinese
                        ? "缺少关卡集信息文件（info*），请检查该关卡集目录是否完整。"
                        : "Missing level set info bundle (info*); check the level set folder.";
                else
                    detail = text.PreparationMissingFile + safe;
            }
            else if (safe.IndexOf("DirectoryNotFoundException", StringComparison.Ordinal) >= 0)
            {
                string quoted = ExtractQuotedPath(safe);
                detail = text.PreparationMissingFolder + (!string.IsNullOrEmpty(quoted)
                    ? PreparationFailure.NormalizePath(quoted)
                    : safe);
            }
            else if (safe.IndexOf("unresolved level references", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                detail = chinese
                    ? "关卡引用的前置资源未能解析（可能缺少共享依赖包 common*/commonW*、前置关卡集或版本不匹配，详见 BepInEx 日志）。\n详情：" + StripExceptionPrefix(safe)
                    : "Unresolved external level references (missing shared packs common*/commonW*, prerequisite set, or version mismatch; see BepInEx log).\nDetail: " + StripExceptionPrefix(safe);
            }
            else if (safe.IndexOf("Qichi", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                detail = chinese
                    ? "七池地图运行库（QichiRuntime / qichi_assets）缺失或加载失败，请检查运行库安装。\n详情：" + StripExceptionPrefix(safe)
                    : "Qichi runtime (QichiRuntime / qichi_assets) is missing or failed to load.\nDetail: " + StripExceptionPrefix(safe);
            }
            else if (safe.IndexOf("NullReferenceException", StringComparison.Ordinal) >= 0)
            {
                detail = chinese
                    ? "必需的关卡资源或前置依赖返回空值（NullReferenceException），请检查缺少的前置资源包、DLC 资源或地图冲突（详见 BepInEx 日志）。"
                    : "A required level asset or prerequisite returned null (NullReferenceException). Check missing dependency packs, DLC assets, or map conflicts (see BepInEx log).";
            }
            else if (safe.IndexOf("Cannot load info dependency", StringComparison.OrdinalIgnoreCase) >= 0
                || safe.IndexOf("Cannot start info dependency", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string stripped = StripExceptionPrefix(safe);
                detail = chinese
                    ? "无法加载关卡依赖资源包（文件可能缺失或损坏）：" + stripped
                    : "Failed to load level dependency bundle (file may be missing or corrupted): " + stripped;
            }
            else if (safe.IndexOf("Level no longer in catalog", StringComparison.OrdinalIgnoreCase) >= 0
                || safe.IndexOf("DIY level not found in catalog", StringComparison.OrdinalIgnoreCase) >= 0
                || safe.IndexOf("Missing scene directory entry", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                detail = chinese
                    ? "关卡不在当前目录中，请点击「刷新关卡列表」或等待启动扫描完成后重试。"
                    : "Level is not in the current catalog. Refresh the level list or wait for startup loading to finish.";
            }
            else if (safe.IndexOf("being prepared", StringComparison.OrdinalIgnoreCase) >= 0
                || safe.IndexOf("catalog refresh is in progress", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                detail = chinese
                    ? "关卡资源包正在初始化或刷新中，请等待右上角进度完成后重试。"
                    : "Level bundles are still preparing or refreshing. Wait for the corner progress indicator to finish.";
            }
            else
            {
                detail = text.PreparationError + StripExceptionPrefix(safe);
            }

            return string.Format(text.PreparationMessagePattern, scene ?? string.Empty, detail);
        }

        internal static string UnwrapReasonText(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return string.Empty;
            const string innerMarker = "---> ";
            int idx = reason.IndexOf(innerMarker, StringComparison.Ordinal);
            if (idx >= 0 && reason.IndexOf("TargetInvocationException", StringComparison.Ordinal) >= 0)
                return reason.Substring(idx + innerMarker.Length).Trim();
            return reason.Trim();
        }

        private static string StripExceptionPrefix(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            int colon = text.IndexOf(": ", StringComparison.Ordinal);
            if (colon > 0 && colon < 60 && text.IndexOf("Exception", 0, colon, StringComparison.Ordinal) >= 0)
                return text.Substring(colon + 2).Trim();
            return text;
        }

        private static string ExtractQuotedPath(string reason)
        {
            int first = reason.IndexOf('"');
            if (first >= 0)
            {
                int second = reason.IndexOf('"', first + 1);
                if (second > first + 1) return reason.Substring(first + 1, second - first - 1);
            }
            first = reason.IndexOf('\'');
            if (first >= 0)
            {
                int second = reason.IndexOf('\'', first + 1);
                if (second > first + 1) return reason.Substring(first + 1, second - first - 1);
            }
            return string.Empty;
        }
    }
}
