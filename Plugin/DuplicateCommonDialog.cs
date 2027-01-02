using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace DIYLevelFastInit
{
    /// <summary>
    /// Detects duplicate loads of any common* asset bundle (including exact "common")
    /// across FastInit, WLoader takeover, and external AssetBundle.LoadFromFile* callers,
    /// logging both paths and showing a coalesced native warning dialog.
    /// </summary>
    internal static class DuplicateCommonDialog
    {
        private sealed class DuplicateEntry
        {
            internal readonly string BundleName;
            internal readonly string LoadedPath;
            internal readonly string DuplicatePath;

            internal DuplicateEntry(string bundleName, string loadedPath, string duplicatePath)
            {
                BundleName = bundleName;
                LoadedPath = loadedPath;
                DuplicatePath = duplicatePath;
            }
        }

        private sealed class PendingLoad
        {
            internal readonly string Path;
            internal readonly AssetBundleCreateRequest Request;

            internal PendingLoad(string path, AssetBundleCreateRequest request)
            {
                Path = path;
                Request = request;
            }
        }

        private const float CoalesceSeconds = 0.25f;

        private static readonly Dictionary<string, string> KnownPaths =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, PendingLoad> PendingLoads =
            new Dictionary<string, PendingLoad>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> RecordedKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<DuplicateEntry> PendingEntries = new List<DuplicateEntry>();

        private static float _showAfter;

        internal static bool IsCommonBundleName(string name)
        {
            return !string.IsNullOrEmpty(name)
                && name.StartsWith("common", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsResident(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (AssetBundle ab in AssetBundle.GetAllLoadedAssetBundles())
                if (ab != null && string.Equals(ab.name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        internal static void Install(Harmony harmony)
        {
            if (harmony == null) return;
            try
            {
                HarmonyMethod prefix = new HarmonyMethod(typeof(DuplicateCommonDialog), nameof(ObserveLoadPrefix));
                HarmonyMethod asyncPostfix = new HarmonyMethod(typeof(DuplicateCommonDialog), nameof(ObserveAsyncLoadPostfix));
                int patched = 0;
                patched += PatchLoad(harmony, "LoadFromFile", new[] { typeof(string) }, prefix, null);
                patched += PatchLoad(harmony, "LoadFromFile", new[] { typeof(string), typeof(uint) }, prefix, null);
                patched += PatchLoad(harmony, "LoadFromFileAsync", new[] { typeof(string) }, prefix, asyncPostfix);
                patched += PatchLoad(harmony, "LoadFromFileAsync", new[] { typeof(string), typeof(uint) }, prefix, asyncPostfix);
                FastInitPlugin.Log.LogInfo("duplicate common* bundle observer ready (" + patched + " load hooks)");
            }
            catch (Exception e)
            {
                FastInitPlugin.Log.LogWarning("duplicate common* bundle observer unavailable: " + e.Message);
            }
        }

        private static int PatchLoad(Harmony harmony, string name, Type[] args, HarmonyMethod prefix, HarmonyMethod postfix)
        {
            MethodInfo method = AccessTools.Method(typeof(AssetBundle), name, args);
            if (method == null) return 0;
            harmony.Patch(method, prefix: prefix, postfix: postfix);
            return 1;
        }

        private static void ObserveLoadPrefix(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return;
                string name = Path.GetFileName(path);
                if (!IsCommonBundleName(name)) return;
                string full = NormalizePath(path);
                if (IsResident(name))
                {
                    RecordDuplicate(name, full);
                    return;
                }
                PendingLoad pending;
                if (PendingLoads.TryGetValue(name, out pending))
                {
                    if (pending.Request != null && !pending.Request.isDone)
                    {
                        if (!string.Equals(pending.Path, full, StringComparison.OrdinalIgnoreCase))
                        {
                            RecordDuplicate(name, full, pending.Path);
                            return;
                        }
                    }
                    else
                    {
                        PendingLoads.Remove(name);
                    }
                }
                KnownPaths[name] = full;
            }
            catch { }
        }

        private static void ObserveAsyncLoadPostfix(string path, AssetBundleCreateRequest __result)
        {
            try
            {
                if (__result == null || string.IsNullOrEmpty(path)) return;
                string name = Path.GetFileName(path);
                if (!IsCommonBundleName(name)) return;
                string full = NormalizePath(path);
                PendingLoad existing;
                if (PendingLoads.TryGetValue(name, out existing) && existing.Request != null && !existing.Request.isDone
                    && !string.Equals(existing.Path, full, StringComparison.OrdinalIgnoreCase))
                    return;
                PendingLoads[name] = new PendingLoad(full, __result);
                if (!KnownPaths.ContainsKey(name)) KnownPaths[name] = full;
            }
            catch { }
        }

        internal static bool TryGetPendingLoad(string bundleName, out AssetBundleCreateRequest request, out string loadedPath)
        {
            request = null;
            loadedPath = null;
            if (string.IsNullOrEmpty(bundleName)) return false;
            PendingLoad pending;
            if (!PendingLoads.TryGetValue(bundleName, out pending)) return false;
            if (pending.Request == null || pending.Request.isDone)
            {
                PendingLoads.Remove(bundleName);
                return false;
            }
            request = pending.Request;
            loadedPath = pending.Path;
            return true;
        }

        internal static void RecordLoaded(string bundleName, string path)
        {
            if (!IsCommonBundleName(bundleName) || string.IsNullOrEmpty(path)) return;
            string full = NormalizePath(path);
            if (!KnownPaths.ContainsKey(bundleName)) KnownPaths[bundleName] = full;
        }

        internal static void RecordDuplicate(string bundleName, string duplicatePath)
        {
            if (!IsCommonBundleName(bundleName)) return;
            string loadedPath;
            KnownPaths.TryGetValue(bundleName, out loadedPath);
            RecordDuplicate(bundleName, duplicatePath, loadedPath);
        }

        internal static void RecordDuplicate(string bundleName, string duplicatePath, string loadedPath)
        {
            if (!IsCommonBundleName(bundleName)) return;
            string fullDuplicate = NormalizePath(duplicatePath);
            string fullLoaded = string.IsNullOrEmpty(loadedPath) ? null : NormalizePath(loadedPath);
            string key = bundleName + "\n" + (fullDuplicate ?? string.Empty);
            if (!RecordedKeys.Add(key)) return;
            if (!string.IsNullOrEmpty(fullLoaded)
                && string.Equals(fullLoaded, fullDuplicate, StringComparison.OrdinalIgnoreCase))
            {
                FastInitPlugin.Log.LogInfo("common bundle already loaded from same path [" + bundleName + "]: \""
                    + fullDuplicate + "\"; skipping duplicate-file warning");
                return;
            }

            PendingEntries.Add(new DuplicateEntry(bundleName, fullLoaded, fullDuplicate));
            _showAfter = Time.unscaledTime + CoalesceSeconds;

            string loadedDesc = string.IsNullOrEmpty(fullLoaded)
                ? "<other plugin>"
                : "\"" + fullLoaded + "\"" + FormatFileSize(fullLoaded);
            string duplicateDesc = string.IsNullOrEmpty(fullDuplicate)
                ? "<unknown>"
                : "\"" + fullDuplicate + "\"" + FormatFileSize(fullDuplicate);
            FastInitPlugin.Log.LogWarning("duplicate common bundle detected [" + bundleName + "]: loaded="
                + loadedDesc + ", duplicate=" + duplicateDesc);
        }

        internal static string TakeWarning()
        {
            if (PendingEntries.Count == 0 || Time.unscaledTime < _showAfter) return null;
            var message = new StringBuilder(I18n.Get(TextKey.HelpDuplicates));
            foreach (var entry in PendingEntries) message.AppendLine().Append(entry.BundleName);
            PendingEntries.Clear();
            return message.ToString();
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            try { return Path.GetFullPath(path); }
            catch { return path; }
        }

        private static string FormatFileSize(string path)
        {
            try
            {
                FileInfo info = new FileInfo(path);
                if (info.Exists) return " (" + info.Length + " bytes)";
            }
            catch { }
            return string.Empty;
        }
    }
}
