using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using LevelEditorStub;
using OC2DIYLevel;
using OC2DIYLevel.Extension;
using Team17.Online;
using UnityEngine;

namespace DIYLevelFastInit.ResourceFailures
{
    /// <summary>Resolve map identity on the main thread and bind actions to a single pooled dialog.</summary>
    internal static class HelpDialog
    {
        private static string status;
        private static float statusUntil;

        internal static string Status { get { return status != null && Time.unscaledTime < statusUntil ? status : null; } }
        internal static void Hint(TextKey key, string name = null)
        {
            status = Join(PlayerHelp.Label(name, 36), I18n.Get(key));
            statusUntil = Time.unscaledTime + 6f;
        }

        internal static void Identify(PlayerHelp help, string scene, string setFolder, string levelName)
        {
            help.Subject = Join(PlayerHelp.Label(setFolder), PlayerHelp.Label(levelName));
            if (string.IsNullOrEmpty(scene)) return;
            try
            {
                var catalog = DIYLevelAssetBundleManager.levelSetInfos;
                if (catalog == null) return;
                foreach (var pair in catalog)
                {
                    LevelSetInfoSO set = pair.Value;
                    if (set == null || set.levelInfos == null) continue;
                    if (!string.IsNullOrEmpty(setFolder) && !string.Equals(PlayerHelp.Name(pair.Key), setFolder,
                        StringComparison.OrdinalIgnoreCase)) continue;
                    foreach (LevelInfoSO level in set.levelInfos)
                    {
                        if (level == null || !string.Equals(scene, level.sceneName, StringComparison.OrdinalIgnoreCase)) continue;
                        string pack = PlayerHelp.Label(I18n.MapName(set.levelSetName, set.levelSetNameZH), 38);
                        string map = PlayerHelp.Label(I18n.MapName(level.levelName, level.levelNameZH), 42);
                        string version = PlayerHelp.Label(set.version, 18);
                        if (pack.Length == 0) pack = PlayerHelp.Name(pair.Key);
                        if (version.Length > 0) pack += " (" + version + ")";
                        help.Subject = Join(pack, map);
                        return;
                    }
                }
            }
            catch (Exception e) { FastInitPlugin.Log.LogDebug("Could not identify failed map: " + e.Message); }
        }

        private static string Join(string a, string b)
        {
            return string.IsNullOrEmpty(a) ? b : string.IsNullOrEmpty(b) ? a : a + " · " + b;
        }

        internal static void Locate(PlayerHelp help, PreparationFailure failure)
        {
            if (string.IsNullOrEmpty(failure.TargetPath) || failure.TargetPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return;
            string path = failure.TargetPath;
            switch (failure.Kind)
            {
                case PreparationFailureKind.MissingLevelSetFolder:
                    help.Folder = Path.GetDirectoryName(path);
                    break;
                case PreparationFailureKind.MissingInfoBundle:
                    help.Folder = path;
                    break;
                case PreparationFailureKind.MissingCoreFile:
                    help.Folder = Path.GetDirectoryName(path);
                    break;
                case PreparationFailureKind.MissingSceneBundle:
                case PreparationFailureKind.MissingDependencyFile:
                case PreparationFailureKind.CorruptOrUnreadableBundle:
                    help.Folder = Path.GetDirectoryName(path);
                    help.File = Relative(path);
                    break;
            }
        }

        // Never treat an exception's message, a URL, or a network share as a shell target.
        internal static string LocalFolder(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path)) return null;
                string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
                if (full.StartsWith(@"\\", StringComparison.Ordinal) || !Directory.Exists(full)) return null;
                string root = Path.GetFullPath(Paths.PluginPath).TrimEnd(Path.DirectorySeparatorChar);
                if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase)
                    || full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return full;
            }
            catch (Exception) { }
            return null;
        }

        internal static string Relative(string file)
        {
            if (string.IsNullOrEmpty(file)) return string.Empty;
            try
            {
                string root = Path.GetFullPath(Paths.PluginPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                string full = Path.GetFullPath(file);
                if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    string relative = full.Substring(root.Length).Replace('\\', '/');
                    if (relative.Length <= 88) return PlayerHelp.Label(relative, 88);
                    return "…/" + PlayerHelp.Name(Path.GetDirectoryName(full)) + "/" + PlayerHelp.Name(full);
                }
            }
            catch (Exception) { }
            return PlayerHelp.Name(file);
        }

        private static void Open(string folder)
        {
            string path = LocalFolder(folder);
            if (path == null) { Hint(TextKey.HelpOpenFailed); return; }
            try
            {
                using (Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true, Verb = "open" })) { }
            }
            catch (Exception e)
            {
                FastInitPlugin.Log.LogWarning("Could not open plug-in folder: " + e.Message);
                Hint(TextKey.HelpOpenFailed);
            }
        }

        private static void Guide()
        {
            T17DialogBox dialog = T17DialogBoxManager.GetDialog(false);
            if (dialog == null) { Hint(TextKey.HelpInstall); return; }
            dialog.Initialize(I18n.Get(TextKey.HelpInstructions), I18n.Get(TextKey.HelpInstall), "Text.Button.Okay",
                null, null, T17DialogBox.Symbols.Warning, false, false, false);
            dialog.OnUpdate = box => { if (!FailureDialogLayout.IsApplied(box)) FailureDialogLayout.Apply(box); };
            dialog.Show();
        }

        private static string Support(PlayerHelp help, string message)
        {
            StringBuilder result = new StringBuilder();
            result.AppendLine(I18n.Get(help.Title)).AppendLine(message);
            if (!string.IsNullOrEmpty(help.SupportList)) result.AppendLine(help.SupportList);
            if (help.Title == TextKey.HelpLevel)
            {
                try
                {
                    bool online = ConnectionStatusPublicizer.IsInSession();
                    TextKey role = !online ? TextKey.HelpLocal : ConnectionStatusPublicizer.IsHost() ? TextKey.HelpHost : TextKey.HelpGuest;
                    var users = ClientUserSystem.m_Users;
                    string players = users != null && users.Count > 0 && users.Count <= 4
                        ? I18n.Format(TextKey.HelpPlayers, users.Count) : string.Empty;
                    result.AppendLine(Join(I18n.Get(role), players));
                }
                catch (Exception) { }
            }
            result.Append("FastInit ").Append(FastInitPlugin.PluginVersion);
            try
            {
                PluginInfo plugin;
                if (Chainloader.PluginInfos.TryGetValue("dev.gua.overcooked.diylevel", out plugin))
                    result.Append(" · OC2DIYLevel ").Append(plugin.Metadata.Version);
                if (help.Title == TextKey.HelpLevel)
                {
                    if (QichiResources.IsAvailable) result.Append(" · QichiRuntime");
                    if (WLoaderInterop.IsWLoaderInstalled) result.Append(" · WLoader");
                }
            }
            catch (Exception) { }
            return result.ToString();
        }

        internal static void Show(T17DialogBox dialog, PlayerHelp help, Action dismiss, bool warning = false)
        {
            string message = help.Message();
            if (help.Title == TextKey.HelpLevel && (help.Action == TextKey.HelpPacks || help.Action == TextKey.HelpRefreshFix))
            {
                try
                {
                    if (ConnectionStatusPublicizer.IsInSession())
                        message += "\n" + I18n.Get(ConnectionStatusPublicizer.IsHost() ? TextKey.HelpHostCheck : TextKey.HelpGuestCheck);
                }
                catch (Exception) { }
            }
            string folder = LocalFolder(help.Folder);
            Action action = null;
            TextKey button = TextKey.Count;
            if (help.Refresh) { button = TextKey.HelpRefresh; action = FastInitPlugin.TrySyncReload; }
            else if (folder != null) { button = TextKey.HelpOpen; action = delegate { Open(folder); }; }
            else if (help.Guide) { button = TextKey.HelpInstructions; action = Guide; }
            if (dialog.m_DeclineButton == null) action = null;

            // T17 focuses Decline when both buttons are present. Keep OK as the default.
            const string okay = "Text.Button.Okay";
            dialog.Initialize(I18n.Get(help.Title), message, action == null ? okay : "\"" + I18n.Get(button) + "\"",
                action == null ? null : okay, null, warning ? T17DialogBox.Symbols.Warning : T17DialogBox.Symbols.Error,
                false, false, false);
            bool closed = false;
            T17DialogBox.DialogEvent close = delegate
            {
                if (closed) return;
                closed = true;
                if (dismiss != null) dismiss();
            };
            dialog.OnCancel = dialog.OnDecline = close;
            dialog.OnConfirm = delegate
            {
                if (closed) return;
                close();
                if (action == null) return;
                try { action(); }
                catch (Exception e)
                {
                    FastInitPlugin.Log.LogWarning("Help action failed: " + e);
                    Hint(help.Refresh ? TextKey.HelpListError : TextKey.HelpUnavailable);
                }
            };

            // A pooled dialog may be queued behind another. Only the visible one owns the clipboard.
            bool copied = false;
            T17DialogBox.DialogEventInfo visible = delegate(T17DialogBox box)
            {
                if (closed || copied || !box.IsActive || !box.gameObject.activeInHierarchy) return;
                copied = true;
                box.OnUpdate = null;
                bool success = false;
                try
                {
                    string summary = Support(help, message);
                    GUIUtility.systemCopyBuffer = summary;
                    success = string.Equals(summary.Replace("\r", ""), (GUIUtility.systemCopyBuffer ?? "").Replace("\r", ""),
                        StringComparison.Ordinal);
                }
                catch (Exception e) { FastInitPlugin.Log.LogDebug("Clipboard not available: " + e.Message); }
                box.SetMessage(message + "\n" + I18n.Get(success ? TextKey.HelpCopied : TextKey.HelpCopyFailed), false);
                FailureDialogLayout.Apply(box);
            };
            dialog.OnUpdate = visible;
            dialog.Show();
            visible(dialog);
        }
    }
}
