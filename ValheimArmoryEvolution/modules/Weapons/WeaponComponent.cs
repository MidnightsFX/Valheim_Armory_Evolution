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

        internal MaterialSlot(string name, MaterialKind kinds) {
            Name = name;
            Kinds = kinds;
        }

        // The slots the handles and stocks are made of. Their names are keys in Materials.yaml and the ends of their texts' names.
        internal static readonly MaterialSlot Wrap = new MaterialSlot("Wrap", MaterialKind.Leather), Binding = new MaterialSlot("Binding", MaterialKind.Leather),
            Timber = new MaterialSlot("Wood", MaterialKind.Wood), Fittings = new MaterialSlot("Fittings", MaterialKind.Metal),
            Metal = new MaterialSlot(Whole, MaterialKind.Metal), Bone = new MaterialSlot(Whole, MaterialKind.Bone), Bones = new MaterialSlot("Bone", MaterialKind.Bone | MaterialKind.RareBone), PlainBone = new MaterialSlot("Bone", MaterialKind.Bone), Shell = new MaterialSlot("Shell", MaterialKind.Shell),
            Scale = new MaterialSlot("Scale", MaterialKind.Scale);

        internal string NameToken => $"$vae_slot_{Name}".ToLowerInvariant();
        internal bool Takes(PartMaterial material) => (Kinds & WeaponCatalog.KindOf(material)) != 0;
    }

    // One of the four kinds of parts a weapon type is made of, such as the blade of a sword, and the shapes it comes in.
    internal abstract class WeaponComponent {
        // "Blade", as in the settings files.
        internal readonly string Name;
        internal readonly IReadOnlyList<string> Shapes;
        // The shape of the plain weapon of a tier.
        internal readonly int Plain;
        // What its material gives it: one of the classes in PartStats.cs.
        internal readonly Type StatsType;
        // What a shape is made of: one material of these kinds, unless Only or Of says otherwise for it.
        private readonly MaterialSlot[] whole;
        private readonly Dictionary<int, MaterialSlot[]> made = new Dictionary<int, MaterialSlot[]>();
        // Whether any shape is of more than one material. Such a component has its metal on the metal layout and everything
        // else on the grip layout, painted in each material.
        internal bool Mixes { get; private set; }
        // Set for a part big enough to be drawn on a texture layout of its own, and for a kind whose models are drawn on another.
        internal string Sheet;
        internal readonly Dictionary<MaterialKind, string> KindSheets = new Dictionary<MaterialKind, string>();

        internal WeaponType Weapon { get; private set; }
        // Its place among the weapon's four.
        internal int Part { get; private set; }
        // "SwordBlade", which its models and texts are named by.
        internal string Key { get; private set; }

        protected WeaponComponent(string name, Type shapes, int plain, Type statsType, MaterialKind kinds) {
            Name = name;
            Shapes = Enum.GetNames(shapes);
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
        internal string ShapeToken(int shape) => $"$vae_{Key}_{Shapes[shape]}".ToLowerInvariant();

        // At most PartChoice.Slots of them. The first gives the part its numbers.
        internal IReadOnlyList<MaterialSlot> SlotsOf(int shape) => made.TryGetValue(shape, out MaterialSlot[] slots) ? slots : whole;
        // Whether any shape has a slot for it.
        internal bool Takes(PartMaterial material) => Enumerable.Range(0, Shapes.Count).Any(shape => SlotsOf(shape).Any(slot => slot.Takes(material)));
        // Whether the shape comes in it: its first slot is the one that says what a part is of.
        internal bool Takes(int shape, PartMaterial material) => SlotsOf(shape)[0].Takes(material);

        protected void Make(int shape, MaterialSlot[] slots) {
            made[shape] = slots;
            Mixes |= slots.Length > 1;
        }

        // The shape as part of a plain weapon of a material: each slot of the material where it takes it, and else of what
        // is found beside it.
        internal PartChoice Beside(int shape, PartMaterial material) {
            return new PartChoice(shape, SlotsOf(shape).Select(slot => WeaponCatalog.Beside(material, slot.Kinds)).ToArray());
        }

        // Null where its models are on the weapon's own layout.
        internal string SheetIn(MaterialKind kind) => KindSheets.TryGetValue(kind, out string sheet) ? sheet : Sheet;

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

    // The number of a shape is saved in items: add to its enum at the end, never reorder or remove. Its name is its key in
    // Parts.yaml, the end of its model's and its text's name, and what the console command takes.
    internal sealed class WeaponComponent<TShape, TStats> : WeaponComponent<TStats> where TShape : struct, Enum where TStats : PartStats {
        internal WeaponComponent(string name, TShape plain = default, MaterialKind kinds = MaterialKind.Metal) : base(name, typeof(TShape), Convert.ToInt32(plain), kinds) { }

        internal WeaponComponent<TShape, TStats> Only(TShape shape, MaterialKind kinds) => Of(shape, new MaterialSlot(MaterialSlot.Whole, kinds));

        internal WeaponComponent<TShape, TStats> Of(TShape shape, params MaterialSlot[] slots) {
            Make(Convert.ToInt32(shape), slots);
            return this;
        }
    }
}
