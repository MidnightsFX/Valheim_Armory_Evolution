using System.Collections.Generic;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum SwordBlade { Short, Arming, Broad, Long, Seeker, Charred, Rime, Falchion, Riven }
    internal enum SwordGuard { Bar, Boat, Lobed, DownCurved, UpCurved, Disc, Wolf, Dragon }
    internal enum SwordGrip { Leather, Wire, Wood, LongGrip }
    internal enum SwordPommel { ThreeLobe, FiveLobe, TeaCosy, BrazilNut, Disc, Ring, Boat, Faceted, Wolf, Raven }

    internal static class Sword {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Sword,
            lead: new WeaponComponent<SwordBlade, LeadStats>("Blade", plain: SwordBlade.Arming)
                .On("SwordBiomeMetal", SwordBlade.Seeker, SwordBlade.Charred, SwordBlade.Rime)
                .On("SwordVanillaMetal", SwordBlade.Falchion, SwordBlade.Riven),
            guard: new WeaponComponent<SwordGuard, GuardStats>("Guard"),
            grip: new WeaponComponent<SwordGrip, GripStats>("Grip")
                .Of(SwordGrip.Leather, MaterialSlot.Wrap, MaterialSlot.Fittings).Of(SwordGrip.Wire, MaterialSlot.Metal)
                .Of(SwordGrip.Wood, MaterialSlot.Timber, MaterialSlot.Fittings).Of(SwordGrip.LongGrip, MaterialSlot.Wrap, MaterialSlot.Fittings),
            end: new WeaponComponent<SwordPommel, EndStats>("Pommel")) {
            Game = new GameWeapons {
                Base = "SwordIron",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "SwordBronze" }, { PartMaterial.Iron, "SwordIron" }, { PartMaterial.Silver, "SwordSilver" },
                    { PartMaterial.BlackMetal, "SwordBlackmetal" }, { PartMaterial.Mistlands, "SwordMistwalker" },
                    { PartMaterial.Flametal, "SwordNiedhogg" }, { PartMaterial.Embersteel, "SwordNiedhogg" }, { PartMaterial.Gold, "SwordGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SwordNiedhoggBlood" }, { Gem.Iolite, "SwordNiedhoggLightning" }, { Gem.Jade, "SwordNiedhoggNature" },
                },
                WithoutGem = "SwordNiedhogg",
            },
            ComesDual = true,
            Joints = new Joints { Lead = "blade", To = "tip", GemPart = 1 },
            Cast = new GoldCast { Item = "VAE_GoldBlade", Looks = "SwordGoldUncooked", Name = "Blade", Weapon = "a sword", Mould = "MoldSword" },
        };
    }
}
