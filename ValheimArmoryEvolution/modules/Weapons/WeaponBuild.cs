using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // The names in the enums here are saved in items: never change one.
    public enum WeaponType { Sword, Axe, Mace, Knife, Fist, Spear, Atgeir, Greatsword, Battleaxe, Sledge, Buckler, RoundShield, KiteShield, TowerShield, Shortbow, Longbow, Greatbow,
        LightCrossbow, Crossbow, HeavyCrossbow }

    internal enum Gem {
        None = 0, Ruby, Amber, Silver, DragonTear, Wisp, Bloodstone, Iolite, Jade,
        AncientBlack, AncientGreen, AncientOrange, AncientPurple, Thunderstone, Frostfire, Thunderblood, Earthspirit,
    }

    // One part as chosen at the forge: its style (the number of one of its component's shapes) and a material for each of
    // the slots that shape has, with no material in the others.
    internal readonly struct PartChoice : IEquatable<PartChoice> {
        internal const int Slots = 3;

        internal readonly int Style;
        // Of the first slot, which the part's numbers come from.
        internal readonly PartMaterial Material;
        private readonly PartMaterial second, third;

        internal PartChoice(int style, PartMaterial material, PartMaterial second = null, PartMaterial third = null) {
            Style = style;
            Material = material;
            this.second = second;
            this.third = third;
        }

        internal PartChoice(int style, IReadOnlyList<PartMaterial> materials) : this(style, materials[0], materials.Count > 1 ? materials[1] : null, materials.Count > 2 ? materials[2] : null) { }

        internal PartMaterial this[int slot] => slot == 0 ? Material : slot == 1 ? second : third;

        internal PartChoice With(int slot, PartMaterial material) {
            return new PartChoice(Style, slot == 0 ? material : Material, slot == 1 ? material : second, slot == 2 ? material : third);
        }

        // Those of the slots it has, in their order.
        internal IEnumerable<PartMaterial> Materials {
            get {
                for (int slot = 0; slot < Slots && this[slot] != null; slot++) { yield return this[slot]; }
            }
        }

        public bool Equals(PartChoice other) => Style == other.Style && Material == other.Material && second == other.second && third == other.third;
        public override bool Equals(object other) => other is PartChoice choice && Equals(choice);
        public override int GetHashCode() => Style | ((Material?.Number ?? 0) << 6) | ((second?.Number ?? 0) << 14) | ((third?.Number ?? 0) << 22);
        public static bool operator ==(PartChoice a, PartChoice b) => a.Equals(b);
        public static bool operator !=(PartChoice a, PartChoice b) => a.Equals(b) == false;
    }

    // Everything that makes one weapon different from another, packed into a few numbers: this is a key many times a second.
    // Saved in the item as a text and synced to other players.
    internal readonly struct WeaponBuild : IEquatable<WeaponBuild> {
        internal const string DataKey = "VAE_build";
        internal static readonly int[] Parts = { 0, 1, 2, 3 };

        // 16 bits each for a part's style plus one and for its three materials.
        private const int Bits = 16;
        private readonly ulong lead, guard, grip, end;
        private readonly byte type, gem, paint;

        private WeaponBuild(ulong lead, ulong guard, ulong grip, ulong end, byte type, byte gem, byte paint) {
            (this.lead, this.guard, this.grip, this.end) = (lead, guard, grip, end);
            (this.type, this.gem, this.paint) = (type, gem, paint);
        }

        // The parts in the order of the weapon's components.
        internal WeaponBuild(WeaponType type, PartChoice lead, PartChoice guard, PartChoice grip, PartChoice end, Gem gem) {
            IReadOnlyList<WeaponComponent> components = WeaponCatalog.Of(type).Components;
            this.lead = Pack(Whole(components[0], lead, lead.Material));
            this.guard = Pack(Whole(components[1], guard, lead.Material));
            this.grip = Pack(Whole(components[2], grip, lead.Material));
            this.end = Pack(Whole(components[3], end, lead.Material));
            (this.type, this.gem, paint) = ((byte)type, (byte)gem, 0);
        }

        // A part given with fewer materials than its shape is made of has the others of what is found beside the leading part's.
        private static PartChoice Whole(WeaponComponent component, PartChoice choice, PartMaterial lead) {
            IReadOnlyList<MaterialSlot> slots = component.SlotsOf(choice.Style);
            for (int slot = 1; slot < slots.Count; slot++) {
                if (choice[slot] == null) { choice = choice.With(slot, slots[slot].Beside(lead)); }
            }
            return choice;
        }

        // The plain weapon of a tier: what one without a readable build is. What cannot be of the material is of what is
        // found beside it.
        internal static WeaponBuild Default(WeaponType type, PartMaterial material) {
            PartChoice[] plain = WeaponCatalog.Of(type).Components.Select(component => component.Beside(component.PlainIn(material), material)).ToArray();
            return new WeaponBuild(type, plain[0], plain[1], plain[2], plain[3], Gem.None);
        }

        internal WeaponType Type => (WeaponType)type;
        internal Gem Gem => (Gem)gem;
        // 0 for bare, else the number of one of ShieldPaints.
        internal int Paint => paint;

        // The part that names the weapon and sets its tier and how it is swung.
        internal PartChoice Lead => Unpack(lead);

        internal PartChoice this[int part] => Unpack(part == 0 ? lead : part == 1 ? guard : part == 2 ? grip : end);

        internal WeaponDefinition Definition => WeaponCatalog.Of(Type);
        internal WeaponComponent Component(int part) => Definition.Components[part];

        internal WeaponBuild With(int part, PartChoice choice) {
            ulong packed = Pack(Whole(Component(part), choice, part == 0 ? choice.Material : Lead.Material));
            return new WeaponBuild(part == 0 ? packed : lead, part == 1 ? packed : guard, part == 2 ? packed : grip, part == 3 ? packed : end, type, gem, paint);
        }

        internal WeaponBuild With(Gem gem) => new WeaponBuild(lead, guard, grip, end, type, (byte)gem, paint);
        internal WeaponBuild Painted(int paint) => new WeaponBuild(lead, guard, grip, end, type, gem, (byte)paint);

        private static ulong Pack(PartChoice choice) {
            ulong bits = (ulong)(choice.Style + 1);
            for (int slot = 0; slot < PartChoice.Slots; slot++) { bits |= (ulong)(choice[slot]?.Number ?? 0) << ((slot + 1) * Bits); }
            return bits;
        }

        private static PartChoice Unpack(ulong bits) {
            return new PartChoice((ushort)bits - 1, PartMaterial.Numbered((ushort)(bits >> Bits)), PartMaterial.Numbered((ushort)(bits >> (2 * Bits))), PartMaterial.Numbered((ushort)(bits >> (3 * Bits))));
        }

        internal string ToText() => BuildText.Write(this);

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
            if (BuildText.TryRead(text, out WeaponType type, out Gem gem, out byte paint, out PartChoice[] parts) == false) { return false; }
            build = new WeaponBuild(Pack(parts[0]), Pack(parts[1]), Pack(parts[2]), Pack(parts[3]), (byte)type, (byte)gem, paint);
            return build.IsSound;
        }

        // False for one naming a weapon type, part, material or gem this version does not have, a part with a material its
        // shape has no slot for or does not come in, or a painted weapon.
        internal bool IsSound {
            get {
                if (WeaponCatalog.Has(Type) == false || WeaponCatalog.Has(Gem) == false || (Paint != 0 && Definition.TakesGem)) { return false; }
                foreach (int part in Parts) {
                    PartChoice choice = this[part];
                    WeaponComponent component = Component(part);
                    if (choice.Style < 0 || choice.Style >= component.Shapes.Count) { return false; }
                    IReadOnlyList<MaterialSlot> slots = component.SlotsOf(choice.Style);
                    for (int slot = 0; slot < PartChoice.Slots; slot++) {
                        if (slot >= slots.Count ? choice[slot] != null : choice[slot] == null || slots[slot].Takes(choice[slot]) == false) { return false; }
                    }
                }
                return true;
            }
        }

        public bool Equals(WeaponBuild other) {
            return lead == other.lead && guard == other.guard && grip == other.grip && end == other.end && type == other.type && gem == other.gem && paint == other.paint;
        }
        public override bool Equals(object other) => other is WeaponBuild build && Equals(build);
        public override int GetHashCode() => ((((lead.GetHashCode() * 397) ^ guard.GetHashCode()) * 397 ^ grip.GetHashCode()) * 397 ^ end.GetHashCode()) * 397 ^ (type | gem << 8 | paint << 16);
        public static bool operator ==(WeaponBuild a, WeaponBuild b) => a.Equals(b);
        public static bool operator !=(WeaponBuild a, WeaponBuild b) => a.Equals(b) == false;

        public override string ToString() {
            string text = "";
            foreach (int part in Parts) { text += $"{Component(part).Shapes[this[part].Style]}:{string.Join("+", this[part].Materials)} "; }
            return text + (Paint == 0 ? Gem.ToString() : "paint " + Paint);
        }
    }
}
