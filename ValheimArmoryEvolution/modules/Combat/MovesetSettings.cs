using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ValheimArmoryEvolution.modules.Parts;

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
        public List<Swing> Combo;
        public Swing Secondary;
    }

    public class MovesetFile {
        public Dictionary<string, Moveset> Blades;
        public Dictionary<string, Moveset> Heads;
        public Dictionary<string, Moveset> MaceHeads;
        public Dictionary<string, Moveset> KnifeBlades;
        public Dictionary<string, Moveset> FistHeads;
        public Dictionary<string, Moveset> FistPairs;
        public Dictionary<string, Moveset> SpearHeads;
        public Dictionary<string, Moveset> AtgeirHeads;
        public Dictionary<string, Moveset> GreatswordBlades;
        public Dictionary<string, Moveset> BattleaxeHeads;
        public Dictionary<string, Moveset> SledgeHeads;
        public Dictionary<string, Moveset> Pairs;
        public Dictionary<string, PairWeight> Weights;

        internal Dictionary<string, Moveset> Of(WeaponType type) => type switch {
            WeaponType.Sword => Blades,
            WeaponType.Axe => Heads,
            WeaponType.Mace => MaceHeads,
            WeaponType.Knife => KnifeBlades,
            WeaponType.Fist => FistHeads,
            WeaponType.Spear => SpearHeads,
            WeaponType.Atgeir => AtgeirHeads,
            WeaponType.Greatsword => GreatswordBlades,
            WeaponType.Battleaxe => BattleaxeHeads,
            _ => SledgeHeads,
        };
    }

    // Movesets.yaml
    internal static class MovesetSettings {
        private static MovesetFile settings;

        // Null where the character keeps the game's own attacks.
        internal static Moveset Of(Humanoid character) {
            if (DualWield.HoldsFists(character) && WeaponItems.TryGetBuild(character.m_rightItem, out WeaponBuild fist)) { return settings.FistPairs[ShapeOf(fist)]; }
            if (DualWield.Holds(character)) {
                PairWeight right = Weight(character.m_rightItem), left = Weight(character.m_leftItem);
                return settings.Pairs[(right > left ? right : left).ToString()];
            }
            return WeaponItems.TryGetBuild(character.m_rightItem, out WeaponBuild build) ? settings.Of(build.Type)[ShapeOf(build)] : null;
        }

        private static string ShapeOf(WeaponBuild build) => PartCatalog.Styles(build.Kind(0))[build.Lead.Style];

        private static PairWeight Weight(ItemDrop.ItemData weapon) {
            if (WeaponItems.TryGetBuild(weapon, out WeaponBuild build) && settings.Weights.TryGetValue(ShapeOf(build), out PairWeight shape)) { return shape; }
            if (weapon.m_dropPrefab != null && settings.Weights.TryGetValue(weapon.m_dropPrefab.name, out PairWeight own)) { return own; }
            return settings.Weights.TryGetValue(weapon.m_shared.m_skillType.ToString(), out PairWeight kind) ? kind : PairWeight.Balanced;
        }

        internal static void Register() {
            MovesetFile builtIn = WeaponSettings.BuiltIn<MovesetFile>("Movesets", out string header);
            YamlConfigManager.Register(new YamlConfigFile<MovesetFile>("Movesets.yaml") {
                Header = header,
                Defaults = () => builtIn,
                Apply = parsed => settings = new MovesetFile {
                    Blades = Complete(parsed.Blades, builtIn.Blades),
                    Heads = Complete(parsed.Heads, builtIn.Heads),
                    MaceHeads = Complete(parsed.MaceHeads, builtIn.MaceHeads),
                    KnifeBlades = Complete(parsed.KnifeBlades, builtIn.KnifeBlades),
                    FistHeads = Complete(parsed.FistHeads, builtIn.FistHeads),
                    FistPairs = Complete(parsed.FistPairs, builtIn.FistPairs),
                    SpearHeads = Complete(parsed.SpearHeads, builtIn.SpearHeads),
                    AtgeirHeads = Complete(parsed.AtgeirHeads, builtIn.AtgeirHeads),
                    GreatswordBlades = Complete(parsed.GreatswordBlades, builtIn.GreatswordBlades),
                    BattleaxeHeads = Complete(parsed.BattleaxeHeads, builtIn.BattleaxeHeads),
                    SledgeHeads = Complete(parsed.SledgeHeads, builtIn.SledgeHeads),
                    Pairs = Complete(parsed.Pairs, builtIn.Pairs),
                    Weights = parsed.Weights ?? builtIn.Weights,
                },
                Validate = (next, _) => {
                    ValidationReport report = Check(next.Pairs, builtIn.Pairs);
                    report.Absorb(Check(next.FistPairs, builtIn.FistPairs));
                    foreach (WeaponType type in PartCatalog.Weapons) { report.Absorb(Check(next.Of(type), builtIn.Of(type))); }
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
