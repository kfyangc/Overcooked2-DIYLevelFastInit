using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace DIYLevelFastInit.ResourceFailures
{
    // Receives structured FastInit preparation failures directly (via Report / ReportException)
    // and also observes BepInEx's log bus through PreparationLogListener as a fallback for
    // unexpected preparation errors. Queued notices wait until T17DialogBoxManager is ready,
    // deduplicate per load attempt, and localize at display time.
    internal static class PreparationFailureNotice
    {
        private sealed class NoticeItem
        {
            internal string Scene;
            internal string RawReason;
            internal string File;
            internal PreparationFailure Structured;
        }

        // FastInitHost.Guard catch: "DIY level preparation [scene] failed: reason"
        private const string SceneFirstTrigger = "DIY level preparation [";
        private const string ClientFirstTrigger = "DIY client preparation [";
        private const string SceneFirstMarker = "] failed:";
        // LoadPrefix catch: "DIY level preparation failed [scene]: reason"
        private const string FailedFirstTrigger = "DIY level preparation failed [";
        private const string FailedFirstMarker = "]:";
        private const int MaxPendingNotices = 5;
        private const int MaxReasonLength = 400;

        private static readonly object Gate = new object();
        private static readonly HashSet<string> reported = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<NoticeItem> pending = new List<NoticeItem>();
        private static T17DialogBox activeDialog;
        private static int shown;
        private static bool popupWaitLogged;

        internal static bool DialogActive
        {
            get
            {
                return activeDialog != null && activeDialog.gameObject != null
                    && activeDialog.gameObject.activeInHierarchy;
            }
        }

        internal static int ShownCount { get { return shown; } }

        internal static void BeginAttempt(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return;
            lock (Gate)
            {
                reported.Remove(scene);
                for (int i = pending.Count - 1; i >= 0; i--)
                    if (string.Equals(pending[i].Scene, scene, StringComparison.OrdinalIgnoreCase)) pending.RemoveAt(i);
            }
        }

        internal static bool TryExtractGuardScene(string what, out string scene)
        {
            scene = string.Empty;
            if (string.IsNullOrEmpty(what)) return false;
            if (TryExtractBracketed(what, SceneFirstTrigger, out scene)) return true;
            if (TryExtractBracketed(what, ClientFirstTrigger, out scene)) return true;
            return false;
        }

        private static bool TryExtractBracketed(string text, string prefix, out string value)
        {
            value = string.Empty;
            if (!text.StartsWith(prefix, StringComparison.Ordinal)) return false;
            int end = text.IndexOf(']', prefix.Length);
            if (end <= prefix.Length) return false;
            value = text.Substring(prefix.Length, end - prefix.Length);
            return value.Length > 0;
        }

        internal static void Report(string scene, PreparationFailure failure)
        {
            if (failure == null) return;
            string key = string.IsNullOrEmpty(scene) ? failure.SceneName : scene;
            if (string.IsNullOrEmpty(key)) key = "__unknown__";
            if (string.IsNullOrEmpty(failure.SceneName) && !string.IsNullOrEmpty(scene))
                failure.SceneName = scene;
            FailureInfo activeFailure = FailureGate.First;
            if (activeFailure != null && !string.IsNullOrEmpty(scene)
                && string.Equals(activeFailure.SceneName, scene, StringComparison.OrdinalIgnoreCase))
                return;
            lock (Gate)
            {
                // A log echo can arrive first. Replace that notice in place without replaying a visible failure.
                for (int i = 0; i < pending.Count; i++)
                {
                    if (!string.Equals(pending[i].Scene, key, StringComparison.OrdinalIgnoreCase)) continue;
                    if (pending[i].Structured == null) pending[i] = new NoticeItem { Scene = key, Structured = failure };
                    return;
                }
                if (pending.Count >= MaxPendingNotices || !reported.Add(key)) return;
                pending.Add(new NoticeItem { Scene = key, Structured = failure });
            }
            BlockerLog.Warning("Preparation", "OBSERVED",
                "FastInit level preparation failed; scene=" + key + " kind=" + failure.Kind + " detail=" + failure.LogSummary);
        }

        internal static void ReportException(string scene, Exception exception)
        {
            if (exception == null) return;
            Exception unwrapped = UnwrapException(exception);
            PreparationFailureException structured = unwrapped as PreparationFailureException;
            if (structured != null && structured.Failure != null)
            {
                Report(scene, structured.Failure);
                return;
            }
            FailureInfo activeFailure = FailureGate.First;
            if (activeFailure != null && !string.IsNullOrEmpty(scene)
                && string.Equals(activeFailure.SceneName, scene, StringComparison.OrdinalIgnoreCase))
                return;
            string key = string.IsNullOrEmpty(scene) ? "__unknown__" : scene;
            FileNotFoundException missing = unwrapped as FileNotFoundException;
            string reason = unwrapped.GetType().FullName + (string.IsNullOrEmpty(unwrapped.Message) ? string.Empty : ": " + unwrapped.Message);
            reason = FirstLine(reason, 0);
            lock (Gate)
            {
                if (pending.Count >= MaxPendingNotices) return;
                if (!reported.Add(key)) return;
                pending.Add(new NoticeItem { Scene = key, RawReason = reason, File = missing == null ? null : missing.FileName });
            }
            BlockerLog.Warning("Preparation", "OBSERVED",
                "FastInit level preparation failed; scene=" + key + " reason=" + reason);
        }

        private static Exception UnwrapException(Exception ex)
        {
            while (ex is TargetInvocationException && ex.InnerException != null)
                ex = ex.InnerException;
            return ex;
        }

        // Called from any thread by PreparationLogListener with the raw log text.
        internal static void Observe(LogLevel level, string sourceName, string message)
        {
            if (message == null) return;
            if ((level & (LogLevel.Error | LogLevel.Fatal)) == 0) return;
            // Self-trigger guard: BlockerLog publishes to the same bus, so its own lines must be skipped by source
            // (their wording also avoids the trigger phrases, but the source check makes it structural).
            if (!string.IsNullOrEmpty(sourceName) && sourceName == BlockerLog.SourceTag) return;
            string scene;
            string reason;
            if (!TryParse(message, out scene, out reason)) return;
            FailureInfo failure = FailureGate.First;
            if (failure != null && string.Equals(failure.SceneName, scene, StringComparison.OrdinalIgnoreCase)) return;
            lock (Gate)
            {
                if (pending.Count >= MaxPendingNotices) return;
                if (!reported.Add(scene)) return;
                pending.Add(new NoticeItem { Scene = scene, RawReason = reason });
            }
            BlockerLog.Warning("Preparation", "OBSERVED",
                "FastInit level preparation failed; scene=" + scene + " reason=" + reason);
        }

        // All observed log shapes share the bracketed scene; the marker after the closing bracket decides the path.
        // Scene and reason must round-trip from arbitrary log text, so parsing is strict: a matching trigger without
        // its marker (for example FastInit's "already pending" debug line) is rejected.
        internal static bool TryParse(string condition, out string scene, out string reason)
        {
            scene = string.Empty;
            reason = string.Empty;
            if (string.IsNullOrEmpty(condition)) return false;
            if (TryParseTrigger(condition, SceneFirstTrigger, SceneFirstMarker, out scene, out reason)) return true;
            if (TryParseTrigger(condition, ClientFirstTrigger, SceneFirstMarker, out scene, out reason)) return true;
            if (TryParseTrigger(condition, FailedFirstTrigger, FailedFirstMarker, out scene, out reason)) return true;
            return false;
        }

        private static bool TryParseTrigger(string condition, string trigger, string marker, out string scene, out string reason)
        {
            scene = string.Empty;
            reason = string.Empty;
            int start = condition.IndexOf(trigger, StringComparison.Ordinal);
            if (start < 0) return false;
            int sceneStart = start + trigger.Length;
            int sceneEnd = condition.IndexOf(']', sceneStart);
            if (sceneEnd > sceneStart && StartsWithAt(condition, marker, sceneEnd))
            {
                scene = condition.Substring(sceneStart, sceneEnd - sceneStart);
                reason = FirstLine(condition, sceneEnd + marker.Length);
                return scene.Length > 0;
            }
            return false;
        }

        // Runs on the Unity main thread from the plugin tick.
        internal static void Tick()
        {
            try
            {
                if (activeDialog != null)
                {
                    if (!FailureDialogLayout.IsApplied(activeDialog)
                        && activeDialog.gameObject != null && activeDialog.gameObject.activeInHierarchy)
                        FailureDialogLayout.Apply(activeDialog);
                    // One notice at a time: the next queued failure waits for the player to confirm this dialog.
                    if (DialogActive) return;
                    activeDialog = null;
                }
                // The FailureGate popup owns the dialog flow while it is active; queued notices resume once the gate
                // is acknowledged and reset (BlockerRuntime.ShowPopup defers to DialogActive the same way).
                FailureInfo active = FailureGate.First;
                if (active != null)
                {
                    lock (Gate)
                    {
                        if (pending.Count > 0)
                            pending.RemoveAll(item => string.Equals(item.Scene, active.SceneName, StringComparison.OrdinalIgnoreCase));
                    }
                    return;
                }
                NoticeItem next = null;
                lock (Gate)
                {
                    if (pending.Count > 0) next = pending[0];
                }
                if (next == null) return;
                Show(next);
            }
            catch (Exception ex) { BlockerLog.Error("Preparation", "TICK_FAILED", ex.ToString()); }
        }

        private static void Show(NoticeItem item)
        {
            if (T17DialogBoxManager.Instance == null)
            {
                // Keep the notice queued: a startup failure fires long before the frontend exists.
                LogPopupWait("native dialog manager not ready yet");
                return;
            }
            string scene = item.Scene;
            PlayerHelp help = item.Structured != null ? PlayerHelp.ForPreparation(item.Structured) : PlayerHelp.ForRaw(item.RawReason);
            if (help.Title == TextKey.HelpWait)
            {
                HelpDialog.Hint(help.Problem);
                lock (Gate) pending.Remove(item);
                return;
            }
            if (item.Structured != null) HelpDialog.Locate(help, item.Structured);
            else if (!string.IsNullOrEmpty(item.File) && item.File.IndexOf(',') < 0)
                help.File = PlayerHelp.Name(item.File);
            string set = item.Structured == null ? null : item.Structured.LevelSetName;
            if (item.Structured != null && (item.Structured.Kind == PreparationFailureKind.MissingDependencyFile
                || item.Structured.Kind == PreparationFailureKind.CorruptOrUnreadableBundle)) set = null;
            HelpDialog.Identify(help, scene, set, null);
            T17DialogBox dialog = T17DialogBoxManager.GetDialog(false);
            if (dialog == null)
            {
                LogPopupWait("native dialog pool has no available dialog");
                return;
            }
            string message = help.Message();
            activeDialog = dialog;
            HelpDialog.Show(dialog, help, delegate
            {
                activeDialog = null;
                BlockerLog.Info("Preparation", "CONFIRMED", "preparation-failure dialog confirmed: scene=" + scene);
            });
            lock (Gate)
            {
                pending.Remove(item);
                shown++;
            }
            popupWaitLogged = false;
            BlockerLog.Info("Preparation", "TEXT", message.Replace("\r", string.Empty).Replace("\n", " | "));
            BlockerLog.Info("Preparation", "SHOWN",
                "native preparation-failure dialog shown: scene=" + scene + " shown=" + shown);
        }

        private static void LogPopupWait(string reason)
        {
            if (popupWaitLogged) return;
            popupWaitLogged = true;
            BlockerLog.Warning("Preparation", "WAIT", "preparation-failure popup is waiting: " + reason);
        }

        private static string FirstLine(string text, int start)
        {
            if (start < 0 || start >= text.Length) return string.Empty;
            string rest = text.Substring(start);
            int newline = rest.IndexOfAny(LineBreaks);
            if (newline >= 0) rest = rest.Substring(0, newline);
            rest = rest.TrimStart(' ');
            if (rest.Length > MaxReasonLength) rest = rest.Substring(0, MaxReasonLength);
            return rest;
        }

        private static readonly char[] LineBreaks = new char[] { '\r', '\n' };

        private static bool StartsWithAt(string text, string marker, int index)
        {
            if (index < 0 || index + marker.Length > text.Length) return false;
            for (int i = 0; i < marker.Length; i++)
                if (text[index + i] != marker[i]) return false;
            return true;
        }

        internal static void ResetForShutdown()
        {
            lock (Gate)
            {
                reported.Clear();
                pending.Clear();
                shown = 0;
            }
            activeDialog = null;
            popupWaitLogged = false;
        }
    }

    // Registered on BepInEx.Logging.Logger.Listeners from the plugin Awake. Receives every log event — all
    // ManualLogSource writes (FastInit included) and Unity logs re-emitted by BepInEx's UnityLogSource — on whatever
    // thread the source logged from; Observe only queues, so thread safety is a lock, not a dispatch.
    internal sealed class PreparationLogListener : ILogListener
    {
        public void LogEvent(object sender, LogEventArgs eventArgs)
        {
            try
            {
                if (eventArgs == null || eventArgs.Data == null) return;
                string message = eventArgs.Data as string;
                if (message == null) message = eventArgs.Data.ToString();
                PreparationFailureNotice.Observe(eventArgs.Level,
                    eventArgs.Source == null ? null : eventArgs.Source.SourceName, message);
            }
            catch { }
        }

        public void Dispose() { }
    }
}
