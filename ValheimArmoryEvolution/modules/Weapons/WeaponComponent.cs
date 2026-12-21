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

        internal MaterialSlot(string name, MaterialKind kinds, string text = null, PartMaterial[] taken = null) {
            Name = name;
            Kinds = kinds;
            NameToken = text ?? $"$vae_slot_{name}".ToLowerInvariant();
            this.taken = taken;
        }

        // The slots the handles and stocks are made of. Their names are keys in Materials.yaml and the ends of their texts' names.
        internal static readonly MaterialSlot Wrap = new MaterialSlot("Wrap", MaterialKind.Leather), Binding = new MaterialSlot("Binding", MaterialKind.Leather),
            Timber = new MaterialSlot("Wood", MaterialKind.Wood), Fittings = new MaterialSlot("Fittings", MaterialKind.Metal),
            Metal = new MaterialSlot(Whole, MaterialKind.Metal), Bone = new MaterialSlot(Whole, MaterialKind.Bone), Bones = new MaterialSlot("Bone", MaterialKind.Bone | MaterialKind.RareBone), PlainBone = new MaterialSlot("Bone", MaterialKind.Bone), Shell = new MaterialSlot("Shell", MaterialKind.Shell),
            Scale = new MaterialSlot("Scale", MaterialKind.Scale),
            // The works of a fist weapon: what drives them, and where more of it goes in.
            Mechanism = new MaterialSlot("Mechanism", MaterialKind.Metal), Gears = new MaterialSlot("Gears", MaterialKind.Metal),
            Lames = new MaterialSlot("Lames", MaterialKind.Metal), Chain = new MaterialSlot("Chain", MaterialKind.Metal);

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
            return (kinds & material.Kind) != 0 ? material.Kind : WeaponCatalog.Kinds.First(kind => (kinds & kind) != 0);
        }
    }

    // One of the four kinds of parts a weapon type is made of, such as the blade of a sword, and the shapes it comes in.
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
        private readonly Dictionary<int, MaterialSlot[]> made = new Dictionary<int, MaterialSlot[]>();
        // The materials another mod named for a slot of a shape, whatever their kind.
        private readonly HashSet<(int Shape, int Slot, PartMaterial Material)> named = new HashSet<(int, int, PartMaterial)>();
        // The shape another mod's is outlined like, whose fitted parts sit on it.
        private readonly Dictionary<int, string> fits = new Dictionary<int, string>();
        // What another mod's is called.
        private readonly Dictionary<int, string> texts = new Dictionary<int, string>();
        // The shapes that took the place of ones the mod no longer has, by the name of those.
        protected readonly Dictionary<string, int> Replaced = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        // Whether any of the mod's own shapes is of more than one material. Such a component has its metal on the metal layout and everything
        // else on the grip layout, painted in each material.
        internal bool Mixes { get; private set; }
        // Set for a part big enough to be drawn on a texture layout of its own, and for a kind whose models are drawn on another.
        internal string Sheet;
        internal readonly Dictionary<MaterialKind, string> KindSheets = new Dictionary<MaterialKind, string>();
        // The metal of shapes that are drawn apart from the rest.
        protected readonly Dictionary<int, string> ShapeSheets = new Dictionary<int, string>();

        internal WeaponType Weapon { get; private set; }
        // Its place among the weapon's four.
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
            Key = weapon + Name;
        }

        internal string NameToken => $"$vae_{Key}".ToLowerInvariant();
        internal string ShapeToken(int shape) => texts.TryGetValue(shape, out string text) ? text : $"$vae_{Key}_{Shapes[shape]}".ToLowerInvariant();

        // At most PartChoice.Slots of them. The first gives the part its numbers.
        internal IReadOnlyList<MaterialSlot> SlotsOf(int shape) => made.TryGetValue(shape, out MaterialSlot[] slots) ? slots : whole;
        internal bool IsOwn(int shape) => shape < ownShapes;
        internal string OutlineOf(int shape) => fits.TryGetValue(shape, out string outline) ? outline : Shapes[shape];
        // Whether any shape has a slot for it.
        internal bool Takes(PartMaterial material) => Enumerable.Range(0, Shapes.Count).Any(shape => SlotsOf(shape).Any(slot => slot.Takes(material)));
        // Whether the shape comes in it: its first slot is the one that says what a part is of.
        internal bool Takes(int shape, PartMaterial material) => SlotsOf(shape)[0].Takes(material);
        // What the mod itself makes its own shapes of.
        internal IEnumerable<PartMaterial> OwnMaterials => WeaponCatalog.Materials.Where(material => Enumerable.Range(0, ownShapes).Any(shape => SlotsOf(shape).Any(slot => slot.IsFor(material))));
        internal bool ComesIn(PartMaterial material) => Enumerable.Range(0, Shapes.Count).Any(shape => Takes(shape, material));

        protected void Make(int shape, MaterialSlot[] slots) {
            made[shape] = slots;
            Mixes |= slots.Length > 1;
        }

        // The shape as part of a plain weapon of a material: each slot of the material where it takes it, and else of what
        // is found beside it.
        internal PartChoice Beside(int shape, PartMaterial material) {
            return new PartChoice(shape, SlotsOf(shape).Select(slot => slot.Beside(material)).ToArray());
        }

        // What a part saved with a shape the mod no longer has is now: each slot of the first of its materials that goes in it. Null
        // for a shape there never was.
        internal PartChoice? Replacing(string shape, PartMaterial[] materials) {
            if (Replaced.TryGetValue(shape, out int now) == false) { return null; }
            return new PartChoice(now, SlotsOf(now).Select(slot => materials.FirstOrDefault(slot.Takes) ?? slot.Beside(materials[0])).ToArray());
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
                made[shape] = SlotsOf(shape).Select((slot, i) => new MaterialSlot(slot.Name, slot.Kinds, slot.NameToken, WeaponCatalog.Materials
                    .Where(material => ((slot.Kinds & material.Kind) != 0 || named.Contains((shape, i, material))) && WeaponSettings.HasStats(material, this)).ToArray())).ToArray();
            }
        }

        // Null where its models are on the weapon's own layout.
        internal string SheetIn(MaterialKind kind, int shape) => KindSheets.TryGetValue(kind, out string sheet) || ShapeSheets.TryGetValue(shape, out sheet) ? sheet : Sheet;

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
            Make(Convert.ToInt32(shape), slots);
            return this;
        }

        // Every shape of the same.
        internal WeaponComponent<TShape, TStats> All(params MaterialSlot[] slots) {
            for (int shape = 0; shape < Shapes.Count; shape++) { Make(shape, slots); }
            return this;
        }

        internal WeaponComponent<TShape, TStats> Was(string name, TShape now) {
            Replaced.Add(name, Convert.ToInt32(now));
            return this;
        }

        internal WeaponComponent<TShape, TStats> On(string sheet, params TShape[] shapes) {
            foreach (TShape shape in shapes) { ShapeSheets[Convert.ToInt32(shape)] = sheet; }
            return this;
        }
    }
}
