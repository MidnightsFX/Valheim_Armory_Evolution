using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum BowGrip { Wrapped, Roped, Coiled, Scaled, Furred, Guarded, Laced }
    internal enum BowTip { Pinecone, Lyre, Wing, Maul, Crescent, Curl, Spur, Wolf, Dragon, Raven }
    internal enum BowWrap { Sinew, Coil, Scroll, Knobbed, Feathers, Fur, Charms, Ribbons, Chains }

    // Its limbs set its tier and how it shoots, its grip holds the gem, its tips how hard the arrow strikes, and its wraps how
    // long it lasts.
    internal sealed class BowWeapon : ShooterWeapon {
        // How the game's bows sit in the left hand, measured in game: their upper limb and which way they shoot. A bow's parts
        // are drawn in place round its grip, Z up the bow and Y towards what it shoots at.
        internal static readonly Quaternion Frame = Quaternion.LookRotation(new Vector3(-0.216f, -0.173f, 0.961f), new Vector3(0.971f, 0.061f, 0.229f));

        // Every size shoots as the game's bow of its tier, with the gems of its Ashlands bow. The game has no bow of black
        // metal; that tier takes Valheim Armory's.
        private static readonly GameWeapons bows = new GameWeapons {
            Base = "BowHuntsman",
            Tiers = new Dictionary<PartMaterial, string> {
                { PartMaterial.Bronze, "BowFineWood" }, { PartMaterial.Iron, "BowHuntsman" }, { PartMaterial.Silver, "BowDraugrFang" },
                { PartMaterial.BlackMetal, "VABlackmetal_bow" }, { PartMaterial.Mistlands, "BowSpineSnap" },
                { PartMaterial.Flametal, "BowAshlands" }, { PartMaterial.Embersteel, "BowAshlands" }, { PartMaterial.Gold, "BowGold" },
            },
            WithGems = new Dictionary<Gem, string> {
                { Gem.Bloodstone, "BowAshlandsBlood" }, { Gem.Iolite, "BowAshlandsStorm" }, { Gem.Jade, "BowAshlandsRoot" },
            },
            WithoutGem = "BowAshlands",
        };

        internal readonly WeaponComponent<LimbStats> Limb;
        internal readonly WeaponComponent<BowGripStats> Grip;
        internal readonly WeaponComponent<EndStats> Tip;
        internal readonly WeaponComponent<RimStats> Wrap;

        internal BowWeapon(WeaponType type, WeaponComponent<LimbStats> limb)
            : this(type, limb,
                Wound(new WeaponComponent<BowGrip, BowGripStats>("Grip"), BowGrip.Wrapped, BowGrip.Roped, BowGrip.Coiled, BowGrip.Furred, BowGrip.Guarded)
                    .Of(BowGrip.Scaled, MaterialSlot.Scale, MaterialSlot.Fittings).Of(BowGrip.Laced, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings),
                new WeaponComponent<BowTip, EndStats>("Tip")
                    .Of(BowTip.Pinecone, MaterialSlot.Metal, MaterialSlot.Horn)
                    .Of(BowTip.Lyre, MaterialSlot.Metal, MaterialSlot.Horn)
                    .Of(BowTip.Curl, MaterialSlot.Metal, MaterialSlot.Horn),
                new WeaponComponent<BowWrap, RimStats>("Wrap").Only(BowWrap.Sinew, MaterialKind.Leather).Only(BowWrap.Ribbons, MaterialKind.Leather)
                    .Of(BowWrap.Charms, MaterialSlot.Bone, MaterialSlot.Binding).Only(BowWrap.Feathers, MaterialKind.Leather).Only(BowWrap.Fur, MaterialKind.Leather)
                    // These two asked for a metal once.
                    .Was("Feathers", BowWrap.Feathers).Was("Fur", BowWrap.Fur)) { }

        private static WeaponComponent<BowGrip, BowGripStats> Wound(WeaponComponent<BowGrip, BowGripStats> grip, params BowGrip[] shapes) {
            foreach (BowGrip shape in shapes) { grip.Of(shape, MaterialSlot.Wrap, MaterialSlot.Fittings); }
            return grip;
        }

        private BowWeapon(WeaponType type, WeaponComponent<LimbStats> limb, WeaponComponent<BowGripStats> grip, WeaponComponent<EndStats> tip, WeaponComponent<RimStats> wrap)
            : base(type, limb, grip, tip, wrap) {
            (Limb, Grip, Tip, Wrap) = (limb, grip, tip, wrap);
            GripSheet = "BowGrip";
            Game = bows;
            Icon = _ => IconView.Bow;
            // On its lower tip, its string to one side.
            Upright = Quaternion.LookRotation(Vector3.up, Vector3.right) * Quaternion.Inverse(Frame);
        }

        internal override Station Station => Station.BowyerBench;
        internal override void Compile(WeaponDraft draft) => ShooterCompiler.Fill(draft, this);
        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Bow(weapon, quality);
    }
}
