using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;

namespace DIYLevelFastInit
{
    public partial class FastInitPlugin
    {
        private void ConfigureBundleCache()
        {
            BundleFileCache.Shutdown();
            try
            {
                BindLoadingSettings();
                Log.LogInfo("level bundles use source files directly; runtime LZ4 cache is disabled (legacy cache options are ignored)");
            }
            catch (Exception e) { Log.LogWarning("level bundle startup options unavailable; defaults retained: " + e.Message); }
        }

        // One startup snapshot of every set's top-level bundle files, in directory
        // order; also seeds the global file counter used by the progress label.
        internal static List<string>[] CollectSetBundlePaths(List<DirectoryInfo> dirs)
        {
            List<string>[] result = new List<string>[dirs.Count];
            int total = 0;
            for (int i = 0; i < dirs.Count; i++)
            {
                List<string> paths = new List<string>();
                foreach (FileInfo file in FastInitHost.SafeGetFiles(dirs[i], "*"))
                    if (LevelBundleFiles.IsBundle(file.FullName)) paths.Add(file.FullName);
                result[i] = paths;
                total += paths.Count;
            }
            InfoOptimizationTotal = total;
            return result;
        }

        // A file is blocked only while the active batch still owns it; settled files
        // of other sets stay loadable while their conversion window is open.
        internal static bool InfoFilePreparing(string path)
        {
            InfoBundleOptimizationBatch batch = _infoOptimization;
            return batch != null && batch.IsPending(path);
        }

        // A set is blocked only while its own conversion batch is running.
        internal static bool InfoSetPreparing(string setDirectory)
        {
            return InfoFilesPreparing && setDirectory != null
                && string.Equals(PreparingSetDirectory, setDirectory, StringComparison.OrdinalIgnoreCase);
        }

        // Per-set startup conversion: this set's files are fully converted (workers
        // drained, work directory cleaned) before its catalog request runs, so the
        // set can publish to the level-set menu immediately (see FastInitHost.LoadHeavy).
        internal static IEnumerator PrepareSetInfoFiles(string setDirectory, List<string> paths)
        {
            string setName = Path.GetFileName(setDirectory);
            InfoBundleOptimizationBatch batch = null;
            try
            {
                batch = new InfoBundleOptimizationBatch(paths.ToArray());
                _infoOptimization = batch;
                InfoFilesPreparing = true;
                PreparingSetDirectory = setDirectory;
                InfoOptimizationStartedRealtime = UnityEngine.Time.realtimeSinceStartup;
                InfoOptimizationProgress = FormatInfoProgress(InfoOptimizationDone, InfoOptimizationTotal, null);
                Log.LogInfo("startup level bundle optimization started [" + setName + "]: " + paths.Count + " files");
                batch.Start();
                while (!batch.Done)
                {
                    UpdateInfoOptimization(batch);
                    yield return null;
                }
                UpdateInfoOptimization(batch);
                Log.LogInfo("startup level bundle preparation complete [" + setName + "]: "
                    + batch.Completed + "/" + batch.Total + " files");
                InfoOptimizationDone += batch.Completed;
                foreach (InfoBundleOptimizationBatch.PreparedFile prepared in batch.PreparedFiles)
                {
                    CatalogIndexStore.Default.UpsertFastFile(
                        Path.GetDirectoryName(prepared.Path),
                        Path.GetFileName(prepared.Path),
                        prepared.Length,
                        prepared.Modified,
                        FastFileStamp.KindFastBundle);
                }
            }
            finally
            {
                if (batch != null) batch.Dispose();
                if (batch == null || batch.Done)
                {
                    InfoFilesPreparing = false;
                    PreparingSetDirectory = null;
                    InfoOptimizationProgress = null;
                    if (ReferenceEquals(_infoOptimization, batch)) _infoOptimization = null;
                }
            }
        }

        // Defensive end-of-startup gate clear (empty levels dir, conversion options
        // off, or an aborted pipeline). A still-running batch keeps the gate.
        internal static void FinishStartupInfoPreparation()
        {
            InfoBundleOptimizationBatch batch = _infoOptimization;
            if (batch == null)
            {
                InfoFilesPreparing = false;
                PreparingSetDirectory = null;
                InfoOptimizationProgress = null;
                return;
            }
            if (batch.Done)
            {
                batch.Dispose();
                _infoOptimization = null;
                InfoFilesPreparing = false;
                PreparingSetDirectory = null;
                InfoOptimizationProgress = null;
            }
        }

        private static void UpdateInfoOptimization(InfoBundleOptimizationBatch batch)
        {
            batch.Drain(delegate(string message) { Log.LogInfo(message); }, delegate(string message) { Log.LogDebug(message); });
            if (batch.Done)
            {
                if (ReferenceEquals(_infoOptimization, batch))
                {
                    InfoFilesPreparing = false;
                    PreparingSetDirectory = null;
                    InfoOptimizationProgress = null;
                }
                return;
            }
            string current = batch.Current;
            InfoOptimizationProgress = FormatInfoProgress(InfoOptimizationDone + batch.Completed, InfoOptimizationTotal,
                string.IsNullOrEmpty(current) ? null : Path.GetFileName(current));
        }

        private static string FormatInfoProgress(int completed, int total, string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return I18n.Format(TextKey.HudInfoChecking, completed, total);
            return I18n.Format(TextKey.HudInfoCheckingFile, completed, total, fileName);
        }

        private void Update()
        {
            if (_legacyConflict != null)
            {
                _legacyConflict.Tick();
                return;
            }
            if (_blockerConflict != null) _blockerConflict.Tick();
            if (_resourceFailureBlocker != null) _resourceFailureBlocker.Tick();
            else if (_blockerConflict == null) ResourceFailures.PreparationFailureNotice.Tick();
            ResourceFailures.BackgroundHelp.Tick();
            DuplicateCommonDialog.Tick(_blockerConflict != null && _blockerConflict.IsActive);
            InfoBundleOptimizationBatch batch = _infoOptimization;
            if (!_patchesReady || batch == null) return;
            UpdateInfoOptimization(batch);
            if (batch.Done && ReferenceEquals(_infoOptimization, batch))
            {
                batch.Dispose();
                _infoOptimization = null;
            }
        }
    }
}
