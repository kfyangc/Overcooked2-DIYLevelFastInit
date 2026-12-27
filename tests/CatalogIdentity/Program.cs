using System;
using System.IO;
using LevelEditorStub;

namespace DIYLevelFastInit
{
    internal static class Program
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
            Console.WriteLine("PASS " + message);
        }

        // A pre-upgrade index with a matching source stamp but no baseUID.
        static void WriteOldIndex(string path, FileInfo info)
        {
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write(0x33434944);
            writer.Write(3);
            writer.Write(1);
            LevelCatalogCache.WriteText(writer, info.DirectoryName);
            writer.Write((byte)1);
            writer.Write(0x32434944);
            writer.Write(2);
            LevelCatalogCache.WriteText(writer, info.DirectoryName);
            LevelCatalogCache.WriteText(writer, info.Name);
            writer.Write(info.Length);
            writer.Write(info.LastWriteTimeUtc.Ticks);
            foreach (string text in new[] { "LevelSetInfo", "Pack", "Pack", "Chef", "version-id", "1" })
                LevelCatalogCache.WriteText(writer, text);
            writer.Write(0);
            writer.Write(1);
            LevelCatalogCache.WriteText(writer, info.Name);
            writer.Write(info.Length);
            writer.Write(info.LastWriteTimeUtc.Ticks);
            writer.Write(FastFileStamp.KindFastBundle);
        }

        static void Main()
        {
            var dir = Directory.CreateTempSubdirectory("catalog-identity-");
            try
            {
                BepInEx.Paths.CachePath = dir.FullName;
                var info = new FileInfo(Path.Combine(dir.FullName, "info_test"));
                File.WriteAllText(info.FullName, "test");
                var store = CatalogIndexStore.Default;
                Directory.CreateDirectory(Path.GetDirectoryName(store.IndexPath));
                WriteOldIndex(store.IndexPath, info);
                store.EnsureLoaded(out var warning);
                Check(warning == null && store.TryGetFastFile(dir.FullName, info.Name, info.Length,
                    info.LastWriteTimeUtc.Ticks, out byte kind) && kind == FastFileStamp.KindFastBundle,
                    "Old index keeps verified bundle stamps");
                Check(!store.TryGetMetadata(dir, info, out _, out _), "Re-read old metadata missing baseUID");

                var player = new LevelConfigSetupPerPlayerCountSO();
                var full = new LevelSetInfoSO {
                    name = "LevelSetInfo", uid = "version-id", BaseForTest = "stable-id", version = "1",
                    levelInfos = new[] { new LevelInfoSO { sceneName = "map", config_1p = player,
                        config_2p = player, config_3p = player, config_4p = player } }
                };
                var fresh = LevelCatalogCache.Extract(dir, info, full);
                Check(fresh.BaseForTest == "stable-id" && fresh.uid == "version-id",
                    "Native extraction preserves both identifiers");
                var reloaded = new CatalogIndexStore(store.IndexPath);
                reloaded.EnsureLoaded(out warning);
                Check(reloaded.TryGetMetadata(dir, info, out var metadata, out _), "Reload upgraded metadata");
                var warm = LevelCatalogCache.CreateFromCachedMetadata(dir, metadata, new InfoLoad());
                Check(warm.BaseForTest == "stable-id" && warm.uid == "version-id"
                    && warm.levelInfos[0].sceneName == "map", "Cache hit restores the private baseUID and original uid");

                full.BaseForTest = "";
                full.uid = "only-uid";
                var legacy = LevelCatalogCache.Extract(dir, info, full);
                Check(string.IsNullOrEmpty(legacy.BaseForTest) && legacy.uid == "only-uid",
                    "Older maps keep their original uid without inventing a baseUID");
            }
            finally { dir.Delete(true); }
        }
    }
}
