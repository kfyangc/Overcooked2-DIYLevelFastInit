using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace DIYLevelFastInit
{
    /// <summary>Extract one private copy per batch, outside plugin discovery.</summary>
    internal sealed class ConverterLaunch : IDisposable
    {
        private readonly List<string> files = new List<string>();
        private readonly Action<string> log;
        internal ConverterLaunch(Action<string> log) { this.log = log; }

        [DllImport("libc", SetLastError = true)]
        private static extern int chmod(string path, int mode);

        private void Extract(string name, string path)
        {
            using (var resource = typeof(ConverterLaunch).Assembly.GetManifestResourceStream(name))
            {
                if (resource == null) throw new IOException("Missing embedded " + name);
                using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    files.Add(path);
                    var bytes = new byte[16384];
                    int count;
                    while ((count = resource.Read(bytes, 0, bytes.Length)) > 0)
                        file.Write(bytes, 0, count);
                }
            }
        }

        private static string Quote(string path)
        {
            return "\"" + path.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        internal ProcessStartInfo Prepare(string cache)
        {
            Directory.CreateDirectory(cache);
            string prefix = Path.Combine(cache, "DIYLevelConverter-" + Guid.NewGuid().ToString("N"));
            string exe = prefix + ".exe";
            Extract("DIYLevelConverter.exe", exe);
            var start = new ProcessStartInfo(exe)
            {
                UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = cache, RedirectStandardInput = true, RedirectStandardOutput = true
            };
            if (Path.DirectorySeparatorChar != '/')
            {
                Extract("converter.config", exe + ".config");
                return start;
            }

            string managed = Path.GetDirectoryName(typeof(object).Assembly.Location);
            var data = Directory.GetParent(managed);
            bool mac = data.Name == "Data" && data.Parent.Name == "Resources";
            string root = mac ? data.Parent.Parent.FullName : data.FullName;
            string library = Path.Combine(root, mac ? "Frameworks/Mono/MonoEmbedRuntime/osx/libmono.0.dylib" : "Mono/x86_64/libmono.so");
            if (!File.Exists(library)) throw new FileNotFoundException("Missing game Mono", library);
            string host = prefix + ".host";
            Extract(mac ? "host-mac" : "host-linux", host);
            if (chmod(host, 448) != 0) throw new IOException("Cannot mark Mono host executable");
            start.FileName = host;
            start.Arguments = Quote(library) + " " + Quote(managed) + " " +
                Quote(Path.Combine(root, "Mono/etc")) + " " + Quote(exe);
            var env = start.EnvironmentVariables;
            env.Remove("LD_PRELOAD");
            env.Remove("DYLD_INSERT_LIBRARIES");
            env.Remove("MONO_PATH");
            env.Remove("MONO_ENV_OPTIONS");
            env["DOORSTOP_ENABLE"] = "FALSE";
            string key = mac ? "DYLD_LIBRARY_PATH" : "LD_LIBRARY_PATH";
            env[key] = Path.GetDirectoryName(library) + (string.IsNullOrEmpty(env[key]) ? "" : ":" + env[key]);
            return start;
        }

        public void Dispose()
        {
            foreach (string file in files)
                try { File.Delete(file); }
                catch (Exception e) { log("Cannot remove " + file + ": " + e.Message); }
        }
    }
}
