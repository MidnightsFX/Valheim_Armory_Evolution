using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using PartStyles = System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, ValheimArmoryEvolution.modules.Weapons.PartStyle>>>;

namespace ValheimArmoryEvolution.modules.Weapons {

    // Parts.yaml, Materials.yaml and Gems.yaml: read once at startup from the copies built into the mod, then replaced by
    // the server's. An entry missing from a file keeps its built-in values.
    internal static class WeaponSettings {
        private static Dictionary<string, MaterialTier> materials;
        // By weapon type, component and shape.
        private static PartStyle[][][] styles;
        private static Dictionary<string, GemStats> gems;
        // What the mod comes with, and what other mods added to it.
        private static Dictionary<string, MaterialTier> builtInMaterials;
        private static PartStyles builtInStyles;
        private static Dictionary<string, GemStats> builtInGems;
        private static string materialsHeader, partsHeader, gemsHeader;

        internal static event Action Changed;

        internal static MaterialTier Tier(PartMaterial material) => materials[material.Name];
        internal static PartStats Stats(WeaponBuild build, int part) => Tier(build[part].Material).Of(build.Component(part));

        private static readonly Dictionary<string, PartCost> free = new Dictionary<string, PartCost>();

        internal static Dictionary<string, PartCost> Cost(WeaponComponent component, MaterialSlot slot, PartMaterial material) {
            PartStats stats = Tier(material).Of(component);
            return stats.SlotCost != null && stats.SlotCost.TryGetValue(slot.Name, out Dictionary<string, PartCost> cost) ? cost ?? free : stats.Cost ?? free;
        }

        // What a part costs: each of its materials, as often as its shape takes them, and all of it twice for a pair.
        internal static IEnumerable<(string Item, int Amount, int PerLevel)> Costs(WeaponBuild build, int part) {
            WeaponComponent component = build.Component(part);
            PartChoice choice = build[part];
            PartStyle style = Style(build, part);
            float times = style.Cost;
            IReadOnlyList<MaterialSlot> slots = component.SlotsOf(choice);
            for (int slot = 0; slot < slots.Count; slot++) {
                foreach (KeyValuePair<string, PartCost> cost in Cost(component, slots[slot], choice[slot])) {
                    yield return (cost.Key, Mathf.RoundToInt(cost.Value.Amount * times) * build.Count, Mathf.RoundToInt(cost.Value.PerLevel * times) * build.Count);
                }
            }
            foreach (KeyValuePair<string, PartCost> cost in style.Items ?? free) { yield return (cost.Key, cost.Value.Amount * build.Count, cost.Value.PerLevel * build.Count); }
        }

        internal static PartStyle Style(WeaponComponent component, int shape) => styles[(int)component.Weapon][component.Part][shape];
        internal static PartStyle Style(WeaponBuild build, int part) => styles[(int)build.Type][part][build[part].Style];
        // Null for no gem.
        internal static GemStats Stats(Gem gem) => gem == Gem.None ? null : gems[gem.ToString()];

        // For a setting outside these files that weapons are worked out from.
        internal static void Reapply() => Changed?.Invoke();

        internal static void Load() {
            builtInMaterials = BuiltIn<Dictionary<string, MaterialTier>>("Materials", out materialsHeader);
            builtInStyles = BuiltIn<PartStyles>("Parts", out partsHeader);
            builtInGems = BuiltIn<Dictionary<string, GemStats>>("Gems", out gemsHeader);
            CheckBuiltIn();
        }

        // Another mod's material has the forge level of the one it is like where it names none.
        internal static void Add(PartMaterial material, int forgeLevel) => builtInMaterials.Add(material.Name, new MaterialTier(forgeLevel > 0 ? forgeLevel : builtInMaterials[material.Like.Name].ForgeLevel));
        internal static void Add(PartMaterial material, WeaponComponent component, PartStats stats) => builtInMaterials[material.Name].Set(component, stats);
        // Another mod's shape takes the items of the one it is outlined like. One that does also has its level where it names none, as
        // it does the same as that one.
        internal static void Add(WeaponComponent component, string shape, PartStyle style, string fits, int forgeLevel) {
            PartStyle like = BuiltInStyle(component, fits == null ? component.Plain : component.Find(fits));
            (style.Items, style.ForgeLevel) = (like?.Items, forgeLevel > 0 || like?.Items == null ? forgeLevel : like.ForgeLevel);
            style.KeepsLoaded = like?.KeepsLoaded == true;
            builtInStyles[component.Weapon.ToString()][component.Name].Add(shape, style);
        }

        // Null for a component that does not come in the material.
        internal static PartStats BuiltInStats(PartMaterial material, WeaponComponent component) => builtInMaterials[material.Name].Of(component);
        internal static bool HasStats(PartMaterial material, WeaponComponent component) => BuiltInStats(material, component) != null;
        internal static PartStyle BuiltInStyle(WeaponComponent component, int shape) => Find(builtInStyles, component, component.Shapes[shape]);

        // Once every mod has added what it has: the files are written with all of it, and what they say of it is read.
        internal static void Register() {
            YamlConfigManager.Register(new YamlConfigFile<Dictionary<string, MaterialTier>>("Materials.yaml") {
                Header = materialsHeader,
                Defaults = () => builtInMaterials,
                Apply = parsed => {
                    materials = Merged(parsed, builtInMaterials);
                    foreach (KeyValuePair<string, MaterialTier> tier in materials) { tier.Value.FillFrom(builtInMaterials[tier.Key]); }
                    Changed?.Invoke();
                },
                Validate = next => {
                    List<string> report = Names(next, builtInMaterials.Keys, "a material");
                    foreach (KeyValuePair<string, MaterialTier> entry in next.Where(entry => entry.Value != null)) {
                        if (entry.Value.Unknown.Count > 0) { report.Add($"{entry.Key} has {string.Join(", ", entry.Value.Unknown)}, which no weapon has, and that is ignored."); }
                        foreach (WeaponComponent component in Components()) {
                            if (entry.Value.Of(component) is not PartStats stats) { continue; }
                            IEnumerable<Dictionary<string, PartCost>> costs = (stats.SlotCost?.Values ?? Enumerable.Empty<Dictionary<string, PartCost>>()).Append(stats.Cost);
                            CheckItems(report, $"{entry.Key} {component.Weapon} {component.Name}", costs.Where(cost => cost != null).SelectMany(cost => cost.Keys));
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
                Validate = next => {
                    List<string> report = Names(next, WeaponCatalog.All.Select(weapon => weapon.Type.ToString()), "a weapon");
                    foreach (WeaponDefinition weapon in WeaponCatalog.All) {
                        if (next.TryGetValue(weapon.Type.ToString(), out Dictionary<string, Dictionary<string, PartStyle>> components) == false || components == null) { continue; }
                        report.AddRange(Names(components, weapon.Components.Select(component => component.Name), $"a component of {weapon.Type}"));
                        foreach (WeaponComponent component in weapon.Components) {
                            if (components.TryGetValue(component.Name, out Dictionary<string, PartStyle> shapes) == false || shapes == null) { continue; }
                            report.AddRange(Names(shapes, component.Shapes, $"a shape of {weapon.Type} {component.Name}"));
                            foreach (KeyValuePair<string, PartStyle> shape in shapes.Where(shape => shape.Value?.Items != null)) { CheckItems(report, $"{weapon.Type} {component.Name} {shape.Key}", shape.Value.Items.Keys); }
                        }
                    }
                    return report;
                },
                NeedsPrefabs = true,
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
                Validate = next => {
                    List<string> report = Names(next, builtInGems.Keys, "a gem");
                    foreach (KeyValuePair<string, GemStats> entry in next.Where(entry => entry.Value?.Item != null)) {
                        CheckItems(report, entry.Key, new[] { entry.Value.Item });
                    }
                    return report;
                },
                NeedsPrefabs = true,
            });
            Conversions.Register();
            Jotunn.Managers.PrefabManager.OnPrefabsRegistered += YamlConfigManager.RevalidatePrefabDependent;
        }

        private static IEnumerable<WeaponComponent> Components() => WeaponCatalog.All.SelectMany(weapon => weapon.Components);

        private static PartStyle Find(PartStyles styles, WeaponComponent component, string shape) {
            return styles.TryGetValue(component.Weapon.ToString(), out Dictionary<string, Dictionary<string, PartStyle>> components) && components != null
                && components.TryGetValue(component.Name, out Dictionary<string, PartStyle> shapes) && shapes != null
                && shapes.TryGetValue(shape, out PartStyle style) ? style : null;
        }

        // Says by name what a new weapon type, shape or material still lacks.
        private static void CheckBuiltIn() {
            foreach (WeaponComponent component in Components()) {
                foreach (string shape in component.Shapes.Where(shape => Find(builtInStyles, component, shape) == null)) { Logger.LogError($"Assets/Config/Parts.yml has no {component.Weapon} {component.Name} {shape}."); }
                foreach (PartMaterial material in WeaponCatalog.Materials.Where(material => component.Takes(material) && (builtInMaterials.TryGetValue(material.Name, out MaterialTier tier) == false || tier.Of(component) == null))) {
                    Logger.LogError($"Assets/Config/Materials.yml has no {material} {component.Weapon} {component.Name}.");
                }
            }
        }

        internal static Dictionary<string, T> Merged<T>(Dictionary<string, T> from, Dictionary<string, T> builtIn) where T : class {
            return builtIn.ToDictionary(entry => entry.Key,
                entry => from != null && from.TryGetValue(entry.Key, out T value) && value != null ? value : entry.Value);
        }

        internal static List<string> Names<T>(Dictionary<string, T> entries, IEnumerable<string> known, string what) {
            List<string> report = new List<string>();
            foreach (string name in (entries?.Keys ?? Enumerable.Empty<string>()).Where(name => known.Contains(name) == false)) {
                report.Add($"'{name}' is not {what} and is ignored.{ConfigValidation.SuggestKey(name, known)}");
            }
            return report;
        }

        private static void CheckItems(List<string> report, string owner, IEnumerable<string> items) {
            if (ZNetScene.instance == null || ZNetScene.instance.m_namedPrefabs.Count == 0) { return; }
            foreach (string item in items.Where(item => ZNetScene.instance.GetPrefab(item) == null)) {
                report.Add($"{owner} names item '{item}', which does not exist, so it costs nothing.");
            }
        }

        // The comment block a built-in file starts with is also the header of the copy written to the config folder.
        internal static T BuiltIn<T>(string name, out string header) {
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"ValheimArmoryEvolution.Assets.Config.{name}.yml");
            using StreamReader reader = new StreamReader(stream);
            string text = reader.ReadToEnd().Replace("\r\n", "\n");
            header = string.Join("\n", text.Split('\n').TakeWhile(line => line.StartsWith("#")));
            return YamlFormat.Deserializer.Deserialize<T>(text);
        }
    }
}
