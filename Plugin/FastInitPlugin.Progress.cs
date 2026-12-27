using System;
using System.Collections.Generic;
using LevelEditorStub;
using OC2DIYLevel;
using UnityEngine;

namespace DIYLevelFastInit
{
    public partial class FastInitPlugin
    {
        // Quick per-set checks last milliseconds; surface the checking line only
        // once a batch runs past this so the corner label never flickers.
        private const float InfoProgressDelaySeconds = 0.5f;

        private void OnGUI()
        {
            bool catalogLoading = !QuietDirectoryRefresh && Loading && (Syncing || TotalSets > 0);
            string infoPreparing = QuietDirectoryRefresh ? null : InfoOptimizationProgress;
            if (infoPreparing != null
                && Time.realtimeSinceStartup - InfoOptimizationStartedRealtime < InfoProgressDelaySeconds)
            {
                infoPreparing = null;
            }
            string commonPreparing = QuietDirectoryRefresh ? null : WLoaderInterop.OptimizationProgress;
            if (commonPreparing != null
                && Time.realtimeSinceStartup - WLoaderInterop.ConversionStartedRealtime < InfoProgressDelaySeconds)
            {
                commonPreparing = null;
            }
            string levelLoading = OnDemandResources.LevelLoadProgress;
            bool thumbnails = !QuietDirectoryRefresh && OnDemandResources.WarmingThumbnails
                && !OnDemandResources.IsTransitioning && !PseudoPrefabManager.isInCustomLevel;
            string hint = ResourceFailures.HelpDialog.Status;
            if (hint == null && !catalogLoading && !thumbnails && levelLoading == null && infoPreparing == null && commonPreparing == null)
            {
                return;
            }
            try
            {
                if (_progressStyle == null)
                {
                    _progressStyle = new GUIStyle(GUI.skin.label);
                    _progressStyle.fontSize = 18;
                    _progressStyle.fontStyle = FontStyle.Bold;
                    _progressStyle.alignment = TextAnchor.UpperRight;
                }
                EnsureProgressFont();
                List<KeyValuePair<string, LevelSetInfoSO>> infos = DIYLevelAssetBundleManager.levelSetInfos;
                int done = (infos != null) ? infos.Count : 0;
                // Foreground level entry outranks background conversion progress.
                string text = hint ?? (levelLoading != null ? levelLoading
                    : infoPreparing != null ? infoPreparing
                    : catalogLoading ? (Syncing ? I18n.Get(TextKey.HudLevelsRefreshing) : I18n.Format(TextKey.HudLevelsLoading, done, TotalSets))
                    : commonPreparing != null ? commonPreparing
                    : I18n.Format(TextKey.HudPreviewsCaching, OnDemandResources.ThumbnailDone, OnDemandResources.ThumbnailTotal));
                Rect rect = new Rect(Screen.width - 336, 6, 330, 26);
                // The label used to assume 330px was enough; longer states (entry dependency
                // progress) were clipped. Size the rect to the text instead, so no wording
                // change can truncate it again; the screen width remains the hard bound.
                GUIContent content = new GUIContent(text);
                float width = Math.Min(Screen.width - 16f, _progressStyle.CalcSize(content).x + 12f);
                if (width > rect.width) rect = new Rect(Screen.width - width - 6f, rect.y, width, rect.height);
                _progressStyle.wordWrap = hint != null;
                if (_progressStyle.wordWrap)
                {
                    rect.width = Mathf.Min(rect.width, Screen.width * 0.65f);
                    rect.x = Screen.width - rect.width - 6f;
                    rect.height = Mathf.Max(rect.height, _progressStyle.CalcHeight(content, rect.width) + 6f);
                }
                _progressStyle.normal.textColor = Color.black;
                GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), content, _progressStyle);
                _progressStyle.normal.textColor = Color.white;
                GUI.Label(rect, content, _progressStyle);
            }
            catch (Exception)
            {
            }
        }

        // Prefer the game's active T17Text font; fall back to an OS dynamic font until UI loads.
        private static void EnsureProgressFont()
        {
            SupportedLanguages language = I18n.CurrentLanguage;
            bool languageChanged = !_progressFontLanguage.HasValue || _progressFontLanguage.Value != language;
            if (!languageChanged && _progressStyle.font != null) return;

            Font resolved = FindActiveGameUiFont();
            if (resolved != null)
            {
                ReleaseOsProgressFont();
                _progressStyle.font = resolved;
                _progressFontLanguage = language;
                return;
            }

            if (languageChanged || _progressOsFont == null)
            {
                ReleaseOsProgressFont();
                try { _progressOsFont = Font.CreateDynamicFontFromOSFont(I18n.GetHudOsFontCandidates(language), 18); }
                catch { _progressOsFont = null; }
            }
            if (_progressOsFont != null)
            {
                _progressStyle.font = _progressOsFont;
                _progressFontLanguage = language;
            }
        }

        private static Font FindActiveGameUiFont()
        {
            try
            {
                T17Text sample = UnityEngine.Object.FindObjectOfType<T17Text>();
                if (sample != null && sample.font != null) return sample.font;
            }
            catch { }
            return null;
        }

        private static void ReleaseOsProgressFont()
        {
            if (_progressOsFont != null)
            {
                if (_progressStyle != null && ReferenceEquals(_progressStyle.font, _progressOsFont))
                    _progressStyle.font = null;
                try { UnityEngine.Object.Destroy(_progressOsFont); }
                catch { }
                _progressOsFont = null;
            }
        }

        internal static void DisposeProgressFont()
        {
            ReleaseOsProgressFont();
            _progressStyle = null;
            _progressFontLanguage = null;
        }
    }
}
