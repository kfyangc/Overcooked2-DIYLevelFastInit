using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using DIYLevelFastInit;
using DIYLevelFastInit.ResourceFailures;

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
            string title = unresolved.FormatTitle();
            string msg = unresolved.FormatMessage();
            string coreTitle = missingCore.FormatTitle();
            string coreMsg = missingCore.FormatMessage();
            string rawMsg = PreparationFailure.FormatRawMessage("s_demo", "System.IO.FileNotFoundException: Could not find file \"/levels/demo/info_demo\"");

            Assert(!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(msg), lang + " unresolved failure formatted empty");
            Assert(msg.Contains("s_demo") && msg.Contains("commonW1") && msg.Contains("common01"),
                lang + " unresolved message missing identifiers");
            Assert(!string.IsNullOrEmpty(coreTitle) && coreMsg.Contains("/plugins/common"),
                lang + " missing core message invalid");
            Assert(rawMsg.Contains("s_demo") && rawMsg.Contains("info_demo"),
                lang + " raw message invalid");
            Assert(I18n.GetHudOsFontCandidates(lang).Length > 0, lang + " HUD font candidates empty");
        }
        I18n.LanguageOverride = null;
    }
}
