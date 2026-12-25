using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum GreatswordBlade { Zweihander, Greatsword, Messer, Flamberge, Executioner, Falx, Jotun }
    internal enum GreatswordGuard { Cross, Claymore, Ring, Swept, Wolf, Dragon }
    internal enum GreatswordGrip { Leather, Wire, Wood, Cord }
    internal enum GreatswordPommel { Wheel, Pear, ScentStopper, Faceted, Wolf, Raven }

    internal static class Greatsword {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Greatsword,
            lead: new WeaponComponent<GreatswordBlade, LeadStats>("Blade", plain: GreatswordBlade.Greatsword)
                .On("GreatswordBiomeMetal", GreatswordBlade.Executioner, GreatswordBlade.Falx, GreatswordBlade.Jotun),
            guard: new WeaponComponent<GreatswordGuard, GuardStats>("Guard"),
            grip: new WeaponComponent<GreatswordGrip, GripStats>("Grip")
                .Of(GreatswordGrip.Leather, MaterialSlot.Wrap, MaterialSlot.Fittings).Of(GreatswordGrip.Wire, MaterialSlot.Metal)
                .Of(GreatswordGrip.Wood, MaterialSlot.Timber, MaterialSlot.Fittings).Of(GreatswordGrip.Cord, MaterialSlot.Wrap, MaterialSlot.Fittings),
            end: new WeaponComponent<GreatswordPommel, EndStats>("Pommel")) {
            // The game has no greatsword before black metal, or of the Mistlands.
            Game = new GameWeapons {
                Base = "THSwordKrom",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "THSwordKrom" }, { PartMaterial.Iron, "THSwordKrom" }, { PartMaterial.Silver, "THSwordKrom" },
                    { PartMaterial.BlackMetal, "THSwordKrom" }, { PartMaterial.Mistlands, "THSwordKrom" },
                    { PartMaterial.Flametal, "THSwordSlayer" }, { PartMaterial.Embersteel, "THSwordSlayer" }, { PartMaterial.Gold, "THSwordGold" },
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
