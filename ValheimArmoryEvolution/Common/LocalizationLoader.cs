using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ValheimArmoryEvolution.Common {
    // Each language in Localizations/ is a JSON file named after it, as in
    // https://valheim-modding.github.io/Jotunn/data/localization/language-list.html
    // It is also written to the config folder, where players can change the texts.
    internal static class LocalizationLoader {
        private const string Folder = "Localizations";

        internal static void AddLocalizations() {
            string folder = Path.Combine(BepInEx.Paths.ConfigPath, ValConfig.cfgFolder, Folder);
            Directory.CreateDirectory(folder);
            foreach (string resource in Assembly.GetExecutingAssembly().GetManifestResourceNames()) {
                if (resource.Contains(Folder) == false) { continue; }
                // Such as ValheimArmoryEvolution.Localizations.English.json.
                string language = resource.Split('.')[2];
                string path = Path.Combine(folder, language + ".json");
                string texts = BuiltIn(resource);
                if (File.Exists(path)) {
                    try {
                        texts = Updated(File.ReadAllText(path), texts);
                    } catch (Exception e) {
                        Logger.LogWarning($"The translation file {path} could not be read ({e.Message}); it is replaced with the built-in one.");
                    }
                }
                File.WriteAllText(path, texts);
                ValheimArmoryEvolution.Localization.AddJsonFile(language, texts);
                Logger.LogDebug($"Added localization: '{language}'");
            }
        }

        // The player's file keeps the texts they changed, takes any added since, and drops those the mod no longer has.
        private static string Updated(string own, string builtIn) {
            Dictionary<string, string> texts = SimpleJson.SimpleJson.DeserializeObject<Dictionary<string, string>>(builtIn);
            foreach (KeyValuePair<string, string> text in SimpleJson.SimpleJson.DeserializeObject<Dictionary<string, string>>(own)) {
                if (texts.ContainsKey(text.Key)) { texts[text.Key] = text.Value; }
            }
            return SimpleJson.SimpleJson.SerializeObject(texts);
        }

        private static string BuiltIn(string resource) {
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
            using StreamReader reader = new StreamReader(stream);
            // These files may have comments, which JSON does not know.
            return Regex.Replace(reader.ReadToEnd(), @"\/\/.*", "");
        }
    }
}
