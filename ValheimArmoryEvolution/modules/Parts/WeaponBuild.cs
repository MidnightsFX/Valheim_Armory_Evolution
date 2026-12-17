using System;
using System.Globalization;

namespace ValheimArmoryEvolution.modules.Parts {

    // The enums here are saved in items: add at the end, never renumber.
    internal enum WeaponType { Sword, Axe, Mace, Knife, Fist, Spear, Atgeir, Greatsword, Battleaxe, Sledge, Buckler, RoundShield, KiteShield, TowerShield, Shortbow, Longbow, Greatbow,
        LightCrossbow, Crossbow, HeavyCrossbow }

    // Every weapon type has four kinds of parts with the same four jobs, so they stand here in fours, in the order of the types:
    // what does the damage and sets the tier, what blocks, what is held, and what balances it. A shield's face sets its tier and
    // how it blocks, and its rim how long it lasts. A bow's limbs set its tier and how it shoots, its grip holds the gem, its tips
    // how hard the arrow strikes, and its wraps how long it lasts. A crossbow's prod sets its tier and how it shoots, its stock
    // holds the gem and sets how long it lasts, its stirrup how hard the bolt strikes, and its spanner only how it loads.
    internal enum PartKind {
        Blade, Guard, Handle, Pommel, Head, Collar, Haft, Cap, MaceHead, MaceCollar, MaceHaft, MaceCap,
        KnifeBlade, KnifeGuard, KnifeHandle, KnifePommel, FistHead, FistPlate, FistGrip, FistCuff, SpearHead, SpearCollar, SpearShaft, SpearButt,
        AtgeirHead, AtgeirCollar, AtgeirShaft, AtgeirButt, GreatswordBlade, GreatswordGuard, GreatswordGrip, GreatswordPommel,
        BattleaxeHead, BattleaxeCollar, BattleaxeHaft, BattleaxeCap, SledgeHead, SledgeCollar, SledgeHaft, SledgeCap,
        BucklerFace, BucklerBoss, BucklerRim, BucklerEmblem, RoundShieldFace, RoundShieldBoss, RoundShieldRim, RoundShieldEmblem,
        KiteShieldFace, KiteShieldBoss, KiteShieldRim, KiteShieldEmblem, TowerShieldFace, TowerShieldBoss, TowerShieldRim, TowerShieldEmblem,
        ShortbowLimb, ShortbowGrip, ShortbowTip, ShortbowWrap, LongbowLimb, LongbowGrip, LongbowTip, LongbowWrap,
        GreatbowLimb, GreatbowGrip, GreatbowTip, GreatbowWrap,
        LightCrossbowProd, LightCrossbowStock, LightCrossbowStirrup, LightCrossbowSpanner,
        CrossbowProd, CrossbowStock, CrossbowStirrup, CrossbowSpanner,
        HeavyCrossbowProd, HeavyCrossbowStock, HeavyCrossbowStirrup, HeavyCrossbowSpanner,
    }

    internal enum Metal { Bronze = 1, Iron, Silver, BlackMetal, Mistlands, Flametal, Gold, Embersteel }

    internal enum Gem {
        None = 0, Ruby, Amber, Silver, DragonTear, Wisp, Bloodstone, Iolite, Jade,
        AncientBlack, AncientGreen, AncientOrange, AncientPurple,
    }

    // One part as chosen at the forge: its style (an index into PartCatalog's list for its kind) and its metal.
    internal readonly struct PartChoice {
        internal readonly int Style;
        internal readonly Metal Metal;

        internal PartChoice(int style, Metal metal) {
            Style = style;
            Metal = metal;
        }
    }

    // Everything that makes one weapon different from another, packed into a number that is saved in the item and
    // synced to other players: ten bits per part (six for its style plus one, four for its metal), then six for the gem,
    // four for the weapon type and six for a shield's paint. The bows outnumbered four bits, so a type's fifth bit comes last.
    internal readonly struct WeaponBuild : IEquatable<WeaponBuild> {
        internal const string DataKey = "VAE_build";
        private const string Format = "1:";
        private const int PartBits = 10, StyleBits = 6, GemShift = 40, TypeShift = 46, PaintShift = 50, TypeHighShift = 56, End = 57;
        private const int PartCount = 4;

        internal static readonly int[] Parts = { 0, 1, 2, 3 };

        internal readonly ulong Code;

        private WeaponBuild(ulong code) {
            Code = code;
        }

        // The parts in the order of PartKind.
        internal WeaponBuild(WeaponType type, PartChoice lead, PartChoice guard, PartChoice grip, PartChoice end, Gem gem) {
            Code = Pack(0, lead) | Pack(1, guard) | Pack(2, grip) | Pack(3, end) | ((ulong)gem << GemShift) | (((ulong)type & 15) << TypeShift) | ((ulong)type >> 4 << TypeHighShift);
        }

        // The plain weapon of a tier: what one without a readable build is.
        internal static WeaponBuild Default(WeaponType type, Metal metal) {
            PartChoice first = new PartChoice(0, metal);
            return new WeaponBuild(type, new PartChoice(PartCatalog.PlainLead, metal), first, first, first, Gem.None);
        }

        internal WeaponType Type => (WeaponType)(((Code >> TypeShift) & 15) | ((Code >> TypeHighShift) & 1) << 4);
        internal Gem Gem => (Gem)((Code >> GemShift) & 63);
        // 0 for bare, else the number of one of ShieldPaints.
        internal int Paint => (int)((Code >> PaintShift) & 63);

        // The part that names the weapon and sets its tier and how it is swung.
        internal PartChoice Lead => this[0];

        internal PartChoice this[int part] {
            get {
                int bits = (int)(Code >> (part * PartBits)) & ((1 << PartBits) - 1);
                return new PartChoice((bits & ((1 << StyleBits) - 1)) - 1, (Metal)(bits >> StyleBits));
            }
        }

        internal static PartKind Kind(WeaponType type, int part) => (PartKind)((int)type * PartCount + part);
        internal PartKind Kind(int part) => Kind(Type, part);

        internal WeaponBuild With(int part, PartChoice choice) {
            ulong mask = ((1ul << PartBits) - 1) << (part * PartBits);
            return new WeaponBuild((Code & ~mask) | Pack(part, choice));
        }

        internal WeaponBuild With(Gem gem) {
            return new WeaponBuild((Code & ~(63ul << GemShift)) | ((ulong)gem << GemShift));
        }

        internal WeaponBuild Painted(int paint) {
            return new WeaponBuild((Code & ~(63ul << PaintShift)) | ((ulong)paint << PaintShift));
        }

        private static ulong Pack(int part, PartChoice choice) {
            return (ulong)((choice.Style + 1) | ((int)choice.Metal << StyleBits)) << (part * PartBits);
        }

        internal string ToText() => Format + Code.ToString("x", CultureInfo.InvariantCulture);

        internal static bool TryParse(string text, out WeaponBuild build) {
            build = default;
            return text != null && text.StartsWith(Format, StringComparison.Ordinal)
                && ulong.TryParse(text.Substring(Format.Length), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong code)
                && TryFromCode(code, out build);
        }

        // False for a code naming a weapon type, part, metal or gem this version does not have, or a painted weapon.
        internal static bool TryFromCode(ulong code, out WeaponBuild build) {
            build = new WeaponBuild(code);
            if (code >> End != 0 || Enum.IsDefined(typeof(WeaponType), build.Type) == false || Enum.IsDefined(typeof(Gem), build.Gem) == false) { return false; }
            if (build.Paint != 0 && PartCatalog.IsShield(build.Type) == false) { return false; }
            foreach (int part in Parts) {
                PartChoice choice = build[part];
                if (choice.Style < 0 || choice.Style >= PartCatalog.Styles(build.Kind(part)).Count || Enum.IsDefined(typeof(Metal), choice.Metal) == false) {
                    return false;
                }
            }
            return true;
        }

        public bool Equals(WeaponBuild other) => Code == other.Code;
        public override bool Equals(object other) => other is WeaponBuild build && Equals(build);
        public override int GetHashCode() => Code.GetHashCode();
        public static bool operator ==(WeaponBuild a, WeaponBuild b) => a.Code == b.Code;
        public static bool operator !=(WeaponBuild a, WeaponBuild b) => a.Code != b.Code;

        public override string ToString() {
            string text = "";
            foreach (int part in Parts) { text += $"{PartCatalog.Styles(Kind(part))[this[part].Style]}:{this[part].Metal} "; }
            return text + (Paint == 0 ? Gem.ToString() : "paint " + Paint);
        }
    }
}
