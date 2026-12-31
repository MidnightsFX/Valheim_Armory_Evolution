using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // One of the materials a shape is made of: what it is called at the forge and in the settings files, and the kinds of
    // material it takes.
    internal readonly struct MaterialSlot {
        // A shape of one material has this one alone.
        internal const string Whole = "Material";

        internal readonly string Name;
        internal readonly MaterialKind Kinds;
        // As a PartMaterial's.
        internal readonly string NameToken;
        // Null where only the mod's own materials of those kinds go in it. Set once another mod has added to the component.
        private readonly PartMaterial[] taken;
        // A part whose first material is of these kinds has no such slot. Only a shape's last slot may have any.
        internal readonly MaterialKind Without;

        internal MaterialSlot(string name, MaterialKind kinds, string text = null, PartMaterial[] taken = null, MaterialKind without = 0) {
            Name = name;
            Kinds = kinds;
            NameToken = text ?? $"$vae_slot_{name}".ToLowerInvariant();
            this.taken = taken;
            Without = without;
        }

        internal MaterialSlot Taking(PartMaterial[] materials) => new MaterialSlot(Name, Kinds, NameToken, materials, Without);

        private const MaterialKind AnyBone = MaterialKind.Bone | MaterialKind.RareBone;
        // Their names are keys in Materials.yaml and the ends of their texts' names.
        internal static readonly MaterialSlot Wrap = new MaterialSlot("Wrap", MaterialKind.Leather), Binding = new MaterialSlot("Binding", MaterialKind.Leather),
            Timber = new MaterialSlot("Wood", MaterialKind.Wood), Fittings = new MaterialSlot("Fittings", MaterialKind.Metal),
            Metal = new MaterialSlot(Whole, MaterialKind.Metal, "$vae_slot_metal"), Bone = new MaterialSlot(Whole, AnyBone, "$vae_slot_bone"),
            Bones = new MaterialSlot("Bone", AnyBone), Horn = new MaterialSlot("Horn", AnyBone), Shell = new MaterialSlot("Shell", MaterialKind.Shell),
            Scale = new MaterialSlot("Scale", MaterialKind.Scale),
            // A shield's face, and the board behind it with its handle, which a face of wood has of its own wood.
            Face = new MaterialSlot(Whole, MaterialKind.Metal | MaterialKind.Wood | MaterialKind.Scale, "$vae_slot_face"),
            Backing = new MaterialSlot("Backing", MaterialKind.Wood, without: MaterialKind.Wood),
            // The roots over a face, which are drawn on the sheet of the shape's metal.
            Roots = new MaterialSlot("Roots", MaterialKind.Wood),
            // What a crossbow's spanner is held and pulled by.
            Handle = new MaterialSlot("Handle", MaterialKind.Wood), Cord = new MaterialSlot("Cord", MaterialKind.Leather),
            // The works of a fist weapon: what drives them, and where more of it goes in.
            Mechanism = new MaterialSlot("Mechanism", MaterialKind.Metal), Gears = new MaterialSlot("Gears", MaterialKind.Metal),
            Lames = new MaterialSlot("Lames", MaterialKind.Metal), Chain = new MaterialSlot("Chain", MaterialKind.Metal),
            Essence = new MaterialSlot("Essence", MaterialKind.Essence);

        internal bool Takes(PartMaterial material) => taken == null ? IsFor(material) : taken.Contains(material);
        // Whether the mod itself makes it of that.
        internal bool IsFor(PartMaterial material) => material.IsOwn && (Kinds & material.Kind) != 0;

        // The material itself where it takes it, else what is found beside it.
        internal PartMaterial Beside(PartMaterial material) {
            if (Takes(material)) { return material; }
            PartMaterial beside = Kinds == 0 ? null : material.Like.Beside(Kinds);
            return beside != null && Takes(beside) ? beside : WeaponCatalog.Materials.First(Takes);
        }

        // What a material counts as in it: one named for a slot of other kinds stands in for the first of those.
        internal MaterialKind KindOf(PartMaterial material) {
            MaterialKind kinds = Kinds;
            if (kinds == 0) { return material.Kind != 0 ? material.Kind : material.Like.Kind; }
            return (kinds & material.Kind) != 0 ? kinds & material.Kind : WeaponCatalog.Kinds.First(kind => (kinds & kind) != 0);
        }
    }

    // One of the kinds of parts a weapon type is made of, such as the blade of a sword, and the shapes it comes in.
    internal abstract class WeaponComponent {
        // "Blade", as in the settings files.
        internal readonly string Name;
        // Another mod's come after the mod's own.
        internal IReadOnlyList<string> Shapes => shapes;
        private readonly List<string> shapes;
        private readonly int ownShapes;
        // The shape of the plain weapon of a tier.
        internal readonly int Plain;
        // What its material gives it: one of the classes in PartStats.cs.
        internal readonly Type StatsType;
        // What a shape is made of: one material of these kinds, unless Only or Of says otherwise for it.
        private readonly MaterialSlot[] whole;
        protected readonly Dictionary<int, MaterialSlot[]> made = new Dictionary<int, MaterialSlot[]>();
        // The materials another mod named for a slot of a shape, whatever their kind.
        private readonly HashSet<(int Shape, int Slot, PartMaterial Material)> named = new HashSet<(int, int, PartMaterial)>();
        // The shape another mod's is outlined like, whose fitted parts sit on it.
        private readonly Dictionary<int, string> fits = new Dictionary<int, string>();
        // What another mod's is called.
        private readonly Dictionary<int, string> texts = new Dictionary<int, string>();
        // The shapes that took the place of ones the mod no longer has, by the name of those.
        protected readonly Dictionary<string, int> Replaced = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        // Set for a part big enough to be drawn on a texture layout of its own, and for a kind whose models are drawn on another.
        internal string Sheet;
        internal readonly Dictionary<MaterialKind, string> KindSheets = new Dictionary<MaterialKind, string>();
        // The metal of shapes that are drawn apart from the rest.
        protected readonly Dictionary<int, string> ShapeSheets = new Dictionary<int, string>();

        // What a shape shows that is of none of its materials, where that is painted on a sheet of its own.
        internal string Body;
        protected readonly Dictionary<int, string> ShapeBodies = new Dictionary<int, string>();
        internal string BodyOf(int shape) => ShapeBodies.TryGetValue(shape, out string body) ? body : Body;

        // The type whose models, metal and texts it has, where they are not its own.
        protected WeaponType? Drawn;

        internal WeaponType Weapon { get; private set; }
        // Its place among the weapon's parts.
        internal int Part { get; private set; }
        // "SwordBlade", which its models and texts are named by.
        internal string Key { get; private set; }

        protected WeaponComponent(string name, Type shapes, int plain, Type statsType, MaterialKind kinds) {
            Name = name;
            this.shapes = Enum.GetNames(shapes).ToList();
            ownShapes = Shapes.Count;
            Plain = plain;
            StatsType = statsType;
            whole = new[] { new MaterialSlot(MaterialSlot.Whole, kinds) };
        }

        internal void JoinTo(WeaponType weapon, int part) {
            Weapon = weapon;
            Part = part;
            Key = (Drawn ?? weapon) + Name;
        }

        internal string NameToken => $"$vae_{Key}".ToLowerInvariant();
        internal string ShapeToken(int shape) => texts.TryGetValue(shape, out string text) ? text : $"$vae_{Key}_{Shapes[shape]}".ToLowerInvariant();

        // At most PartChoice.Slots of them. The first gives the part its numbers.
        internal IReadOnlyList<MaterialSlot> SlotsOf(int shape) => made.TryGetValue(shape, out MaterialSlot[] slots) ? slots : whole;
        // Those a part has with the first material it is of.
        internal IReadOnlyList<MaterialSlot> SlotsOf(PartChoice part) {
            IReadOnlyList<MaterialSlot> slots = SlotsOf(part.Style);
            MaterialKind without = slots[slots.Count - 1].Without;
            return without == 0 || (without & slots[0].KindOf(part.Material)) == 0 ? slots : slots.Take(slots.Count - 1).ToArray();
        }
        internal bool IsOwn(int shape) => shape < ownShapes;
        internal string OutlineOf(int shape) => fits.TryGetValue(shape, out string outline) ? outline : Shapes[shape];
        // Which of the mod's own shapes one is, or is outlined like.
        internal T Like<T>(int shape, T other) where T : struct => Enum.TryParse(OutlineOf(shape), out T own) ? own : other;
        // Whether any shape has a slot for it.
        internal bool Takes(PartMaterial material) => Enumerable.Range(0, Shapes.Count).Any(shape => SlotsOf(shape).Any(slot => slot.Takes(material)));
        // Whether the shape comes in it: its first slot is the one that says what a part is of.
        internal bool Takes(int shape, PartMaterial material) => SlotsOf(shape)[0].Takes(material);
        // What the mod itself makes its own shapes of.
        internal IEnumerable<PartMaterial> OwnMaterials => WeaponCatalog.Materials.Where(material => Enumerable.Range(0, ownShapes).Any(shape => SlotsOf(shape).Any(slot => slot.IsFor(material))));
        internal bool ComesIn(PartMaterial material) => Enumerable.Range(0, Shapes.Count).Any(shape => Takes(shape, material));

        // The shape as part of a plain weapon of a material: each slot of the material where it takes it, and else of what
        // is found beside it.
        internal PartChoice Beside(int shape, PartMaterial material) {
            PartChoice lead = new PartChoice(shape, SlotsOf(shape)[0].Beside(material));
            return new PartChoice(shape, SlotsOf(lead).Select(slot => slot.Beside(material)).ToArray());
        }

        // What a part saved with a shape the mod no longer has, or in a material that shape no longer comes in, is now: each slot of
        // the first of its materials that goes in it. Null for a shape there never was.
        internal PartChoice? Replacing(string shape, PartMaterial[] materials) {
            if (Replaced.TryGetValue(shape, out int now) == false) { return null; }
            return new PartChoice(now, SlotsOf(now).Select(slot => materials.FirstOrDefault(slot.Takes) ?? slot.Beside(materials[0])).ToArray());
        }

        // What is left of a part whose shape, or some of whose materials, this game does not have, which are null here. In place of
        // the shape is the first the forge lists, and in place of a material one the part is also of, or what is found beside the
        // leading part's. That one keeps its material, which the item's prefab is of.
        internal PartChoice Mended(string shape, PartMaterial[] materials, PartMaterial lead) {
            if (Part == 0) { materials = materials.Skip(1).Prepend(lead).ToArray(); }
            int now = Find(shape);
            if (now < 0 && Replaced.TryGetValue(shape, out int replaced)) { now = replaced; }
            if (now < 0 || (Part == 0 && Takes(now, lead) == false)) { now = PlainIn(materials.FirstOrDefault(material => material != null) ?? lead); }
            return new PartChoice(now, SlotsOf(now).Select((slot, i) =>
                materials.Skip(i).Take(1).Concat(materials).FirstOrDefault(material => material != null && slot.Takes(material)) ?? slot.Beside(lead)).ToArray());
        }

        // The shape a plain weapon of a material has. What leads it has to come in the material, and another mod's may come in no
        // shapes but that mod's.
        internal int PlainIn(PartMaterial material) {
            if (Takes(Plain, material) || (Part > 0 && material.IsOwn)) { return Plain; }
            return Enumerable.Range(0, Shapes.Count).Where(shape => Takes(shape, material)).DefaultIfEmpty(Plain).First();
        }

        // Another mod's shape, with the materials it names for each slot.
        internal void Add(string shape, string text, MaterialSlot[] slots, IReadOnlyList<PartMaterial>[] materials, string outline) {
            int number = shapes.Count;
            shapes.Add(shape);
            texts[number] = text;
            made[number] = slots;
            if (outline != null) { fits[number] = OutlineOf(Find(outline)); }
            for (int slot = 0; slot < slots.Length; slot++) {
                foreach (PartMaterial material in materials[slot]) { named.Add((number, slot, material)); }
            }
            Settle();
        }

        internal void AlsoOf(int shape, PartMaterial material) => named.Add((shape, 0, material));

        // Works out anew what goes in each slot: what is of its kinds or named for it, and has numbers for this component.
        internal void Settle() {
            for (int shape = 0; shape < Shapes.Count; shape++) {
                made[shape] = SlotsOf(shape).Select((slot, i) => slot.Taking(WeaponCatalog.Materials
                    .Where(material => ((slot.Kinds & material.Kind) != 0 || named.Contains((shape, i, material))) && WeaponSettings.HasStats(material, this)).ToArray())).ToArray();
            }
        }

        // Null where its models are on the weapon's own layout.
        internal string SheetIn(MaterialKind kind, int shape) => KindSheets.TryGetValue(kind, out string sheet) || ShapeSheets.TryGetValue(shape, out sheet) ? sheet : Sheet;

        // What a shape drawn apart from the rest is drawn on, in metal.
        internal string ApartSheet(int shape) => ShapeSheets.TryGetValue(shape, out string sheet) ? sheet : null;

        // -1 when there is no shape of that name.
        internal int Find(string shape) {
            for (int i = 0; i < Shapes.Count; i++) {
                if (Shapes[i].Equals(shape, StringComparison.OrdinalIgnoreCase)) { return i; }
            }
            return -1;
        }
    }

    internal abstract class WeaponComponent<TStats> : WeaponComponent where TStats : PartStats {
        protected WeaponComponent(string name, Type shapes, int plain, MaterialKind kinds) : base(name, shapes, plain, typeof(TStats), kinds) { }

        internal TStats StatsOf(WeaponBuild build) => (TStats)WeaponSettings.Stats(build, Part);
    }

    // The name of a shape is saved in items, so one that goes needs a Was. It is also its key in Parts.yaml, the end of its model's and
    // its text's name, and what the console command takes.
    internal sealed class WeaponComponent<TShape, TStats> : WeaponComponent<TStats> where TShape : struct, Enum where TStats : PartStats {
        internal WeaponComponent(string name, TShape plain = default, MaterialKind kinds = MaterialKind.Metal) : base(name, typeof(TShape), Convert.ToInt32(plain), kinds) { }

        internal WeaponComponent<TShape, TStats> Only(TShape shape, MaterialKind kinds) => Of(shape, new MaterialSlot(MaterialSlot.Whole, kinds));

        internal WeaponComponent<TShape, TStats> Of(TShape shape, params MaterialSlot[] slots) {
            made[Convert.ToInt32(shape)] = slots;
            return this;
        }

        // Every shape of the same.
        internal WeaponComponent<TShape, TStats> All(params MaterialSlot[] slots) {
            for (int shape = 0; shape < Shapes.Count; shape++) { made[shape] = slots; }
            return this;
        }

        internal WeaponComponent<TShape, TStats> Was(string name, TShape now) {
            Replaced.Add(name, Convert.ToInt32(now));
            return this;
        }

        // As the same component of another type, whose shapes it has.
        internal WeaponComponent<TShape, TStats> DrawnAs(WeaponType type, string sheet = null) {
            Drawn = type;
            Sheet = sheet ?? type + "Metal";
            return this;
        }

        internal WeaponComponent<TShape, TStats> On(string sheet, params TShape[] shapes) {
            foreach (TShape shape in shapes) { ShapeSheets[Convert.ToInt32(shape)] = sheet; }
            return this;
        }

        internal WeaponComponent<TShape, TStats> WithBody(string sheet, params TShape[] shapes) {
            foreach (TShape shape in shapes) { ShapeBodies[Convert.ToInt32(shape)] = sheet; }
            return this;
        }
    }
}
