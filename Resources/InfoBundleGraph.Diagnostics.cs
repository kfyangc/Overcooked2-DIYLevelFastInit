using System;
using System.Collections.Generic;
using System.IO;
using DIYLevelFastInit.ResourceFailures;

namespace DIYLevelFastInit
{
    internal static partial class InfoBundleGraph
    {
        // Failure-only diagnostic pass: inspects external CAB references in the selected level's
        // info/scene bundles and maps them against all installed info* and shared common*/commonW*
        // bundles so unresolved-reference errors name the exact missing or failed packs.
        internal static UnresolvedReferenceReport DiagnoseUnresolved(string scene, string infoFile, string sceneFile,
            HashSet<string> requiredBundles, Dictionary<string, int> fieldCounts, string diyPluginDir)
        {
            UnresolvedReferenceReport report = new UnresolvedReferenceReport();
            if (fieldCounts != null)
            {
                foreach (KeyValuePair<string, int> pair in fieldCounts)
                    report.FieldCounts[pair.Key] = pair.Value;
            }
            report.WLoaderInstalled = WLoaderInterop.IsWLoaderInstalled;
            report.WaitEndReason = WLoaderInterop.LastWaitEndReason;
            report.SharedStateSummary = WLoaderInterop.StateDescription();

            try
            {
                HashSet<string> selfCabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                HashSet<string> referencedCabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                List<string> inspectTargets = new List<string>();
                if (!string.IsNullOrEmpty(infoFile) && File.Exists(infoFile)) inspectTargets.Add(Path.GetFullPath(infoFile));
                if (requiredBundles != null)
                {
                    foreach (string req in requiredBundles)
                    {
                        if (!string.IsNullOrEmpty(req) && QichiResources.IsRequired(req) && !QichiResources.IsAvailable)
                            report.MissingQichiRuntime = true;
                        if (!string.IsNullOrEmpty(req) && File.Exists(req))
                        {
                            string full = Path.GetFullPath(req);
                            if (!inspectTargets.Contains(full)) inspectTargets.Add(full);
                        }
                    }
                }
                if (!string.IsNullOrEmpty(infoFile) && QichiResources.IsRequired(infoFile) && !QichiResources.IsAvailable)
                    report.MissingQichiRuntime = true;
                if (!string.IsNullOrEmpty(sceneFile) && File.Exists(sceneFile))
                {
                    string fullScene = Path.GetFullPath(sceneFile);
                    if (!inspectTargets.Contains(fullScene)) inspectTargets.Add(fullScene);
                }

                for (int i = 0; i < inspectTargets.Count; i++)
                {
                    Source source = TryOpenSilent(inspectTargets[i]);
                    if (source == null) continue;
                    CollectCabinetNames(source, selfCabs);
                    string[] refs = TryReferencesSilent(source);
                    if (refs == null) continue;
                    for (int r = 0; r < refs.Length; r++) referencedCabs.Add(refs[r]);
                }

                // Map known CABs from installed shared packs (common* / commonW*), other info* bundles,
                // and auxiliary top-level bundles in the same set directory (such as custom_recipes).
                Dictionary<string, string> sharedCabOwners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, string> localCabOwners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                int diyCommonCount;
                List<string> sharedPaths = WLoaderInterop.GetKnownSharedBundlePaths(diyPluginDir, out diyCommonCount);
                report.DiyCommonCount = diyCommonCount;
                HashSet<string> installedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < sharedPaths.Count; i++)
                {
                    string sharedPath = sharedPaths[i];
                    string name = Path.GetFileName(sharedPath);
                    if (!string.Equals(name, "common", StringComparison.OrdinalIgnoreCase) && installedNames.Add(name))
                        report.InstalledSharedBundles.Add(name);
                    Source source = TryOpenSilent(sharedPath);
                    if (source == null) continue;
                    foreach (Node node in source.Nodes)
                    {
                        if (!IsCabinetNode(node.Name)) continue;
                        if (!sharedCabOwners.ContainsKey(node.Name)) sharedCabOwners.Add(node.Name, name);
                    }
                }
                report.InstalledSharedBundles.Sort(StringComparer.OrdinalIgnoreCase);

                // Scan same-set auxiliary bundles (e.g. custom_recipes) and other levels/*/info* bundles.
                if (!string.IsNullOrEmpty(infoFile))
                {
                    string setDir = Path.GetDirectoryName(Path.GetFullPath(infoFile));
                    if (!string.IsNullOrEmpty(setDir) && Directory.Exists(setDir))
                    {
                        foreach (FileInfo file in FastInitHost.SafeGetFiles(new DirectoryInfo(setDir), "*"))
                        {
                            if (!LevelBundleFiles.IsBundle(file.FullName)) continue;
                            Source source = TryOpenSilent(file.FullName);
                            if (source == null) continue;
                            string label = Path.GetFileName(setDir) + "/" + file.Name;
                            foreach (Node node in source.Nodes)
                            {
                                if (!IsCabinetNode(node.Name)) continue;
                                if (!localCabOwners.ContainsKey(node.Name)) localCabOwners.Add(node.Name, label);
                            }
                        }
                        DirectoryInfo parent = Directory.GetParent(setDir);
                        if (parent != null && parent.Exists)
                        {
                            foreach (DirectoryInfo dir in FastInitHost.SafeGetDirs(parent.FullName))
                            {
                                List<FileInfo> infos = FastInitHost.SafeGetFiles(dir, "info*");
                                if (infos.Count == 0) continue;
                                Source source = TryOpenSilent(infos[0].FullName);
                                if (source == null) continue;
                                string label = dir.Name + "/" + infos[0].Name;
                                foreach (Node node in source.Nodes)
                                {
                                    if (!IsCabinetNode(node.Name)) continue;
                                    if (!localCabOwners.ContainsKey(node.Name)) localCabOwners.Add(node.Name, label);
                                }
                            }
                        }
                    }
                }

                HashSet<string> failedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                HashSet<string> unloadedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                HashSet<string> loadedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                HashSet<string> missingCabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (string cab in referencedCabs)
                {
                    if (selfCabs.Contains(cab)) continue;
                    string sharedName;
                    if (sharedCabOwners.TryGetValue(cab, out sharedName))
                    {
                        if (WLoaderInterop.IsBundleFailed(sharedName))
                            failedSet.Add(sharedName);
                        else if (!WLoaderInterop.IsBundleResident(sharedName))
                            unloadedSet.Add(sharedName);
                        else
                            loadedSet.Add(sharedName);
                        continue;
                    }
                    string localName;
                    if (localCabOwners.TryGetValue(cab, out localName))
                    {
                        string bundleFileName = Path.GetFileName(localName);
                        if (!WLoaderInterop.IsBundleResident(bundleFileName))
                            unloadedSet.Add(localName);
                        else
                            loadedSet.Add(localName);
                        continue;
                    }
                    missingCabs.Add(cab);
                }

                // Also include any shared bundles that failed to load or remained unloaded overall
                // if none of the referenced CABs directly mapped to a failed/unloaded bundle
                // (for instance, a corrupt common* whose UnityFS header could not be parsed).
                foreach (string failed in WLoaderInterop.GetFailedBundleNames())
                    failedSet.Add(failed);
                if (unloadedSet.Count == 0)
                {
                    foreach (string unloaded in WLoaderInterop.GetUnloadedScheduledNames())
                        unloadedSet.Add(unloaded);
                }

                report.FailedBundles.AddRange(failedSet);
                report.FailedBundles.Sort(StringComparer.OrdinalIgnoreCase);
                report.UnloadedBundles.AddRange(unloadedSet);
                report.UnloadedBundles.Sort(StringComparer.OrdinalIgnoreCase);
                report.LoadedReferencedBundles.AddRange(loadedSet);
                report.LoadedReferencedBundles.Sort(StringComparer.OrdinalIgnoreCase);
                report.MissingCabs.AddRange(missingCabs);
                report.MissingCabs.Sort(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception e)
            {
                FastInitPlugin.Log.LogWarning("unresolved reference diagnostics failed [" + scene + "]: " + e.Message);
            }
            return report;
        }

        private static bool IsCabinetNode(string name)
        {
            if (string.IsNullOrEmpty(name) || !name.StartsWith("CAB-", StringComparison.OrdinalIgnoreCase)) return false;
            return !name.EndsWith(".resS", StringComparison.OrdinalIgnoreCase)
                && !name.EndsWith(".resource", StringComparison.OrdinalIgnoreCase);
        }

        private static void CollectCabinetNames(Source source, HashSet<string> target)
        {
            foreach (Node node in source.Nodes)
                if (IsCabinetNode(node.Name)) target.Add(node.Name);
        }

        private static Source TryOpenSilent(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                return Open(Path.GetFullPath(path));
            }
            catch { return null; }
        }

        private static string[] TryReferencesSilent(Source source)
        {
            try { return References(source); }
            catch { return null; }
        }
    }
}
