using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum SpearHead { Javelin, Leaf, Winged, Hewing }
    internal enum SpearCollar { Band, Langets, Rings, Feathers, Wolf, Dragon }
    internal enum SpearShaft { Straight, Wrapped, Carved, Long }
    internal enum SpearButt { Cap, Knob, Ring, Spike, Wolf, Raven }

    internal static class Spear {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Spear,
            lead: new WeaponComponent<SpearHead, LeadMetal>("Head", plain: SpearHead.Leaf),
            guard: new WeaponComponent<SpearCollar, GuardMetal>("Collar"),
            grip: new WeaponComponent<SpearShaft, GripMetal>("Shaft"),
            end: new WeaponComponent<SpearButt, EndMetal>("Butt")) {
            // The game has no spear of black metal.
            Game = new GameWeapons {
                Base = "SpearWolfFang",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "SpearBronze" }, { Metal.Iron, "SpearElderbark" }, { Metal.Silver, "SpearWolfFang" },
                    { Metal.BlackMetal, "SpearElderbark" }, { Metal.Mistlands, "SpearCarapace" },
                    { Metal.Flametal, "SpearSplitner" }, { Metal.Embersteel, "SpearSplitner" }, { Metal.Gold, "SpearGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SpearSplitner_Blood" }, { Gem.Iolite, "SpearSplitner_Lightning" }, { Gem.Jade, "SpearSplitner_Nature" },
                },
                WithoutGem = "SpearSplitner",
            },
            Joints = new Joints { Lead = "head", To = "tip", GemPart = 1, Headed = true, Neck = -0.22f },
            Thrown = true,
            Hold = Hold.PointForward,
            Icon = _ => IconView.Point,
            Cast = new GoldCast { Item = "VAE_GoldSpearHead", Looks = "SpearGoldUncooked", Name = "Spear Head", Weapon = "a spear", Mould = "MoldSpear" },
        };
    }
}
