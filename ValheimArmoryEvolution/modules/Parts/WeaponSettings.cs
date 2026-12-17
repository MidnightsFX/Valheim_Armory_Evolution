using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ValheimArmoryEvolution.modules.Parts {

    public class Damages {
        public float Slash, Pierce, Blunt, Chop, Fire, Frost, Lightning, Poison, Spirit;

        internal HitData.DamageTypes ToGame(float factor = 1f) => new HitData.DamageTypes {
            m_slash = Slash * factor, m_pierce = Pierce * factor, m_blunt = Blunt * factor, m_chop = Chop * factor,
            m_fire = Fire * factor, m_frost = Frost * factor, m_lightning = Lightning * factor,
            m_poison = Poison * factor, m_spirit = Spirit * factor,
        };
    }

    public class PartCost {
        public int Amount;
        public int PerLevel;
    }

    // What a part gets from its metal, by the job it does in the weapon.
    public abstract class PartMetal {
        public Dictionary<string, PartCost> Cost;
    }

    public class LeadMetal : PartMetal {
        public Damages Damage;
        public Damages DamagePerLevel;
        public float Stamina;
        public float SecondaryStamina;
        public int ToolTier;
    }

    public class GuardMetal : PartMetal {
        public float Block;
        public float BlockPerLevel;
        public float Deflection;
        public float DeflectionPerLevel;
        public float Parry;
    }

    public class GripMetal : PartMetal {
        public float StaminaFactor;
        public float Durability;
        public float DurabilityPerLevel;
    }

    public class EndMetal : PartMetal {
        public float Knockback;
        public float Backstab;
    }

    // A shield's face sets how it blocks and how heavy it is, and its rim how long it lasts. Its boss and emblem only cost.
    public class FaceMetal : PartMetal {
        public float Block;
        public float BlockPerLevel;
        public float Deflection;
        public float DeflectionPerLevel;
        public float Parry;
        public float Weight;
    }

    public class RimMetal : PartMetal {
        public float Durability;
        public float DurabilityPerLevel;
    }

    public class FittingMetal : PartMetal { }

    // A bow's limbs set how it shoots and how its holder moves while drawing it: DrawnWalk and DrawnRun are parts of walking
    // and running speed, and a DrawnRun of 0 cannot run while drawing, as with the game's bows.
    public class LimbMetal : PartMetal {
        public Damages Damage;
        public Damages DamagePerLevel;
        public float DrawTime;
        [DefaultValue(0.2f)] public float SkilledDraw = 0.2f;
        public float DrawStamina;
        public float ArrowSpeed;
        [DefaultValue(1f)] public float DrawnWalk = 1f;
        public float DrawnRun;
    }

    // Spread: how far an arrow may stray, in degrees, when fully drawn.
    public class BowGripMetal : PartMetal {
        [DefaultValue(1f)] public float StaminaFactor = 1f;
        public float Spread;
    }

    // A crossbow's prod sets how it shoots and how its holder moves while loading it: ReloadWalk and ReloadRun are parts of
    // walking and running speed, and a ReloadRun of 0 cannot run while loading, as with the game's crossbows. SkilledReload is
    // the share of the reload time left at full skill.
    public class ProdMetal : PartMetal {
        public Damages Damage;
        public Damages DamagePerLevel;
        public float ReloadTime;
        [DefaultValue(0.5f)] public float SkilledReload = 0.5f;
        public float ReloadStamina;
        public float BoltSpeed;
        public float Spread;
        [DefaultValue(1f)] public float ReloadWalk = 1f;
        public float ReloadRun;
    }

    public class MetalTier {
        public string Station;
        public int StationLevel;
        public LeadMetal Blade;
        public GuardMetal Guard;
        public GripMetal Handle;
        public EndMetal Pommel;
        public LeadMetal Head;
        public GuardMetal Collar;
        public GripMetal Haft;
        public EndMetal Cap;
        public LeadMetal MaceHead;
        public GuardMetal MaceCollar;
        public GripMetal MaceHaft;
        public EndMetal MaceCap;
        public LeadMetal KnifeBlade;
        public GuardMetal KnifeGuard;
        public GripMetal KnifeHandle;
        public EndMetal KnifePommel;
        public LeadMetal FistHead;
        public GuardMetal FistPlate;
        public GripMetal FistGrip;
        public EndMetal FistCuff;
        public LeadMetal SpearHead;
        public GuardMetal SpearCollar;
        public GripMetal SpearShaft;
        public EndMetal SpearButt;
        public LeadMetal AtgeirHead;
        public GuardMetal AtgeirCollar;
        public GripMetal AtgeirShaft;
        public EndMetal AtgeirButt;
        public LeadMetal GreatswordBlade;
        public GuardMetal GreatswordGuard;
        public GripMetal GreatswordGrip;
        public EndMetal GreatswordPommel;
        public LeadMetal BattleaxeHead;
        public GuardMetal BattleaxeCollar;
        public GripMetal BattleaxeHaft;
        public EndMetal BattleaxeCap;
        public LeadMetal SledgeHead;
        public GuardMetal SledgeCollar;
        public GripMetal SledgeHaft;
        public EndMetal SledgeCap;
        public FaceMetal BucklerFace;
        public FittingMetal BucklerBoss;
        public RimMetal BucklerRim;
        public FittingMetal BucklerEmblem;
        public FaceMetal RoundShieldFace;
        public FittingMetal RoundShieldBoss;
        public RimMetal RoundShieldRim;
        public FittingMetal RoundShieldEmblem;
        public FaceMetal KiteShieldFace;
        public FittingMetal KiteShieldBoss;
        public RimMetal KiteShieldRim;
        public FittingMetal KiteShieldEmblem;
        public FaceMetal TowerShieldFace;
        public FittingMetal TowerShieldBoss;
        public RimMetal TowerShieldRim;
        public FittingMetal TowerShieldEmblem;
        public LimbMetal ShortbowLimb;
        public BowGripMetal ShortbowGrip;
        public EndMetal ShortbowTip;
        public RimMetal ShortbowWrap;
        public LimbMetal LongbowLimb;
        public BowGripMetal LongbowGrip;
        public EndMetal LongbowTip;
        public RimMetal LongbowWrap;
        public LimbMetal GreatbowLimb;
        public BowGripMetal GreatbowGrip;
        public EndMetal GreatbowTip;
        public RimMetal GreatbowWrap;
        public ProdMetal LightCrossbowProd;
        public RimMetal LightCrossbowStock;
        public EndMetal LightCrossbowStirrup;
        public FittingMetal LightCrossbowSpanner;
        public ProdMetal CrossbowProd;
        public RimMetal CrossbowStock;
        public EndMetal CrossbowStirrup;
        public FittingMetal CrossbowSpanner;
        public ProdMetal HeavyCrossbowProd;
        public RimMetal HeavyCrossbowStock;
        public EndMetal HeavyCrossbowStirrup;
        public FittingMetal HeavyCrossbowSpanner;

        private static readonly FieldInfo[] parts = PartCatalog.Kinds.Select(kind => typeof(MetalTier).GetField(kind.ToString())).ToArray();

        internal PartMetal Of(PartKind kind) => (PartMetal)parts[(int)kind].GetValue(this);

        internal void FillFrom(MetalTier builtIn) {
            Station ??= builtIn.Station;
            foreach (FieldInfo part in parts.Where(part => part.GetValue(this) == null)) { part.SetValue(this, part.GetValue(builtIn)); }
        }
    }

    // What a part's shape does, on top of what its metal gives. Everything multiplies except Slash, Pierce and Blunt, which
    // part of those three damages together is of that kind, and Range, MoveSpeed and Weight, which are added up.
    public class PartStyle {
        [DefaultValue(1f)] public float Damage = 1f;
        [DefaultValue(1f)] public float Chop = 1f;
        [DefaultValue(1f)] public float Stamina = 1f;
        [DefaultValue(1f)] public float Block = 1f;
        [DefaultValue(1f)] public float Deflection = 1f;
        [DefaultValue(1f)] public float Parry = 1f;
        [DefaultValue(1f)] public float Knockback = 1f;
        [DefaultValue(1f)] public float Backstab = 1f;
        [DefaultValue(1f)] public float Durability = 1f;
        [DefaultValue(1f)] public float Throw = 1f;
        [DefaultValue(1f)] public float ThrowSpeed = 1f;
        [DefaultValue(1f)] public float DrawTime = 1f;
        [DefaultValue(1f)] public float ArrowSpeed = 1f;
        [DefaultValue(1f)] public float ReloadTime = 1f;
        [DefaultValue(1f)] public float BoltSpeed = 1f;
        public float Slash;
        public float Pierce;
        public float Blunt;
        public float Range;
        public float MoveSpeed;
        public float Weight;
        // Degrees an arrow or bolt may stray.
        public float Spread;
    }

    public class PartStyles {
        public Dictionary<string, PartStyle> Blades;
        public Dictionary<string, PartStyle> Guards;
        public Dictionary<string, PartStyle> Handles;
        public Dictionary<string, PartStyle> Pommels;
        public Dictionary<string, PartStyle> Heads;
        public Dictionary<string, PartStyle> Collars;
        public Dictionary<string, PartStyle> Hafts;
        public Dictionary<string, PartStyle> Caps;
        public Dictionary<string, PartStyle> MaceHeads;
        public Dictionary<string, PartStyle> MaceCollars;
        public Dictionary<string, PartStyle> MaceHafts;
        public Dictionary<string, PartStyle> MaceCaps;
        public Dictionary<string, PartStyle> KnifeBlades;
        public Dictionary<string, PartStyle> KnifeGuards;
        public Dictionary<string, PartStyle> KnifeHandles;
        public Dictionary<string, PartStyle> KnifePommels;
        public Dictionary<string, PartStyle> FistHeads;
        public Dictionary<string, PartStyle> FistPlates;
        public Dictionary<string, PartStyle> FistGrips;
        public Dictionary<string, PartStyle> FistCuffs;
        public Dictionary<string, PartStyle> SpearHeads;
        public Dictionary<string, PartStyle> SpearCollars;
        public Dictionary<string, PartStyle> SpearShafts;
        public Dictionary<string, PartStyle> SpearButts;
        public Dictionary<string, PartStyle> AtgeirHeads;
        public Dictionary<string, PartStyle> AtgeirCollars;
        public Dictionary<string, PartStyle> AtgeirShafts;
        public Dictionary<string, PartStyle> AtgeirButts;
        public Dictionary<string, PartStyle> GreatswordBlades;
        public Dictionary<string, PartStyle> GreatswordGuards;
        public Dictionary<string, PartStyle> GreatswordGrips;
        public Dictionary<string, PartStyle> GreatswordPommels;
        public Dictionary<string, PartStyle> BattleaxeHeads;
        public Dictionary<string, PartStyle> BattleaxeCollars;
        public Dictionary<string, PartStyle> BattleaxeHafts;
        public Dictionary<string, PartStyle> BattleaxeCaps;
        public Dictionary<string, PartStyle> SledgeHeads;
        public Dictionary<string, PartStyle> SledgeCollars;
        public Dictionary<string, PartStyle> SledgeHafts;
        public Dictionary<string, PartStyle> SledgeCaps;
        public Dictionary<string, PartStyle> BucklerFaces;
        public Dictionary<string, PartStyle> BucklerBosses;
        public Dictionary<string, PartStyle> BucklerRims;
        public Dictionary<string, PartStyle> BucklerEmblems;
        public Dictionary<string, PartStyle> RoundShieldFaces;
        public Dictionary<string, PartStyle> RoundShieldBosses;
        public Dictionary<string, PartStyle> RoundShieldRims;
        public Dictionary<string, PartStyle> RoundShieldEmblems;
        public Dictionary<string, PartStyle> KiteShieldFaces;
        public Dictionary<string, PartStyle> KiteShieldBosses;
        public Dictionary<string, PartStyle> KiteShieldRims;
        public Dictionary<string, PartStyle> KiteShieldEmblems;
        public Dictionary<string, PartStyle> TowerShieldFaces;
        public Dictionary<string, PartStyle> TowerShieldBosses;
        public Dictionary<string, PartStyle> TowerShieldRims;
        public Dictionary<string, PartStyle> TowerShieldEmblems;
        public Dictionary<string, PartStyle> ShortbowLimbs;
        public Dictionary<string, PartStyle> ShortbowGrips;
        public Dictionary<string, PartStyle> ShortbowTips;
        public Dictionary<string, PartStyle> ShortbowWraps;
        public Dictionary<string, PartStyle> LongbowLimbs;
        public Dictionary<string, PartStyle> LongbowGrips;
        public Dictionary<string, PartStyle> LongbowTips;
        public Dictionary<string, PartStyle> LongbowWraps;
        public Dictionary<string, PartStyle> GreatbowLimbs;
        public Dictionary<string, PartStyle> GreatbowGrips;
        public Dictionary<string, PartStyle> GreatbowTips;
        public Dictionary<string, PartStyle> GreatbowWraps;
        public Dictionary<string, PartStyle> LightCrossbowProds;
        public Dictionary<string, PartStyle> LightCrossbowStocks;
        public Dictionary<string, PartStyle> LightCrossbowStirrups;
        public Dictionary<string, PartStyle> LightCrossbowSpanners;
        public Dictionary<string, PartStyle> CrossbowProds;
        public Dictionary<string, PartStyle> CrossbowStocks;
        public Dictionary<string, PartStyle> CrossbowStirrups;
        public Dictionary<string, PartStyle> CrossbowSpanners;
        public Dictionary<string, PartStyle> HeavyCrossbowProds;
        public Dictionary<string, PartStyle> HeavyCrossbowStocks;
        public Dictionary<string, PartStyle> HeavyCrossbowStirrups;
        public Dictionary<string, PartStyle> HeavyCrossbowSpanners;

        private static readonly FieldInfo[] kinds = PartCatalog.Kinds.Select(kind => typeof(PartStyles).GetField(kind + (kind.ToString().EndsWith("s") ? "es" : "s"))).ToArray();

        internal Dictionary<string, PartStyle> Of(PartKind kind) => (Dictionary<string, PartStyle>)kinds[(int)kind].GetValue(this);

        internal static PartStyles Merged(PartStyles parsed, PartStyles builtIn) {
            PartStyles merged = new PartStyles();
            foreach (PartKind kind in PartCatalog.Kinds) { kinds[(int)kind].SetValue(merged, WeaponSettings.Merged(parsed.Of(kind), builtIn.Of(kind))); }
            return merged;
        }
    }

    public class GemStats {
        public string Item;
        public Damages Damage;
        [DefaultValue(1f)] public float Stamina = 1f;
        public float DamagePerMissingHealth;
        public float SparkChance;
        public float NatureChance;
        public GlowStats Glow;
        public DarkMistStats DarkMist;
        public SiphonStats Siphon;
        public SunderStats Sunder;
        public GravityMarkStats GravityMark;
    }

    public class GlowStats {
        public float MistRange;
        public float LightRange;
    }

    public class DarkMistStats {
        public float Duration;
        public float Weakens;
        public float OnBosses;
    }

    public class SiphonStats {
        public float Duration;
        public float Interval;
        public float Health;
        public float Stamina;
        public int MostEnemies;
        public float KillStamina;
    }

    public class SunderStats {
        public float Duration;
        public float PerStack;
        public int MostStacks;
    }

    public class GravityMarkStats {
        public float Duration;
        public float Interval;
        public float PullRange;
        public float PullStrength;
        public int MostPulled;
        public bool PullsBosses;
        public float BlastRange;
        public float BlastDamage;
        public float BlastDamagePerLevel;
        public bool AffectsTamed;
    }

    // Parts.yaml, Metals.yaml and Gems.yaml: read once at startup from the copies built into the mod, then replaced by
    // the server's. An entry missing from a file keeps its built-in values.
    internal static class WeaponSettings {
        private static Dictionary<string, MetalTier> metals;
        private static PartStyles styles;
        private static Dictionary<string, GemStats> gems;

        internal static event Action Changed;

        internal static MetalTier Tier(Metal metal) => metals[metal.ToString()];
        internal static PartMetal Metal(WeaponBuild build, int part) => Tier(build[part].Metal).Of(build.Kind(part));
        internal static PartStyle Style(WeaponBuild build, int part) => styles.Of(build.Kind(part))[PartCatalog.Styles(build.Kind(part))[build[part].Style]];
        // Null for no gem.
        internal static GemStats Stats(Gem gem) => gem == Gem.None ? null : gems[gem.ToString()];

        internal static void Register() {
            Dictionary<string, MetalTier> builtInMetals = BuiltIn<Dictionary<string, MetalTier>>("Metals", out string metalsHeader);
            PartStyles builtInStyles = BuiltIn<PartStyles>("Parts", out string partsHeader);
            Dictionary<string, GemStats> builtInGems = BuiltIn<Dictionary<string, GemStats>>("Gems", out string gemsHeader);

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
                        foreach (PartKind kind in PartCatalog.Kinds) {
                            if (entry.Value.Of(kind)?.Cost is Dictionary<string, PartCost> cost) { CheckItems(report, $"{entry.Key} {kind}", cost.Keys); }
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
                    styles = PartStyles.Merged(parsed, builtInStyles);
                    Changed?.Invoke();
                },
                Validate = (next, _) => {
                    ValidationReport report = new ValidationReport();
                    foreach (PartKind kind in PartCatalog.Kinds) {
                        report.Absorb(Names(next.Of(kind), PartCatalog.Styles(kind), $"a {kind.ToString().ToLowerInvariant()}"));
                    }
                    return report;
                },
            });
            YamlConfigManager.Register(new YamlConfigFile<Dictionary<string, GemStats>>("Gems.yaml") {
                Header = gemsHeader,
                Defaults = () => builtInGems,
                Apply = parsed => {
                    gems = Merged(parsed, builtInGems);
                    foreach (string name in gems.Keys.ToList()) {
                        GemStats gem = gems[name], builtIn = builtInGems[name];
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
