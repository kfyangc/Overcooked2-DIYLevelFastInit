using System;
using System.IO;
using System.Text;
namespace CacheProbe
{
    internal static partial class Entry
    {
        private static void U16(Stream s, long value) { s.WriteByte((byte)(value >> 8)); s.WriteByte((byte)value); }
        private static void U32(Stream s, long value) { U16(s, value >> 16); U16(s, value); }
        private static void U64(Stream s, long value) { U32(s, value >> 32); U32(s, value); }
        private static void Text(Stream s, string value)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(value);
            s.Write(bytes, 0, bytes.Length);
            s.WriteByte(0);
        }

        // UnityFS v6 with one storage block and a single synthetic node. No game data.
        private static string Bundle(string directory, string name, byte[] packed, int plainLength, int compression, string node = "payload")
        {
            string parent = Path.Combine(_root, directory);
            Directory.CreateDirectory(parent);
            string path = Path.Combine(parent, name);
            byte[] metadata;
            using (MemoryStream table = new MemoryStream())
            {
                table.Write(new byte[16], 0, 16);
                U32(table, 1);
                U32(table, plainLength); U32(table, packed.Length); U16(table, compression);
                U32(table, 1);
                U64(table, 0); U64(table, plainLength); U32(table, node == "payload" ? 0 : 4); Text(table, node);
                metadata = table.ToArray();
            }
            using (FileStream output = File.Create(path))
            {
                Text(output, "UnityFS"); U32(output, 6); Text(output, "5.x.x"); Text(output, "2017.4.8f1");
                long sizeOffset = output.Position;
                U64(output, 0); U32(output, metadata.Length); U32(output, metadata.Length); U32(output, 64);
                output.Write(metadata, 0, metadata.Length);
                output.Write(packed, 0, packed.Length);
                long length = output.Length;
                output.Position = sizeOffset;
                U64(output, length);
            }
            return path;
        }
        private static string Lzma(string directory, string name)
        {
            string fixture = Path.Combine(Path.Combine(Path.GetDirectoryName(typeof(Entry).Assembly.Location), "Fixtures"), "pattern-2mib.lzma.b64");
            return Bundle(directory, name, Convert.FromBase64String(File.ReadAllText(fixture)), 2 * (int)MiB, 1);
        }
    }
}
