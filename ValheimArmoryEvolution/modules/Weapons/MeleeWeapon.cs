using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // How a type's parts join, by the marks on them: where the leading part stands on the guard, which part carries the
    // gem, and between which points of the leading part the trail of a swing runs. Headed: what a blade has along all of
    // it, a head has round itself. Round: it is as deep as it is wide, where the others are flat. GemBand: the gem sits on
    // a band of its own at the end of that part, unless the guard has a place for it. GemSize: against the gem of a sword.
    // Worn: drawn in its place on the right hand, so the left one's is its mirror image, and only its outer side has a gem.
    // Neck: where behind the head what surrounds it begins, if not at the hand.
    internal sealed class Joints {
        internal string Lead, From, To;
        internal int GemPart;
        internal bool Headed, Round, GemBand, Worn;
        internal float GemSize = 1f;
        internal float? Neck;
    }

    // What is swung. Its components: what does the damage and sets the tier, what blocks, what is held, and what balances it.
    internal sealed class MeleeWeapon : WeaponDefinition {
        internal readonly WeaponComponent<LeadStats> Lead;
        internal readonly WeaponComponent<GuardStats> Guard;
        internal readonly WeaponComponent<GripStats> Grip;
        internal readonly WeaponComponent<EndStats> End;
        internal Joints Joints;
        // Its secondary throws it.
        internal bool Thrown;
        // Where it is not that of the game's weapon.
        internal ItemDrop.ItemData.ItemType? ItemType;
        // Its metals' tooltips say whether they can cut the game's toughest trees.
        internal bool ShowsFelling;

        internal MeleeWeapon(WeaponType type, WeaponComponent<LeadStats> lead, WeaponComponent<GuardStats> guard, WeaponComponent<GripStats> grip, WeaponComponent<EndStats> end)
            : base(type, lead, guard, grip, end) {
            (Lead, Guard, Grip, End) = (lead, guard, grip, end);
            GripSheet = grip.Key;
        }

        internal override int GemPart => Joints.GemPart;
        internal override int GemPartOf(WeaponBuild build) => Joints.GemBand && PartModels.Get(build, Guard.Part).HasMark("gem") ? Guard.Part : GemPart;
        internal override void Compile(WeaponDraft draft) => MeleeCompiler.Fill(draft, this);
        internal override WeaponAssembler AddAssembler(GameObject attach) => attach.AddComponent<MeleeAssembler>();
        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Melee(weapon, quality);
    }
}
