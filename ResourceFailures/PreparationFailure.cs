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
        internal int DiyCommonCount = -1;
        internal bool InspectionIncomplete;
        internal readonly List<string> OtherFailures = new List<string>();
        internal readonly List<string> OtherPending = new List<string>();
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
            if (report.OtherFailures.Count > 0)
                log.Append("; otherFailures=").Append(string.Join(",", report.OtherFailures.ToArray()));
            if (report.OtherPending.Count > 0)
                log.Append("; otherPending=").Append(string.Join(",", report.OtherPending.ToArray()));
            if (report.InspectionIncomplete) log.Append("; diagnostics=incomplete");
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
