using Jotunn.Entities;
using System;
using System.Collections.Generic;
using YamlDotNet.Core;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // One settings file. YamlConfigManager writes, watches and syncs it.
    internal abstract class YamlConfigFile {
        internal string FileName { get; set; }
        // The comments above the settings, which are all that tells an admin what they do.
        internal string Header { get; set; }
        // Validate looks up items, which there are none of yet when the file is first read.
        internal bool NeedsPrefabs { get; set; }

        internal string Path { get; set; }
        internal CustomRPC Rpc { get; set; }
        // What is in force, which players who join are sent: the file itself may hold an edit that could not be read.
        internal string AppliedText { get; private protected set; }
        // Whether that came from the server this game is connected to.
        internal bool FromServer { get; set; }
        // The file as the mod comes with it.
        internal string DefaultText { get; private protected set; }

        internal abstract void Prepare();
        // The file as a version came with it, or null when that is not known.
        internal abstract string Released(string version);
        // False when it could not be read. What was in force then stays so.
        internal abstract bool LoadFrom(string yaml);
        internal abstract void Revalidate();
    }

    internal sealed class YamlConfigFile<T> : YamlConfigFile where T : class {
        internal YamlConfigFile(string fileName) => FileName = fileName;

        internal Func<T> Defaults { get; set; }
        internal Action<T> Apply { get; set; }
        // What is wrong with the values, which are used all the same.
        internal Func<T, List<string>> Validate { get; set; }

        private T value;

        internal override void Prepare() => DefaultText = DefaultsUpgrade.Stamped($"{Header}\n{Written(Defaults())}\n");

        // Written anew, as that leaves out what the files in the config folder leave out too.
        internal override string Released(string version) =>
            DefaultsUpgrade.Released(version, System.IO.Path.ChangeExtension(FileName, ".yml")) is string yaml ? Written(YamlFormat.TolerantDeserializer.Deserialize<T>(yaml)) : null;

        private static string Written(T settings) => YamlFormat.Serializer.Serialize(settings).Replace("\r\n", "\n").TrimEnd();

        internal override bool LoadFrom(string yaml) {
            if (yaml == AppliedText) { return true; }
            // The defaults need no reading, which takes far longer than writing them.
            T read = yaml == DefaultText ? Defaults() : Read(yaml, out string problem) ?? Failed(problem);
            if (read == null) { return false; }
            (value, AppliedText) = (read, yaml);
            Revalidate();
            Apply(read);
            return true;
        }

        private T Failed(string problem) {
            Logger.LogError($"{FileName} could not be loaded because {problem}. {(value == null ? "The mod's own settings" : "The settings that last loaded")} are in use; your file was left alone.");
            if (value == null) { LoadFrom(DefaultText); }
            return null;
        }

        internal override void Revalidate() {
            foreach (string warning in Validate(value)) { Logger.LogWarning($"{FileName}: {warning}"); }
        }

        // Strictly first, as only that says which line has a name that does not exist.
        private T Read(string yaml, out string problem) {
            problem = "it is empty or contains only comments";
            try {
                return YamlFormat.Deserializer.Deserialize<T>(yaml);
            } catch (YamlException strict) {
                try {
                    T read = YamlFormat.TolerantDeserializer.Deserialize<T>(yaml);
                    Logger.LogWarning($"{FileName} {Describe(strict)} That setting was ignored; the rest of the file loaded normally.");
                    return read;
                } catch (YamlException broken) {
                    problem = Describe(broken);
                    return null;
                }
            }
        }

        // The inner one says what is wrong.
        private static string Describe(YamlException e) => $"line {e.Start.Line}: {(e.InnerException ?? e).Message}";
    }
}
