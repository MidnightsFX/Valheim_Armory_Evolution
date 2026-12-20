using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // The enums here are saved in items: add at the end, never renumber.
    internal enum WeaponType { Sword, Axe, Mace, Knife, Fist, Spear, Atgeir, Greatsword, Battleaxe, Sledge, Buckler, RoundShield, KiteShield, TowerShield, Shortbow, Longbow, Greatbow,
        LightCrossbow, Crossbow, HeavyCrossbow }

    internal enum PartMaterial { Bronze = 1, Iron, Silver, BlackMetal, Mistlands, Flametal, Gold, Embersteel,
        Wood, Bone, Corewood, Finewood, AncientBark, TarredWood, YggdrasilWood, Ashwood, Timberwood, SerpentScale,
        DeerHide, BearHide, TrollHide, RedJute, Linen, BlueJute, MorgenSinew, MooseSinew,
        WitheredBone, UndeadBjornRibcage, CharredBone, Chitin, Carapace }

    // A component says which of these its parts come in. The rare bones are those only a bow is made of.
    [Flags] internal enum MaterialKind { Metal = 1, Wood = 2, Bone = 4, Scale = 8, Leather = 16, Shell = 32, RareBone = 64 }

    internal enum Gem {
        None = 0, Ruby, Amber, Silver, DragonTear, Wisp, Bloodstone, Iolite, Jade,
        AncientBlack, AncientGreen, AncientOrange, AncientPurple,
    }

    // One part as chosen at the forge: its style (the number of one of its component's shapes) and a material for each of
    // the slots that shape has, with no material in the others.
    internal readonly struct PartChoice : IEquatable<PartChoice> {
        internal const int Slots = 3;

        internal readonly int Style;
        // Of the first slot, which the part's numbers come from.
        internal readonly PartMaterial Material;
        private readonly PartMaterial second, third;

        internal PartChoice(int style, PartMaterial material, PartMaterial second = default, PartMaterial third = default) {
            Style = style;
            Material = material;
            this.second = second;
            this.third = third;
        }

        internal PartChoice(int style, IReadOnlyList<PartMaterial> materials) : this(style, materials[0], materials.Count > 1 ? materials[1] : default, materials.Count > 2 ? materials[2] : default) { }

        internal PartMaterial this[int slot] => slot == 0 ? Material : slot == 1 ? second : third;

        internal PartChoice With(int slot, PartMaterial material) {
            return new PartChoice(Style, slot == 0 ? material : Material, slot == 1 ? material : second, slot == 2 ? material : third);
        }

        // Those of the slots it has, in their order.
        internal IEnumerable<PartMaterial> Materials {
            get {
                for (int slot = 0; slot < Slots && this[slot] != default; slot++) { yield return this[slot]; }
            }
        }

        public bool Equals(PartChoice other) => Style == other.Style && Material == other.Material && second == other.second && third == other.third;
        public override bool Equals(object other) => other is PartChoice choice && Equals(choice);
        public override int GetHashCode() => Style | ((int)Material << 6) | ((int)second << 11) | ((int)third << 16);
        public static bool operator ==(PartChoice a, PartChoice b) => a.Equals(b);
        public static bool operator !=(PartChoice a, PartChoice b) => a.Equals(b) == false;
    }

    // Everything that makes one weapon different from another, packed into two numbers that are saved in the item as a text
    // and synced to other players: 21 bits per part (six for its style plus one, five for each of its three materials), then
    // six for the gem, five for the weapon type and six for a shield's paint.
    internal readonly struct WeaponBuild : IEquatable<WeaponBuild> {
        internal const string DataKey = "VAE_build";
        private const string Format = "3:";
        // The highest number a material can have and still be saved.
        internal const int MostMaterials = (1 << MaterialBits) - 1;
        private const int StyleBits = 6, MaterialBits = 5, PartBits = StyleBits + PartChoice.Slots * MaterialBits;
        // The first three parts fill one number. The last starts the other, before the gem, the type and the paint.
        private const int Packed = 3, GemShift = PartBits, TypeShift = GemShift + 6, PaintShift = TypeShift + 5, End = PaintShift + 6;
        private const int PartsDigits = 16;

        internal static readonly int[] Parts = { 0, 1, 2, 3 };

        private readonly ulong parts, rest;

        private WeaponBuild(ulong parts, ulong rest) {
            this.parts = parts;
            this.rest = rest;
        }

        // The parts in the order of the weapon's components.
        internal WeaponBuild(WeaponType type, PartChoice lead, PartChoice guard, PartChoice grip, PartChoice end, Gem gem) {
            IReadOnlyList<WeaponComponent> components = WeaponCatalog.Of(type).Components;
            parts = Pack(Whole(components[0], lead, lead.Material)) | (Pack(Whole(components[1], guard, lead.Material)) << PartBits) | (Pack(Whole(components[2], grip, lead.Material)) << (2 * PartBits));
            rest = Pack(Whole(components[3], end, lead.Material)) | ((ulong)gem << GemShift) | ((ulong)type << TypeShift);
        }

        // A part given with fewer materials than its shape is made of has the others of what is found beside the leading part's.
        private static PartChoice Whole(WeaponComponent component, PartChoice choice, PartMaterial lead) {
            IReadOnlyList<MaterialSlot> slots = component.SlotsOf(choice.Style);
            for (int slot = 1; slot < slots.Count; slot++) {
                if (choice[slot] == default) { choice = choice.With(slot, WeaponCatalog.Beside(lead, slots[slot].Kinds)); }
            }
            return choice;
        }

        // The plain weapon of a tier: what one without a readable build is. What cannot be of the material is of what is
        // found beside it.
        internal static WeaponBuild Default(WeaponType type, PartMaterial material) {
            PartChoice[] plain = WeaponCatalog.Of(type).Components.Select(component => component.Beside(component.Plain, material)).ToArray();
            return new WeaponBuild(type, plain[0], plain[1], plain[2], plain[3], Gem.None);
        }

        internal WeaponType Type => (WeaponType)((rest >> TypeShift) & 31);
        internal Gem Gem => (Gem)((rest >> GemShift) & 63);
        // 0 for bare, else the number of one of ShieldPaints.
        internal int Paint => (int)((rest >> PaintShift) & 63);

        // The part that names the weapon and sets its tier and how it is swung.
        internal PartChoice Lead => this[0];

        internal PartChoice this[int part] {
            get {
                int bits = (int)((part < Packed ? parts >> (part * PartBits) : rest) & ((1ul << PartBits) - 1));
                return new PartChoice((bits & ((1 << StyleBits) - 1)) - 1, Material(bits, 0), Material(bits, 1), Material(bits, 2));
            }
        }

        private static PartMaterial Material(int bits, int slot) => (PartMaterial)((bits >> (StyleBits + slot * MaterialBits)) & ((1 << MaterialBits) - 1));

        internal WeaponDefinition Definition => WeaponCatalog.Of(Type);
        internal WeaponComponent Component(int part) => Definition.Components[part];

        internal WeaponBuild With(int part, PartChoice choice) {
            choice = Whole(Component(part), choice, part == 0 ? choice.Material : Lead.Material);
            ulong mask = (1ul << PartBits) - 1;
            if (part >= Packed) { return new WeaponBuild(parts, (rest & ~mask) | Pack(choice)); }
            return new WeaponBuild((parts & ~(mask << (part * PartBits))) | (Pack(choice) << (part * PartBits)), rest);
        }

        internal WeaponBuild With(Gem gem) {
            return new WeaponBuild(parts, (rest & ~(63ul << GemShift)) | ((ulong)gem << GemShift));
        }

        internal WeaponBuild Painted(int paint) {
            return new WeaponBuild(parts, (rest & ~(63ul << PaintShift)) | ((ulong)paint << PaintShift));
        }

        private static ulong Pack(PartChoice choice) {
            ulong bits = (ulong)(choice.Style + 1);
            for (int slot = 0; slot < PartChoice.Slots; slot++) { bits |= (ulong)choice[slot] << (StyleBits + slot * MaterialBits); }
            return bits;
        }

        internal string ToText() => Format + rest.ToString("x", CultureInfo.InvariantCulture) + parts.ToString("x" + PartsDigits, CultureInfo.InvariantCulture);

        // Items are asked for their build many times a second while a bow is drawn. Null for a text that is none.
        private static readonly Dictionary<string, WeaponBuild?> parsed = new Dictionary<string, WeaponBuild?>();

        internal static bool TryParse(string text, out WeaponBuild build) {
            build = default;
            if (string.IsNullOrEmpty(text)) { return false; }
            if (parsed.TryGetValue(text, out WeaponBuild? known) == false) { parsed[text] = known = Parse(text, out WeaponBuild read) ? read : null; }
            build = known ?? default;
            return known != null;
        }

        private static bool Parse(string text, out WeaponBuild build) {
            build = default;
            int split = text.Length - PartsDigits;
            if (text.StartsWith(Format, StringComparison.Ordinal) == false || split <= Format.Length
                || ulong.TryParse(text.Substring(Format.Length, split - Format.Length), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong rest) == false
                || ulong.TryParse(text.Substring(split), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong parts) == false) {
                return false;
            }
            build = new WeaponBuild(parts, rest);
            return build.IsSound;
        }

        // False for one naming a weapon type, part, material or gem this version does not have, a part with a material its
        // shape has no slot for or does not come in, or a painted weapon.
        internal bool IsSound {
            get {
                if (rest >> End != 0 || parts >> (Packed * PartBits) != 0 || WeaponCatalog.Has(Type) == false || WeaponCatalog.Has(Gem) == false) { return false; }
                if (Paint != 0 && Definition.TakesGem) { return false; }
                foreach (int part in Parts) {
                    PartChoice choice = this[part];
                    WeaponComponent component = Component(part);
                    if (choice.Style < 0 || choice.Style >= component.Shapes.Count) { return false; }
                    IReadOnlyList<MaterialSlot> slots = component.SlotsOf(choice.Style);
                    for (int slot = 0; slot < PartChoice.Slots; slot++) {
                        if (slot >= slots.Count ? choice[slot] != default : WeaponCatalog.Has(choice[slot]) == false || slots[slot].Takes(choice[slot]) == false) { return false; }
                    }
                }
                return true;
            }
        }

        public bool Equals(WeaponBuild other) => parts == other.parts && rest == other.rest;
        public override bool Equals(object other) => other is WeaponBuild build && Equals(build);
        public override int GetHashCode() => parts.GetHashCode() ^ (rest.GetHashCode() * 397);
        public static bool operator ==(WeaponBuild a, WeaponBuild b) => a.Equals(b);
        public static bool operator !=(WeaponBuild a, WeaponBuild b) => a.Equals(b) == false;

        public override string ToString() {
            string text = "";
            foreach (int part in Parts) { text += $"{Component(part).Shapes[this[part].Style]}:{string.Join("+", this[part].Materials)} "; }
            return text + (Paint == 0 ? Gem.ToString() : "paint " + Paint);
        }
    }
}
