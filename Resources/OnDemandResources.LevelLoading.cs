using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using LevelEditorStub;
using OC2DIYLevel;
using OC2DIYLevel.Extension;
using Team17.Online.Multiplayer;
using UnityEngine;

namespace DIYLevelFastInit
{
    internal static partial class OnDemandResources
    {

        private sealed class ServerPreparation
        {
            private readonly FieldInfo _serverMailbox, _clientMailbox, _peer, _localConnection, _serverConnection;
            private readonly object _mailbox, _client, _serverPeer, _clientPeer, _local, _connection;
            private readonly bool _online, _host;
            private readonly long _generation;

            internal ServerPreparation(long generation)
            {
                Type mailbox = typeof(NetworkUtils).Assembly.GetType("Mailbox", true);
                _serverMailbox = AccessTools.Field(mailbox, "Server");
                _clientMailbox = AccessTools.Field(mailbox, "Client");
                _peer = AccessTools.Field(mailbox, "m_Peer");
                _localConnection = AccessTools.Field(typeof(Server), "m_LocalClientConnection");
                _serverConnection = AccessTools.Field(typeof(Client), "m_ServerConnection");
                if (_serverMailbox == null || _clientMailbox == null || _peer == null || _localConnection == null || _serverConnection == null)
                    throw new MissingMemberException("DIY server preparation connection contract changed");
                _generation = generation;
                _online = ConnectionStatusPublicizer.IsInSession();
                _host = ConnectionStatusPublicizer.IsHost();
                _mailbox = _serverMailbox.GetValue(null);
                _client = _clientMailbox.GetValue(null);
                _serverPeer = _peer.GetValue(_mailbox);
                _clientPeer = _peer.GetValue(_client);
                _local = _serverPeer == null ? null : _localConnection.GetValue(_serverPeer);
                _connection = _clientPeer == null ? null : _serverConnection.GetValue(_clientPeer);
            }

            internal bool IsCurrent(string scene)
            {
                return !ResourceFailures.FailureGate.Active && FastInitPlugin.Instance != null && _serverPreparing && _generation == _serverPreparationGeneration
                    && string.Equals(_pendingScene, scene, StringComparison.OrdinalIgnoreCase)
                    && ConnectionStatusPublicizer.IsInSession() == _online && ConnectionStatusPublicizer.IsHost() == _host
                    && (!_online || _host)
                    && ReferenceEquals(_serverMailbox.GetValue(null), _mailbox)
                    && ReferenceEquals(_clientMailbox.GetValue(null), _client)
                    && ReferenceEquals(_peer.GetValue(_mailbox), _serverPeer)
                    && ReferenceEquals(_peer.GetValue(_client), _clientPeer)
                    && ReferenceEquals(_serverPeer == null ? null : _localConnection.GetValue(_serverPeer), _local)
                    && ReferenceEquals(_clientPeer == null ? null : _serverConnection.GetValue(_clientPeer), _connection);
            }
        }

        private static bool LoadPrefix(string sceneName)
        {
            if (ResourceFailures.FailureGate.Active) return false;
            if (FastInitPlugin.InfoFilesPreparing)
            {
                // Published sets enter while later sets still convert; only unpublished
                // targets (or the set being converted itself) must wait.
                string preparing;
                if (!TryFindScenePath(sceneName, out preparing) || FastInitPlugin.InfoSetPreparing(preparing))
                {
                    ResourceFailures.PreparationFailure failure = ResourceFailures.PreparationFailure.StillPreparing(sceneName, false);
                    ResourceFailures.PreparationFailureNotice.Report(sceneName, failure);
                    throw new ResourceFailures.PreparationFailureException(failure);
                }
            }
            if (FastInitPlugin.Syncing)
            {
                ResourceFailures.PreparationFailure failure = ResourceFailures.PreparationFailure.StillPreparing(sceneName, true);
                ResourceFailures.PreparationFailureNotice.Report(sceneName, failure);
                throw new ResourceFailures.PreparationFailureException(failure);
            }
            ResourceFailures.PreparationFailureNotice.BeginAttempt(sceneName);
            try { PrepareLevel(sceneName); }
            catch (Exception e)
            {
                _pendingScene = null;
                EndSaveSelectionView(CaptureSaveSelectionView(), true);
                ResourceFailures.PreparationFailureNotice.ReportException(sceneName, e);
                FastInitPlugin.Log.LogError("DIY level preparation failed [" + sceneName + "]: " + e);
                ReleaseUnused();
                throw;
            }
            return true;
        }

        private static bool ServerLoadPrefix(string sceneName)
        {
            if (ResourceFailures.FailureGate.Active) return false;
            if (_resumeServerLoad) return true;
            if (FastInitPlugin.InfoFilesPreparing)
            {
                // A published set can enter while another set's conversion batch runs;
                // its own files settled before publication.
                string published;
                if (!TryFindScenePath(sceneName, out published))
                {
                    ResourceFailures.HelpDialog.Hint(TextKey.HelpPreparing);
                    return false;
                }
            }
            if (FastInitPlugin.Syncing)
            {
                ResourceFailures.PreparationFailure failure = ResourceFailures.PreparationFailure.StillPreparing(sceneName, true);
                ResourceFailures.PreparationFailureNotice.Report(sceneName, failure);
                throw new ResourceFailures.PreparationFailureException(failure);
            }
            if (_serverPreparing)
            {
                FastInitPlugin.Log.LogDebug("DIY level preparation already pending; ignoring duplicate load: " + sceneName);
                return false;
            }
            if (FastInitPlugin.Instance == null) return LoadPrefix(sceneName);
            ResourceFailures.PreparationFailureNotice.BeginAttempt(sceneName);
            string path;
            try { path = FindScenePath(sceneName); }
            catch (Exception e)
            {
                ResourceFailures.PreparationFailureNotice.ReportException(sceneName, e);
                FastInitPlugin.Log.LogError("DIY level preparation failed [" + sceneName + "]: " + e);
                throw;
            }
            ServerPreparation request = new ServerPreparation(++_serverPreparationGeneration);
            ClientLoadGate.Cancel("server level entry");
            _pendingScene = sceneName;
            _serverPreparing = true;
            LevelLoadProgress = FormatLevelProgress(false, "...");
            FastInitPlugin.Instance.StartCoroutine(FastInitHost.Guard(PrepareServerLevel(path, sceneName, request), "DIY level preparation [" + sceneName + "]"));
            return false;
        }

        internal static void CancelServerPreparation(string reason)
        {
            if (!_serverPreparing) return;
            _serverPreparationGeneration++;
            EndSaveSelectionView(CaptureSaveSelectionView(), true);
            FastInitPlugin.Log.LogInfo("DIY server level preparation cancelled: " + reason);
        }

        private static IEnumerator PrepareServerLevel(string path, string scene, ServerPreparation request)
        {
            bool resumed = false;
            SaveSelectionView view = CaptureSaveSelectionView();
            try
            {
                yield return null;
                FastInitPlugin.Log.LogInfo("async level preparation started: " + scene);
                Func<bool> current = () => request.IsCurrent(scene);
                if (!current()) yield break;
                yield return FinishSaveSelection(current, "server", owned => view = owned);
                if (!current()) yield break;
                CancelPreview();
                ThumbnailCache.ClearMemory();
                while (_warmLoading || _previewLoading || _catalogBundles != null || ClientLoadGate.Running)
                {
                    if (!current()) yield break;
                    yield return null;
                }
                if (!current()) yield break;
                BoostEntryPriority(scene);
                yield return PrepareResources(path, scene, false, current);
                if (!current()) yield break;
                try
                {
                    _resumeServerLoad = true;
                    if (_entryPriorityActive) _entrySceneHandoff = _entryPriorityTimer.ElapsedMilliseconds;
                    DIYLevelAssetBundleManager.LoadLevelServer(scene);
                    resumed = true;
                }
                finally { _resumeServerLoad = false; }
            }
            finally
            {
                if (!ClientLoadGate.Running) LevelLoadProgress = null;
                _serverPreparing = false;
                _preparingBundles = null;
                if (!resumed)
                {
                    EndSaveSelectionView(view, true);
                    if (!ClientLoadGate.Running) _pendingScene = null;
                    RestoreEntryPriority("preparation interrupted");
                }
                ReleaseUnused();
            }
        }

        internal static void BeginClientPreparation(string scene)
        {
            ResourceFailures.PreparationFailureNotice.BeginAttempt(scene);
            _pendingScene = scene;
            CancelPreview();
            LevelLoadProgress = FormatLevelProgress(true, "...");
        }

        internal static void EndClientPreparation(bool handedOff)
        {
            if (!_serverPreparing)
            {
                LevelLoadProgress = null;
                if (!handedOff) _pendingScene = null;
            }
            ReleaseUnused();
        }

        internal static IEnumerator PrepareClientLevel(string path, string scene, Func<bool> current, Box<bool> ready)
        {
            yield return null;
            if (!current()) yield break;
            FastInitPlugin.Log.LogInfo("async client level preparation started: " + scene);
            ThumbnailCache.ClearMemory();
            while (_warmLoading || _previewLoading || _catalogBundles != null || _serverPreparing)
            {
                if (!current()) yield break;
                yield return null;
            }
            try
            {
                yield return PrepareResources(path, scene, true, current);
                ready.Value = current();
            }
            finally
            {
                _clientPreparingBundles = null;
                ReleaseUnused();
            }
        }

        private static IEnumerator PrepareResources(string path, string scene, bool client, Func<bool> current)
        {
            string context = client ? "client " : "";
            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
            if (!current()) yield break;
            ReleaseUnused();
            if (!Directory.Exists(path))
                throw new ResourceFailures.PreparationFailureException(
                    ResourceFailures.PreparationFailure.MissingLevelSetFolder(scene, path));
            List<FileInfo> files = FastInitHost.SafeGetFiles(new DirectoryInfo(path), "info*");
            if (files.Count == 0)
                throw new ResourceFailures.PreparationFailureException(
                    ResourceFailures.PreparationFailure.MissingInfoBundle(scene, path));
            string scenePath = Path.Combine(path, scene);
            if (!File.Exists(scenePath))
                throw new ResourceFailures.PreparationFailureException(
                    ResourceFailures.PreparationFailure.MissingSceneBundle(scene, path, scenePath));
            HashSet<string> requiredBundles = InfoBundleGraph.Required(files[0].FullName, scenePath);
            if (client) _clientPreparingBundles = requiredBundles;
            else _preparingBundles = requiredBundles;
            // Ensure every shared dependency bundle (common0* and commonW*) has settled
            // BEFORE opening info_* or loading LevelInfoSO. Once converted to LZ4HC,
            // startup finishes loading all shared packs in ~1s so this check is a no-op.
            bool waitedShared = false;
            if (!WLoaderInterop.AllReady)
            {
                waitedShared = true;
                FastInitPlugin.Log.LogInfo(context + "waiting for shared dependency bundles before entry: " + scene
                    + " (" + WLoaderInterop.StateDescription() + ")");
                yield return WLoaderInterop.AwaitAllReady((settled, total, fraction) =>
                    LevelLoadProgress = FormatLevelProgress(client, FormatSharedAssetsProgress(settled, total, fraction)),
                    current);
                if (!current()) yield break;
            }
            LoadedSet cachedSet;
            if (Sets.TryGetValue(path, out cachedSet)
                && (waitedShared || cachedSet.SharedBundleRevision != WLoaderInterop.SettledRevision))
            {
                DropCachedSet(path, requiredBundles);
            }
            foreach (string required in requiredBundles)
            {
                if (!current()) yield break;
                bool resident = InfoBundles.ContainsKey(required);
                System.Diagnostics.Stopwatch bundleTimer = System.Diagnostics.Stopwatch.StartNew();
                yield return EnsureInfoBundleAsync(required, 10);
                if (!current()) yield break;
                FastInitPlugin.Log.LogInfo(context + "level bundle ready: " + Path.GetFileName(required) + " ("
                    + (resident ? "resident" : "async") + ", " + bundleTimer.ElapsedMilliseconds + " ms elapsed)");
            }
            Box<LevelInfoSO> info = new Box<LevelInfoSO>();
            LevelInfoSO full;
            try
            {
                System.Diagnostics.Stopwatch assetTimer = System.Diagnostics.Stopwatch.StartNew();
                yield return EnsureLevelInfoAsync(path, scene, info, 10, current);
                if (!current()) yield break;
                full = info.Value;
                if (full == null)
                    throw new ResourceFailures.PreparationFailureException(
                        ResourceFailures.PreparationFailure.MissingBundleAsset(scene, path, files[0].FullName, scene + " (LevelInfo)"));
                FastInitPlugin.Log.LogInfo(context + "level info asset ready: " + scene + " (" + assetTimer.ElapsedMilliseconds + " ms elapsed)");
            }
            finally { info.Value = null; }
        // Cross-bundle recipe references deserialize as null while the shared web
        // dependency bundles are still loading; resolve them before config factories.
        Box<LevelInfoSO> level = new Box<LevelInfoSO>();
        level.Value = full;
        yield return EnsureResolvedReferences(path, scene, files[0].FullName, scenePath, requiredBundles, current, level);
        if (!current()) yield break;
        full = level.Value;
        if (full == null)
            throw new ResourceFailures.PreparationFailureException(
                ResourceFailures.PreparationFailure.MissingBundleAsset(scene, path, files[0].FullName, scene + " (LevelInfo)"));
            Sets[path].SceneDependencies[scene] = requiredBundles;
            FastInitPlugin.Log.LogInfo("async " + context + "level resources ready: " + scene + " (" + timer.ElapsedMilliseconds + " ms elapsed)");
            LevelLoadProgress = FormatLevelProgress(client, "0/4");
            SceneDirectoryData.SceneDirectoryEntry entry = PrepareSessionEntry(scene);
            entry.LoadScreenOverride = full.screenshot;
            for (int i = 0; i < entry.SceneVarients.Length; i++)
            {
                if (!current()) yield break;
                System.Diagnostics.Stopwatch configTimer = System.Diagnostics.Stopwatch.StartNew();
                PrepareVariant(full, entry.SceneVarients[i]);
                LevelLoadProgress = FormatLevelProgress(client, (i + 1) + "/" + entry.SceneVarients.Length);
                string timing = context + "level config prepared: " + scene + " (" + (i + 1) + "p, " + configTimer.ElapsedMilliseconds + " ms)";
                if (configTimer.ElapsedMilliseconds >= 50) FastInitPlugin.Log.LogInfo(timing);
                else FastInitPlugin.Log.LogDebug(timing);
                yield return null;
            }
            if (!current()) yield break;
            FastInitPlugin.Log.LogInfo("on-demand config ready: " + scene + " (" + Levels.Count + " levels retained, async "
                + context + "level entry, " + timer.ElapsedMilliseconds + " ms elapsed)");
        }

        // Waits only for the shared web packs this level references, then reloads the info
        // graph so null references deserialize again against the now-resident targets. The
        // validation covers every reference array SetupConfig consumes (recipes,
        // includeRecipeMatchLists, optional items, ingredients, steps, per-player
        // scripted recipes, horde waves); each null would otherwise crash setup with its
        // own NullReferenceException. Two reload attempts cover a settle that completes
        // mid-wait; a persisting null is a broken dependency and fails with a precise
        // message instead.
        private static IEnumerator EnsureResolvedReferences(string path, string scene, string infoFile, string sceneFile,
            HashSet<string> requiredBundles, Func<bool> current, Box<LevelInfoSO> full)
        {
            string detail;
            Dictionary<string, int> parts;
            int unresolved = CountUnresolvedReferences(full.Value, out detail, out parts);
            if (unresolved == 0) yield break;
            FastInitPlugin.Log.LogWarning("level references unresolved: " + scene + " (" + detail
                + "; shared bundles " + WLoaderInterop.StateDescription() + ")");
            yield return WLoaderInterop.AwaitAllReady((settled, total, fraction) =>
                LevelLoadProgress = FormatLevelProgress(ClientLoadGate.Running, FormatSharedAssetsProgress(settled, total, fraction)),
                current);
            if (!current()) yield break;
            for (int attempt = 1; attempt <= 2 && CountUnresolvedReferences(full.Value) > 0; attempt++)
            {
                FastInitPlugin.Log.LogInfo("reloading level info to resolve references: " + scene + " (attempt " + attempt + ")");
                yield return ReloadLevelInfo(path, scene, requiredBundles, current);
                if (!current()) yield break;
                LoadedSet set;
                full.Value = Sets.TryGetValue(path, out set) && set.LoadedLevels.ContainsKey(scene) ? set.LoadedLevels[scene] : null;
            }
            unresolved = CountUnresolvedReferences(full.Value, out detail, out parts);
            if (unresolved > 0)
            {
                ResourceFailures.UnresolvedReferenceReport report = InfoBundleGraph.DiagnoseUnresolved(
                    scene, infoFile, sceneFile, requiredBundles, parts, FastInitPlugin.GetDiyPluginDir());
                throw new ResourceFailures.PreparationFailureException(
                    ResourceFailures.PreparationFailure.UnresolvedReferences(scene, path, report));
            }
        }

        private static void DropCachedSet(string path, HashSet<string> requiredBundles)
        {
            Sets.Remove(path);
            foreach (string required in new List<string>(requiredBundles))
            {
                // Someone else's in-flight request keeps its own container.
                if (PendingBundles.ContainsKey(required)) continue;
                AssetBundle bundle;
                if (!InfoBundles.TryGetValue(required, out bundle)) continue;
                InfoBundles.Remove(required);
                try { bundle.Unload(false); }
                catch (Exception e) { FastInitPlugin.Log.LogWarning("unloading " + Path.GetFileName(required) + ": " + e.Message); }
                ReleaseInfoBundleLease(required);
            }
        }

        // Drops the cached set and closes its bundles, then repeats the async container
        // and LevelInfo requests; a fresh bundle load re-resolves external references.
        private static string FormatLevelProgress(bool client, string detail)
        {
            return I18n.Format(client ? TextKey.HudLevelPreparingClient : TextKey.HudLevelPreparing, detail);
        }

        private static string FormatSharedAssetsProgress(int settled, int total, float fraction)
        {
            if (fraction > 0.01f)
                return I18n.Format(TextKey.HudSharedAssetsPercent, settled, total, (int)(fraction * 100f));
            return I18n.Format(TextKey.HudSharedAssetsCount, settled, total);
        }

        private static IEnumerator ReloadLevelInfo(string path, string scene, HashSet<string> requiredBundles, Func<bool> current)
        {
            DropCachedSet(path, requiredBundles);
            foreach (string required in requiredBundles)
            {
                yield return EnsureInfoBundleAsync(required, 10);
                if (!current()) yield break;
            }
            Box<LevelInfoSO> info = new Box<LevelInfoSO>();
            yield return EnsureLevelInfoAsync(path, scene, info, 10, current);
        }

        private static void BoostEntryPriority(string scene)
        {
            RestoreEntryPriority("new level request");
            _previousEntryPriority = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = UnityEngine.ThreadPriority.High;
            _entryPriorityScene = scene;
            _entryPriorityTimer = System.Diagnostics.Stopwatch.StartNew();
            _entrySceneHandoff = -1;
            _entryPriorityActive = true;
            FastInitPlugin.Log.LogInfo("level loading priority: " + _previousEntryPriority + " -> High [" + scene + "]");
        }

        internal static void RestoreEntryPriority(string reason)
        {
            if (!_entryPriorityActive) return;
            _entryPriorityActive = false;
            if (Application.backgroundLoadingPriority == UnityEngine.ThreadPriority.High)
                Application.backgroundLoadingPriority = _previousEntryPriority;
            long elapsed = _entryPriorityTimer.ElapsedMilliseconds;
            FastInitPlugin.Log.LogInfo("level loading priority released: " + Application.backgroundLoadingPriority + ", " + reason + " [" + _entryPriorityScene
                + "] (" + elapsed + " ms total" + (_entrySceneHandoff < 0 ? "" : ", " + (elapsed - _entrySceneHandoff) + " ms since scene handoff") + ")");
            _entryPriorityScene = null;
            _entryPriorityTimer = null;
        }
    }
}
