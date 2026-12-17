using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum ShieldBoss { Dome, Spiked, Cone, Flanged, Wolf, Dragon }
    internal enum ShieldRim { Band, Rawhide, Studded, Double }
    internal enum ShieldEmblem { Rivets, Cross, Ring, Knot, Wolf, Raven }

    // How a shield sits on the hand, measured in game from the game's shield of its shape: which way the face looks and the
    // top points, and where on the back of ours the hand holds it.
    internal sealed class Strap {
        internal Vector3 Out, Up, Hand;

        // Turns a shield's drawing, face to +Z and top to +Y, into its place on the hand.
        internal Quaternion Facing => Quaternion.LookRotation(Out, Up);
    }

    // Its face sets its tier and how it blocks, and its rim how long it lasts. Its boss and emblem only cost.
    internal sealed class ShieldWeapon : WeaponDefinition {
        internal readonly WeaponComponent<FaceMetal> Face;
        internal readonly WeaponComponent<RimMetal> Rim;
        internal readonly Strap Strap;

        internal ShieldWeapon(WeaponType type, Strap strap, WeaponComponent<FaceMetal> face, WeaponComponent<RimMetal> rim)
            : base(type, face, new WeaponComponent<ShieldBoss, FittingMetal>("Boss"), rim, new WeaponComponent<ShieldEmblem, FittingMetal>("Emblem")) {
            (Strap, Face, Rim) = (strap, face, rim);
            GripSheet = type + "Wood";
            // Face on, turned a little to show its rim.
            IconView icon = new IconView(Quaternion.Euler(0f, 15f, 0f) * Quaternion.Inverse(strap.Facing));
            Icon = _ => icon;
            Upright = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(strap.Facing);
        }

        internal override string GroupToken => "$vae_type_shields";
        internal override bool TakesGem => false;
        internal override void Compile(WeaponDraft draft) => ShieldCompiler.Fill(draft, this);
        internal override WeaponAssembler AddAssembler(GameObject attach) => attach.AddComponent<ShieldAssembler>();
        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Shield(weapon, quality);
    }
}
