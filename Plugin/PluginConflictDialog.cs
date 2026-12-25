using System;
using BepInEx;
using BepInEx.Bootstrap;
using DIYLevelFastInit.ResourceFailures;

namespace DIYLevelFastInit
{
    /// <summary>Native uninstall notice for a conflicting plugin DLL, deferred until native UI is ready.</summary>
    internal sealed class PluginConflictDialog
    {
        internal const string LegacyGuid = "yang.oc2.diylevel.fastinit";
        // The standalone blocker shipped the resource-failure hooks FastInit now integrates.
        internal const string StandaloneBlockerGuid = "com.ch3ngyz.plugin.overcooked2.diylevel.resourcereadfailureblocker";

        private readonly string _path;
        private readonly TextKey _problem, _action;
        private T17DialogBox _dialog;
        private bool _shown, _errorLogged;

        internal bool IsActive
        {
            get
            {
                return _dialog != null && _dialog.gameObject != null && _dialog.gameObject.activeInHierarchy;
            }
        }

        private PluginConflictDialog(string path, TextKey problem, TextKey action)
        {
            _path = path;
            _problem = problem;
            _action = action;
        }

        // Legacy FastInit cannot coexist at all: both versions install the same core hooks.
        internal static PluginConflictDialog DetectLegacyFastInit()
        {
            PluginInfo legacy;
            if (!Chainloader.PluginInfos.TryGetValue(LegacyGuid, out legacy)) return null;
            FastInitPlugin.Log.LogError("Legacy FastInit detected (" + LegacyGuid + "): " + legacy.Location
                + ". New FastInit hooks disabled. Uninstall the old DLL and restart the game.");
            return new PluginConflictDialog(legacy.Location, TextKey.HelpLegacy, TextKey.HelpMoveOld);
        }

        // The standalone blocker only duplicates the integrated failure hooks: FastInit core
        // keeps running and the integrated blocker stays uninstalled until the DLL is removed.
        internal static PluginConflictDialog DetectStandaloneBlocker()
        {
            PluginInfo blocker;
            if (!Chainloader.PluginInfos.TryGetValue(StandaloneBlockerGuid, out blocker)) return null;
            FastInitPlugin.Log.LogError("Standalone ResourceReadFailureBlocker detected (" + StandaloneBlockerGuid + "): "
                + blocker.Location + ". Integrated failure hooks stay disabled; the rest of FastInit keeps running. Uninstall the standalone DLL and restart the game.");
            return new PluginConflictDialog(blocker.Location,
                TextKey.HelpStandalone, TextKey.HelpMoveStandalone);
        }

        internal void Tick()
        {
            try
            {
                if (_shown)
                {
                    if (_dialog != null && _dialog.gameObject.activeInHierarchy && !FailureDialogLayout.IsApplied(_dialog))
                        FailureDialogLayout.Apply(_dialog);
                    return;
                }
                if (T17DialogBoxManager.Instance == null) return;
                T17DialogBox dialog = T17DialogBoxManager.GetDialog(false);
                if (dialog == null) return;
                var help = new PlayerHelp(_problem, _action, TextKey.HelpConflict)
                {
                    File = HelpDialog.Relative(_path),
                    Folder = string.IsNullOrEmpty(_path) ? null : System.IO.Path.GetDirectoryName(_path)
                };
                _dialog = dialog;
                HelpDialog.Show(dialog, help, delegate { _dialog = null; });
                _shown = true;
            }
            catch (Exception error)
            {
                if (_errorLogged) return;
                _errorLogged = true;
                FastInitPlugin.Log.LogWarning("Plugin conflict dialog is waiting: " + error);
            }
        }
    }
}
