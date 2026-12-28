using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using YamlDotNet.RepresentationModel;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // Brings the files in the config folder up to date with what the mod now comes with, keeping what someone changed in them.
    // What a file came with is told from the record in Defaults/. A file that was copied without its record, as mod managers do
    // when a profile is shared, names the version that wrote it, and the mod holds the files of every released version.
    internal static class DefaultsUpgrade {
        // Not .yaml or .json: mod managers list those for players to edit.
        private static string RecordOf(string path) => Path.Combine(Path.GetDirectoryName(path), "Defaults", Path.GetFileName(path) + ".default");

        private static readonly Regex versionLine = new Regex(@"(settings.version\W+)(\d+(?:\.\d+)+)", RegexOptions.IgnoreCase);

        // The only one released before files had a version in them.
        private const string FirstVersion = "1.0.0";

        private static string VersionOf(string text) => versionLine.Match(text) is { Success: true } line ? line.Groups[2].Value : null;

        // The text with this version of the mod in it.
        internal static string Stamped(string text) {
            const string version = ValheimArmoryEvolution.PluginVersion;
            if (VersionOf(text) != null) { return versionLine.Replace(text, line => line.Groups[1].Value + version, 1); }
            return text.TrimStart().StartsWith("{")
                ? new Regex(@"\{").Replace(text, $"{{\n\"vae_settings_version\": \"{version}\",", 1)
                : $"# Settings version: {version} (leave this as it is: with it, an update can tell your changes from the mod's own values)\n{text}";
        }

        // A file of Assets/Released, or null when there is none of that version.
        internal static string Released(string version, string file) {
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Released/{version}/{file}");
            return stream == null ? null : new StreamReader(stream).ReadToEnd().Replace("\r\n", "\n");
        }

        // released: what the file came with in a version, or null when that is not known.
        // merge: of the file, what it came with and what the mod comes with now, or null for nothing to change.
        internal static void Run(string path, string now, Func<string, string> released, Func<string, string, string, string> merge) {
            string record = RecordOf(path);
            string own = File.Exists(path) ? Read(path) : "", was = File.Exists(record) ? Read(record) : null;
            // A file of another version than its record was put there since.
            string version = VersionOf(own) ?? (was == null ? FirstVersion : null);
            if (version != null && (was == null || VersionOf(was) != version)) { was = released(version) ?? was; }
            if (was == now && own.Trim().Length > 0) { return; }
            if (own.Trim().Length == 0 || own == was) {
                File.WriteAllText(path, now);
            } else if (was == null || merge(own, was, now) is not string merged) {
                if (was != null || VersionOf(own) == null) { File.WriteAllText(path, Stamped(own)); }
            } else {
                File.WriteAllText(path + ".old", own);
                File.WriteAllText(path, Stamped(merged));
                Logger.LogInfo($"{Path.GetFileName(path)} was brought up to date with this version. Your changes in it were kept, and the file as it was is {Path.GetFileName(path)}.old.");
            }
            // When it is not known what a file came with, whatever is not as it comes now counts as someone's change.
            Directory.CreateDirectory(Path.GetDirectoryName(record));
            File.WriteAllText(record, now);
        }

        // An editor on Windows may have changed how lines end.
        internal static string Read(string path) => File.ReadAllText(path).Replace("\r\n", "\n");

        internal static string MergeYaml(string own, string was, string now, string header) {
            YamlNode mine = Parse(own);
            if (mine == null) { return now; }
            YamlNode merged = Merge(mine, Parse(was), Parse(now));
            // Also keeps the comments someone wrote into it.
            if (Same(merged, mine)) { return null; }
            if (Same(merged, Parse(now))) { return now; }
            StringWriter text = new StringWriter { NewLine = "\n" };
            new YamlStream(new YamlDocument(merged)).Save(text, assignAnchors: false);
            string yaml = text.ToString().Replace("\r\n", "\n").TrimEnd();
            return $"{header}\n{(yaml.EndsWith("\n...") ? yaml.Substring(0, yaml.Length - 4) : yaml)}\n";
        }

        private static YamlNode Parse(string text) {
            YamlStream stream = new YamlStream();
            stream.Load(new StringReader(text));
            return stream.Documents.FirstOrDefault()?.RootNode as YamlMappingNode;
        }

        // Entry by entry; a list, such as the swings of a combo, is one entry.
        private static YamlNode Merge(YamlNode own, YamlNode was, YamlNode now) {
            if (own is not YamlMappingNode mine || now is not YamlMappingNode next || was is not null and not YamlMappingNode) { return Same(own, was) ? now : own; }
            YamlMappingNode merged = new YamlMappingNode { Style = mine.Style };
            foreach (KeyValuePair<YamlNode, YamlNode> entry in mine) {
                YamlNode before = Find(was, entry.Key), after = Find(next, entry.Key);
                YamlNode kept = after == null ? (Same(entry.Value, before) ? null : entry.Value) : Merge(entry.Value, before, after);
                if (kept != null) { merged.Add(entry.Key, kept); }
            }
            // One that was there before and is not now was taken out by someone.
            foreach (KeyValuePair<YamlNode, YamlNode> entry in next.Where(entry => Find(mine, entry.Key) == null && Find(was, entry.Key) == null)) { merged.Add(entry.Key, entry.Value); }
            return merged;
        }

        // The settings are read in any casing too.
        private static YamlNode Find(YamlNode map, YamlNode key) =>
            (map as YamlMappingNode)?.FirstOrDefault(entry => string.Equals(entry.Key.ToString(), key.ToString(), StringComparison.OrdinalIgnoreCase)).Value;

        private static bool Same(YamlNode a, YamlNode b) {
            return (a, b) switch {
                (YamlScalarNode one, YamlScalarNode other) => one.Value == other.Value || (Number(one, out double first) && Number(other, out double second) && first == second),
                (YamlSequenceNode one, YamlSequenceNode other) => one.Children.Count == other.Children.Count && one.Children.Zip(other.Children, Same).All(same => same),
                (YamlMappingNode one, YamlMappingNode other) => one.Children.Count == other.Children.Count && one.All(entry => Find(other, entry.Key) is YamlNode match && Same(entry.Value, match)),
                _ => a == null && b == null,
            };
        }

        private static bool Number(YamlScalarNode node, out double number) => double.TryParse(node.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
    }
}
