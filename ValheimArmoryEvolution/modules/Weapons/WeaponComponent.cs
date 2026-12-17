using System;
using System.Collections.Generic;

namespace ValheimArmoryEvolution.modules.Weapons {

    // One of the four kinds of parts a weapon type is made of, such as the blade of a sword, and the shapes it comes in.
    internal abstract class WeaponComponent {
        // "Blade", as in the settings files.
        internal readonly string Name;
        internal readonly IReadOnlyList<string> Shapes;
        // The shape of the plain weapon of a tier.
        internal readonly int Plain;
        // What its metal gives it: one of the classes in PartMetals.cs.
        internal readonly Type MetalStats;
        // Set for a part big enough to be drawn on a texture layout of its own.
        internal string Sheet;

        internal WeaponType Weapon { get; private set; }
        // Its place among the weapon's four.
        internal int Part { get; private set; }
        // "SwordBlade", which its models and texts are named by.
        internal string Key { get; private set; }

        protected WeaponComponent(string name, Type shapes, int plain, Type metalStats) {
            Name = name;
            Shapes = Enum.GetNames(shapes);
            Plain = plain;
            MetalStats = metalStats;
        }

        internal void JoinTo(WeaponType weapon, int part) {
            Weapon = weapon;
            Part = part;
            Key = weapon + Name;
        }

        internal string NameToken => $"$vae_{Key}".ToLowerInvariant();
        internal string ShapeToken(int shape) => $"$vae_{Key}_{Shapes[shape]}".ToLowerInvariant();

        // -1 when there is no shape of that name.
        internal int Find(string shape) {
            for (int i = 0; i < Shapes.Count; i++) {
                if (Shapes[i].Equals(shape, StringComparison.OrdinalIgnoreCase)) { return i; }
            }
            return -1;
        }
    }

    internal abstract class WeaponComponent<TMetal> : WeaponComponent where TMetal : PartMetal {
        protected WeaponComponent(string name, Type shapes, int plain) : base(name, shapes, plain, typeof(TMetal)) { }

        internal TMetal MetalOf(WeaponBuild build) => (TMetal)WeaponSettings.Metal(build, Part);
    }

    // The number of a shape is saved in items: add to its enum at the end, never reorder or remove. Its name is its key in
    // Parts.yaml, the end of its model's and its text's name, and what the console command takes.
    internal sealed class WeaponComponent<TShape, TMetal> : WeaponComponent<TMetal> where TShape : struct, Enum where TMetal : PartMetal {
        internal WeaponComponent(string name, TShape plain = default) : base(name, typeof(TShape), Convert.ToInt32(plain)) { }
    }
}
