using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    internal class Swing {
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
        public string Then;
        public float Shatter;
        [DefaultValue(1)] public int Strikes = 1;
    }

    internal class Moveset {
        // For a weapon's own moveset: how heavy it counts beside one in the other hand.
        public PairWeight? Weight;
        public List<Swing> Combo;
        public Swing Secondary;
    }

    internal class MovesetFile {
        // By weapon type and the shape of its leading part.
        public Dictionary<string, Dictionary<string, Moveset>> Weapons;
        public Dictionary<string, Moveset> FistPairs;
        public Dictionary<string, Moveset> Pairs;
        public Dictionary<string, PairWeight> Weights;
    }

    internal static class MovesetSettings {
        private static MovesetFile settings;
        // What the mod comes with, and what other mods added to it.
        private static MovesetFile builtIn;
        private static string header;

        // Null where the character keeps the game's own attacks.
        internal static Moveset Of(Humanoid character) {
            if (DualWield.HoldsFists(character) && WeaponItems.TryGetBuild(character.m_rightItem, out WeaponBuild fist)) { return settings.FistPairs[fist.Component(0).Shapes[fist.Lead.Style]]; }
            if (DualWield.Holds(character)) {
                PairWeight right = Weight(character.m_rightItem), left = Weight(DualWield.OffHandOf(character));
                return settings.Pairs[(right > left ? right : left).ToString()];
            }
            // Two weapons that only another mod puts in the hands are swung its way.
            if (character.m_leftItem?.m_shared.m_itemType is ItemDrop.ItemData.ItemType.OneHandedWeapon or ItemDrop.ItemData.ItemType.TwoHandedWeapon) { return null; }
            return WeaponItems.TryGetBuild(character.m_rightItem, out WeaponBuild build) ? Of(build) : null;
        }

        internal static Moveset Of(WeaponBuild build) => build.Definition is MeleeWeapon ? settings.Weapons[build.Type.ToString()][build.Component(0).Shapes[build.Lead.Style]] : null;

        private static PairWeight Weight(ItemDrop.ItemData weapon) {
            if (WeaponItems.TryGetBuild(weapon, out WeaponBuild build) && Of(build)?.Weight is PairWeight shape) { return shape; }
            if (weapon.m_dropPrefab != null && settings.Weights.TryGetValue(weapon.m_dropPrefab.name, out PairWeight own)) { return own; }
            return settings.Weights.TryGetValue(weapon.m_shared.m_skillType.ToString(), out PairWeight kind) ? kind : PairWeight.Balanced;
        }

        internal static void Load() {
            builtIn = WeaponSettings.BuiltIn<MovesetFile>("Movesets", out header);
            foreach (WeaponComponent lead in WeaponCatalog.All.Where(weapon => weapon is MeleeWeapon).Select(weapon => weapon.Components[0])) {
                builtIn.Weapons.TryGetValue(lead.Weapon.ToString(), out Dictionary<string, Moveset> shapes);
                foreach (string shape in lead.Shapes.Where(shape => shapes?.ContainsKey(shape) != true)) { Logger.LogError($"Assets/Config/Movesets.yml has no {lead.Weapon} {shape}."); }
            }
        }

        // Of another mod's shape, as a weapon and, for a fist weapon, as a pair: what they leave out is as the plain shape has it.
        internal static void Add(WeaponComponent lead, string shape, Moveset moves, Moveset pair) {
            Dictionary<string, Moveset> shapes = builtIn.Weapons[lead.Weapon.ToString()];
            string plain = lead.Shapes[lead.Plain];
            shapes.Add(shape, Whole(moves, shapes[plain]));
            if (lead.Weapon == WeaponType.Fist) { builtIn.FistPairs.Add(shape, Whole(pair, builtIn.FistPairs[plain])); }
        }

        // pair: a fist weapon on each hand.
        internal static Moveset BuiltIn(WeaponComponent lead, int shape, bool pair) => (pair ? builtIn.FistPairs : builtIn.Weapons[lead.Weapon.ToString()])[lead.Shapes[shape]];

        internal static void Register() {
            YamlConfigManager.Register(new YamlConfigFile<MovesetFile>("Movesets.yaml") {
                Header = header,
                Defaults = () => builtIn,
                Apply = parsed => settings = new MovesetFile {
                    Weapons = builtIn.Weapons.ToDictionary(weapon => weapon.Key, weapon => Complete(parsed.Weapons != null && parsed.Weapons.TryGetValue(weapon.Key, out Dictionary<string, Moveset> shapes) ? shapes : null, weapon.Value)),
                    FistPairs = Complete(parsed.FistPairs, builtIn.FistPairs),
                    Pairs = Complete(parsed.Pairs, builtIn.Pairs),
                    Weights = parsed.Weights ?? builtIn.Weights,
                },
                Validate = next => {
                    List<string> report = Check(next.Pairs, builtIn.Pairs);
                    report.AddRange(Check(next.FistPairs, builtIn.FistPairs));
                    report.AddRange(WeaponSettings.Names(next.Weapons, builtIn.Weapons.Keys, "a weapon with movesets"));
                    foreach (KeyValuePair<string, Dictionary<string, Moveset>> weapon in builtIn.Weapons) {
                        if (next.Weapons != null && next.Weapons.TryGetValue(weapon.Key, out Dictionary<string, Moveset> shapes)) { report.AddRange(Check(shapes, weapon.Value)); }
                    }
                    return report;
                },
            });
        }

        // The file's movesets, with what is missing or unusable filled in from the built-in ones.
        private static Dictionary<string, Moveset> Complete(Dictionary<string, Moveset> movesets, Dictionary<string, Moveset> builtIn) {
            Dictionary<string, Moveset> complete = WeaponSettings.Merged(movesets, builtIn);
            foreach (string name in builtIn.Keys) {
                complete[name] = Whole(complete[name], builtIn[name]);
            }
            return complete;
        }

        private static Moveset Whole(Moveset moves, Moveset from) {
            List<Swing> combo = moves?.Combo?.Where(IsUsable).ToList();
            return new Moveset {
                Weight = moves?.Weight ?? from.Weight,
                Combo = combo?.Count > 0 ? combo : from.Combo,
                Secondary = IsUsable(moves?.Secondary) ? moves.Secondary : from.Secondary,
            };
        }

        internal const float MinSpeed = 0.1f;
        internal static bool IsUsable(Swing swing) => string.IsNullOrEmpty(swing?.Animation) == false && swing.Speed >= MinSpeed;

        private static List<string> Check(Dictionary<string, Moveset> movesets, Dictionary<string, Moveset> builtIn) {
            List<string> report = WeaponSettings.Names(movesets, builtIn.Keys, "a moveset");
            foreach (KeyValuePair<string, Moveset> entry in movesets ?? new Dictionary<string, Moveset>()) {
                if (entry.Value == null) { continue; }
                if (entry.Value.Combo?.All(IsUsable) == false || (entry.Value.Secondary != null && IsUsable(entry.Value.Secondary) == false)) {
                    report.Add($"A swing of {entry.Key} has no animation, or a speed below {MinSpeed}, and is left out.");
                }
            }
            return report;
        }
    }
}
