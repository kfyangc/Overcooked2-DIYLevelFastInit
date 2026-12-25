using System;
using System.Collections.Generic;
using System.IO;

namespace DIYLevelFastInit
{
    internal static partial class InfoBundleGraph
    {
        private sealed class Node { internal string Name; }
        private sealed class Source
        {
            internal List<Node> Nodes = new();
            internal string[] External = Array.Empty<string>();
        }
        private static Source Open(string file)
        {
            if (Path.GetFileName(file) == "info_demo") return new Source { External = new[] { "CAB-common01" } };
            return new Source { Nodes = { new Node { Name = "CAB-" + Path.GetFileName(file) } } };
        }
        private static string[] References(Source source) => source.External;
    }

    internal static class WLoaderInterop
    {
        internal static bool IsWLoaderInstalled => true;
        internal static string LastWaitEndReason => "stall";
        internal static string StateDescription() => "fixture";
        internal static bool IsBundleFailed(string name) => name == "common01";
        internal static bool IsBundleResident(string name) => false;
        internal static string[] GetFailedBundleNames() => new[] { "common01", "common02" };
        internal static string[] GetUnloadedScheduledNames() => new[] { "common03" };
        internal static List<string> GetKnownSharedBundlePaths(string dir, out int count)
        {
            if (dir == null) throw new UnauthorizedAccessException();
            string file = Path.Combine(dir, "common01");
            File.WriteAllText(file, "");
            count = 1;
            return new List<string> { file };
        }
    }

    internal static class QichiResources
    {
        internal static bool IsRequired(string file) => false;
        internal static bool IsAvailable => false;
    }

    internal static class FastInitHost
    {
        internal static List<FileInfo> SafeGetFiles(DirectoryInfo dir, string pattern) => new(dir.GetFiles(pattern));
        internal static IEnumerable<DirectoryInfo> SafeGetDirs(string path) => new DirectoryInfo(path).GetDirectories();
    }

    internal static class LevelBundleFiles { internal static bool IsBundle(string path) => false; }
    internal sealed class FastInitPlugin
    {
        internal const string PluginVersion = "test";
        internal static int Refreshes;
        internal static bool Loading { get; set; }
        internal static void TrySyncReload() { Refreshes++; }
        internal void LogDebug(string message) { }
        internal static readonly FastInitPlugin Log = new();
        internal void LogWarning(string message) { }
    }
}
