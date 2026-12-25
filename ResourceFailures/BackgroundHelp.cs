using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using OC2DIYLevel;
using UnityEngine;

namespace DIYLevelFastInit.ResourceFailures
{
    /// <summary>Coalesces startup and catalog failures, deferring them until the menu is idle.</summary>
    internal static class BackgroundHelp
    {
        private static PlayerHelp startup, catalog, recovery;
        private static string previous;
        private static T17DialogBox active;
        private static TextKey deferred = TextKey.Count;
        private static float nextCheck;
        private static bool runtimeIssue, failed;

        internal static void Later(TextKey key) { deferred = key; }

        // The game's disconnect handler is internal. Observe the actual notification, never a reset request.
        internal static void WatchConnection(bool attach)
        {
            try
            {
                Type type = typeof(T17DialogBox).Assembly.GetType("DisconnectionHandler", false);
                FieldInfo field = type == null ? null : type.GetField("SessionConnectionLostEvent", BindingFlags.Public | BindingFlags.Static);
                if (field == null) return;
                Delegate callback = Delegate.CreateDelegate(field.FieldType, typeof(BackgroundHelp).GetMethod(nameof(ConnectionLost),
                    BindingFlags.NonPublic | BindingFlags.Static));
                Delegate current = (Delegate)field.GetValue(null);
                field.SetValue(null, attach ? Delegate.Combine(current, callback) : Delegate.Remove(current, callback));
            }
            catch (Exception e) { FastInitPlugin.Log.LogDebug("Disconnect hint unavailable: " + e.Message); }
        }

        private static void ConnectionLost()
        {
            if (ClientLoadGate.Tracing) Later(TextKey.HelpRejoin);
        }

        internal static void RuntimeIssue() { runtimeIssue = true; }
        internal static void ReturnedToMenu()
        {
            if (runtimeIssue) Later(TextKey.HelpFeedback);
            runtimeIssue = false;
        }

        internal static void StartupFailed()
        {
            startup = new PlayerHelp(TextKey.HelpPlugin, TextKey.HelpStartup, TextKey.HelpPlugin);
        }

        internal static void Scanned(List<string> missingInfo, List<string> unreadable, bool manual)
        {
            if (recovery != null) return;
            var files = new List<string>(missingInfo);
            files.AddRange(unreadable);
            files.Sort(StringComparer.OrdinalIgnoreCase);
            string signature = missingInfo.Count + "\n" + string.Join("\n", files.ToArray());
            if (files.Count == 0)
            {
                previous = null;
                catalog = null;
                return;
            }
            if (!manual && string.Equals(previous, signature, StringComparison.OrdinalIgnoreCase)) return;
            previous = signature;
            catalog = Group(files, TextKey.HelpSkipped, unreadable.Count == 0 ? TextKey.HelpUnpack : TextKey.HelpReadFix, TextKey.HelpList);
        }

        private static PlayerHelp Group(IList<string> paths, TextKey problem, TextKey action, TextKey title)
        {
            List<string> names = new List<string>();
            foreach (string path in paths) names.Add(HelpDialog.Relative(path));
            string first = names[0];
            if (names.Count > 1) first += I18n.Format(TextKey.CommonMoreItemsSuffix, names.Count - 1);
            string folder = paths[0];
            if (title == TextKey.HelpRecover || paths.Count > 1) folder = Path.GetDirectoryName(folder);
            return new PlayerHelp(problem, action, title)
            {
                File = first, Folder = folder,
                SupportList = names.Count > 1 ? string.Join("\n", names.GetRange(1, names.Count - 1).ToArray()) : null
            };
        }

        internal static void Tick()
        {
            try
            {
                string[] files = InfoBundleOptimizer.TakeRecoveryWarning();
                if (files != null)
                {
                    recovery = Group(files, TextKey.HelpRecover, TextKey.HelpPreserve, TextKey.HelpRecover);
                    catalog = null;
                }
                if (active != null && active.gameObject.activeInHierarchy) return;
                active = null;
                if (deferred == TextKey.Count && recovery == null && startup == null && catalog == null) return;
                if (Time.unscaledTime < nextCheck || FailureGate.Active || PreparationFailureNotice.DialogActive) return;
                nextCheck = Time.unscaledTime + 0.5f;
                if (OnDemandResources.IsTransitioning || OnDemandResources.HasDiySaveSelection
                    || PseudoPrefabManager.isInCustomLevel || LoadingScreenFlow.IsLoading
                    || GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu") == null) return;
                if (T17DialogBoxManager.Instance != null && T17DialogBoxManager.HasAnyOpenDialogs())
                {
                    if (deferred == TextKey.HelpRejoin) deferred = TextKey.Count;
                    return;
                }
                if (deferred != TextKey.Count)
                {
                    HelpDialog.Hint(deferred);
                    deferred = TextKey.Count;
                }
                if (T17DialogBoxManager.Instance == null || FastInitPlugin.Loading) return;
                PlayerHelp item = recovery ?? startup ?? catalog;
                if (item == null) return;
                T17DialogBox dialog = T17DialogBoxManager.GetDialog(false);
                if (dialog == null) return;
                HelpDialog.Show(dialog, item, null, item == catalog);
                active = dialog;
                if (item == recovery) recovery = null;
                else if (item == startup) startup = null;
                else catalog = null;
                failed = false;
            }
            catch (Exception error)
            {
                if (failed) return;
                failed = true;
                FastInitPlugin.Log.LogWarning("Background notification unavailable: " + error);
                HelpDialog.Hint(TextKey.HelpUnavailable);
            }
        }

        internal static void Reset()
        {
            startup = catalog = recovery = null;
            previous = null;
            active = null;
            nextCheck = 0;
            runtimeIssue = failed = false;
            deferred = TextKey.Count;
        }
    }
}
