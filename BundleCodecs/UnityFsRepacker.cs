using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DIYLevelFastInit.BundleCodecs
{
    /// <summary>Streams bounded UnityFS v6 LZMA or LZ4/raw payloads into independent LZ4HC blocks.</summary>
    internal static class UnityFsRepacker
    {
        internal enum SourceKind { Unsupported, AlreadyHighCompression, FastLayout, NeedsConversion }

        internal sealed class ConversionResult
        {
            internal byte[] SourceHash, DataHash, OutputHash;
            internal long SourceLength, OutputLength, DataLength;
            internal int BlockCount;
        }

        internal sealed class WorkPlan
        {
            internal long SourceLength, SourceModified, ReservationBytes, WorkingBytes;
            internal long SerialBytes;
            internal bool Parallel, Exclusive;
        }

        private sealed class Node
        {
            internal long Offset, Size;
            internal uint Flags;
            internal byte[] Name;
        }

        private sealed class Layout
        {
            internal byte[] UnityVersion, Revision, Hash, Properties;
            internal long DataStart, SourceLength, DataLength;
            internal long MetadataMemory;
            internal uint Flags, Plain, Packed;
            internal ushort BlockFlags;
            internal readonly List<Node> Nodes = new List<Node>();
            internal readonly List<Block> Blocks = new List<Block>();
        }

        private sealed class Block
        {
            internal uint Plain, Packed;
            internal ushort Flags;
        }

        internal const int ChunkSize = 128 * 1024;
        private const int CheckSize = 64 * 1024, MaxMetadata = 8 * 1024 * 1024;
        private const long MaxBytes = 2L * 1024 * 1024 * 1024 - 1;
        private const uint MaxDictionary = 64 * 1024 * 1024;
        internal static WorkPlan Plan(string path, long budget, int workers)
        {
            FileInfo stamp = new FileInfo(path);
            WorkPlan plan = new WorkPlan { SourceLength = stamp.Length, SourceModified = stamp.LastWriteTimeUtc.Ticks };
            Layout layout = null;
            using (FileStream input = OpenSource(path))
            {
                try { layout = ReadLayout(input); }
                catch (IOException) { }
            }
            plan.Parallel = layout != null && layout.DataLength > ChunkSize;
            plan.SerialBytes = WorkingMemory(layout, false, workers);
            plan.WorkingBytes = WorkingMemory(layout, plan.Parallel, workers);
            if (plan.WorkingBytes > budget && plan.Parallel)
            {
                plan.Parallel = false;
                plan.WorkingBytes = plan.SerialBytes;
            }
            if (plan.WorkingBytes > budget)
                throw new IOException("Conversion needs an estimated " + plan.WorkingBytes + " bytes, exceeding the "
                    + budget + " byte conversion budget even without parallel blocks; increase ConversionMemoryBudgetMiB");
            plan.Exclusive = plan.SourceLength > budget;
            plan.ReservationBytes = plan.Exclusive ? budget : Math.Max(plan.SourceLength, plan.WorkingBytes);
            CheckPlan(path, plan);
            return plan;
        }

        private static long WorkingMemory(Layout layout, bool parallel, int workers)
        {
            long memory = 8L * 1024 * 1024;
            if (layout == null) return memory;
            long sourceBuffers = CheckSize;
            if (layout.Properties != null) sourceBuffers += LzmaMemory(layout.Properties);
            else
            {
                long packed = CheckSize, plain = 0;
                foreach (Block block in layout.Blocks)
                    if ((block.Flags & 63) != 0)
                    {
                        packed = Math.Max(packed, block.Packed); plain = Math.Max(plain, block.Plain);
                    }
                sourceBuffers += packed + plain;
            }
            long outputBlocks = (layout.DataLength + ChunkSize - 1) / ChunkSize;
            long outputMetadata = 24 + outputBlocks * 74;
            foreach (Node node in layout.Nodes) outputMetadata += 128 + node.Name.Length * 2L;
            long buffers = ChunkSize * 2L + ChunkSize / 255 + 16;
            long encoding = parallel
                ? Math.Min(outputBlocks, workers * 2L) * buffers + Math.Min(outputBlocks, workers) * 512 * 1024
                : 512 * 1024;
            // Include parser/validation copies and slack for managed allocation overhead.
            return memory + 2 * (sourceBuffers + layout.MetadataMemory + outputMetadata + buffers + encoding);
        }

        private static long LzmaMemory(byte[] properties)
        {
            uint dictionary = (uint)(properties[1] | properties[2] << 8 | properties[3] << 16 | properties[4] << 24);
            int lc = properties[0] % 9, lp = properties[0] / 9 % 5;
            return Math.Max(4096L, dictionary) + (1L << (lc + lp)) * 0x300 * 4 + 64 * 1024;
        }

        internal static void CheckPlan(string path, WorkPlan plan)
        {
            if (plan == null) return;
            FileInfo stamp = new FileInfo(path);
            if (stamp.Length != plan.SourceLength || stamp.LastWriteTimeUtc.Ticks != plan.SourceModified)
                throw new IOException("Source bundle changed after conversion memory planning; original retained");
        }

        internal static bool IsEligible(string path)
        {
            try
            {
                using (FileStream stream = OpenSource(path)) ReadLayout(stream);
                return true;
            }
            catch (System.IO.IsolatedStorage.IsolatedStorageException) { return false; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
            catch (System.Security.SecurityException) { return false; }
        }

        internal static bool IsIndependent(string path)
        {
            try
            {
                using (FileStream stream = OpenSource(path)) ReadIndependentLayout(stream);
                return true;
            }
            catch (System.IO.IsolatedStorage.IsolatedStorageException) { return false; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
            catch (System.Security.SecurityException) { return false; }
        }

        internal static bool IsHighCompression(string path)
        {
            try
            {
                using (FileStream stream = OpenSource(path))
                    foreach (Block block in ReadIndependentLayout(stream).Blocks)
                        if (block.Flags != 3) return false;
                return true;
            }
            catch (System.IO.IsolatedStorage.IsolatedStorageException) { return false; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
            catch (System.Security.SecurityException) { return false; }
        }

        // Only LZMA data is worth converting: native LZMA decode is the slow path,
        // while raw/LZ4/LZ4HC blocks decode fast enough to keep as-is. True iff the
        // data section is the supported single-block LZMA layout.
        internal static bool NeedsConversion(string path)
        {
            try
            {
                using (FileStream stream = OpenSource(path)) return ReadLayout(stream).Properties != null;
            }
            catch (System.IO.IsolatedStorage.IsolatedStorageException) { return false; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
            catch (System.Security.SecurityException) { return false; }
        }

        // Single header read mirroring IsHighCompression -> IsEligible -> NeedsConversion.
        internal static SourceKind Classify(string path)
        {
            try
            {
                using (FileStream stream = OpenSource(path))
                {
                    Layout layout = ReadContainerLayout(stream);
                    bool allHighCompression = true;
                    foreach (Block block in layout.Blocks)
                    {
                        if (block.Flags != 3 || block.Packed > (long)block.Plain + block.Plain / 255 + 16)
                        {
                            allHighCompression = false;
                            break;
                        }
                    }
                    if (allHighCompression) return SourceKind.AlreadyHighCompression;
                    if (layout.Blocks.Count == 1 && (layout.Blocks[0].Flags & 63) == 1)
                    {
                        Block block = layout.Blocks[0];
                        if ((block.Flags & ~127) != 0 || block.Packed < 10) return SourceKind.Unsupported;
                        stream.Position = layout.DataStart;
                        ValidateProperties(Exact(stream, 5));
                        return SourceKind.NeedsConversion;
                    }
                    foreach (Block block in layout.Blocks)
                    {
                        int compression = block.Flags & 63;
                        if ((block.Flags & ~127) != 0 || (compression != 0 && compression != 2 && compression != 3)
                            || block.Plain > MaxMetadata || (compression == 0 && block.Packed != block.Plain)
                            || block.Packed > (long)block.Plain + block.Plain / 255 + 16)
                            return SourceKind.Unsupported;
                    }
                    return SourceKind.FastLayout;
                }
            }
            catch (System.IO.IsolatedStorage.IsolatedStorageException) { return SourceKind.Unsupported; }
            catch (IOException) { return SourceKind.Unsupported; }
            catch (UnauthorizedAccessException) { return SourceKind.Unsupported; }
            catch (ArgumentException) { return SourceKind.Unsupported; }
            catch (NotSupportedException) { return SourceKind.Unsupported; }
            catch (System.Security.SecurityException) { return SourceKind.Unsupported; }
        }

        internal static void ValidateConverted(string source, string output, ConversionResult result, Func<bool> cancelled)
        {
            ValidateConverted(source, output, result, cancelled, true, null);
        }

        internal static void ValidateConverted(string source, string output, ConversionResult result, Func<bool> cancelled, bool verifySourceHash)
        {
            ValidateConverted(source, output, result, cancelled, verifySourceHash, null);
        }

        internal static void ValidateConverted(string source, string output, ConversionResult result, Func<bool> cancelled, Action<float> progress)
        {
            ValidateConverted(source, output, result, cancelled, true, progress);
        }

        internal static void ValidateConverted(string source, string output, ConversionResult result, Func<bool> cancelled, bool verifySourceHash, Action<float> progress)
        {
            if (result == null || result.SourceLength <= 0 || result.SourceLength > MaxBytes
                || result.OutputLength <= 0 || result.OutputLength > MaxBytes || result.DataLength <= 0
                || result.DataLength > MaxBytes || result.BlockCount <= 0 || result.SourceHash == null
                || result.SourceHash.Length != 32 || result.OutputHash == null || result.OutputHash.Length != 32
                || result.DataHash == null || result.DataHash.Length != 32) throw new IOException("Invalid conversion result");
            Check(cancelled, null);
            using (FileStream input = OpenSource(source))
            using (FileStream converted = OpenSource(output))
            {
                Layout before = ReadLayout(input), after = ReadIndependentLayout(converted);
                if (before.SourceLength != result.SourceLength || after.SourceLength != result.OutputLength
                    || before.DataLength != result.DataLength || after.DataLength != result.DataLength
                    || after.Blocks.Count != result.BlockCount || after.Blocks.Count != (result.DataLength + ChunkSize - 1) / ChunkSize
                    || after.Flags != (before.Flags & 64U) || !Same(before.UnityVersion, after.UnityVersion)
                    || !Same(before.Revision, after.Revision) || !Same(before.Hash, after.Hash)
                    || before.Nodes.Count != after.Nodes.Count) throw new IOException("Converted UnityFS layout changed");
                for (int i = 0; i < before.Nodes.Count; i++)
                {
                    Node a = before.Nodes[i], b = after.Nodes[i];
                    if (a.Offset != b.Offset || a.Size != b.Size || a.Flags != b.Flags || !Same(a.Name, b.Name))
                        throw new IOException("Converted UnityFS directory changed");
                }
                if (verifySourceHash && !Same(HashStream(input, before.SourceLength, cancelled, null), result.SourceHash))
                    throw new IOException("Converted UnityFS file hash changed");
                // Hash the full output file and verify every decoded HC block in a single sequential pass.
                byte[] packed = new byte[ChunkSize + ChunkSize / 255 + 16], plain = new byte[ChunkSize];
                converted.Position = 0;
                float lastReported = 0.85f;
                ReportProgress(progress, lastReported);
                using (SHA256 outputHash = SHA256.Create())
                using (SHA256 dataHash = SHA256.Create())
                {
                    HashRegion(converted, after.DataStart, outputHash, packed, cancelled);
                    for (int i = 0; i < after.Blocks.Count; i++)
                    {
                        Check(cancelled, null);
                        Block block = after.Blocks[i];
                        if (block.Plain > ChunkSize || block.Packed > packed.Length
                            || (i != after.Blocks.Count - 1 && block.Plain != ChunkSize)
                            || block.Flags != 3) throw new IOException("Invalid converted UnityFS HC block");
                        int count = (int)block.Packed, length = (int)block.Plain;
                        ReadExact(converted, packed, count);
                        outputHash.TransformBlock(packed, 0, count, packed, 0);
                        DecodeLz4(packed, count, plain, length, true);
                        dataHash.TransformBlock(plain, 0, length, plain, 0);
                        if (progress != null)
                        {
                            float fraction = 0.85f + 0.12f * (i + 1) / after.Blocks.Count;
                            if (fraction - lastReported >= 0.01f || i == after.Blocks.Count - 1)
                            {
                                lastReported = fraction;
                                ReportProgress(progress, fraction);
                            }
                        }
                    }
                    long trailing = after.SourceLength - converted.Position;
                    if (trailing < 0) throw new IOException("Converted UnityFS file hash changed");
                    if (trailing > 0) HashRegion(converted, trailing, outputHash, packed, cancelled);
                    if (converted.Length != after.SourceLength) throw new IOException("Converted UnityFS file hash changed");
                    outputHash.TransformFinalBlock(new byte[0], 0, 0);
                    dataHash.TransformFinalBlock(new byte[0], 0, 0);
                    if (!Same(outputHash.Hash, result.OutputHash)) throw new IOException("Converted UnityFS file hash changed");
                    if (!Same(dataHash.Hash, result.DataHash)) throw new IOException("Converted UnityFS payload hash changed");
                }
                Check(cancelled, null);
            }
        }

        private static void HashRegion(Stream stream, long length, SHA256 hash, byte[] buffer, Func<bool> cancelled)
        {
            long remaining = length;
            while (remaining > 0)
            {
                Check(cancelled, null);
                int read = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                if (read == 0) throw new IOException("File truncated during hashing");
                hash.TransformBlock(buffer, 0, read, buffer, 0);
                remaining -= read;
            }
        }

        internal static ConversionResult Convert(string source, string destination, Func<bool> cancelled)
        {
            return Convert(source, destination, cancelled, null);
        }

        internal static ConversionResult Convert(string source, string destination, Func<bool> cancelled, Action checkpoint)
        {
            return Convert(source, destination, cancelled, checkpoint, null);
        }

        internal static ConversionResult Convert(string source, string destination, Func<bool> cancelled, Action checkpoint, BundleWorkScheduler scheduler)
        {
            return Convert(source, destination, cancelled, checkpoint, scheduler, null);
        }

        internal static ConversionResult Convert(string source, string destination, Func<bool> cancelled, Action checkpoint, BundleWorkScheduler scheduler, WorkPlan plan)
        {
            return Convert(source, destination, cancelled, checkpoint, scheduler, plan, null);
        }

        internal static ConversionResult Convert(string source, string destination, Func<bool> cancelled, Action checkpoint, BundleWorkScheduler scheduler, WorkPlan plan, Action<float> progress)
        {
            if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
                throw new IOException("The source bundle cannot be a conversion destination");
            Check(cancelled, checkpoint);
            using (FileStream input = OpenSource(source))
            {
                CheckPlan(source, plan);
                Layout layout = ReadLayout(input);
                int count = checked((int)((layout.DataLength + ChunkSize - 1) / ChunkSize));
                int metadataSize = 16 + 4 + count * 10 + 4;
                foreach (Node node in layout.Nodes) metadataSize = checked(metadataSize + 21 + node.Name.Length);
                if (metadataSize > MaxMetadata) throw new IOException("Converted UnityFS metadata is too large");
                Check(cancelled, checkpoint);
                using (FileStream output = new FileStream(destination, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, CheckSize))
                {
                    WriteHeader(output, layout, 0, metadataSize);
                    long metadataStart = output.Position;
                    long bodyStart = metadataStart + metadataSize;
                    if (bodyStart + layout.DataLength > MaxBytes) throw new IOException("Converted bundle exceeds the output limit");
                    output.SetLength(bodyStart);
                    output.Position = bodyStart;
                    byte[] dataHash;
                    List<Block> blocks;
                    using (SHA256 hash = SHA256.Create())
                    {
                        bool parallel = scheduler != null && (plan == null ? layout.DataLength > ChunkSize : plan.Parallel);
                        using (ChunkOutput sink = new ChunkOutput(output, layout.DataLength, hash, cancelled, checkpoint, parallel ? scheduler : null, progress))
                        {
                            DecodeSource(input, layout, sink, cancelled, checkpoint);
                            sink.Finish();
                            hash.TransformFinalBlock(new byte[0], 0, 0);
                            dataHash = hash.Hash;
                            blocks = sink.Blocks;
                        }
                    }
                    if (blocks.Count != count) throw new IOException("Converted UnityFS block count changed");
                    long length = output.Position;
                    output.Position = metadataStart;
                    WriteMetadata(output, layout, blocks);
                    if (output.Position != bodyStart) throw new IOException("Converted UnityFS metadata reservation changed");
                    output.Position = 0;
                    WriteHeader(output, layout, length, metadataSize);
                    output.Flush();
                    return new ConversionResult
                    {
                        SourceLength = layout.SourceLength, DataLength = layout.DataLength, OutputLength = length, BlockCount = count,
                        SourceHash = HashStream(input, layout.SourceLength, cancelled, checkpoint), DataHash = dataHash,
                        OutputHash = HashStream(output, length, cancelled, checkpoint)
                    };
                }
            }
        }

        private static FileStream OpenSource(string path)
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, CheckSize);
        }

        private static Layout ReadLayout(FileStream stream)
        {
            Layout result = ReadContainerLayout(stream);
            if (result.Blocks.Count == 1 && (result.Blocks[0].Flags & 63) == 1)
            {
                Block block = result.Blocks[0];
                result.Plain = block.Plain;
                result.Packed = block.Packed;
                result.BlockFlags = block.Flags;
                if ((block.Flags & ~127) != 0 || result.Packed < 10) throw new IOException("Unsupported UnityFS LZMA block");
                stream.Position = result.DataStart;
                result.Properties = Exact(stream, 5);
                ValidateProperties(result.Properties);
            }
            else foreach (Block block in result.Blocks)
            {
                int compression = block.Flags & 63;
                if ((block.Flags & ~127) != 0 || (compression != 0 && compression != 2 && compression != 3)
                    || block.Plain > MaxMetadata || (compression == 0 && block.Packed != block.Plain)
                    || block.Packed > (long)block.Plain + block.Plain / 255 + 16)
                    throw new IOException("Unsupported UnityFS LZ4/raw source block");
            }
            return result;
        }

        private static void DecodeSource(FileStream input, Layout layout, Stream output, Func<bool> cancelled, Action checkpoint)
        {
            if (layout.Properties != null)
            {
                input.Position = layout.DataStart + 5;
                Compression.LZMA.Decoder decoder = new Compression.LZMA.Decoder();
                decoder.SetDecoderProperties(layout.Properties);
                using (LimitedInput limited = new LimitedInput(input, layout.Packed - 5, cancelled, checkpoint))
                    decoder.Code(limited, output, layout.Packed - 5, layout.Plain, null);
                return;
            }
            int maxPacked = CheckSize, maxPlain = 0;
            foreach (Block block in layout.Blocks)
            {
                if ((block.Flags & 63) == 0) continue;
                maxPacked = Math.Max(maxPacked, (int)block.Packed);
                maxPlain = Math.Max(maxPlain, (int)block.Plain);
            }
            byte[] packed = new byte[maxPacked], plain = new byte[maxPlain];
            input.Position = layout.DataStart;
            foreach (Block block in layout.Blocks)
            {
                Check(cancelled, checkpoint);
                if ((block.Flags & 63) == 0)
                {
                    int remaining = (int)block.Plain;
                    while (remaining > 0)
                    {
                        Check(cancelled, checkpoint);
                        int count = Math.Min(remaining, packed.Length);
                        ReadExact(input, packed, count);
                        output.Write(packed, 0, count);
                        remaining -= count;
                    }
                }
                else
                {
                    ReadExact(input, packed, (int)block.Packed);
                    DecodeLz4(packed, (int)block.Packed, plain, (int)block.Plain, false);
                    output.Write(plain, 0, (int)block.Plain);
                }
            }
        }

        private static Layout ReadIndependentLayout(FileStream stream)
        {
            Layout result = ReadContainerLayout(stream);
            foreach (Block block in result.Blocks)
            {
                if ((block.Flags != 0 && block.Flags != 2 && block.Flags != 3)
                    || (block.Flags == 0 && block.Packed != block.Plain)
                    || block.Packed > (long)block.Plain + block.Plain / 255 + 16)
                    throw new IOException("Unsupported independent UnityFS block");
            }
            return result;
        }

        private static Layout ReadContainerLayout(FileStream stream)
        {
            if (stream.Length > MaxBytes || stream.Length < 40) throw new IOException("Unsupported UnityFS file size");
            if (Encoding.ASCII.GetString(CString(stream, 8)) != "UnityFS" || U32(stream) != 6) throw new IOException("Unsupported UnityFS header");
            Layout result = new Layout();
            result.UnityVersion = CString(stream, 128);
            result.Revision = CString(stream, 128);
            result.SourceLength = stream.Length;
            if (U64(stream) != (ulong)stream.Length) throw new IOException("UnityFS size does not match the file");
            int packed = Bounded(U32(stream), MaxMetadata), plain = Bounded(U32(stream), MaxMetadata);
            result.Flags = U32(stream);
            if ((result.Flags & ~255U) != 0 || (result.Flags & 64) == 0) throw new IOException("Unsupported UnityFS flags");
            long headerEnd = stream.Position;
            bool atEnd = (result.Flags & 128) != 0;
            long metadataStart = atEnd ? stream.Length - packed : headerEnd;
            result.DataStart = atEnd ? headerEnd : headerEnd + packed;
            if (metadataStart < headerEnd || metadataStart > stream.Length - packed) throw new IOException("Invalid UnityFS metadata extent");
            stream.Position = metadataStart;
            byte[] packedMetadata = Exact(stream, packed);
            result.MetadataMemory = packed + plain * 2L;
            if ((result.Flags & 63) == 1 && packedMetadata.Length >= 5)
            {
                byte[] properties = new byte[5]; Buffer.BlockCopy(packedMetadata, 0, properties, 0, 5);
                ValidateProperties(properties);
                result.MetadataMemory += LzmaMemory(properties);
            }
            byte[] metadata = DecodeMetadata(packedMetadata, plain, (int)(result.Flags & 63));
            using (MemoryStream table = new MemoryStream(metadata, false))
            {
                result.Hash = Exact(table, 16);
                int blocks = Bounded(U32(table), 65536);
                if (blocks == 0 || blocks > (table.Length - table.Position - 4) / 10) throw new IOException("Invalid UnityFS block count");
                long packedLength = 0;
                for (int i = 0; i < blocks; i++)
                {
                    Block block = new Block { Plain = U32(table), Packed = U32(table), Flags = U16(table) };
                    if (block.Plain == 0 || block.Packed == 0 || block.Plain > MaxBytes - result.DataLength
                        || block.Packed > MaxBytes - packedLength) throw new IOException("Invalid UnityFS block extent");
                    result.DataLength += block.Plain;
                    packedLength += block.Packed;
                    result.Blocks.Add(block);
                }
                long expectedEnd = atEnd ? metadataStart : stream.Length;
                if (result.DataStart + packedLength != expectedEnd) throw new IOException("Invalid UnityFS data extent");
                int nodes = Bounded(U32(table), 20000);
                if (nodes == 0) throw new IOException("UnityFS has no directory nodes");
                for (int i = 0; i < nodes; i++)
                {
                    ulong offset = U64(table), size = U64(table);
                    uint flags = U32(table);
                    byte[] name = CString(table, 4096);
                    if (offset > (ulong)result.DataLength || size > (ulong)result.DataLength - offset) throw new IOException("UnityFS node exceeds the data extent");
                    result.Nodes.Add(new Node { Offset = (long)offset, Size = (long)size, Flags = flags, Name = name });
                }
                if (table.Position != table.Length) throw new IOException("Trailing UnityFS metadata");
            }
            return result;
        }

        private static byte[] DecodeMetadata(byte[] packed, int length, int compression)
        {
            if (compression == 0)
            {
                if (packed.Length != length) throw new IOException("UnityFS metadata length mismatch");
                return packed;
            }
            if (compression == 1)
            {
                if (packed.Length < 10) throw new IOException("Truncated LZMA metadata");
                byte[] properties = new byte[5];
                Buffer.BlockCopy(packed, 0, properties, 0, 5);
                ValidateProperties(properties);
                using (MemoryStream input = new MemoryStream(packed, 5, packed.Length - 5, false))
                using (MemoryStream output = new MemoryStream(length))
                using (LimitedInput limited = new LimitedInput(input, packed.Length - 5, null, null))
                {
                    Compression.LZMA.Decoder decoder = new Compression.LZMA.Decoder();
                    decoder.SetDecoderProperties(properties);
                    CappedOutput capped = new CappedOutput(output, length);
                    decoder.Code(limited, capped, packed.Length - 5, length, null);
                    if (capped.Written != length) throw new IOException("Truncated LZMA metadata");
                    return output.ToArray();
                }
            }
            if (compression != 2 && compression != 3) throw new IOException("Unsupported UnityFS metadata compression");
            byte[] bytes = new byte[length];
            DecodeLz4(packed, packed.Length, bytes, length, false);
            return bytes;
        }

        private static void DecodeLz4(byte[] packed, int packedLength, byte[] bytes, int length, bool strictEnd)
        {
            int source = 0, target = 0;
            int finalLiterals = -1, lastMatch = -1;
            while (source < packedLength)
            {
                int token = packed[source++];
                int literals = Lz4Length(packed, ref source, token >> 4, packedLength);
                if (literals > packedLength - source || literals > length - target) throw new IOException("Invalid LZ4 literal");
                Buffer.BlockCopy(packed, source, bytes, target, literals);
                source += literals;
                target += literals;
                if (source == packedLength) { finalLiterals = literals; break; }
                if (source > packedLength - 2) throw new IOException("Truncated LZ4 distance");
                int distance = packed[source] | packed[source + 1] << 8;
                source += 2;
                if (distance == 0 || distance > target) throw new IOException("Invalid LZ4 distance");
                int match = Lz4Length(packed, ref source, token & 15, packedLength) + 4;
                if (match > length - target) throw new IOException("Invalid LZ4 match");
                lastMatch = target;
                if (distance >= match && match >= 8)
                {
                    Buffer.BlockCopy(bytes, target - distance, bytes, target, match);
                    target += match;
                }
                else
                {
                    int end = target + match;
                    while (target < end) { bytes[target] = bytes[target - distance]; target++; }
                }
            }
            if (target != length) throw new IOException("LZ4 metadata length mismatch");
            if (strictEnd && (finalLiterals < Math.Min(5, length) || (lastMatch >= 0 && lastMatch > length - 12)))
                throw new IOException("Invalid LZ4 final sequence");
        }

        private static int Lz4Length(byte[] bytes, ref int position, int length, int limit)
        {
            if (length != 15) return length;
            int next;
            do
            {
                if (position == limit || length > MaxMetadata) throw new IOException("Invalid LZ4 length");
                next = bytes[position++];
                length += next;
            } while (next == 255);
            return length;
        }

        private static void ValidateProperties(byte[] properties)
        {
            uint dictionary = (uint)(properties[1] | properties[2] << 8 | properties[3] << 16 | properties[4] << 24);
            if (properties[0] >= 225 || dictionary > MaxDictionary) throw new IOException("Unsupported LZMA dictionary or properties");
        }

        private static byte[] HashStream(Stream stream, long length, Func<bool> cancelled, Action checkpoint)
        {
            stream.Position = 0;
            using (SHA256 hash = SHA256.Create())
            {
                byte[] buffer = new byte[CheckSize];
                long remaining = length;
                while (remaining != 0)
                {
                    Check(cancelled, checkpoint);
                    int read = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                    if (read == 0) throw new IOException("File truncated during hashing");
                    hash.TransformBlock(buffer, 0, read, buffer, 0);
                    remaining -= read;
                }
                if (stream.Length != length) throw new IOException("File changed during hashing");
                hash.TransformFinalBlock(new byte[0], 0, 0);
                Check(cancelled, checkpoint);
                return hash.Hash;
            }
        }

        private static void WriteHeader(Stream stream, Layout layout, long length, int metadataSize)
        {
            WriteCString(stream, Encoding.ASCII.GetBytes("UnityFS"));
            Write32(stream, 6);
            WriteCString(stream, layout.UnityVersion);
            WriteCString(stream, layout.Revision);
            Write64(stream, (ulong)length);
            Write32(stream, (uint)metadataSize);
            Write32(stream, (uint)metadataSize);
            Write32(stream, layout.Flags & 64U);
        }

        private static void WriteMetadata(Stream stream, Layout layout, List<Block> blocks)
        {
            stream.Write(layout.Hash, 0, layout.Hash.Length);
            Write32(stream, (uint)blocks.Count);
            foreach (Block block in blocks) { Write32(stream, block.Plain); Write32(stream, block.Packed); Write16(stream, block.Flags); }
            Write32(stream, (uint)layout.Nodes.Count);
            foreach (Node node in layout.Nodes)
            {
                Write64(stream, (ulong)node.Offset); Write64(stream, (ulong)node.Size); Write32(stream, node.Flags); WriteCString(stream, node.Name);
            }
        }

        private static void Check(Func<bool> cancelled, Action checkpoint)
        {
            if (cancelled != null && cancelled()) throw new OperationCanceledException("Bundle conversion cancelled");
            if (checkpoint != null) checkpoint();
            if (cancelled != null && cancelled()) throw new OperationCanceledException("Bundle conversion cancelled");
        }

        private static void ReportProgress(Action<float> progress, float fraction)
        {
            if (progress == null) return;
            try { progress(fraction); }
            catch (Exception) { }
        }

        private abstract class ForwardStream : Stream
        {
            public override bool CanRead { get { return false; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return false; } }
            public override long Length { get { throw new NotSupportedException(); } }
            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
            public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
            public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
            public override void SetLength(long value) { throw new NotSupportedException(); }
        }

        private sealed class LimitedInput : ForwardStream
        {
            private readonly Stream _source;
            private readonly Func<bool> _cancelled;
            private readonly Action _checkpoint;
            private long _remaining;
            private int _untilCheck;
            internal LimitedInput(Stream source, long length, Func<bool> cancelled, Action checkpoint)
            { _source = source; _remaining = length; _cancelled = cancelled; _checkpoint = checkpoint; }
            public override bool CanRead { get { return true; } }
            public override int ReadByte()
            {
                if (_untilCheck-- <= 0) { Check(_cancelled, _checkpoint); _untilCheck = CheckSize; }
                if (_remaining == 0) throw new IOException("Truncated LZMA input");
                int value = _source.ReadByte();
                if (value < 0) throw new IOException("Truncated LZMA input");
                _remaining--;
                return value;
            }
            public override int Read(byte[] buffer, int offset, int count)
            {
                Check(_cancelled, _checkpoint);
                int read = _source.Read(buffer, offset, (int)Math.Min(Math.Min(count, CheckSize), _remaining));
                if (read == 0 && count != 0) throw new IOException("Truncated LZMA input");
                _remaining -= read;
                return read;
            }
        }

        private sealed class CappedOutput : ForwardStream
        {
            private readonly Stream _output;
            private readonly long _limit;
            internal long Written;
            internal CappedOutput(Stream output, long limit) { _output = output; _limit = limit; }
            public override bool CanWrite { get { return true; } }
            public override void Write(byte[] buffer, int offset, int count)
            {
                if (count > _limit - Written) throw new IOException("LZMA output exceeds the declared length");
                _output.Write(buffer, offset, count);
                Written += count;
            }
        }

        private sealed class ChunkOutput : ForwardStream
        {
            private sealed class PendingBlock
            {
                internal BundleWorkScheduler.Job Job;
                internal byte[] Plain, Packed;
                internal int Length, PackedLength;
            }

            private readonly Stream _output;
            private readonly long _limit;
            private readonly SHA256 _hash;
            private readonly Func<bool> _cancelled;
            private readonly Action _checkpoint;
            private readonly Action<float> _progress;
            private readonly byte[] _plain = new byte[ChunkSize], _packed = new byte[ChunkSize + ChunkSize / 255 + 16];
            private readonly Lz4BlockEncoder _encoder;
            private readonly BundleWorkScheduler _scheduler;
            private readonly Queue<PendingBlock> _pending = new Queue<PendingBlock>();
            private readonly Queue<PendingBlock> _available = new Queue<PendingBlock>();
            private long _written;
            private int _filled;
            private float _lastReported = -1f;
            internal readonly List<Block> Blocks = new List<Block>();
            internal ChunkOutput(Stream output, long limit, SHA256 hash, Func<bool> cancelled, Action checkpoint, BundleWorkScheduler scheduler, Action<float> progress)
            {
                _output = output; _limit = limit; _hash = hash; _cancelled = cancelled; _checkpoint = checkpoint;
                _scheduler = scheduler; _progress = progress;
                if (scheduler == null) _encoder = new Lz4BlockEncoder();
            }
            public override bool CanWrite { get { return true; } }
            public override void Write(byte[] buffer, int offset, int count)
            {
                if (count > _limit - _written) throw new IOException("Decoded output exceeds the declared length");
                while (count != 0)
                {
                    Check(_cancelled, _checkpoint);
                    int take = Math.Min(Math.Min(count, CheckSize), ChunkSize - _filled);
                    _hash.TransformBlock(buffer, offset, take, buffer, offset);
                    Buffer.BlockCopy(buffer, offset, _plain, _filled, take);
                    _filled += take; _written += take; offset += take; count -= take;
                    if (_filled == ChunkSize) FlushBlock();
                }
            }
            internal void Finish()
            {
                if (_written != _limit) throw new IOException("Truncated decoded output");
                if (_filled != 0) FlushBlock();
                while (_pending.Count != 0) WritePending();
                ReportProgress(_progress, 0.85f);
            }
            private void FlushBlock()
            {
                Check(_cancelled, _checkpoint);
                if (_progress != null && _limit > 0)
                {
                    float fraction = 0.85f * _written / _limit;
                    if (fraction - _lastReported >= 0.01f)
                    {
                        _lastReported = fraction;
                        ReportProgress(_progress, fraction);
                    }
                }
                if (_scheduler != null)
                {
                    PendingBlock block = _available.Count != 0 ? _available.Dequeue() : new PendingBlock
                        { Plain = new byte[ChunkSize], Packed = new byte[ChunkSize + ChunkSize / 255 + 16] };
                    block.Length = _filled;
                    Buffer.BlockCopy(_plain, 0, block.Plain, 0, _filled);
                    block.Job = _scheduler.QueueBlock(delegate
                    {
                        Check(_cancelled, null);
                        block.PackedLength = _scheduler.Encode(block.Plain, block.Length, block.Packed);
                    });
                    _pending.Enqueue(block);
                    _filled = 0;
                    if (_pending.Count >= _scheduler.WorkerCount * 2) WritePending();
                    return;
                }
                int packed = _encoder.Encode(_plain, _filled, _packed);
                if (_output.Position > MaxBytes - packed) throw new IOException("Converted bundle exceeds the output limit");
                _output.Write(_packed, 0, packed);
                Blocks.Add(new Block { Plain = (uint)_filled, Packed = (uint)packed, Flags = 3 });
                _filled = 0;
                Check(_cancelled, _checkpoint);
            }

            private void WritePending()
            {
                PendingBlock block = _pending.Peek();
                _scheduler.Wait(block.Job, _cancelled);
                Check(_cancelled, _checkpoint);
                if (_output.Position > MaxBytes - block.PackedLength) throw new IOException("Converted bundle exceeds the output limit");
                _output.Write(block.Packed, 0, block.PackedLength);
                Blocks.Add(new Block { Plain = (uint)block.Length, Packed = (uint)block.PackedLength, Flags = 3 });
                _pending.Dequeue();
                block.Job = null;
                _available.Enqueue(block);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && _scheduler != null)
                    while (_pending.Count != 0)
                    {
                        PendingBlock block = _pending.Dequeue();
                        try { _scheduler.Wait(block.Job, null); }
                        catch (Exception) { }
                    }
                _available.Clear();
                base.Dispose(disposing);
            }
        }

        private static int Bounded(uint value, int max) { if (value > max) throw new IOException("UnityFS field exceeds its limit"); return (int)value; }
        private static bool Same(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
        private static void ReadExact(Stream stream, byte[] bytes, int count)
        {
            int position = 0;
            while (position < count) { int read = stream.Read(bytes, position, count - position); if (read == 0) throw new IOException("Truncated UnityFS file"); position += read; }
        }
        private static byte[] Exact(Stream stream, int count)
        {
            byte[] bytes = new byte[count];
            ReadExact(stream, bytes, count);
            return bytes;
        }
        private static byte[] CString(Stream stream, int limit)
        {
            using (MemoryStream bytes = new MemoryStream())
            {
                for (int i = 0; i < limit; i++) { int next = stream.ReadByte(); if (next < 0) throw new IOException("Truncated UnityFS string"); if (next == 0) return bytes.ToArray(); bytes.WriteByte((byte)next); }
            }
            throw new IOException("UnityFS string exceeds its limit");
        }
        private static ushort U16(Stream stream) { int a = stream.ReadByte(), b = stream.ReadByte(); if (a < 0 || b < 0) throw new IOException("Truncated UnityFS field"); return (ushort)(a << 8 | b); }
        private static uint U32(Stream stream) { return (uint)U16(stream) << 16 | U16(stream); }
        private static ulong U64(Stream stream) { return (ulong)U32(stream) << 32 | U32(stream); }
        private static void Write16(Stream stream, ushort value) { stream.WriteByte((byte)(value >> 8)); stream.WriteByte((byte)value); }
        private static void Write32(Stream stream, uint value) { Write16(stream, (ushort)(value >> 16)); Write16(stream, (ushort)value); }
        private static void Write64(Stream stream, ulong value) { Write32(stream, (uint)(value >> 32)); Write32(stream, (uint)value); }
        private static void WriteCString(Stream stream, byte[] bytes) { stream.Write(bytes, 0, bytes.Length); stream.WriteByte(0); }
    }
}
