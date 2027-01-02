using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using OC2DIYLevel;
using OC2DIYLevel.LevelSetBundles;
using OC2DIYLevel.Networking;
using UnityEngine;
using DiyManager = OC2DIYLevel.LevelSetBundles.DIYLevelAssetBundleManager;

namespace DIYLevelFastInit
{
    /// <summary>Keep profile completion independent of native DIY catalog readiness.</summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInProcess("Overcooked2.exe")]
    [BepInDependency("dev.gua.overcooked.diylevel")]
    [BepInDependency("yang.oc2.diylevel.fastinit", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class FastInitPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "oc2.diylevel.fastinit";
        public const string PluginName = "DIYLevel 快速载入 / DIYLevel 启动速度优化 / DIYLevel FastInit";
        public const string PluginVersion = "1.11.3";
        internal const string NoticeSource = "[DIYLevelFastInit]";
        internal static ManualLogSource Log;
        internal static bool TakeOverWLoaderBundles, OptimizeSharedCommonBundlesOnStartup;
        internal static bool Ready, Requested, Initializing;
        internal static BundlePlan Plan;
        private Harmony hooks;
        private string root, levels, warning;
        private bool busy, stopped, refresh;
        private float nextCheck;
        private ConversionBatch batch;
        private LevelDirectoryPoller poller;
        private LevelDirectorySnapshot snapshot;

        private void Awake()
        {
            Log = Logger;
            if (Chainloader.PluginInfos.ContainsKey("yang.oc2.diylevel.fastinit"))
            {
                Log.LogError("Remove the legacy FastInit plugin before using this build.");
                return;
            }
            if (Chainloader.PluginInfos["dev.gua.overcooked.diylevel"].Metadata.Version < new Version(0, 12, 0))
            {
                Log.LogWarning("FastInit requires OC2DIYLevel 0.12.0 or later.");
                return;
            }
            try
            {
                TakeOverWLoaderBundles = Config.Bind("Loading", "TakeOverWLoaderSharedBundles", true, "Schedule WLoader shared bundles.").Value;
                OptimizeSharedCommonBundlesOnStartup = Config.Bind("Loading", "OptimizeSharedCommonBundlesOnStartup", true, "Repack shared LZMA bundles.").Value;
                int budget = Config.Bind("Loading", "ConversionMemoryBudgetMiB", 800, "Fixed budget in MiB when automatic budgeting is disabled (16-16384).").Value;
                bool automatic = Config.Bind("Loading", "AutoConversionMemoryBudget", budget == 800,
                    "Adapt the x64 conversion budget to available physical memory. Disable to use ConversionMemoryBudgetMiB.").Value;
                ConversionBatch.CacheDirectory = Path.Combine(Paths.CachePath, "DIYLevelFastInit");
                ConversionBatch.MemoryBudgetBytes = automatic ? 0 : Math.Max(16, Math.Min(16384, budget)) * 1048576L;
                hooks = new Harmony(PluginGuid);
                NativeLoading.Install(hooks);
                DuplicateCommonDialog.Install(hooks);
                DirtyPlateStackDestroyFix.Install(hooks);
                WashingStationCountEvents.Install(hooks);
                WLoaderInterop.TryInstall();
            }
            catch (Exception error)
            {
                Log.LogError(error);
                OnDestroy();
            }
        }

        private void Start()
        {
            if (hooks != null) NativeLoading.ConnectBrowser(hooks);
        }

        private static bool Frontend()
        {
            return LevelSetLoader.Current == null && DiyManager.selectedLevelSet == null && DiyManager.sessionLevelSet == null
                && DIYLevelCommunication.levelSetCheck == null && GameObject.Find("/Frontend/FrontendParent/FrontendRootMenu") != null;
        }

        private void Update()
        {
            if (hooks == null || busy || stopped || !Requested) return;
            if (Ready)
            {
                if (Time.unscaledTime < nextCheck) return;
                nextCheck = Time.unscaledTime + 1;
                if (!Frontend()) return;
                if (warning == null) warning = DuplicateCommonDialog.TakeWarning();
                if (warning != null && T17DialogBoxManager.Instance != null) ShowWarning();
                LevelDirectorySnapshot next;
                string error;
                if (poller == null && Directory.Exists(levels)) poller = new LevelDirectoryPoller(levels);
                if (poller == null || !poller.TryTake(out next, out error)) return;
                if (error != null) { Log.LogWarning(error); return; }
                if (!next.RecoveredFile && next.SameAs(snapshot)) return;
                refresh = true;
            }
            busy = true;
            Ready = false;
            StartCoroutine(Guard(Prepare()));
        }

        private IEnumerator Guard(IEnumerator work)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(work);
            try
            {
                while (stack.Count != 0)
                {
                    var step = stack.Peek();
                    bool more;
                    try { more = step.MoveNext(); }
                    catch (Exception e)
                    {
                        Log.LogError("DIY preparation failed: " + e);
                        stopped = true;
                        yield break;
                    }
                    if (!more) { stack.Pop(); continue; }
                    var nested = step.Current as IEnumerator;
                    if (nested != null) stack.Push(nested);
                    else yield return step.Current;
                }
            }
            finally
            {
                while (stack.Count != 0) (stack.Pop() as IDisposable)?.Dispose();
                busy = false;
            }
        }

        private IEnumerator Prepare()
        {
            root = Path.GetDirectoryName(typeof(DiyManager).Assembly.Location);
            levels = Path.Combine(root, "levels");
            if (!refresh)
            {
                yield return WLoaderInterop.LoadSharedBundles(root);
            }

            var plan = new BundlePlan();
            yield return Background(() =>
            {
                if (Directory.Exists(levels)) snapshot = LevelDirectorySnapshot.Read(levels);
                plan.Discover(levels);
            });
            var prepared = new ConversionBatch.PreparedFile[0];
            if (plan.Files.Count > 0)
            {
                using (batch = new ConversionBatch(plan.Files.ToArray()))
                {
                    batch.Start();
                    while (!batch.Done) yield return null;
                    batch.Drain(m => Log.LogInfo(m));
                    string path;
                    InfoBundleOptimizer.Result result;
                    while (batch.TryDequeueSettled(out path, out result)) plan.Settle(path, result);
                    prepared = batch.PreparedFiles;
                }
                batch = null;
            }
            var failedShared = WLoaderInterop.GetFailedBundleNames();
            int count;
            var shared = WLoaderInterop.GetKnownSharedBundlePaths(root, out count);
            yield return Background(() =>
            {
                plan.Finish();
                foreach (var file in shared)
                    if (failedShared.Exists(n => string.Equals(n, Path.GetFileName(file), StringComparison.OrdinalIgnoreCase)))
                        Index(plan, file, true);
                foreach (var file in plan.Files)
                    Index(plan, file, plan.Failures.ContainsKey(Path.GetDirectoryName(file)));
                if (snapshot != null)
                {
                    foreach (var file in prepared) snapshot.UpdateBundle(file.Path, file.Length, file.Modified);
                    var current = LevelDirectorySnapshot.Read(levels);
                    foreach (var dir in plan.Allowed())
                    {
                        SetSnapshot before, after;
                        if (!snapshot.Sets.TryGetValue(dir, out before) || !current.Sets.TryGetValue(dir, out after)
                            || !LevelDirectorySnapshot.SameSet(before, after))
                            plan.Failures[dir] = "Changed during preparation";
                    }
                }
                plan.Graph.Propagate(plan.Failures);
            });
            Plan = plan;
            LevelSetCatalog catalog;
            if (!refresh)
            {
                Initializing = true;
                try { DiyManager.Initialize(); }
                finally { Initializing = false; }
                if (DiyManager.Instance == null) throw new IOException("DIYLevel common unavailable");
                catalog = (LevelSetCatalog)AccessTools.Field(typeof(DiyManager), "catalog").GetValue(null);
            }
            else
            {
                catalog = new LevelSetCatalog();
                catalog.Scan(levels);
            }
            if (!catalog.Ready) yield return catalog.Generate(delegate { });
            else catalog.ShowWarnings();
            if (!catalog.Ready) throw new IOException("Catalog not ready");
            if (refresh)
            {
                var live = (LevelSetCatalog)AccessTools.Field(typeof(DiyManager), "catalog").GetValue(null);
                live.Entries.Clear();
                live.Entries.AddRange(catalog.Entries);
            }
            Ready = true;
            Log.LogInfo("DIY sets ready: " + catalog.Entries.Count + ", excluded: " + plan.Failures.Count);
            if (plan.Failures.Count != 0 || failedShared.Count != 0)
            {
                var names = new List<string>(failedShared);
                foreach (var failed in plan.Failures)
                {
                    names.Add(Path.GetFileName(failed.Key));
                    Log.LogError("Excluded " + failed.Key + ": " + failed.Value);
                }
                warning = I18n.Get(TextKey.HelpRead) + "\n" + string.Join(", ", names.ToArray()) + "\n" + I18n.Get(TextKey.HelpReadFix);
            }
            if (Directory.Exists(levels))
            {
                if (poller == null) poller = new LevelDirectoryPoller(levels);
                poller.Rescan(plan.CanRetry);
            }
            try { if (Frontend()) NativeLoading.RefreshMenu(); }
            catch (Exception e) { Log.LogWarning("Deferred DIY menu refresh: " + e); }
        }

        private static void Index(BundlePlan plan, string file, bool missing)
        {
            try { plan.Graph.Index(file, missing); }
            catch (Exception e) { Log.LogWarning("CAB index skipped " + file + ": " + e.Message); }
        }

        private static IEnumerator Background(Action action)
        {
            Exception error = null;
            var thread = new Thread(new ThreadStart(delegate
            {
                try { action(); }
                catch (Exception e) { error = e; }
            })) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal };
            thread.Start();
            while (!thread.Join(0)) yield return null;
            if (error != null) throw error;
        }

        private void ShowWarning()
        {
            var dialog = T17DialogBoxManager.GetDialog(false);
            if (dialog == null) return;
            // The game focuses Decline first. Keep Continue as the default.
            const string resume = "Text.Button.Continue";
            bool twoButtons = dialog.m_DeclineButton != null;
            dialog.Initialize("Text.Warning", NoticeSource + " " + warning,
                twoButtons ? "\"" + I18n.Get(TextKey.OpenLogFolder) + "\"" : resume,
                twoButtons ? resume : null, null, T17DialogBox.Symbols.Warning, true, false);
            if (twoButtons) dialog.OnConfirm = OpenLogFolder;
            dialog.Show();
            warning = null;
        }

        private static void OpenLogFolder()
        {
            string folder = Paths.BepInExRootPath;
            try
            {
                if (Application.platform == RuntimePlatform.WindowsPlayer)
                {
                    var start = new System.Diagnostics.ProcessStartInfo { FileName = folder, UseShellExecute = true, Verb = "open" };
                    using (System.Diagnostics.Process.Start(start)) { }
                }
                else Application.OpenURL(new Uri(folder + Path.DirectorySeparatorChar).AbsoluteUri);
            }
            catch (Exception error)
            {
                Log.LogWarning("Could not open log folder: " + error.Message);
                if (T17DialogBoxManager.Instance != null)
                    OC2DIYLevel.UIUtils.ShowWarningDialog(NoticeSource + " " + Path.Combine(folder, "LogOutput.log"));
            }
        }

        private void OnGUI()
        {
            if (!busy && !stopped) return;
            string message = stopped ? NoticeSource + "\n" + I18n.Get(TextKey.HelpRead) : WLoaderInterop.OptimizationProgress ??
                (batch == null ? I18n.Get(TextKey.HudLevelsRefreshing) : I18n.Format(TextKey.HudInfoChecking, batch.Completed, batch.Total));
            GUI.Box(new Rect(Screen.width - 430, 12, 420, stopped ? 52 : 32), message);
            if (stopped && GUI.Button(new Rect(Screen.width - 430, 66, 420, 32), I18n.Get(TextKey.OpenLogFolder)))
                OpenLogFolder();
        }

        private void OnDestroy()
        {
            if (hooks == null) return;
            poller?.Dispose();
            batch?.Dispose();
            WLoaderInterop.Shutdown();
            WLoaderInterop.Release("shutdown");
            hooks.UnpatchSelf();
            hooks = null;
        }
    }
}
