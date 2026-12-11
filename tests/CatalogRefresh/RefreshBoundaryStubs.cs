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