using System.Collections.Generic;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // An entry of Conversions.yaml, which says what these are.
    internal class Conversion {
        public string Build;
        public string Like;
        public string Gem;
        public List<string> Paints;
        public Dictionary<string, string> Counts;
    }

    // What the game's own weapons become when a station turns them into forged ones.
    internal static class Conversions {
        private static Dictionary<string, Conversion> designs = new Dictionary<string, Conversion>();
        private static Dictionary<string, Conversion> builtIn;
        private static string header;

        internal static IEnumerable<string> Weapons => designs.Keys;

        internal static void Load() => builtIn = designs = WeaponSettings.BuiltIn<Dictionary<string, Conversion>>("Conversions", out header);

        internal static void Register() {
            YamlConfigManager.Register(new YamlConfigFile<Dictionary<string, Conversion>>("Conversions.yaml") {
                Header = header,
                Defaults = () => builtIn,
                Apply = parsed => {
                    designs = parsed;
                    WeaponSettings.Reapply();
                },
                Validate = next => next.Keys.Where(weapon => TryGet(next, weapon, 0, out _) == false).Select(weapon => $"{weapon} has no build that can be made, so it cannot be converted.").ToList(),
                NeedsPrefabs = true,
            });
        }

        // For another mod, before the settings files are read.
        internal static void Add(string prefab, Conversion design) => builtIn[prefab] = design;

        internal static bool Has(string prefab) => designs.ContainsKey(prefab);

        // Null for a weapon without a design of its own.
        internal static Conversion Of(string prefab) => designs.TryGetValue(prefab, out Conversion design) ? design : null;

        // False for what is already forged, too.
        internal static bool TryGet(ItemDrop.ItemData item, out WeaponBuild build) {
            build = default;
            return item?.m_dropPrefab != null && ValConfig.ConvertWeapons.Value && WeaponItems.IsOurs(item.m_dropPrefab) == false && TryGet(designs, item.m_dropPrefab.name, item.m_variant, out build);
        }

        private static bool TryGet(Dictionary<string, Conversion> from, string weapon, int pattern, out WeaponBuild build) {
            build = default;
            if (from.TryGetValue(weapon, out Conversion design) == false || design == null) { return false; }
            string text = design.Build;
            if (text == null && (design.Like == null || from.TryGetValue(design.Like, out Conversion like) == false || (text = like?.Build) == null)) { return false; }
            if (WeaponBuild.TryParse(text, out build) == false) { return false; }
            if (design.Gem != null) {
                if (System.Enum.TryParse(design.Gem, out Gem gem) == false || WeaponCatalog.Has(gem) == false) { return false; }
                build = build.With(gem);
            }
            if (pattern > 0 && build.Definition.TakesPaint) { build = build.Painted(Visuals.ShieldPaints.Numbered(design.Paints?.ElementAtOrDefault(pattern - 1))); }
            return true;
        }
    }
}
