using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // The enums here are saved in items: add at the end, never renumber.
    internal enum WeaponType { Sword, Axe, Mace, Knife, Fist, Spear, Atgeir, Greatsword, Battleaxe, Sledge, Buckler, RoundShield, KiteShield, TowerShield, Shortbow, Longbow, Greatbow,
        LightCrossbow, Crossbow, HeavyCrossbow }

    internal enum Metal { Bronze = 1, Iron, Silver, BlackMetal, Mistlands, Flametal, Gold, Embersteel }

    internal enum Gem {
        None = 0, Ruby, Amber, Silver, DragonTear, Wisp, Bloodstone, Iolite, Jade,
        AncientBlack, AncientGreen, AncientOrange, AncientPurple,
    }

    // One part as chosen at the forge: its style (the number of one of its component's shapes) and its metal.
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

        internal static readonly int[] Parts = { 0, 1, 2, 3 };

        internal readonly ulong Code;

        private WeaponBuild(ulong code) {
            Code = code;
        }

        // The parts in the order of the weapon's components.
        internal WeaponBuild(WeaponType type, PartChoice lead, PartChoice guard, PartChoice grip, PartChoice end, Gem gem) {
            Code = Pack(0, lead) | Pack(1, guard) | Pack(2, grip) | Pack(3, end) | ((ulong)gem << GemShift) | (((ulong)type & 15) << TypeShift) | ((ulong)type >> 4 << TypeHighShift);
        }

        // The plain weapon of a tier: what one without a readable build is.
        internal static WeaponBuild Default(WeaponType type, Metal metal) {
            PartChoice[] plain = WeaponCatalog.Of(type).Components.Select(component => new PartChoice(component.Plain, metal)).ToArray();
            return new WeaponBuild(type, plain[0], plain[1], plain[2], plain[3], Gem.None);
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

        internal WeaponDefinition Definition => WeaponCatalog.Of(Type);
        internal WeaponComponent Component(int part) => Definition.Components[part];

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

        // Items are asked for their build many times a second while a bow is drawn. Null for a text that is none.
        private static readonly Dictionary<string, WeaponBuild?> parsed = new Dictionary<string, WeaponBuild?>();

        internal static bool TryParse(string text, out WeaponBuild build) {
            build = default;
            if (text == null) { return false; }
            if (parsed.TryGetValue(text, out WeaponBuild? known) == false) { parsed[text] = known = Parse(text, out WeaponBuild read) ? read : null; }
            build = known ?? default;
            return known != null;
        }

        private static bool Parse(string text, out WeaponBuild build) {
            build = default;
            return text.StartsWith(Format, StringComparison.Ordinal)
                && ulong.TryParse(text.Substring(Format.Length), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong code)
                && TryFromCode(code, out build);
        }

        // False for a code naming a weapon type, part, metal or gem this version does not have, or a painted weapon.
        internal static bool TryFromCode(ulong code, out WeaponBuild build) {
            build = new WeaponBuild(code);
            if (code >> End != 0 || WeaponCatalog.Has(build.Type) == false || WeaponCatalog.Has(build.Gem) == false) { return false; }
            if (build.Paint != 0 && build.Definition.TakesGem) { return false; }
            foreach (int part in Parts) {
                PartChoice choice = build[part];
                if (choice.Style < 0 || choice.Style >= build.Component(part).Shapes.Count || WeaponCatalog.Has(choice.Metal) == false) {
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
            foreach (int part in Parts) { text += $"{Component(part).Shapes[this[part].Style]}:{this[part].Metal} "; }
            return text + (Paint == 0 ? Gem.ToString() : "paint " + Paint);
        }
    }
}
