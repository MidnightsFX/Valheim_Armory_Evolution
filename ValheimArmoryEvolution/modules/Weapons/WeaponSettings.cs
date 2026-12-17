using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PartStyles = System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, ValheimArmoryEvolution.modules.Weapons.PartStyle>>>;

namespace ValheimArmoryEvolution.modules.Weapons {

    // Parts.yaml, Metals.yaml and Gems.yaml: read once at startup from the copies built into the mod, then replaced by
    // the server's. An entry missing from a file keeps its built-in values.
    internal static class WeaponSettings {
        private static Dictionary<string, MetalTier> metals;
        // By weapon type, component and shape.
        private static PartStyle[][][] styles;
        private static Dictionary<string, GemStats> gems;

        internal static event Action Changed;

        internal static MetalTier Tier(Metal metal) => metals[metal.ToString()];
        internal static PartMetal Metal(WeaponBuild build, int part) => Tier(build[part].Metal).Of(build.Component(part));
        internal static PartStyle Style(WeaponBuild build, int part) => styles[(int)build.Type][part][build[part].Style];
        // Null for no gem.
        internal static GemStats Stats(Gem gem) => gem == Gem.None ? null : gems[gem.ToString()];

        internal static void Register() {
            Dictionary<string, MetalTier> builtInMetals = BuiltIn<Dictionary<string, MetalTier>>("Metals", out string metalsHeader);
            PartStyles builtInStyles = BuiltIn<PartStyles>("Parts", out string partsHeader);
            Dictionary<string, GemStats> builtInGems = BuiltIn<Dictionary<string, GemStats>>("Gems", out string gemsHeader);
            CheckBuiltIn(builtInMetals, builtInStyles);

            YamlConfigManager.Register(new YamlConfigFile<Dictionary<string, MetalTier>>("Metals.yaml") {
                Header = metalsHeader,
                Defaults = () => builtInMetals,
                Apply = parsed => {
                    metals = Merged(parsed, builtInMetals);
                    foreach (KeyValuePair<string, MetalTier> tier in metals) { tier.Value.FillFrom(builtInMetals[tier.Key]); }
                    Changed?.Invoke();
                },
                Validate = (next, _) => {
                    ValidationReport report = Names(next, builtInMetals.Keys, "a metal");
                    foreach (KeyValuePair<string, MetalTier> entry in next.Where(entry => entry.Value != null)) {
                        if (entry.Value.Unknown.Count > 0) { report.Warn($"{entry.Key} has {string.Join(", ", entry.Value.Unknown)}, which no weapon has, and that is ignored."); }
                        foreach (WeaponComponent component in Components()) {
                            if (entry.Value.Of(component)?.Cost is Dictionary<string, PartCost> cost) { CheckItems(report, $"{entry.Key} {component.Weapon} {component.Name}", cost.Keys); }
                        }
                    }
                    return report;
                },
                NeedsPrefabs = true,
            });
            YamlConfigManager.Register(new YamlConfigFile<PartStyles>("Parts.yaml") {
                Header = partsHeader,
                Defaults = () => builtInStyles,
                Apply = parsed => {
                    styles = WeaponCatalog.All.OrderBy(weapon => weapon.Type).Select(weapon => weapon.Components
                        .Select(component => component.Shapes.Select(shape => Find(parsed, component, shape) ?? Find(builtInStyles, component, shape) ?? new PartStyle()).ToArray()).ToArray()).ToArray();
                    Changed?.Invoke();
                },
                Validate = (next, _) => {
                    ValidationReport report = Names(next, WeaponCatalog.All.Select(weapon => weapon.Type.ToString()), "a weapon");
                    foreach (WeaponDefinition weapon in WeaponCatalog.All) {
                        if (next.TryGetValue(weapon.Type.ToString(), out Dictionary<string, Dictionary<string, PartStyle>> components) == false || components == null) { continue; }
                        report.Absorb(Names(components, weapon.Components.Select(component => component.Name), $"a component of {weapon.Type}"));
                        foreach (WeaponComponent component in weapon.Components) {
                            if (components.TryGetValue(component.Name, out Dictionary<string, PartStyle> shapes)) { report.Absorb(Names(shapes, component.Shapes, $"a shape of {weapon.Type} {component.Name}")); }
                        }
                    }
                    return report;
                },
            });
            YamlConfigManager.Register(new YamlConfigFile<Dictionary<string, GemStats>>("Gems.yaml") {
                Header = gemsHeader,
                Defaults = () => builtInGems,
                Apply = parsed => {
                    gems = Merged(parsed, builtInGems);
                    foreach (KeyValuePair<string, GemStats> entry in gems) {
                        GemStats gem = entry.Value, builtIn = builtInGems[entry.Key];
                        gem.Item ??= builtIn.Item;
                        gem.Glow ??= builtIn.Glow;
                        gem.DarkMist ??= builtIn.DarkMist;
                        gem.Siphon ??= builtIn.Siphon;
                        gem.Sunder ??= builtIn.Sunder;
                        gem.GravityMark ??= builtIn.GravityMark;
                    }
                    Changed?.Invoke();
                },
                Validate = (next, _) => {
                    ValidationReport report = Names(next, builtInGems.Keys, "a gem");
                    foreach (KeyValuePair<string, GemStats> entry in next.Where(entry => entry.Value?.Item != null)) {
                        CheckItems(report, entry.Key, new[] { entry.Value.Item });
                    }
                    return report;
                },
                NeedsPrefabs = true,
            });
            Jotunn.Managers.PrefabManager.OnPrefabsRegistered += YamlConfigManager.RevalidatePrefabDependent;
        }

        private static IEnumerable<WeaponComponent> Components() => WeaponCatalog.All.SelectMany(weapon => weapon.Components);

        private static PartStyle Find(PartStyles styles, WeaponComponent component, string shape) {
            return styles.TryGetValue(component.Weapon.ToString(), out Dictionary<string, Dictionary<string, PartStyle>> components) && components != null
                && components.TryGetValue(component.Name, out Dictionary<string, PartStyle> shapes) && shapes != null
                && shapes.TryGetValue(shape, out PartStyle style) ? style : null;
        }

        // Says by name what a new weapon type, shape or metal still lacks.
        private static void CheckBuiltIn(Dictionary<string, MetalTier> metals, PartStyles styles) {
            foreach (WeaponComponent component in Components()) {
                foreach (string shape in component.Shapes.Where(shape => Find(styles, component, shape) == null)) { Logger.LogError($"Assets/Config/Parts.yml has no {component.Weapon} {component.Name} {shape}."); }
                foreach (Metal metal in WeaponCatalog.Metals.Where(metal => metals[metal.ToString()].Of(component) == null)) { Logger.LogError($"Assets/Config/Metals.yml has no {metal} {component.Weapon} {component.Name}."); }
            }
        }

        internal static Dictionary<string, T> Merged<T>(Dictionary<string, T> from, Dictionary<string, T> builtIn) where T : class {
            return builtIn.ToDictionary(entry => entry.Key,
                entry => from != null && from.TryGetValue(entry.Key, out T value) && value != null ? value : entry.Value);
        }

        internal static ValidationReport Names<T>(Dictionary<string, T> entries, IEnumerable<string> known, string what) {
            ValidationReport report = new ValidationReport();
            foreach (string name in (entries?.Keys ?? Enumerable.Empty<string>()).Where(name => known.Contains(name) == false)) {
                report.Warn($"'{name}' is not {what} and is ignored.{ConfigValidation.SuggestKey(name, known)}");
            }
            return report;
        }

        private static void CheckItems(ValidationReport report, string owner, IEnumerable<string> items) {
            if (ZNetScene.instance == null || ZNetScene.instance.m_namedPrefabs.Count == 0) { return; }
            foreach (string item in items.Where(item => ZNetScene.instance.GetPrefab(item) == null)) {
                report.Warn($"{owner} names item '{item}', which does not exist, so it costs nothing.");
            }
        }

        // The comment block a built-in file starts with is also the header of the copy written to the config folder.
        internal static T BuiltIn<T>(string name, out string header) {
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"ValheimArmoryEvolution.Assets.Config.{name}.yml");
            using StreamReader reader = new StreamReader(stream);
            string text = reader.ReadToEnd().Replace("\r\n", "\n");
            header = string.Join("\n", text.Split('\n').TakeWhile(line => line.StartsWith("#")));
            return YamlFormat.Default.Deserializer.Deserialize<T>(text);
        }
    }
}
