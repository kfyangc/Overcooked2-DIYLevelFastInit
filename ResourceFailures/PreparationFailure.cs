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

        internal string FormatFields()
        {
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, int> pair in FieldCounts)
            {
                string label = LocalizeFieldName(pair.Key);
                parts.Add(I18n.Format(TextKey.CommonFieldCount, label, pair.Value));
            }
            return string.Join(I18n.Get(TextKey.CommonListSeparator), parts.ToArray());
        }

        private static string LocalizeFieldName(string key)
        {
            switch (key)
            {
                case "recipes": return I18n.Get(TextKey.FieldRecipes);
                case "includeRecipeMatchLists": return I18n.Get(TextKey.FieldIncludeRecipeMatchLists);
                case "optionalRecipeMatchListItems": return I18n.Get(TextKey.FieldOptionalRecipes);
                case "allIngredients": return I18n.Get(TextKey.FieldAllIngredients);
                case "allCookingSteps": return I18n.Get(TextKey.FieldAllCookingSteps);
                case "recipeListSOs": return I18n.Get(TextKey.FieldRecipeListSOs);
                case "phaseRecipes": return I18n.Get(TextKey.FieldPhaseRecipes);
                case "playerConfigs": return I18n.Get(TextKey.FieldPlayerConfigs);
                case "scriptedRecipes": return I18n.Get(TextKey.FieldScriptedRecipes);
                case "hordeWaves": return I18n.Get(TextKey.FieldHordeWaves);
                case "hordeEnemies": return I18n.Get(TextKey.FieldHordeEnemies);
                case "hordeRecipes": return I18n.Get(TextKey.FieldHordeRecipes);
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

        internal string FormatTitle()
        {
            if (Kind == PreparationFailureKind.MissingCoreFile)
                return I18n.Get(TextKey.PrepTitleMissingCore);
            return I18n.Get(TextKey.PrepTitleDefault);
        }

        internal string FormatMessage()
        {
            string scene = string.IsNullOrEmpty(SceneName) ? I18n.Get(TextKey.CommonUnknown) : SceneName;
            string setSuffix = string.IsNullOrEmpty(LevelSetName)
                ? string.Empty
                : I18n.Format(TextKey.CommonSetSuffix, LevelSetName);

            switch (Kind)
            {
                case PreparationFailureKind.MissingCoreFile:
                {
                    bool unreadable = string.IsNullOrEmpty(AssetName) && !string.IsNullOrEmpty(TechnicalDetail);
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine(I18n.Get(unreadable ? TextKey.PrepCoreUnreadableHeader : TextKey.PrepCoreMissingHeader));
                    sb.AppendLine(I18n.Format(unreadable ? TextKey.PrepCoreBundleLine : TextKey.PrepCoreMissingLine, DisplayTarget));
                    if (!string.IsNullOrEmpty(TargetPath))
                        sb.AppendLine(I18n.Format(TextKey.PrepPathLine, TargetPath));
                    sb.Append(I18n.Get(TextKey.PrepCoreFooter));
                    return sb.ToString();
                }

                case PreparationFailureKind.MissingLevelSetFolder:
                    return I18n.Format(TextKey.PrepHeader, scene, setSuffix) + "\n"
                        + I18n.Format(TextKey.PrepMissingSetFolderBody, DisplayTarget, TargetPath);

                case PreparationFailureKind.MissingInfoBundle:
                    return I18n.Format(TextKey.PrepHeader, scene, setSuffix) + "\n"
                        + I18n.Format(TextKey.PrepMissingInfoBundleBody, DisplayTarget, TargetPath);

                case PreparationFailureKind.MissingSceneBundle:
                    return I18n.Format(TextKey.PrepHeader, scene, setSuffix) + "\n"
                        + I18n.Format(TextKey.PrepMissingSceneBundleBody, DisplayTarget, TargetPath);

                case PreparationFailureKind.MissingDependencyFile:
                    return I18n.Format(TextKey.PrepHeader, scene, setSuffix) + "\n"
                        + I18n.Format(TextKey.PrepMissingDependencyBody, DisplayTarget, TargetPath);

                case PreparationFailureKind.CorruptOrUnreadableBundle:
                {
                    string reason = string.IsNullOrEmpty(TechnicalDetail)
                        ? string.Empty
                        : I18n.Format(TextKey.CommonParenthetical, TechnicalDetail);
                    return I18n.Format(TextKey.PrepHeader, scene, setSuffix) + "\n"
                        + I18n.Format(TextKey.PrepCorruptBundleBody, DisplayTarget, reason);
                }

                case PreparationFailureKind.MissingBundleAsset:
                    return I18n.Format(TextKey.PrepHeader, scene, setSuffix) + "\n"
                        + I18n.Format(TextKey.PrepMissingAssetBody, DisplayTarget, AssetName);

                case PreparationFailureKind.CatalogOutOfSync:
                    return I18n.Format(TextKey.PrepCatalogOutOfSync, scene);

                case PreparationFailureKind.StillPreparing:
                {
                    bool refreshing = string.Equals(TechnicalDetail, "refreshing", StringComparison.OrdinalIgnoreCase);
                    return I18n.Format(refreshing ? TextKey.PrepStillRefreshing : TextKey.PrepStillPreparing, scene);
                }

                case PreparationFailureKind.MissingQichiRuntime:
                    return I18n.Format(TextKey.PrepHeader, scene, string.Empty) + "\n"
                        + I18n.Get(TextKey.PrepMissingQichiRuntimeBody);

                case PreparationFailureKind.QichiDependencyFailed:
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine(I18n.Format(TextKey.PrepHeader, scene, string.Empty));
                    sb.AppendLine(I18n.Get(TextKey.PrepQichiFailedHeader));
                    if (!string.IsNullOrEmpty(TechnicalDetail))
                        sb.AppendLine(I18n.Format(TextKey.PrepDetailLine, TechnicalDetail));
                    sb.Append(I18n.Get(TextKey.PrepQichiFailedFooter));
                    return sb.ToString();
                }

                case PreparationFailureKind.UnresolvedReferences:
                    return FormatUnresolvedMessage(scene, setSuffix);

                case PreparationFailureKind.SetupConfigFailed:
                    return FormatSetupConfigFailedMessage(scene, setSuffix);

                default:
                    return FormatRawMessage(scene, TechnicalDetail ?? LogSummary);
            }
        }

        private string FormatUnresolvedMessage(string scene, string setSuffix)
        {
            UnresolvedReferenceReport report = Unresolved;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(I18n.Format(TextKey.PrepUnresolvedHeader, scene, setSuffix));
            if (report != null && report.FieldCounts.Count > 0)
                sb.AppendLine(I18n.Format(TextKey.PrepUnresolvedFieldsLine, report.FormatFields()));
            if (report != null)
            {
                bool namedCause = false;
                if (report.MissingQichiRuntime)
                {
                    sb.AppendLine(I18n.Get(TextKey.PrepUnresolvedMissingQichi));
                    namedCause = true;
                }
                if (report.FailedBundles.Count > 0)
                {
                    sb.AppendLine(I18n.Format(TextKey.PrepUnresolvedFailedBundles, JoinLimited(report.FailedBundles, 6)));
                    namedCause = true;
                }
                if (report.UnloadedBundles.Count > 0)
                {
                    TextKey hintKey = report.WaitEndReason == "timeout" ? TextKey.PrepUnresolvedWaitTimeout
                        : report.WaitEndReason == "stall" ? TextKey.PrepUnresolvedWaitStall
                        : TextKey.PrepUnresolvedWaitNotResident;
                    sb.AppendLine(I18n.Format(TextKey.PrepUnresolvedUnloadedBundles,
                        JoinLimited(report.UnloadedBundles, 6), I18n.Get(hintKey)));
                    namedCause = true;
                }
                if (report.DiyCommonCount == 0)
                {
                    sb.AppendLine(I18n.Get(TextKey.PrepUnresolvedNoDiyCommon));
                    namedCause = true;
                }
                if (report.MissingCabs.Count > 0)
                {
                    sb.AppendLine(I18n.Format(TextKey.PrepUnresolvedMissingCabs,
                        report.MissingCabs.Count, FormatShortCabs(report.MissingCabs, 2)));
                    if (!report.WLoaderInstalled)
                        sb.Append(I18n.Get(TextKey.PrepUnresolvedNoWLoader));
                    else
                        sb.Append(I18n.Format(TextKey.PrepUnresolvedInstalledShared, JoinLimited(report.InstalledSharedBundles, 8)));
                    namedCause = true;
                }
                if (!namedCause)
                {
                    if (report.LoadedReferencedBundles.Count > 0)
                        sb.Append(I18n.Format(TextKey.PrepUnresolvedLoadedMismatch, JoinLimited(report.LoadedReferencedBundles, 6)));
                    else
                        sb.Append(I18n.Get(TextKey.PrepUnresolvedGeneric));
                }
            }
            return sb.ToString().TrimEnd('\r', '\n');
        }

        private string FormatSetupConfigFailedMessage(string scene, string setSuffix)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(I18n.Format(TextKey.PrepSetupConfigHeader, scene, setSuffix));
            if (!string.IsNullOrEmpty(DisplayTarget))
                sb.AppendLine(I18n.Format(TextKey.PrepSetupConfigBundleLine, DisplayTarget));
            if (!string.IsNullOrEmpty(AssetName))
                sb.AppendLine(I18n.Format(TextKey.PrepSetupConfigAssetLine, AssetName));
            if (!string.IsNullOrEmpty(TechnicalDetail))
                sb.AppendLine(I18n.Format(TextKey.PrepSetupConfigReasonLine, TechnicalDetail));
            sb.Append(I18n.Get(TextKey.PrepSetupConfigFooter));
            return sb.ToString();
        }

        // Fallback formatter when a preparation error arrives as raw log text instead of a
        // structured PreparationFailure. Unwraps TargetInvocationException and translates
        // common file/resource exceptions into localized player-facing text.
        internal static string FormatRawMessage(string scene, string reason)
        {
            string safe = UnwrapReasonText(reason ?? string.Empty);
            string detail;

            if (safe.IndexOf("FileNotFoundException", StringComparison.Ordinal) >= 0
                || safe.IndexOf("IsolatedStorageException", StringComparison.Ordinal) >= 0)
            {
                string quoted = ExtractQuotedPath(safe);
                if (!string.IsNullOrEmpty(quoted))
                    detail = I18n.Format(TextKey.PrepRawMissingFileWithPath, ShortenBundlePath(quoted), NormalizePath(quoted));
                else if (safe.IndexOf("Missing info bundle", StringComparison.OrdinalIgnoreCase) >= 0)
                    detail = I18n.Get(TextKey.PrepRawMissingInfo);
                else
                    detail = I18n.Format(TextKey.PrepRawMissingFile, safe);
            }
            else if (safe.IndexOf("DirectoryNotFoundException", StringComparison.Ordinal) >= 0)
            {
                string quoted = ExtractQuotedPath(safe);
                detail = I18n.Format(TextKey.PrepRawMissingFolder, !string.IsNullOrEmpty(quoted) ? NormalizePath(quoted) : safe);
            }
            else if (safe.IndexOf("unresolved level references", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                detail = I18n.Format(TextKey.PrepRawUnresolved, StripExceptionPrefix(safe));
            }
            else if (safe.IndexOf("Qichi", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                detail = I18n.Format(TextKey.PrepRawQichi, StripExceptionPrefix(safe));
            }
            else if (safe.IndexOf("NullReferenceException", StringComparison.Ordinal) >= 0)
            {
                detail = I18n.Get(TextKey.PrepRawNullRef);
            }
            else if (safe.IndexOf("Cannot load info dependency", StringComparison.OrdinalIgnoreCase) >= 0
                || safe.IndexOf("Cannot start info dependency", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                detail = I18n.Format(TextKey.PrepRawDependencyLoad, StripExceptionPrefix(safe));
            }
            else if (safe.IndexOf("Level no longer in catalog", StringComparison.OrdinalIgnoreCase) >= 0
                || safe.IndexOf("DIY level not found in catalog", StringComparison.OrdinalIgnoreCase) >= 0
                || safe.IndexOf("Missing scene directory entry", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                detail = I18n.Get(TextKey.PrepRawCatalogMissing);
            }
            else if (safe.IndexOf("being prepared", StringComparison.OrdinalIgnoreCase) >= 0
                || safe.IndexOf("catalog refresh is in progress", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                detail = I18n.Get(TextKey.PrepRawStillPreparing);
            }
            else
            {
                detail = I18n.Format(TextKey.PrepRawError, StripExceptionPrefix(safe));
            }

            return I18n.Format(TextKey.PrepHeader, scene ?? string.Empty, string.Empty) + "\n" + detail;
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

        private static string JoinLimited(List<string> items, int maxShown)
        {
            if (items == null || items.Count == 0) return I18n.Get(TextKey.CommonNone);
            int count = Math.Min(items.Count, maxShown);
            string[] head = new string[count];
            for (int i = 0; i < count; i++) head[i] = items[i];
            string joined = string.Join(I18n.Get(TextKey.CommonListSeparator), head);
            if (items.Count > count)
                joined += I18n.Format(TextKey.CommonMoreItemsSuffix, items.Count - count);
            return joined;
        }

        private static string FormatShortCabs(List<string> cabs, int maxShown)
        {
            int count = Math.Min(cabs.Count, maxShown);
            string[] head = new string[count];
            for (int i = 0; i < count; i++)
            {
                string cab = cabs[i] ?? string.Empty;
                head[i] = cab.Length > 14 ? cab.Substring(0, 12) + "..." : cab;
            }
            string joined = string.Join(I18n.Get(TextKey.CommonListSeparator), head);
            if (cabs.Count > count)
                joined += I18n.Get(TextKey.CommonMoreItemsEllipsis);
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
