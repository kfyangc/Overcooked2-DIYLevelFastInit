using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;
using OC2DIYLevel;
using OC2DIYLevel.LevelSetBundles;
using OC2DIYLevel.Networking;
using UnityEngine;
using DiyManager = OC2DIYLevel.LevelSetBundles.DIYLevelAssetBundleManager;

namespace DIYLevelFastInit
{
    /// <summary>Intercept only native bootstrap, enumeration and the optional single-kitchen dispatch.</summary>
    internal static class NativeLoading
    {
        private static readonly Type ManagerType = typeof(DiyManager);
        private static readonly FieldInfo Source = AccessTools.Field(typeof(LevelSetLoader), "source");
        private static readonly FieldInfo Residents = AccessTools.Field(typeof(InfoBundle), "residentBundles");
        private static readonly Dictionary<InfoBundle, List<AssetBundle>> Owned = new Dictionary<InfoBundle, List<AssetBundle>>();
        private static LevelSetMetadata directSet;
        private static string directScene;

        private static HarmonyMethod Hook(string name) { return new HarmonyMethod(typeof(NativeLoading), name); }

        internal static void Install(Harmony h)
        {
            h.Patch(AccessTools.Method(ManagerType, "Initialize"), prefix: Hook(nameof(Initialize)), transpiler: Hook(nameof(SkipScheduled)));
            h.Patch(AccessTools.Method(ManagerType, "FinishProfile"), prefix: Hook(nameof(Finish)));
            h.Patch(AccessTools.PropertyGetter(ManagerType, "IsInitialized"), postfix: Hook(nameof(Readiness)));
            h.Patch(AccessTools.PropertyGetter(ManagerType, "levelSetInfos"), prefix: Hook(nameof(Entries)));
            h.Patch(AccessTools.Method(typeof(LevelSetCatalog), "Scan"), transpiler: Hook(nameof(FilterScan)));
            var generate = new LevelSetCatalog().Generate(delegate { }).GetType();
            h.Patch(AccessTools.Method(generate, "MoveNext"), transpiler: Hook(nameof(NonModal)));
            h.Patch(AccessTools.Method(typeof(DIYLevelEntryUI), "OnLevelSetSelected"), prefix: Hook(nameof(Available)));
            h.Patch(AccessTools.Method(typeof(DIYLevelCommunication), "BeginLevelSetCheck"), prefix: Hook(nameof(CheckSelection)));
            h.Patch(AccessTools.Method(typeof(InfoBundle), "LoadResident"), prefix: Hook(nameof(AllowResident)));
            h.Patch(AccessTools.Method(typeof(InfoBundle), "Load"), postfix: Hook(nameof(Load)));
            h.Patch(AccessTools.Method(typeof(InfoBundle), "Dispose"), postfix: Hook(nameof(Dispose)));
            h.Patch(AccessTools.Method(ManagerType, "ReleaseSession"), postfix: Hook(nameof(Clear)));
            h.Patch(AccessTools.Method(ManagerType, "LoadWorldMapClientPatch"), prefix: Hook(nameof(Clear)));
            h.Patch(AccessTools.Method(typeof(LevelConfigSetup), "Populate"), prefix: Hook(nameof(Populate)));
        }

        private static bool Initialize()
        {
            FastInitPlugin.Requested = true;
            return FastInitPlugin.Initializing;
        }

        private static bool Available(LevelSetMetadata __0)
        {
            return FastInitPlugin.Ready && DiyManager.levelSetInfos.Exists(entry => entry.Value == __0);
        }

        private static bool CheckSelection()
        {
            if (DiyManager.selectedLevelSet == null) return FastInitPlugin.Ready;
            if (Available(DiyManager.selectedLevelSet)) return true;
            DiyManager.selectedLevelSet = null;
            return false;
        }

        private static bool Finish(CallbackVoid __0)
        {
            FastInitPlugin.Requested = true;
            __0();
            return false;
        }

        private static void Readiness(ref bool __result) { __result &= FastInitPlugin.Ready; }

        private static bool Entries(ref List<KeyValuePair<string, LevelSetMetadata>> __result)
        {
            if (FastInitPlugin.Ready) return true;
            __result = new List<KeyValuePair<string, LevelSetMetadata>>();
            return false;
        }

        private static bool AllowResident(string __0)
        {
            return FastInitPlugin.Plan != null && !FastInitPlugin.Plan.Failures.ContainsKey(Path.GetDirectoryName(__0));
        }

        private static FileInfo[] Scheduled(DirectoryInfo directory, string pattern)
        {
            return pattern == "common*" ? new FileInfo[0] : directory.GetFiles(pattern);
        }

        private static string[] Approved(string root) { return FastInitPlugin.Plan.Allowed(); }

        // Generate already supports a missing spinner. Keep the truck interactive.
        private static T17DialogBox NoSpinner(bool singleUser) { return null; }

        private static IEnumerable<CodeInstruction> NonModal(IEnumerable<CodeInstruction> code)
        {
            return Replace(code, AccessTools.Method(typeof(T17DialogBoxManager), "GetDialog", new[] { typeof(bool) }), nameof(NoSpinner));
        }

        private static IEnumerable<CodeInstruction> SkipScheduled(IEnumerable<CodeInstruction> code)
        {
            return Replace(code, AccessTools.Method(typeof(DirectoryInfo), "GetFiles", new[] { typeof(string) }), nameof(Scheduled));
        }

        private static IEnumerable<CodeInstruction> FilterScan(IEnumerable<CodeInstruction> code)
        {
            return Replace(code, AccessTools.Method(typeof(Directory), "GetDirectories", new[] { typeof(string) }), nameof(Approved));
        }

        private static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> code, MethodInfo method, string replacement)
        {
            int found = 0;
            foreach (var op in code)
            {
                if (method.Equals(op.operand))
                {
                    op.opcode = OpCodes.Call;
                    op.operand = AccessTools.Method(typeof(NativeLoading), replacement);
                    found++;
                }
                yield return op;
            }
            if (found != 1) throw new InvalidOperationException("Unexpected DIYLevel call count: " + method);
        }

        internal static void RefreshMenu()
        {
            var menu = AccessTools.Field(typeof(DIYLevelEntryUI), "levelSetSelectionMenu").GetValue(null) as FrontendOptionsMenu;
            if (menu != null)
            {
                OC2DIYLevel.UIUtils.allMenus.Remove(menu);
                menu.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(menu.gameObject);
            }
            DIYLevelEntryUI.AddUI();
        }

        internal static void ConnectBrowser(Harmony h)
        {
            try
            {
                BepInEx.PluginInfo plugin;
                if (!Chainloader.PluginInfos.TryGetValue("oc2.levelbrowser", out plugin) || plugin.Instance == null) return;
                var type = plugin.Instance.GetType().Assembly.GetType("LevelBrowser.DiyBundles", true);
                h.Patch(AccessTools.Method(type, "Dispatch"), prefix: Hook(nameof(Dispatch)));
            }
            catch (Exception e) { FastInitPlugin.Log.LogWarning("Using full set configuration: " + e); }
        }

        private static void Clear() { directSet = null; directScene = null; }

        private static void Dispatch(object __0)
        {
            Clear();
            var type = __0.GetType();
            var set = AccessTools.Field(type, "Set")?.GetValue(__0) as LevelSetMetadata;
            var scene = AccessTools.Field(type, "Scene")?.GetValue(__0) as string;
            if (set == null || string.IsNullOrEmpty(scene) || !set.HasScene(scene) || set != DiyManager.sessionLevelSet) return;
            directSet = set;
            directScene = scene;
        }

        private static bool Populate(LevelEditorStub.LevelInfoSO __1)
        {
            return directSet == null || LevelSetLoader.Current?.LevelSet != directSet
                || string.Equals(__1.sceneName, directScene, StringComparison.OrdinalIgnoreCase);
        }

        private static void Load(InfoBundle __instance, string __0, ref IEnumerator __result)
        {
            var loader = LevelSetLoader.Current;
            if (loader == null || Source.GetValue(loader) != __instance) return;
            string scene = directSet == loader.LevelSet ? directScene : null;
            var dependencies = FastInitPlugin.Plan.Graph.Dependencies(__0, scene);
            if (dependencies.Count > 0) __result = LoadDependencies(__instance, dependencies, __result);
        }

        private static IEnumerator LoadDependencies(InfoBundle source, List<string> paths, IEnumerator original)
        {
            var owned = new List<AssetBundle>();
            Owned.Add(source, owned);
            var residents = (Dictionary<string, AssetBundle>)Residents.GetValue(null);
            foreach (var path in paths)
            {
                if (residents.ContainsKey(path)) continue;
                AssetBundleCreateRequest request = null;
                try { request = AssetBundle.LoadFromFileAsync(path); }
                catch (Exception e) { FastInitPlugin.Log.LogError(e); }
                if (request != null) yield return request;
                var bundle = request == null ? null : request.assetBundle;
                if (bundle == null)
                {
                    var error = new IOException(FastInitPlugin.NoticeSource + " Failed to load CAB dependency: " + path);
                    FastInitPlugin.Log.LogError(error);
                    AccessTools.PropertySetter(typeof(InfoBundle), "Error").Invoke(source, new object[] { error });
                    yield break;
                }
                owned.Add(bundle);
            }
            yield return original;
        }

        private static void Dispose(InfoBundle __instance)
        {
            List<AssetBundle> bundles;
            if (!Owned.TryGetValue(__instance, out bundles)) return;
            Owned.Remove(__instance);
            for (int i = bundles.Count - 1; i >= 0; i--)
                if (bundles[i] != null) bundles[i].Unload(true);
        }
    }
}
