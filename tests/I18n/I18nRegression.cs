using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using DIYLevelFastInit;
using DIYLevelFastInit.ResourceFailures;
using UnityEngine;
using OC2DIYLevel;
using OC2DIYLevel.Extension;
using LevelEditorStub;

public enum SupportedLanguages
{
    English,
    French,
    Italian,
    German,
    Spanish,
    Russian,
    Chinese,
    ChineseTraditional,
    Japanese,
    Korean,
    Polish,
    Brazilian
}

public static class Localization
{
    public static SupportedLanguages StubLanguage = SupportedLanguages.English;
    public static bool ThrowOnGetLanguage;

    public static SupportedLanguages GetLanguage()
    {
        if (ThrowOnGetLanguage) throw new InvalidOperationException("simulated game localization failure");
        return StubLanguage;
    }
}

internal static class I18nRegression
{
    private static int _assertions;

    private static int Main()
    {
        VerifyUtf8Bom();
        VerifyAllLanguagesAndKeys();
        VerifyDiagnosticScope();
        VerifyTraditionalChineseDistinct();
        VerifyLanguageResolutionAndFallback();
        VerifyPreparationFailureFormattingAcrossLanguages();
        VerifyPlayerAdvice();
        VerifyHelpDialogs();
        VerifyBackgroundHelp();
        Console.WriteLine("I18nRegression PASSED (" + _assertions + " assertions)");
        return 0;
    }

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new Exception("Assertion failed: " + message);
    }

    private static void VerifyDiagnosticScope()
    {
        string dir = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "test-maps", "demo")).FullName;
        string info = Path.Combine(dir, "info_demo");
        File.WriteAllText(info, "");
        var report = InfoBundleGraph.DiagnoseUnresolved("test", info, null, null, null, dir);
        Assert(report.FailedBundles.Count == 1 && report.FailedBundles[0] == "common01", "only traced failures");
        Assert(report.UnloadedBundles.Count == 0 && report.OtherPending.Contains("common03"), "exclude unrelated pending files");
        Assert(report.OtherFailures.Contains("common02"), "retain background diagnostics");
        Assert(PreparationFailure.UnresolvedReferences("demo", dir, report).LogSummary.Contains("otherFailures=common02"),
            "background failures available to support");
        var incomplete = InfoBundleGraph.DiagnoseUnresolved("test", info, null, null, null, null);
        Assert(incomplete.InspectionIncomplete && incomplete.DiyCommonCount < 0, "failed listing is not an empty listing");
    }

    private static void VerifyUtf8Bom()
    {
        string i18nPath = null;
        DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            string candidate = Path.Combine(dir.FullName, "Infrastructure", "I18n.cs");
            if (File.Exists(candidate))
            {
                i18nPath = candidate;
                break;
            }
            dir = dir.Parent;
        }
        Assert(i18nPath != null && File.Exists(i18nPath), "Infrastructure/I18n.cs not found above " + AppContext.BaseDirectory);
        byte[] bytes = File.ReadAllBytes(i18nPath);
        Assert(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF,
            "Infrastructure/I18n.cs must retain UTF-8 BOM for net35 csc");
    }

    private static void VerifyAllLanguagesAndKeys()
    {
        Assert(I18n.AllLanguages.Length == 12, "Expected 12 supported languages");
        int keyCount = (int)TextKey.Count;
        Assert(keyCount > 50, "Expected full TextKey inventory");

        Regex placeholderRegex = new Regex(@"\{(\d+)\}", RegexOptions.Compiled);

        for (int k = 0; k < keyCount; k++)
        {
            TextKey key = (TextKey)k;
            string en = I18n.Get(SupportedLanguages.English, key);
            Assert(!string.IsNullOrEmpty(en), "English missing key " + key);
            HashSet<int> enPlaceholders = ExtractPlaceholders(placeholderRegex, en, SupportedLanguages.English, key);

            int maxIndex = -1;
            foreach (int idx in enPlaceholders)
                if (idx > maxIndex) maxIndex = idx;
            object[] sampleArgs = new object[maxIndex + 1];
            for (int i = 0; i < sampleArgs.Length; i++)
                sampleArgs[i] = "ARG_" + i;

            foreach (SupportedLanguages lang in I18n.AllLanguages)
            {
                string val = I18n.Get(lang, key);
                Assert(!string.IsNullOrEmpty(val), lang + " missing key " + key);
                Assert(val.IndexOf('\uFFFD') < 0, lang + " contains replacement char for " + key);

                HashSet<int> langPlaceholders = ExtractPlaceholders(placeholderRegex, val, lang, key);
                Assert(enPlaceholders.SetEquals(langPlaceholders),
                    "Placeholder mismatch for " + lang + "." + key + ": en=" + en + " vs " + val);

                string formatted = I18n.Format(lang, key, sampleArgs);
                for (int i = 0; i < sampleArgs.Length; i++)
                    Assert(formatted.IndexOf("ARG_" + i, StringComparison.Ordinal) >= 0,
                        "Formatted output missing ARG_" + i + " for " + lang + "." + key);
            }
        }
    }

    private static HashSet<int> ExtractPlaceholders(Regex regex, string pattern, SupportedLanguages lang, TextKey key)
    {
        // Reject unbalanced braces (strict check since none of our strings use literal braces).
        int open = 0;
        for (int i = 0; i < pattern.Length; i++)
        {
            if (pattern[i] == '{') open++;
            else if (pattern[i] == '}') open--;
            Assert(open >= 0 && open <= 1, "Unbalanced braces in " + lang + "." + key + ": " + pattern);
        }
        Assert(open == 0, "Unclosed brace in " + lang + "." + key + ": " + pattern);

        HashSet<int> set = new HashSet<int>();
        foreach (Match m in regex.Matches(pattern))
            set.Add(int.Parse(m.Groups[1].Value));
        return set;
    }

    private static void VerifyTraditionalChineseDistinct()
    {
        int different = 0;
        for (int k = 0; k < (int)TextKey.Count; k++)
        {
            TextKey key = (TextKey)k;
            if (I18n.Get(SupportedLanguages.Chinese, key) != I18n.Get(SupportedLanguages.ChineseTraditional, key))
                different++;
        }
        Assert(different >= 60, "ChineseTraditional should be independently translated (diff=" + different + ")");
    }

    private static void VerifyLanguageResolutionAndFallback()
    {
        I18n.LanguageOverride = null;
        Localization.ThrowOnGetLanguage = false;
        Localization.StubLanguage = SupportedLanguages.Japanese;
        Assert(I18n.CurrentLanguage == SupportedLanguages.Japanese, "Follows game language dynamically");

        Localization.StubLanguage = SupportedLanguages.Polish;
        Assert(I18n.CurrentLanguage == SupportedLanguages.Polish, "Tracks live game language changes");

        I18n.LanguageOverride = SupportedLanguages.Korean;
        Assert(I18n.CurrentLanguage == SupportedLanguages.Korean, "LanguageOverride overrides game language for tests");

        I18n.LanguageOverride = null;
        Localization.ThrowOnGetLanguage = true;
        Assert(I18n.CurrentLanguage == SupportedLanguages.English, "Exception in Localization.GetLanguage falls back to English");
        Localization.ThrowOnGetLanguage = false;
    }

    private static void VerifyPreparationFailureFormattingAcrossLanguages()
    {
        UnresolvedReferenceReport report = new UnresolvedReferenceReport
        {
            MissingQichiRuntime = true,
            WLoaderInstalled = false,
            DiyCommonCount = 0,
            WaitEndReason = "timeout"
        };
        report.FieldCounts["recipes"] = 2;
        report.FieldCounts["hordeWaves"] = 1;
        report.FailedBundles.Add("commonW1");
        report.UnloadedBundles.Add("common01");
        report.MissingCabs.Add("CAB-0123456789abcdef");

        PreparationFailure unresolved = PreparationFailure.UnresolvedReferences("s_demo", "/levels/demo_set", report);
        PreparationFailure missingCore = PreparationFailure.MissingCoreFile("/plugins/common", null, false, null);

        foreach (SupportedLanguages lang in I18n.AllLanguages)
        {
            I18n.LanguageOverride = lang;
            var advice = PlayerHelp.ForPreparation(unresolved);
            string msg = advice.Message();
            string coreMsg = PlayerHelp.ForPreparation(missingCore).Message();
            Assert(advice.Problem == TextKey.HelpQichiMissing && msg.Contains("QichiRuntime"), lang + " actionable known cause");
            Assert(!msg.Contains("commonW1") && !msg.Contains("common01") && !msg.Contains("CAB-"), lang + " diagnostic dump");
            Assert(!coreMsg.Contains("/plugins/") && coreMsg.Contains("OC2DIYLevel"), lang + " core advice");
            foreach (PreparationFailureKind kind in Enum.GetValues(typeof(PreparationFailureKind)))
            {
                PlayerHelp entry = PlayerHelp.ForPreparation(new PreparationFailure { Kind = kind, TechnicalDetail = "opaque error" });
                string body = entry.Message();
                Assert(body.Length > 5 && !body.Contains("opaque error") && !body.Contains("{0}"), lang + " player message " + kind);
            }
            foreach (string reason in new[] { "FileNotFoundException", "IsolatedStorageException", "DirectoryNotFoundException",
                "NullReferenceException", "IOException: Cannot load info dependency", "Unresolved level references", "unknown" })
            {
                string raw = PlayerHelp.ForRaw(reason + ": C:\\Users\\Private\\something").Message();
                Assert(!raw.Contains("Private") && !raw.Contains("Exception"), lang + " raw error leaked");
            }
            Assert(I18n.GetHudOsFontCandidates(lang).Length > 0, lang + " HUD font candidates empty");
        }
        I18n.LanguageOverride = null;
    }

    private static void VerifyPlayerAdvice()
    {
        var report = new UnresolvedReferenceReport { DiyCommonCount = 1 };
        var failure = PreparationFailure.UnresolvedReferences("s_internal", "/levels/example", report);
        report.OtherFailures.Add("common99");
        report.OtherPending.Add("commonW3");
        Assert(PlayerHelp.ForPreparation(failure).Action == TextKey.HelpOther, "unrelated failures are not proof");
        report.MissingCabs.Add("CAB-sample");
        Assert(PlayerHelp.ForPreparation(failure).Action == TextKey.HelpWeb, "conditional web instructions");
        report.WLoaderInstalled = true;
        Assert(PlayerHelp.ForPreparation(failure).Action == TextKey.HelpPacks, "installed loader never requires reinstall by default");
        report.InspectionIncomplete = true;
        report.DiyCommonCount = 0;
        Assert(PlayerHelp.ForPreparation(failure).Action == TextKey.HelpOther, "incomplete inspection avoids installation advice");
        report.InspectionIncomplete = false;
        Assert(PlayerHelp.ForPreparation(failure).Action == TextKey.HelpCheckCore, "confirm before repairing core");
        report.UnloadedBundles.Add("common01");
        report.WaitEndReason = "timeout";
        Assert(PlayerHelp.ForPreparation(failure).Problem == TextKey.HelpSlow, "timeout");
        report.WaitEndReason = "stall";
        Assert(PlayerHelp.ForPreparation(failure).Problem == TextKey.HelpStalled, "stalled");
        report.FailedBundles.Add("common02");
        Assert(PlayerHelp.ForPreparation(failure).File == "common02", "only directly relevant file");
        foreach (string reason in new[] { "unsupported Qichi runtime resource loader", "Qichi runtime still has an active resource request",
            "qichi_assets bundle returned null" })
        {
            var help = PlayerHelp.ForPreparation(PreparationFailure.QichiDependencyFailed("s_hidden", reason));
            TextKey expected = reason.StartsWith("unsupported") ? TextKey.HelpQichiVersion
                : reason.Contains("active") ? TextKey.HelpPending : TextKey.HelpQichiRead;
            Assert(help.Problem == expected && !help.Message().Contains(reason), "Qichi action");
        }
        Assert(PlayerHelp.ForRaw("System.IO.IOException: Level no longer in catalog").Refresh, "specific cause before generic IO");
        Assert(PlayerHelp.ForRaw("System.UnauthorizedAccessException: no access").Problem == TextKey.HelpAccess, "access denied");
        Assert(PlayerHelp.ForRaw("the files are being prepared").Title == TextKey.HelpWait, "raw busy state");
        Assert(PlayerHelp.Label(new string('x', 10000)).Length <= 65 && !PlayerHelp.Label("x\n<color>").Contains("<"),
            "bounded single-line map names");
    }

    private static void VerifyHelpDialogs()
    {
        I18n.LanguageOverride = SupportedLanguages.Chinese;
        var catalog = DIYLevelAssetBundleManager.levelSetInfos;
        catalog.Add(new("demo", new LevelSetInfoSO
        {
            levelSetName = "Test", levelSetNameZH = "测试包", version = "7",
            levelInfos = new[] { new LevelInfoSO { sceneName = "s_map", levelName = "Map", levelNameZH = "厨房" } }
        }));
        var help = PlayerHelp.ForPreparation(PreparationFailure.CatalogOutOfSync("s_map", "secret"));
        HelpDialog.Identify(help, "s_map", null, null);
        Assert(help.Subject.Contains("测试包") && help.Subject.Contains("厨房") && help.Subject.Contains("7"), "map identity");
        Assert(HelpDialog.LocalFolder(AppContext.BaseDirectory) != null, "plugin root allowed");
        Assert(HelpDialog.LocalFolder(Path.Combine(AppContext.BaseDirectory, "..")) == null, "no parent escape");
        Assert(HelpDialog.LocalFolder("https://example.invalid/") == null, "no arbitrary shell target");
        Assert(PlayerHelp.Label("C:\\Users\\Private") == "" && PlayerHelp.Label(" /Users/Private") == "", "no profile paths");
        var dialog = new T17DialogBox { Queued = true };
        ConnectionStatusPublicizer.Online = true;
        int confirms = 0;
        HelpDialog.Show(dialog, help, () => confirms++);
        Assert(GUIUtility.Writes == 0 && dialog.OnUpdate != null, "queued dialog did not copy");
        var update = dialog.OnUpdate;
        update(dialog);
        Assert(GUIUtility.Writes == 0, "invisible dialog did not copy");
        dialog.IsActive = true;
        update(dialog);
        string first = GUIUtility.Buffer;
        Assert(first.Contains("厨房") && first.Contains("2 人") && first.Contains("加入房间")
            && first.Contains("FastInit test") && first.Contains("OC2DIYLevel") && first.Contains("WLoader")
            && !first.Contains("secret") && !first.Contains("s_map") && !first.Contains("已复制"), "actionable minimal summary");
        Assert(dialog.Message.Contains("已复制") && dialog.Decline == "Text.Button.Okay", "visible success and default OK");
        GUIUtility.Buffer = "new user text";
        update(dialog);
        Assert(GUIUtility.Writes == 1 && GUIUtility.Buffer == "new user text", "no per-frame overwrite");
        dialog.OnConfirm();
        dialog.OnCancel();
        Assert(confirms == 1 && FastInitPlugin.Refreshes == 1, "single close and refresh");
        dialog.Queued = false;
        dialog.m_DeclineButton = null;
        HelpDialog.Show(dialog, help, null);
        dialog.OnConfirm();
        Assert(dialog.Confirm == "Text.Button.Okay" && FastInitPlugin.Refreshes == 1, "single button safely dismisses");
        dialog.m_DeclineButton = new object();
        GUIUtility.Deny = true;
        HelpDialog.Show(dialog, help, () => confirms++);
        dialog.OnDecline();
        Assert(dialog.Message.Contains("截图") && !dialog.Message.Contains("已复制") && confirms == 2 && FastInitPlugin.Refreshes == 1,
            "clipboard failure does not block default dismissal");
        GUIUtility.Deny = false;
        GUIUtility.Buffer = "unchanged";
        GUIUtility.Ignore = true;
        HelpDialog.Show(dialog, help, null);
        Assert(dialog.Message.Contains("截图"), "verify clipboard readback");
        GUIUtility.Ignore = false;
        ConnectionStatusPublicizer.Host = true;
        dialog.IsActive = false;
        T17DialogBoxManager.Next = dialog;
        int previous = GUIUtility.Writes;
        PreparationFailureNotice.Report("s_map", PreparationFailure.StillPreparing("s_map", true));
        PreparationFailureNotice.Tick();
        Assert(GUIUtility.Writes == previous && !dialog.IsActive, "normal waits never overwrite clipboard");
        PreparationFailureNotice.BeginAttempt("s_map");
        PreparationFailureNotice.Report("s_map", PreparationFailure.MissingSceneBundle("s_map", "demo",
            Path.Combine(AppContext.BaseDirectory, "demo", "map1")));
        PreparationFailureNotice.Observe(BepInEx.Logging.LogLevel.Error, "other", "DIY level preparation [s_map] failed: private");
        PreparationFailureNotice.Tick();
        Assert(GUIUtility.Writes == previous + 1 && GUIUtility.Buffer.Contains("map1") && GUIUtility.Buffer.Contains("房主")
            && !GUIUtility.Buffer.Contains(AppContext.BaseDirectory) && !GUIUtility.Buffer.Contains("private"), "structured before log echo");
        dialog.IsActive = false;
        PreparationFailureNotice.Tick();
        Assert(GUIUtility.Writes == previous + 1, "one copy per attempt");
        PreparationFailureNotice.BeginAttempt("s_map");
        PreparationFailureNotice.ReportException("s_map", new Exception("private"));
        PreparationFailureNotice.Report("s_map", PreparationFailure.MissingQichiRuntime("s_map"));
        PreparationFailureNotice.Tick();
        Assert(GUIUtility.Buffer.Contains("QichiRuntime") && GUIUtility.Buffer.Contains("七池地图插件"), "upgrade pending raw error");
        dialog.IsActive = false;
        PreparationFailureNotice.BeginAttempt("s_map");
        PreparationFailureNotice.Report("s_map", PreparationFailure.CatalogOutOfSync("s_map", null));
        FailureGate.First = new FailureInfo { SceneName = "s_map" };
        PreparationFailureNotice.Tick();
        FailureGate.First = null;
        PreparationFailureNotice.Tick();
        Assert(!dialog.IsActive, "one gate owns this failure");
        var save = PlayerHelp.ForSave("unknown", "System.NullReferenceException", true, null);
        save.SupportList = "test";
        HelpDialog.Show(dialog, save, null);
        Assert(GUIUtility.Buffer.Contains("无需删除存档") && !GUIUtility.Buffer.Contains("Exception"), "save advice");
        PreparationFailureNotice.ResetForShutdown();
        I18n.LanguageOverride = null;
    }
    private static void VerifyBackgroundHelp()
    {
        I18n.LanguageOverride = SupportedLanguages.Chinese;
        int writes = GUIUtility.Writes;
        var dialog = new T17DialogBox();
        T17DialogBoxManager.Next = dialog;
        var missing = new List<string> { Path.Combine(AppContext.BaseDirectory, "map1"), Path.Combine(AppContext.BaseDirectory, "map2") };
        var empty = new List<string>();
        BackgroundHelp.Scanned(missing, empty, false);
        PseudoPrefabManager.isInCustomLevel = true;
        BackgroundHelp.Tick();
        Assert(GUIUtility.Writes == writes, "no background clipboard writes while playing");
        PseudoPrefabManager.isInCustomLevel = false;
        Time.unscaledTime++;
        BackgroundHelp.Tick();
        Assert(dialog.IsActive && GUIUtility.Writes == ++writes && GUIUtility.Buffer.Contains("map1")
            && GUIUtility.Buffer.Contains("map2") && !GUIUtility.Buffer.Contains(AppContext.BaseDirectory), "one complete relative list");
        dialog.IsActive = false;
        Time.unscaledTime++;
        BackgroundHelp.Scanned(missing, empty, false);
        BackgroundHelp.Tick();
        Assert(GUIUtility.Writes == writes, "auto refresh does not repeat identical alerts");
        BackgroundHelp.Scanned(missing, empty, true);
        InfoBundleOptimizer.Recovery = new[] { Path.Combine(AppContext.BaseDirectory, "map1", "info_bad") };
        Time.unscaledTime++;
        BackgroundHelp.Tick();
        Assert(GUIUtility.Writes == ++writes && GUIUtility.Buffer.Contains("备份") && !GUIUtility.Buffer.Contains("解压"),
            "preserve recovery files before any generic reinstall advice");
        dialog.IsActive = false;
        Time.unscaledTime++;
        BackgroundHelp.Tick();
        Assert(GUIUtility.Writes == writes, "no conflicting catalog warning after recovery");
        BackgroundHelp.WatchConnection(true);
        ClientLoadGate.Tracing = true;
        DisconnectionHandler.SessionConnectionLostEvent();
        Time.unscaledTime++;
        BackgroundHelp.Tick();
        Assert(GUIUtility.Writes == writes && HelpDialog.Status.Contains("联机"), "real disconnect is a non-blocking hint");
        BackgroundHelp.WatchConnection(false);
        Assert(DisconnectionHandler.SessionConnectionLostEvent == null, "disconnect callback removed");
        BackgroundHelp.Reset();
        I18n.LanguageOverride = null;
    }
}
