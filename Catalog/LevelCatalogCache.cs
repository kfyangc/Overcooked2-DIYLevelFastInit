using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using LevelEditorStub;

namespace DIYLevelFastInit
{

    internal static class LevelCatalogCache
    {
        private static string CachePath(DirectoryInfo dir)
        {
            using (SHA256 hash = SHA256.Create())
            {
                string key = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(dir.FullName.ToLowerInvariant()))).Replace("-", "");
                return Path.Combine(Path.Combine(Paths.CachePath, "DIYLevelFastInit"), key + ".catalog");
            }
        }

        internal static SetMetadata ReadCachedData(DirectoryInfo dir, FileInfo file, out string miss)
        {
            string warning;
            SetMetadata result = ReadCachedData(dir, file, out miss, out warning);
            if (warning != null) FastInitPlugin.Log.LogWarning(warning);
            return result;
        }

        // Pure managed cache lookup safe to call from background workers (never touches Unity or BepInEx Log).
        // Checks the unified single-file index first, then falls back to legacy per-set .catalog files
        // and promotes valid legacy entries into the unified index so the next startup needs one read.
        internal static SetMetadata ReadCachedData(DirectoryInfo dir, FileInfo file, out string miss, out string warning)
        {
            miss = null;
            warning = null;
            CatalogIndexStore store = CatalogIndexStore.Default;
            string indexWarning;
            store.EnsureLoaded(out indexWarning);
            if (indexWarning != null) warning = indexWarning;

            SetMetadata data;
            string indexMiss;
            if (store.TryGetMetadata(dir, file, out data, out indexMiss))
                return data;

            // Legacy per-set .catalog fallback for seamless migration from older FastInit caches.
            string legacyMiss;
            string legacyWarning;
            SetMetadata legacy = ReadLegacyCachedData(dir, file, out legacyMiss, out legacyWarning);
            if (legacy != null)
            {
                store.PutMetadata(dir.FullName, legacy);
                return legacy;
            }
            if (legacyWarning != null) warning = warning == null ? legacyWarning : warning + "; " + legacyWarning;
            miss = store.LoadedFromDisk ? indexMiss : legacyMiss;
            return null;
        }

        private static SetMetadata ReadLegacyCachedData(DirectoryInfo dir, FileInfo file, out string miss, out string warning)
        {
            miss = null;
            warning = null;
            try
            {
                string path = CachePath(dir);
                if (!File.Exists(path)) { miss = "missing file"; return null; }
                if (new FileInfo(path).Length > 8 * 1024 * 1024) { miss = "oversized file"; return null; }
                SetMetadata data;
                using (FileStream stream = File.OpenRead(path))
                using (BinaryReader reader = new BinaryReader(stream, Encoding.UTF8)) data = ReadData(reader);
                if (!string.Equals(data.directory, dir.FullName, StringComparison.OrdinalIgnoreCase)) miss = "directory changed";
                else if (data.infoFile != file.Name) miss = "info filename changed";
                else if (data.length != file.Length) miss = "info length changed";
                else if (data.modified != file.LastWriteTimeUtc.Ticks) miss = "info timestamp changed";
                else if (!data.IsValid(dir, file)) miss = "invalid metadata";
                return miss == null ? data : null;
            }
            catch (Exception e)
            {
                miss = "unreadable cache (" + e.GetType().Name + ")";
                warning = "catalog cache ignored [" + dir.Name + "]: " + e.Message;
                return null;
            }
        }

        internal static LevelSetInfoSO TryRead(DirectoryInfo dir, FileInfo file, InfoLoad timing)
        {
            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
            string warning;
            SetMetadata data = ReadCachedData(dir, file, out timing.CacheMiss, out warning);
            timing.CacheReadMs = timer.Elapsed.TotalMilliseconds;
            if (warning != null) FastInitPlugin.Log.LogWarning(warning);
            if (data == null) return null;
            return CreateFromCachedMetadata(dir, data, timing);
        }

        // Main-thread lightweight SO creation from pre-validated SetMetadata (no disk I/O).
        internal static LevelSetInfoSO CreateFromCachedMetadata(DirectoryInfo dir, SetMetadata data, InfoLoad timing)
        {
            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                LevelSetInfoSO result = data.Create();
                timer.Stop();
                timing.CacheHit = true;
                FastInitPlugin.Log.LogInfo("catalog cache hit: " + dir.Name);
                return result;
            }
            catch (Exception e)
            {
                timing.CacheMiss = "object creation failed (" + e.GetType().Name + ")";
                FastInitPlugin.Log.LogWarning("catalog cache ignored [" + dir.Name + "]: " + e.Message);
                return null;
            }
            finally { timing.CreateMs = timer.Elapsed.TotalMilliseconds; }
        }

        internal static void FlushIndex()
        {
            string warning;
            bool flushed = CatalogIndexStore.Default.Flush(out warning);
            if (warning != null) FastInitPlugin.Log.LogWarning(warning);
            else if (flushed)
                FastInitPlugin.Log.LogInfo("catalog index saved: " + CatalogIndexStore.Default.EntryCount + " entries");
        }

        internal static LevelSetInfoSO Extract(DirectoryInfo dir, FileInfo file, LevelSetInfoSO full, bool flushImmediately = true)
        {
            try
            {
                SetMetadata data = new SetMetadata
                {
                    directory = dir.FullName, infoFile = file.Name,
                    length = file.Length, modified = file.LastWriteTimeUtc.Ticks,
                    name = full.name, levelSetName = full.levelSetName, levelSetNameZH = full.levelSetNameZH,
                    author = full.author, uid = full.uid, baseUID = SetBaseUid.Read(full), version = full.version,
                    levels = new LevelMetadata[full.levelInfos.Length]
                };
                for (int i = 0; i < data.levels.Length; i++)
                {
                    LevelInfoSO level = full.levelInfos[i];
                    if (level == null) throw new IOException("Null level in catalog");
                    data.levels[i] = new LevelMetadata
                    {
                        name = level.name, levelName = level.levelName, levelNameZH = level.levelNameZH,
                        sceneName = level.sceneName, dependencies = level.dependencies ?? new string[0],
                        players = new[] { PlayerMetadata.From(level.config_1p), PlayerMetadata.From(level.config_2p),
                            PlayerMetadata.From(level.config_3p), PlayerMetadata.From(level.config_4p) }
                    };
                }
                return CreateAndStore(dir, file, data, flushImmediately);
            }
            catch (Exception e)
            {
                FastInitPlugin.Log.LogError("catalog extraction failed [" + dir.Name + "]: " + e);
                return null;
            }
        }

        internal static LevelSetInfoSO CreateAndStore(DirectoryInfo dir, FileInfo file, SetMetadata data, bool flushImmediately = true)
        {
            if (!data.IsValid(dir, file)) throw new IOException("Invalid level catalog");
            LevelSetInfoSO result = data.Create();
            CatalogIndexStore.Default.PutMetadata(dir.FullName, data);
            if (flushImmediately) FlushIndex();
            return result;
        }

        internal static void WriteText(BinaryWriter writer, string value)
        {
            if (value == null) { writer.Write(-1); return; }
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            if (bytes.Length > 1024 * 1024) throw new IOException("Catalog string too long");
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }

        internal static string ReadText(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            if (length == -1) return null;
            if (length < 0 || length > 1024 * 1024 || length > reader.BaseStream.Length - reader.BaseStream.Position)
                throw new IOException("Invalid catalog string length");
            return Encoding.UTF8.GetString(reader.ReadBytes(length));
        }

        internal static int ReadCount(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > 20000) throw new IOException("Invalid catalog array length");
            return count;
        }

        internal static void WriteData(BinaryWriter writer, SetMetadata data)
        {
            writer.Write(0x32434944);
            writer.Write(data.schema);
            WriteText(writer, data.directory);
            WriteText(writer, data.infoFile);
            writer.Write(data.length);
            writer.Write(data.modified);
            WriteText(writer, data.name);
            WriteText(writer, data.levelSetName);
            WriteText(writer, data.levelSetNameZH);
            WriteText(writer, data.author);
            WriteText(writer, data.uid);
            if (data.schema == SetMetadata.CurrentSchema) WriteText(writer, data.baseUID);
            WriteText(writer, data.version);
            writer.Write(data.levels.Length);
            foreach (LevelMetadata level in data.levels)
            {
                WriteText(writer, level.name);
                WriteText(writer, level.levelName);
                WriteText(writer, level.levelNameZH);
                WriteText(writer, level.sceneName);
                writer.Write(level.dependencies.Length);
                foreach (string dependency in level.dependencies) WriteText(writer, dependency);
                foreach (PlayerMetadata player in level.players)
                {
                    writer.Write(player.orderLifeTime);
                    writer.Write(player.timeBetweenOrders);
                    writer.Write(player.plateReturnTime);
                    writer.Write(player.roundTime);
                    writer.Write(player.survivalTimeMultiplier);
                    writer.Write(player.one);
                    writer.Write(player.two);
                    writer.Write(player.three);
                    writer.Write(player.four);
                }
            }
        }

        internal static SetMetadata ReadData(BinaryReader reader)
        {
            SetMetadata data = ReadDataBody(reader);
            if (reader.BaseStream.Position != reader.BaseStream.Length) throw new IOException("Trailing catalog data");
            return data;
        }

        internal static SetMetadata ReadDataBody(BinaryReader reader)
        {
            if (reader.ReadInt32() != 0x32434944) throw new IOException("Unsupported catalog format");
            // Consume old records to preserve the surrounding index and its fast-file stamps.
            // IsValid rejects those records so each source is read once for its stable ID.
            int schema = reader.ReadInt32();
            if (schema != 2 && schema != SetMetadata.CurrentSchema) throw new IOException("Unsupported catalog format");
            SetMetadata data = new SetMetadata { schema = schema };
            data.directory = ReadText(reader);
            data.infoFile = ReadText(reader);
            data.length = reader.ReadInt64();
            data.modified = reader.ReadInt64();
            data.name = ReadText(reader);
            data.levelSetName = ReadText(reader);
            data.levelSetNameZH = ReadText(reader);
            data.author = ReadText(reader);
            data.uid = ReadText(reader);
            if (schema == SetMetadata.CurrentSchema) data.baseUID = ReadText(reader);
            data.version = ReadText(reader);
            data.levels = new LevelMetadata[ReadCount(reader)];
            for (int i = 0; i < data.levels.Length; i++)
            {
                LevelMetadata level = new LevelMetadata();
                data.levels[i] = level;
                level.name = ReadText(reader);
                level.levelName = ReadText(reader);
                level.levelNameZH = ReadText(reader);
                level.sceneName = ReadText(reader);
                level.dependencies = new string[ReadCount(reader)];
                for (int j = 0; j < level.dependencies.Length; j++) level.dependencies[j] = ReadText(reader);
                level.players = new PlayerMetadata[4];
                for (int j = 0; j < 4; j++)
                {
                    level.players[j] = new PlayerMetadata
                    {
                        orderLifeTime = reader.ReadInt32(), timeBetweenOrders = reader.ReadInt32(),
                        plateReturnTime = reader.ReadInt32(), roundTime = reader.ReadInt32(),
                        survivalTimeMultiplier = reader.ReadSingle(),
                        one = reader.ReadInt32(), two = reader.ReadInt32(), three = reader.ReadInt32(), four = reader.ReadInt32()
                    };
                }
            }
            return data;
        }

        internal static void DestroyLightweight(LevelSetInfoSO set)
        {
            if (set == null) return;
            if (set.levelInfos != null)
                foreach (LevelInfoSO level in set.levelInfos)
                {
                    if (level == null) continue;
                    UnityEngine.Object.DestroyImmediate(level.config_1p);
                    UnityEngine.Object.DestroyImmediate(level.config_2p);
                    UnityEngine.Object.DestroyImmediate(level.config_3p);
                    UnityEngine.Object.DestroyImmediate(level.config_4p);
                    UnityEngine.Object.DestroyImmediate(level);
                }
            UnityEngine.Object.DestroyImmediate(set);
        }
    }
}
