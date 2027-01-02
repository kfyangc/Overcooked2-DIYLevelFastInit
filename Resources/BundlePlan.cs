using System;
using System.IO;
using System.Collections.Generic;

namespace DIYLevelFastInit
{
    /// <summary>Publishes only directories whose entire batch settled successfully.</summary>
    internal sealed class BundlePlan
    {
        internal readonly Dictionary<string, string> Failures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        internal readonly List<string> Files = new List<string>();
        internal readonly InfoBundleGraph Graph = new InfoBundleGraph();
        private readonly List<string> folders = new List<string>();
        private readonly HashSet<string> pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        internal void Discover(string root)
        {
            if (!Directory.Exists(root)) return;
            foreach (var folder in Directory.GetDirectories(root))
            {
                folders.Add(folder);
                try
                {
                    if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("Refusing to repack a linked directory");
                    foreach (var file in Directory.GetFiles(folder))
                    {
                        var name = Path.GetFileName(file);
                        if (name.EndsWith(".manifest", StringComparison.OrdinalIgnoreCase)
                            || name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)
                            || name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                        if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                            throw new IOException("Linked file: " + name);
                        if (LevelBundleFiles.IsBundle(file))
                        {
                            Files.Add(file);
                            pending.Add(file);
                        }
                        else if (name.StartsWith("info", StringComparison.OrdinalIgnoreCase)
                            || name.StartsWith("s_", StringComparison.OrdinalIgnoreCase) && !name.Contains("."))
                            Failures[folder] = name;
                    }
                }
                catch (Exception e) { Failures[folder] = e.Message; }
            }
        }

        internal void Settle(string path, InfoBundleOptimizer.Result result)
        {
            if (!pending.Remove(path)) return;
            if (result != InfoBundleOptimizer.Result.FastLayout && result != InfoBundleOptimizer.Result.Replaced
                && result != InfoBundleOptimizer.Result.AlreadyOptimized)
                Failures[Path.GetDirectoryName(path)] = Path.GetFileName(path) + " (" + result + ")";
        }

        internal void Finish()
        {
            foreach (var path in pending) Failures[Path.GetDirectoryName(path)] = Path.GetFileName(path);
            Graph.Propagate(Failures);
        }

        internal string[] Allowed()
        {
            return folders.FindAll(folder => !Failures.ContainsKey(folder)).ToArray();
        }
    }
}
