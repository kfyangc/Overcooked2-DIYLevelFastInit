using System;
using System.Text;

namespace DIYLevelFastInit.ResourceFailures
{
    /// <summary>Player-facing decisions. Exceptions and raw log messages never become UI or clipboard text.</summary>
    internal sealed class PlayerHelp
    {
        internal readonly TextKey Title, Problem, Action;
        internal string Subject, File, Folder, SupportList;
        internal bool Refresh, Guide;

        internal PlayerHelp(TextKey problem, TextKey action, TextKey title = TextKey.HelpLevel)
        {
            Title = title;
            Problem = problem;
            Action = action;
        }

        internal static PlayerHelp ForPreparation(PreparationFailure failure)
        {
            switch (failure.Kind)
            {
                case PreparationFailureKind.MissingCoreFile:
                    TextKey core = !string.IsNullOrEmpty(failure.AssetName) ? TextKey.HelpCoreContent
                        : string.IsNullOrEmpty(failure.TechnicalDetail) ? TextKey.HelpCoreMissing : TextKey.HelpCoreUnreadable;
                    return new PlayerHelp(core, TextKey.HelpRepairCore, TextKey.HelpPlugin);
                case PreparationFailureKind.MissingLevelSetFolder:
                    return Reload(TextKey.HelpNoSet);
                case PreparationFailureKind.MissingInfoBundle:
                    return new PlayerHelp(TextKey.HelpNoInfo, TextKey.HelpUnpack);
                case PreparationFailureKind.MissingSceneBundle:
                    return new PlayerHelp(TextKey.HelpNoScene, TextKey.HelpRepairMap);
                case PreparationFailureKind.MissingDependencyFile:
                    return Required(TextKey.HelpNoFile);
                case PreparationFailureKind.CorruptOrUnreadableBundle:
                    return ReadError(failure.TechnicalDetail);
                case PreparationFailureKind.MissingBundleAsset:
                    return Reload(failure.AssetName == "LevelSetInfo" ? TextKey.HelpSkipped : TextKey.HelpNoData);
                case PreparationFailureKind.CatalogOutOfSync:
                    return Reload(TextKey.HelpNotListed);
                case PreparationFailureKind.StillPreparing:
                    return Waiting(failure.TechnicalDetail == "refreshing");
                case PreparationFailureKind.MissingQichiRuntime:
                    return Qichi(TextKey.HelpQichiMissing);
                case PreparationFailureKind.QichiDependencyFailed:
                    string detail = failure.TechnicalDetail;
                    if (Contains(detail, "unsupported Qichi")) return Qichi(TextKey.HelpQichiVersion);
                    if (Contains(detail, "active resource request") || Contains(detail, "loading without"))
                        return new PlayerHelp(TextKey.HelpPending, TextKey.HelpWaitFix);
                    return Qichi(TextKey.HelpQichiRead);
                case PreparationFailureKind.UnresolvedReferences:
                    return ForUnresolved(failure.Unresolved);
                case PreparationFailureKind.SetupConfigFailed:
                    return new PlayerHelp(TextKey.HelpSetup, TextKey.HelpOther);
                default:
                    return ForRaw(failure.TechnicalDetail ?? failure.LogSummary);
            }
        }

        private static PlayerHelp ForUnresolved(UnresolvedReferenceReport report)
        {
            if (report == null) return Required(TextKey.HelpRequired);
            if (report.MissingQichiRuntime) return Qichi(TextKey.HelpQichiMissing);
            if (report.FailedBundles.Count > 0)
                return new PlayerHelp(TextKey.HelpRead, TextKey.HelpReadFix) { File = Name(report.FailedBundles[0]) };
            if (report.UnloadedBundles.Count > 0)
                return new PlayerHelp(report.WaitEndReason == "timeout" ? TextKey.HelpSlow
                    : report.WaitEndReason == "stall" ? TextKey.HelpStalled : TextKey.HelpPending, TextKey.HelpWaitFix);
            if (!report.InspectionIncomplete && report.DiyCommonCount == 0)
                return new PlayerHelp(TextKey.HelpNoCommon, TextKey.HelpCheckCore) { Guide = true };
            TextKey problem = Content(report);
            if (report.InspectionIncomplete) return new PlayerHelp(problem, TextKey.HelpOther);
            if (report.MissingCabs.Count > 0)
                return new PlayerHelp(problem, report.WLoaderInstalled ? TextKey.HelpPacks : TextKey.HelpWeb) { Guide = true };
            if (report.LoadedReferencedBundles.Count > 0)
                return Required(problem == TextKey.HelpRequired ? TextKey.HelpMatch : problem);
            return new PlayerHelp(problem, TextKey.HelpOther);
        }

        private static TextKey Content(UnresolvedReferenceReport report)
        {
            var fields = report.FieldCounts;
            if (fields.ContainsKey("hordeWaves") || fields.ContainsKey("hordeEnemies") || fields.ContainsKey("hordeRecipes"))
                return TextKey.HelpHorde;
            if (fields.ContainsKey("allIngredients") || fields.ContainsKey("allCookingSteps")) return TextKey.HelpFood;
            if (fields.ContainsKey("recipes") || fields.ContainsKey("includeRecipeMatchLists")
                || fields.ContainsKey("optionalRecipeMatchListItems") || fields.ContainsKey("recipeListSOs")
                || fields.ContainsKey("phaseRecipes") || fields.ContainsKey("scriptedRecipes")) return TextKey.HelpRecipes;
            if (fields.ContainsKey("playerConfigs")) return TextKey.HelpCounts;
            return TextKey.HelpRequired;
        }

        internal static PlayerHelp ForSave(string phase, string exceptionType, bool missingReference, string failedBundle)
        {
            TextKey problem = TextKey.HelpSave;
            if (Contains(exceptionType, "UnauthorizedAccess")) problem = TextKey.HelpAccess;
            else if (Contains(exceptionType, "FileNotFound")) problem = TextKey.HelpNoFile;
            else if (Contains(exceptionType, "DirectoryNotFound")) problem = TextKey.HelpNoSet;
            else if (Contains(exceptionType, "IsolatedStorage")) problem = TextKey.HelpRead;
            else if (!string.IsNullOrEmpty(failedBundle)) problem = TextKey.HelpRead;
            else if (missingReference || Contains(phase, "template")) problem = TextKey.HelpSetup;
            else if (Contains(phase, "RecipeHelper")) problem = TextKey.HelpRecipes;
            else if (Contains(phase, "asset load")) problem = TextKey.HelpRead;
            return new PlayerHelp(problem, TextKey.HelpSaveFix) { File = Name(failedBundle) };
        }

        internal static PlayerHelp ForRaw(string reason)
        {
            if (Contains(reason, "DirectoryNotFoundException")) return Reload(TextKey.HelpNoSet);
            if (Contains(reason, "Missing info bundle")) return new PlayerHelp(TextKey.HelpNoInfo, TextKey.HelpUnpack);
            if (Contains(reason, "FileNotFoundException")) return Required(TextKey.HelpNoFile);
            if (Contains(reason, "unresolved level references") || Contains(reason, "info dependency"))
                return Required(TextKey.HelpRequired);
            if (Contains(reason, "Qichi"))
                return Contains(reason, "pending") ? new PlayerHelp(TextKey.HelpPending, TextKey.HelpWaitFix)
                    : Qichi(TextKey.HelpQichiRead);
            if (Contains(reason, "catalog refresh is in progress")) return Waiting(true);
            if (Contains(reason, "being prepared")) return Waiting(false);
            if (Contains(reason, "not in catalog") || Contains(reason, "not found in catalog")
                || Contains(reason, "no longer in catalog") || Contains(reason, "Missing scene directory entry"))
                return Reload(TextKey.HelpNotListed);
            if (Contains(reason, "IsolatedStorageException") || Contains(reason, "UnauthorizedAccessException")
                || Contains(reason, "IOException")) return ReadError(reason);
            if (Contains(reason, "NullReferenceException")) return new PlayerHelp(TextKey.HelpRequired, TextKey.HelpRetry);
            return new PlayerHelp(TextKey.HelpUnknown, TextKey.HelpRetry);
        }

        private static bool Contains(string value, string token)
        {
            return !string.IsNullOrEmpty(value) && value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static PlayerHelp ReadError(string detail)
        {
            return new PlayerHelp(Contains(detail, "UnauthorizedAccess") ? TextKey.HelpAccess : TextKey.HelpRead,
                TextKey.HelpReadFix);
        }

        private static PlayerHelp Qichi(TextKey problem)
        {
            return new PlayerHelp(problem, TextKey.HelpQichiInstall) { Guide = true };
        }

        private static PlayerHelp Reload(TextKey problem)
        {
            return new PlayerHelp(problem, TextKey.HelpRefreshFix) { Refresh = true };
        }

        private static PlayerHelp Required(TextKey problem)
        {
            return new PlayerHelp(problem, TextKey.HelpPacks) { Guide = true };
        }

        private static PlayerHelp Waiting(bool refresh)
        {
            return new PlayerHelp(refresh ? TextKey.HelpRefreshing : TextKey.HelpPreparing, TextKey.Count, TextKey.HelpWait);
        }

        // Map metadata can contain formatting, control characters or absolute paths.
        internal static string Label(string value, int max = 64)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            value = value.Trim();
            if (value.Contains("\\") || value.Contains(":/")
                || value.StartsWith("/", StringComparison.Ordinal) || Contains(value, "CAB-") || Contains(value, "Exception")) return string.Empty;
            StringBuilder text = new StringBuilder();
            foreach (char c in value)
            {
                if (char.IsControl(c) || c == '<' || c == '>' || c == '[' || c == ']') continue;
                if (text.Length >= max)
                {
                    if (char.IsHighSurrogate(text[text.Length - 1])) text.Length--;
                    text.Append("…");
                    break;
                }
                text.Append(c);
            }
            return text.ToString().Trim();
        }

        internal static string Name(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            string normalized = path.Replace('\\', '/').TrimEnd('/');
            return Label(normalized.Substring(normalized.LastIndexOf('/') + 1), 54);
        }

        internal string Message()
        {
            StringBuilder text = new StringBuilder();
            if (!string.IsNullOrEmpty(Subject)) text.AppendLine(Subject);
            if (Problem != Title) text.Append(I18n.Get(Problem));
            if (!string.IsNullOrEmpty(File))
            {
                if (text.Length != 0) text.AppendLine();
                text.Append(File);
            }
            if (Action != TextKey.Count)
            {
                if (text.Length != 0) text.AppendLine();
                if (Action == TextKey.HelpStartup) text.Append(I18n.Format(Action, I18n.Get(TextKey.MenuMoreLevels)));
                else if (Action == TextKey.HelpRefreshFix)
                    text.Append(I18n.Format(Action, I18n.Get(TextKey.MenuMoreLevels), I18n.Get(TextKey.MenuReloadLevelSets)));
                else text.Append(I18n.Get(Action));
            }
            return text.ToString();
        }
    }
}
