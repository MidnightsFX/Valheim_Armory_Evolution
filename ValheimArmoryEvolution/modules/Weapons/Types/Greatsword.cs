using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum GreatswordBlade { Zweihander, Greatsword, Messer, Flamberge }
    internal enum GreatswordGuard { Cross, Claymore, Ring, Swept, Wolf, Dragon }
    internal enum GreatswordGrip { Leather, Wire, Wood, Cord }
    internal enum GreatswordPommel { Wheel, Pear, ScentStopper, Faceted, Wolf, Raven }

    internal static class Greatsword {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Greatsword,
            lead: new WeaponComponent<GreatswordBlade, LeadMetal>("Blade", plain: GreatswordBlade.Greatsword),
            guard: new WeaponComponent<GreatswordGuard, GuardMetal>("Guard"),
            grip: new WeaponComponent<GreatswordGrip, GripMetal>("Grip"),
            end: new WeaponComponent<GreatswordPommel, EndMetal>("Pommel")) {
            // The game has no greatsword before black metal, or of the Mistlands.
            Game = new GameWeapons {
                Base = "THSwordKrom",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "THSwordKrom" }, { Metal.Iron, "THSwordKrom" }, { Metal.Silver, "THSwordKrom" },
                    { Metal.BlackMetal, "THSwordKrom" }, { Metal.Mistlands, "THSwordKrom" },
                    { Metal.Flametal, "THSwordSlayer" }, { Metal.Embersteel, "THSwordSlayer" }, { Metal.Gold, "THSwordGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "THSwordSlayerBlood" }, { Gem.Iolite, "THSwordSlayerLightning" }, { Gem.Jade, "THSwordSlayerNature" },
                },
                WithoutGem = "THSwordSlayer",
            },
            Joints = new Joints { Lead = "blade", To = "tip", GemPart = 1, GemSize = 1.2f },
            Hold = Hold.Straight,
            Cast = new GoldCast { Item = "VAE_GoldGreatswordBlade", Looks = "THSwordGoldUncooked", Name = "Greatsword Blade", Weapon = "a greatsword", Mould = "MoldSword2H" },
        };
    }
}
