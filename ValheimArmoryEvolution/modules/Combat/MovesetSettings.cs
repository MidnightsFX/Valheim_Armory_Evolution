using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // Which weapon lands a swing made with one in each hand. The last two are for animations that hit twice.
    public enum Hands { Main, Off, Both, MainThenOff, OffThenMain }

    public enum PairWeight { Quick, Light, Balanced, Heavy }

    public class Swing {
        public string Animation;
        public Hands Hands;
        [DefaultValue(1f)] public float Speed = 1f;
        [DefaultValue(1f)] public float Damage = 1f;
        [DefaultValue(1f)] public float Stamina = 1f;
        [DefaultValue(1f)] public float Stagger = 1f;
        [DefaultValue(1f)] public float Knockback = 1f;
        public float Range;
        public float Angle;
        public float Radius;
        public bool? Overhead;
        public float NextAfter;
    }

    public class Moveset {
        // For a weapon's own moveset: how heavy it counts beside one in the other hand.
        public PairWeight? Weight;
        public List<Swing> Combo;
        public Swing Secondary;
    }

    public class MovesetFile {
        // By weapon type and the shape of its leading part.
        public Dictionary<string, Dictionary<string, Moveset>> Weapons;
        public Dictionary<string, Moveset> FistPairs;
        public Dictionary<string, Moveset> Pairs;
        public Dictionary<string, PairWeight> Weights;
    }

    // Movesets.yaml
    internal static class MovesetSettings {
        private static MovesetFile settings;

        // Null where the character keeps the game's own attacks.
        internal static Moveset Of(Humanoid character) {
            if (DualWield.HoldsFists(character) && WeaponItems.TryGetBuild(character.m_rightItem, out WeaponBuild fist)) { return settings.FistPairs[fist.Component(0).Shapes[fist.Lead.Style]]; }
            if (DualWield.Holds(character)) {
                PairWeight right = Weight(character.m_rightItem), left = Weight(character.m_leftItem);
                return settings.Pairs[(right > left ? right : left).ToString()];
            }
            return WeaponItems.TryGetBuild(character.m_rightItem, out WeaponBuild build) ? Of(build) : null;
        }

        private static Moveset Of(WeaponBuild build) => settings.Weapons[build.Type.ToString()][build.Component(0).Shapes[build.Lead.Style]];

        private static PairWeight Weight(ItemDrop.ItemData weapon) {
            if (WeaponItems.TryGetBuild(weapon, out WeaponBuild build) && Of(build).Weight is PairWeight shape) { return shape; }
            if (weapon.m_dropPrefab != null && settings.Weights.TryGetValue(weapon.m_dropPrefab.name, out PairWeight own)) { return own; }
            return settings.Weights.TryGetValue(weapon.m_shared.m_skillType.ToString(), out PairWeight kind) ? kind : PairWeight.Balanced;
        }

        internal static void Register() {
            MovesetFile builtIn = WeaponSettings.BuiltIn<MovesetFile>("Movesets", out string header);
            foreach (WeaponComponent lead in WeaponCatalog.All.Where(weapon => weapon is MeleeWeapon).Select(weapon => weapon.Components[0])) {
                builtIn.Weapons.TryGetValue(lead.Weapon.ToString(), out Dictionary<string, Moveset> shapes);
                foreach (string shape in lead.Shapes.Where(shape => shapes?.ContainsKey(shape) != true)) { Logger.LogError($"Assets/Config/Movesets.yml has no {lead.Weapon} {shape}."); }
            }
            YamlConfigManager.Register(new YamlConfigFile<MovesetFile>("Movesets.yaml") {
                Header = header,
                Defaults = () => builtIn,
                Apply = parsed => settings = new MovesetFile {
                    Weapons = builtIn.Weapons.ToDictionary(weapon => weapon.Key, weapon => Complete(parsed.Weapons != null && parsed.Weapons.TryGetValue(weapon.Key, out Dictionary<string, Moveset> shapes) ? shapes : null, weapon.Value)),
                    FistPairs = Complete(parsed.FistPairs, builtIn.FistPairs),
                    Pairs = Complete(parsed.Pairs, builtIn.Pairs),
                    Weights = parsed.Weights ?? builtIn.Weights,
                },
                Validate = (next, _) => {
                    ValidationReport report = Check(next.Pairs, builtIn.Pairs);
                    report.Absorb(Check(next.FistPairs, builtIn.FistPairs));
                    report.Absorb(WeaponSettings.Names(next.Weapons, builtIn.Weapons.Keys, "a weapon with movesets"));
                    foreach (KeyValuePair<string, Dictionary<string, Moveset>> weapon in builtIn.Weapons) {
                        if (next.Weapons != null && next.Weapons.TryGetValue(weapon.Key, out Dictionary<string, Moveset> shapes)) { report.Absorb(Check(shapes, weapon.Value)); }
                    }
                    return report;
                },
            });
        }

        // The file's movesets, with what is missing or unusable filled in from the built-in ones.
        private static Dictionary<string, Moveset> Complete(Dictionary<string, Moveset> movesets, Dictionary<string, Moveset> builtIn) {
            Dictionary<string, Moveset> complete = WeaponSettings.Merged(movesets, builtIn);
            foreach (string name in builtIn.Keys) {
                List<Swing> combo = complete[name].Combo?.Where(IsUsable).ToList();
                complete[name] = new Moveset {
                    Weight = complete[name].Weight ?? builtIn[name].Weight,
                    Combo = combo?.Count > 0 ? combo : builtIn[name].Combo,
                    Secondary = IsUsable(complete[name].Secondary) ? complete[name].Secondary : builtIn[name].Secondary,
                };
            }
            return complete;
        }

        private static bool IsUsable(Swing swing) => string.IsNullOrEmpty(swing?.Animation) == false && swing.Speed >= 0.1f;

        private static ValidationReport Check(Dictionary<string, Moveset> movesets, Dictionary<string, Moveset> builtIn) {
            ValidationReport report = WeaponSettings.Names(movesets, builtIn.Keys, "a moveset");
            foreach (KeyValuePair<string, Moveset> entry in movesets ?? new Dictionary<string, Moveset>()) {
                if (entry.Value == null) { continue; }
                if (entry.Value.Combo?.All(IsUsable) == false || (entry.Value.Secondary != null && IsUsable(entry.Value.Secondary) == false)) {
                    report.Warn($"A swing of {entry.Key} has no animation, or a speed below 0.1, and is left out.");
                }
            }
            return report;
        }
    }
}
