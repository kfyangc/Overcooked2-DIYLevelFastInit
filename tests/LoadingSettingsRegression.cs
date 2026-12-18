using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace BepInEx.Configuration
{
    internal sealed class ConfigDescription
    {
        internal readonly string Description;
        internal readonly object[] Tags;

        internal ConfigDescription(string description, object range, params object[] tags)
        {
            Description = description;
            Tags = tags;
        }
    }

    internal sealed class ConfigEntry<T> { internal T Value; }

    internal sealed class ConfigFile
    {
        internal readonly Dictionary<string, object> Values = new Dictionary<string, object>();
        internal readonly Dictionary<string, object> Defaults = new Dictionary<string, object>();

        internal ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, ConfigDescription description)
        {
            if (section != "Loading" || string.IsNullOrWhiteSpace(description.Description))
                throw new Exception("Unexpected section or missing description for " + key);
            // Match the settings panels' reflection contract without referencing a manager DLL.
            object tag = description.Tags[0];
            Type type = tag.GetType();
            var field = type.GetField("Browsable");
            if (type.Name != "ConfigurationManagerAttributes" || field == null
                || field.FieldType != typeof(bool?) || !Equals(field.GetValue(tag), false))
                throw new Exception("Visible setting: " + key);
            Defaults.Add(key, defaultValue);
            return new ConfigEntry<T> { Value = Values.TryGetValue(key, out object value) ? (T)value : defaultValue };
        }
    }
}

namespace DIYLevelFastInit
{
    internal static class InfoBundleOptimizationBatch { internal static long MemoryBudgetBytes; }

    public partial class FastInitPlugin
    {
        private readonly ConfigFile Config = new ConfigFile();
        private static bool OptimizeInfoFilesOnStartup, OptimizeSharedCommonBundlesOnStartup, TakeOverWLoaderBundles;

        private void Check(bool levels, bool shared, bool takeover, int budgetMiB)
        {
            BindLoadingSettings();
            var defaults = Config.Defaults;
            if (defaults.Count != 4 || !Equals(defaults["OptimizeInfoBundlesOnStartup"], true)
                || !Equals(defaults["OptimizeSharedCommonBundlesOnStartup"], true)
                || !Equals(defaults["TakeOverWLoaderSharedBundles"], true)
                || !Equals(defaults["ConversionMemoryBudgetMiB"], 800))
                throw new Exception("Unexpected loading keys or defaults");
            if (OptimizeInfoFilesOnStartup != levels || OptimizeSharedCommonBundlesOnStartup != shared
                || TakeOverWLoaderBundles != takeover || InfoBundleOptimizationBatch.MemoryBudgetBytes != budgetMiB * 1024L * 1024)
                throw new Exception("Unexpected runtime settings");
        }

        public static void Main()
        {
            new FastInitPlugin().Check(true, true, true, 800);
            var existing = new FastInitPlugin();
            existing.Config.Values["OptimizeInfoBundlesOnStartup"] = false;
            existing.Config.Values["TakeOverWLoaderSharedBundles"] = false;
            existing.Config.Values["ConversionMemoryBudgetMiB"] = 432;
            existing.Config.Values["RestoreOriginalInfoBundlesOnStartup"] = true;
            existing.Check(false, true, false, 432);
            var low = new FastInitPlugin();
            low.Config.Values["OptimizeSharedCommonBundlesOnStartup"] = false;
            low.Config.Values["ConversionMemoryBudgetMiB"] = 1;
            low.Check(true, false, true, 16);
            var high = new FastInitPlugin();
            high.Config.Values["ConversionMemoryBudgetMiB"] = 4096;
            high.Check(true, true, true, 2048);
            Console.WriteLine("PASS four hidden loading settings, defaults, overrides and memory bounds");
        }
    }
}
