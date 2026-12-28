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
                string texts = DefaultsUpgrade.Stamped(BuiltIn(resource));
                try {
                    DefaultsUpgrade.Run(path, texts, version => DefaultsUpgrade.Released(version, language + ".json") is string released ? WithoutComments(released) : null, Merged);
                    texts = DefaultsUpgrade.Read(path);
                    // Throws now rather than in Jotunn, which would leave the game without any of them.
                    Texts(texts);
                } catch (Exception e) {
                    Logger.LogWarning($"The translation file {path} could not be used ({e.Message}), so the texts are those the mod comes with.");
                    texts = BuiltIn(resource);
                }
                ValheimArmoryEvolution.Localization.AddJsonFile(language, texts);
            }
        }

        // Every text of this version, in the words of whoever changed it.
        private static string Merged(string own, string was, string now) {
            Dictionary<string, string> mine = Texts(own), before = Texts(was), texts = Texts(now);
            foreach (KeyValuePair<string, string> text in mine) {
                if (texts.ContainsKey(text.Key) && (before.TryGetValue(text.Key, out string old) == false || old != text.Value)) { texts[text.Key] = text.Value; }
            }
            return SimpleJson.SimpleJson.SerializeObject(texts).Replace("\",\"", "\",\n\"");
        }

        private static Dictionary<string, string> Texts(string json) => SimpleJson.SimpleJson.DeserializeObject<Dictionary<string, string>>(json);

        private static string BuiltIn(string resource) {
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
            using StreamReader reader = new StreamReader(stream);
            return WithoutComments(reader.ReadToEnd().Replace("\r\n", "\n"));
        }

        // These files may have comments, which JSON does not know.
        private static string WithoutComments(string json) => Regex.Replace(json, @"\/\/.*", "");
    }
}
