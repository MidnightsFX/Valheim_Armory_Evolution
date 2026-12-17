using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum BowGrip { Wrapped, Carved, Plated, Antler }
    internal enum BowTip { Horn, Capped, Hooked, Spur, Wolf, Dragon }
    internal enum BowWrap { Sinew, Leather, Bands, Runes, Feathers, Fur }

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
            Tiers = new Dictionary<Metal, string> {
                { Metal.Bronze, "BowFineWood" }, { Metal.Iron, "BowHuntsman" }, { Metal.Silver, "BowDraugrFang" },
                { Metal.BlackMetal, "VABlackmetal_bow" }, { Metal.Mistlands, "BowSpineSnap" },
                { Metal.Flametal, "BowAshlands" }, { Metal.Embersteel, "BowAshlands" }, { Metal.Gold, "BowGold" },
            },
            WithGems = new Dictionary<Gem, string> {
                { Gem.Bloodstone, "BowAshlandsBlood" }, { Gem.Iolite, "BowAshlandsStorm" }, { Gem.Jade, "BowAshlandsRoot" },
            },
            WithoutGem = "BowAshlands",
        };

        internal readonly WeaponComponent<LimbMetal> Limb;
        internal readonly WeaponComponent<BowGripMetal> Grip;
        internal readonly WeaponComponent<EndMetal> Tip;
        internal readonly WeaponComponent<RimMetal> Wrap;

        internal BowWeapon(WeaponType type, WeaponComponent<LimbMetal> limb)
            : this(type, limb, new WeaponComponent<BowGrip, BowGripMetal>("Grip"), new WeaponComponent<BowTip, EndMetal>("Tip"), new WeaponComponent<BowWrap, RimMetal>("Wrap")) { }

        private BowWeapon(WeaponType type, WeaponComponent<LimbMetal> limb, WeaponComponent<BowGripMetal> grip, WeaponComponent<EndMetal> tip, WeaponComponent<RimMetal> wrap)
            : base(type, limb, grip, tip, wrap) {
            (Limb, Grip, Tip, Wrap) = (limb, grip, tip, wrap);
            GripSheet = "BowGrip";
            Game = bows;
            Icon = _ => IconView.Bow;
            // On its lower tip, its string to one side.
            Upright = Quaternion.LookRotation(Vector3.up, Vector3.right) * Quaternion.Inverse(Frame);
        }

        internal override string GroupToken => "$vae_type_bows";
        internal override void Compile(WeaponDraft draft) => ShooterCompiler.Fill(draft, this);
        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Bow(weapon, quality);
    }
}
