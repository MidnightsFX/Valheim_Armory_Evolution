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
        // Across: the head is long to both sides of the haft.
        internal bool Headed, Across, Round, GemBand, Worn;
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
        // The game's weapons whose throw its secondary is. Null for one that is not thrown.
        internal GameWeapons Throwing;
        // It flies end over end.
        internal bool Tumbles;
        // Its secondary carries its wielder forward.
        internal bool Lunges;
        // What the damage of that throw is multiplied by.
        internal float ThrowDamage = 1f;
        // Where it is not the Weapon Forge.
        internal Station MadeAt;
        // Where it is not that of the game's weapon.
        internal ItemDrop.ItemData.ItemType? ItemType;
        // The shapes that sound like bare hands where the game's weapon sounds like a sword.
        internal int[] Punches = new int[0];
        // What not every metal of it can cut or mine, by the tool tier that takes, which its stats say yes or no to.
        internal (string Token, int Tier)[] Works = new (string, int)[0];

        internal MeleeWeapon(WeaponType type, WeaponComponent<LeadStats> lead, WeaponComponent<GuardStats> guard, WeaponComponent<GripStats> grip, WeaponComponent<EndStats> end)
            : base(type, lead, guard, grip, end) {
            (Lead, Guard, Grip, End) = (lead, guard, grip, end);
            GripSheet = grip.Key;
        }

        internal override Station Station => MadeAt ?? Station.WeaponForge;
        internal override int GemPart => Joints.GemPart;
        internal override int GemPartOf(WeaponBuild build) => Joints.GemBand && PartModels.Get(build, Guard.Part).HasMark("gem") ? Guard.Part : GemPart;
        internal override void Compile(WeaponDraft draft) => MeleeCompiler.Fill(draft, this);
        internal override WeaponAssembler AddAssembler(GameObject attach) => attach.AddComponent<MeleeAssembler>();
        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Melee(weapon, quality);
    }
}
