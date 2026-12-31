using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // The names are saved in items: never change one.
    internal enum Gem {
        None = 0, Ruby, Amber, Silver, DragonTear, Wisp, Bloodstone, Iolite, Jade,
        AncientBlack, AncientGreen, AncientOrange, AncientPurple, Thunderstone, Frostfire, Thunderblood, Earthspirit,
    }

    // One part as chosen at the forge: its style (the number of one of its component's shapes) and a material for each of
    // the slots that shape has, with no material in the others.
    internal readonly struct PartChoice : IEquatable<PartChoice> {
        internal const int Slots = 4;

        internal readonly int Style;
        // Of the first slot, which the part's numbers come from.
        internal readonly PartMaterial Material;
        private readonly PartMaterial second, third, fourth;

        internal PartChoice(int style, PartMaterial material, PartMaterial second = null, PartMaterial third = null, PartMaterial fourth = null) {
            Style = style;
            Material = material;
            this.second = second;
            this.third = third;
            this.fourth = fourth;
        }

        internal PartChoice(int style, IReadOnlyList<PartMaterial> materials)
            : this(style, materials[0], materials.ElementAtOrDefault(1), materials.ElementAtOrDefault(2), materials.ElementAtOrDefault(3)) { }

        internal PartMaterial this[int slot] => slot == 0 ? Material : slot == 1 ? second : slot == 2 ? third : fourth;

        internal PartChoice With(int slot, PartMaterial material) {
            return new PartChoice(Style, slot == 0 ? material : Material, slot == 1 ? material : second, slot == 2 ? material : third, slot == 3 ? material : fourth);
        }

        // Those of the slots it has, in their order.
        internal IEnumerable<PartMaterial> Materials {
            get {
                for (int slot = 0; slot < Slots && this[slot] != null; slot++) { yield return this[slot]; }
            }
        }

        public bool Equals(PartChoice other) => Style == other.Style && Material == other.Material && second == other.second && third == other.third && fourth == other.fourth;
        public override bool Equals(object other) => other is PartChoice choice && Equals(choice);
        public override int GetHashCode() => Style | ((Material?.Number ?? 0) << 6) | ((second?.Number ?? 0) << 14) | ((third?.Number ?? 0) << 22) ^ ((fourth?.Number ?? 0) << 18);
        public static bool operator ==(PartChoice a, PartChoice b) => a.Equals(b);
        public static bool operator !=(PartChoice a, PartChoice b) => a.Equals(b) == false;
    }

    // Everything that makes one weapon different from another, packed into a few numbers: this is a key many times a second.
    // Saved in the item as a text and synced to other players.
    internal readonly struct WeaponBuild : IEquatable<WeaponBuild> {
        internal const string DataKey = "VAE_build";
        internal const int MostParts = 4;
        // By how many parts a weapon has.
        private static readonly int[][] counted = Enumerable.Range(0, MostParts + 1).Select(count => Enumerable.Range(0, count).ToArray()).ToArray();

        // 12 bits each for a part's style plus one and for its four materials. 0 for a part this type of weapon does not have.
        private const int Bits = 12;
        private readonly ulong lead, guard, grip, end;
        private readonly byte type, gem, paint;
        private readonly bool dual;

        private WeaponBuild(ulong lead, ulong guard, ulong grip, ulong end, byte type, byte gem, byte paint, bool dual) {
            (this.lead, this.guard, this.grip, this.end) = (lead, guard, grip, end);
            (this.type, this.gem, this.paint, this.dual) = (type, gem, paint, dual);
        }

        private WeaponBuild(ulong[] parts, WeaponType type, Gem gem, byte paint, bool dual)
            : this(parts[0], parts.ElementAtOrDefault(1), parts.ElementAtOrDefault(2), parts.ElementAtOrDefault(3), (byte)type, (byte)gem, paint, dual) { }

        // The parts in the order of the weapon's components.
        internal WeaponBuild(WeaponType type, PartChoice[] parts, Gem gem)
            : this(parts.Select((part, i) => Pack(Whole(WeaponCatalog.Of(type).Components[i], part, parts[0].Material))).ToArray(), type, gem, 0, false) { }

        // A part whose first material was changed for one that leaves a slot out loses what was in that.
        private static PartChoice Whole(WeaponComponent component, PartChoice choice, PartMaterial lead) {
            for (int slot = component.SlotsOf(choice).Count; slot < PartChoice.Slots; slot++) { choice = choice.With(slot, null); }
            return Filled(component, choice, lead);
        }

        // A part given with fewer materials than it is made of, or saved when its shape was of fewer, has the others of what is
        // found beside the leading part's.
        private static PartChoice Filled(WeaponComponent component, PartChoice choice, PartMaterial lead) {
            IReadOnlyList<MaterialSlot> slots = component.SlotsOf(choice);
            for (int slot = 1; slot < slots.Count; slot++) {
                if (choice[slot] == null) { choice = choice.With(slot, slots[slot].Beside(lead)); }
            }
            return choice;
        }

        // The plain weapon of a tier: what one without a readable build is. What cannot be of the material is of what is
        // found beside it.
        internal static WeaponBuild Default(WeaponType type, PartMaterial material) {
            return new WeaponBuild(type, WeaponCatalog.Of(type).Components.Select(component => component.Beside(component.PlainIn(material), material)).ToArray(), Gem.None);
        }

        internal WeaponType Type => (WeaponType)type;
        internal Gem Gem => (Gem)gem;
        // 0 for bare, else the number of one of ShieldPaints.
        internal int Paint => paint;
        // Two of this weapon made as one item, which fills both hands.
        internal bool Dual => dual;
        internal int Count => dual ? 2 : 1;
        internal WeaponKind Kind => new WeaponKind(Type, dual);

        // The numbers of its parts.
        internal int[] Parts => counted[Definition.Components.Count];

        // The part that names the weapon and sets its tier and how it is swung.
        internal PartChoice Lead => Unpack(lead);

        internal PartChoice this[int part] => Unpack(part == 0 ? lead : part == 1 ? guard : part == 2 ? grip : end);

        internal WeaponDefinition Definition => WeaponCatalog.Of(Type);
        internal WeaponComponent Component(int part) => Definition.Components[part];

        internal WeaponBuild With(int part, PartChoice choice) {
            ulong packed = Pack(Whole(Component(part), choice, part == 0 ? choice.Material : Lead.Material));
            return new WeaponBuild(part == 0 ? packed : lead, part == 1 ? packed : guard, part == 2 ? packed : grip, part == 3 ? packed : end, type, gem, paint, dual);
        }

        internal WeaponBuild With(Gem gem) => new WeaponBuild(lead, guard, grip, end, type, (byte)gem, paint, dual);
        internal WeaponBuild Painted(int paint) => new WeaponBuild(lead, guard, grip, end, type, gem, (byte)paint, dual);
        internal WeaponBuild Paired(bool dual) => new WeaponBuild(lead, guard, grip, end, type, gem, paint, dual);

        private static ulong Pack(PartChoice choice) {
            ulong bits = (ulong)(choice.Style + 1);
            for (int slot = 0; slot < PartChoice.Slots; slot++) { bits |= (ulong)(choice[slot]?.Number ?? 0) << ((slot + 1) * Bits); }
            return bits;
        }

        private static PartChoice Unpack(ulong bits) {
            int At(int place) => (int)(bits >> (place * Bits)) & ((1 << Bits) - 1);
            return new PartChoice(At(0) - 1, PartMaterial.Numbered(At(1)), PartMaterial.Numbered(At(2)), PartMaterial.Numbered(At(3)), PartMaterial.Numbered(At(4)));
        }

        internal string ToText() => BuildText.Write(this);

        // Items are asked for their build many times a second while a bow is drawn. Null for a text that is none.
        private static readonly Dictionary<string, WeaponBuild?> parsed = new Dictionary<string, WeaponBuild?>();

        internal static bool TryParse(string text, out WeaponBuild build) {
            build = default;
            if (string.IsNullOrEmpty(text)) { return false; }
            if (parsed.TryGetValue(text, out WeaponBuild? known) == false) {
                parsed[text] = known = Parse(text, out WeaponBuild read) ? read : null;
                if (known == null) { Logger.LogWarning($"The weapon {text} is of parts this game does not have, from another version of this mod or from a mod that is missing. Others stand in for them."); }
            }
            build = known ?? default;
            return known != null;
        }

        private static readonly Dictionary<(string, WeaponBuild), WeaponBuild> mended = new Dictionary<(string, WeaponBuild), WeaponBuild>();

        // For a text that is none, of an item whose plain weapon this is.
        internal static WeaponBuild Mend(string text, WeaponBuild plain) {
            if (mended.TryGetValue((text, plain), out WeaponBuild build)) { return build; }
            return mended[(text, plain)] = BuildText.Mend(text, plain);
        }

        private static bool Parse(string text, out WeaponBuild build) {
            build = default;
            if (BuildText.TryRead(text, out WeaponType type, out Gem gem, out byte paint, out bool dual, out PartChoice[] parts) == false) { return false; }
            IReadOnlyList<WeaponComponent> components = WeaponCatalog.Of(type).Components;
            build = new WeaponBuild(parts.Select((part, i) => Pack(Filled(components[i], part, parts[0].Material))).ToArray(), type, gem, paint, dual);
            return build.IsSound;
        }

        // False for one naming a weapon type, part, material or gem this version does not have, a part with a material its
        // shape has no slot for or does not come in, a painted weapon, or a pair of what is not made as one.
        internal bool IsSound {
            get {
                if (WeaponCatalog.Has(Type) == false || WeaponCatalog.Has(Gem) == false || (Paint != 0 && Definition.TakesPaint == false) || (Dual && Definition.ComesDual == false)) { return false; }
                foreach (int part in Parts) {
                    PartChoice choice = this[part];
                    WeaponComponent component = Component(part);
                    if (choice.Style < 0 || choice.Style >= component.Shapes.Count) { return false; }
                    IReadOnlyList<MaterialSlot> slots = component.SlotsOf(choice);
                    for (int slot = 0; slot < PartChoice.Slots; slot++) {
                        if (slot >= slots.Count ? choice[slot] != null : choice[slot] == null || slots[slot].Takes(choice[slot]) == false) { return false; }
                    }
                }
                return true;
            }
        }

        public bool Equals(WeaponBuild other) {
            return lead == other.lead && guard == other.guard && grip == other.grip && end == other.end && type == other.type && gem == other.gem && paint == other.paint && dual == other.dual;
        }
        public override bool Equals(object other) => other is WeaponBuild build && Equals(build);
        public override int GetHashCode() => ((((lead.GetHashCode() * 397) ^ guard.GetHashCode()) * 397 ^ grip.GetHashCode()) * 397 ^ end.GetHashCode()) * 397 ^ (type | gem << 8 | paint << 16 | Count << 24);
        public static bool operator ==(WeaponBuild a, WeaponBuild b) => a.Equals(b);
        public static bool operator !=(WeaponBuild a, WeaponBuild b) => a.Equals(b) == false;
    }
}
