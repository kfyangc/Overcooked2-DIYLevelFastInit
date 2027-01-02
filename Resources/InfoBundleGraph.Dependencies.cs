using System;
using System.Collections.Generic;
using System.IO;

namespace DIYLevelFastInit
{
    /// <summary>One immutable CAB index per publication, including owners excluded by conversion.</summary>
    internal sealed partial class InfoBundleGraph
    {
        private readonly Dictionary<string, string> owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string[]> references = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> missing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        internal void Index(string path, bool unavailable)
        {
            var source = ReadSource(new FileInfo(path));
            foreach (var node in source.Nodes)
                if (node.Name.StartsWith("CAB-", StringComparison.OrdinalIgnoreCase))
                {
                    if (unavailable) missing.Add(node.Name);
                    else if (Path.GetFileName(path).StartsWith("info", StringComparison.OrdinalIgnoreCase)
                        && !owners.ContainsKey(node.Name)) owners.Add(node.Name, path);
                }
            if (!unavailable) references[path] = References(source);
        }

        internal void Propagate(Dictionary<string, string> failures)
        {
            bool changed;
            do
            {
                changed = false;
                foreach (var file in references)
                {
                    string folder = Path.GetDirectoryName(file.Key);
                    if (failures.ContainsKey(folder)) continue;
                    foreach (var cab in file.Value)
                    {
                        string owner;
                        if (owners.TryGetValue(cab, out owner) ? failures.ContainsKey(Path.GetDirectoryName(owner)) : missing.Contains(cab))
                        {
                            failures.Add(folder, owner ?? cab);
                            changed = true;
                            break;
                        }
                    }
                }
            } while (changed);
        }

        internal List<string> Dependencies(string info, string scene)
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { info };
            var queue = new Queue<string>();
            queue.Enqueue(info);
            foreach (string file in references.Keys)
                if (Path.GetDirectoryName(file) == Path.GetDirectoryName(info)
                    && (scene == null || string.Equals(Path.GetFileName(file), scene, StringComparison.OrdinalIgnoreCase)))
                    queue.Enqueue(file);
            while (queue.Count > 0)
            {
                string[] links;
                if (!references.TryGetValue(queue.Dequeue(), out links)) continue;
                foreach (var cab in links)
                {
                    string owner;
                    if (owners.TryGetValue(cab, out owner) && seen.Add(owner))
                    {
                        result.Add(owner);
                        queue.Enqueue(owner);
                    }
                }
            }
            result.Reverse();
            return result;
        }
    }
}
