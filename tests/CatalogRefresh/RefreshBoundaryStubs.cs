namespace DIYLevelFastInit
{
    internal static class WLoaderInterop { internal static bool IsConvertingSharedBundles; }
    internal static class LevelCatalogCache { internal static void FlushIndex() {} }
    internal static class FastFileStamp { internal const byte KindFastBundle = 1; }
    internal sealed class CatalogIndexStore
    {
        internal static readonly CatalogIndexStore Default = new CatalogIndexStore();
        internal void UpsertFastFile(string directory, string file, long length, long modified, byte kind) {}
    }
}
namespace DIYLevelFastInit
{
    internal enum TextKey { HelpStale, HelpBusy, HelpRefreshing, HelpOptimizing, HelpListError }
    namespace ResourceFailures
    {
        internal static class HelpDialog
        {
            internal static TextKey? Last;
            internal static void Hint(TextKey key, string name = null) { Last = key; }
        }
        internal static class BackgroundHelp
        {
            internal static int Missing, Unreadable;
            internal static void Scanned(System.Collections.Generic.List<string> missing, System.Collections.Generic.List<string> unreadable, bool manual)
            {
                Missing = missing.Count;
                Unreadable = unreadable.Count;
            }
        }
    }
}
