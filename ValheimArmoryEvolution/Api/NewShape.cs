using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.Api {

    // One of the materials a shape is made of. The first slot is the one that gives the part its numbers.
    public sealed class ShapeSlot {
        // One of the mod's slot names (Material, Wrap, Binding, Wood, Fittings, Bone, Shell, Scale) or one of your own.
        public string Name = "Material";
        // The English name of a slot of your own.
        public string Text;
        // It takes every material of these kinds, and those named here of any kind, where they have numbers for the part.
        public MaterialKind Kinds;
        public string[] Materials;
    }

    // A shape a part can have.
    public sealed class NewShape {
        public WeaponType Weapon;
        // "Blade", as in Parts.yaml.
        public string Part;
        // As a material's name is, and the shape's key in Parts.yaml. No two shapes of a part may have the same.
        public string Name;
        // Its English name, which for the part that leads a weapon is the weapon's: "Longsword". For other languages add
        // $vae_<weapon><part>_<name>, all in lower case, to your own localization.
        public string Text;
        // One mesh with a material for each slot, in their order (but none for metal in one marked no_metal), and an empty child
        // for each mark; any further materials wear the weapon's plain grip. API.md lists the marks each part needs.
        public GameObject Model;
        // A look for each slot, whatever material is chosen for it. Null, or a null among them, for the chosen material's own.
        public PartLook[] Looks;
        // For a part that leads a weapon: the shape of it that this one is outlined like. The mod has tips and wraps for each curve
        // of a bow's limbs, and rims for some shields' faces, and puts those made for that shape on this one.
        public string Fits;
        // For a part that leads a weapon with gems: the shell its glow is drawn on. Left out, one is made from the model.
        public GameObject Glow;
        // Left out, those of the part's plain shape.
        public ShapeSlot[] Slots;
        // What the shape changes; ArmoryParts.StyleOf gives a copy of another's to start from. Left out, nothing.
        public PartStyle Style;
        // For the part that leads a weapon swung by hand, how it is swung, and for a fist weapon how a pair is. What is left out
        // is as the plain shape has it.
        public Moveset Moves;
        public Moveset PairMoves;
    }
}
