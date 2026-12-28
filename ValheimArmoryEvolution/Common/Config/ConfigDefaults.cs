using BepInEx.Configuration;
using HarmonyLib;
using System.Collections.Generic;
using System.IO;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // BepInEx keeps the value a setting was first written with, even where the mod's own has changed since. It also writes that
    // one above each setting, which tells the settings nobody changed: those take the mod's value of now.
    internal static class ConfigDefaults {
        private const string DefaultLine = "# Default value: ";

        // Before the settings are bound: one that BepInEx has no value for is bound with the mod's own.
        internal static void Update(ConfigFile config) {
            if (File.Exists(config.ConfigFilePath) == false) { return; }
            Dictionary<ConfigDefinition, string> read = (Dictionary<ConfigDefinition, string>)AccessTools.Property(typeof(ConfigFile), "OrphanedEntries").GetValue(config);
            foreach (ConfigDefinition setting in Unchanged(File.ReadAllLines(config.ConfigFilePath))) { read.Remove(setting); }
        }

        private static IEnumerable<ConfigDefinition> Unchanged(string[] lines) {
            string section = "", was = null;
            foreach (string line in lines) {
                string text = line.Trim();
                if (text.StartsWith("[") && text.EndsWith("]")) {
                    section = text.Substring(1, text.Length - 2);
                } else if (line.StartsWith(DefaultLine)) {
                    was = line.Substring(DefaultLine.Length).Trim();
                } else if (text.StartsWith("#") == false && text.IndexOf('=') is int equals and > 0) {
                    if (was == text.Substring(equals + 1).Trim()) { yield return new ConfigDefinition(section, text.Substring(0, equals).Trim()); }
                    was = null;
                }
            }
        }
    }
}
