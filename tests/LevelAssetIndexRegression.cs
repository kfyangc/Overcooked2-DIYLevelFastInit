using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using DIYLevelFastInit;

class IndexChecks
{
    private static int _checks;
    private static void Resolves(LevelAssetIndex index, string name, string expected)
    {
        string actual;
        if (!index.TryResolve(name, out actual) || actual != expected) throw new Exception("Wrong address for " + name + ": " + actual);
        _checks++;
    }
    private static void Missing(LevelAssetIndex index, string name)
    {
        string actual = "stale";
        if (index.TryResolve(name, out actual) || actual != null) throw new Exception("Missing/ambiguous name resolved: " + name);
        _checks++;
    }
    public static int Main(string[] args)
    {
        LevelAssetIndex basic = new LevelAssetIndex(new[] {
            "assets/level/LevelInfo_A.asset", "folder.v1/stage.1.asset", "folder\\sub\\Windows_Name.ASSET",
            "assets/without_extension", null, "", "assets/", "assets/.asset", "assets/.hidden.asset",
            "assets/\u5173\u5361\u540d.asset", "assets/SPACE NAME.asset", "assets/  spaced  .asset" });
        Resolves(basic, "LevelInfo_A", "assets/level/LevelInfo_A.asset");
        Resolves(basic, "levelinfo_a", "assets/level/LevelInfo_A.asset");
        Resolves(basic, "stage.1", "folder.v1/stage.1.asset");
        Resolves(basic, "windows_name", "folder\\sub\\Windows_Name.ASSET");
        Resolves(basic, "without_extension", "assets/without_extension");
        Resolves(basic, ".hidden", "assets/.hidden.asset");
        Resolves(basic, "\u5173\u5361\u540d", "assets/\u5173\u5361\u540d.asset");
        Resolves(basic, "space name", "assets/SPACE NAME.asset");
        Resolves(basic, "  spaced  ", "assets/  spaced  .asset");
        foreach (string missing in new[] { null, "", "missing", "stage", "LevelInfo_A.asset", "assets/level/LevelInfo_A.asset", "spaced" }) Missing(basic, missing);
        LevelAssetIndex duplicates = new LevelAssetIndex(new[] {
            "a/same.asset", "b/SAME.asset", "c/same.prefab", "a/exact.asset", "a/exact.asset", "a/ok.asset" });
        Missing(duplicates, "same"); Missing(duplicates, "SAME"); Missing(duplicates, "exact");
        Resolves(duplicates, "ok", "a/ok.asset");
        LevelAssetIndex reordered = new LevelAssetIndex(new[] { "c/same.prefab", "b/SAME.asset", "a/same.asset" });
        Missing(reordered, "same");
        Resolves(new LevelAssetIndex(new[] { "new/same.asset" }), "same", "new/same.asset");
        Missing(new LevelAssetIndex(new string[0]), "same");
        CultureInfo previous = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
            Resolves(new LevelAssetIndex(new[] { "assets/LevelInfo_I.asset" }), "levelinfo_i", "assets/LevelInfo_I.asset");
        }
        finally { Thread.CurrentThread.CurrentCulture = previous; }
        try { new LevelAssetIndex(null); throw new Exception("Null sequence accepted"); }
        catch (ArgumentNullException) { _checks++; }
        Console.WriteLine("PASS " + _checks + " index assertions with synthetic asset addresses.");
        Console.WriteLine("Managed desktop CLR checks only; native LoadAssetAsync and lifetime integration require separate verification.");
        return 0;
    }
}
