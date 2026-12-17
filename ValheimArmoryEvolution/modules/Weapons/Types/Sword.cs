using System.Collections.Generic;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum SwordBlade { Short, Arming, Broad, Long }
    internal enum SwordGuard { Bar, Boat, Lobed, DownCurved, UpCurved, Disc, Wolf, Dragon }
    internal enum SwordGrip { Leather, Wire, Wood, LongGrip }
    internal enum SwordPommel { ThreeLobe, FiveLobe, TeaCosy, BrazilNut, Disc, Ring, Boat, Faceted, Wolf, Raven }

    internal static class Sword {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Sword,
            lead: new WeaponComponent<SwordBlade, LeadMetal>("Blade", plain: SwordBlade.Arming),
            guard: new WeaponComponent<SwordGuard, GuardMetal>("Guard"),
            grip: new WeaponComponent<SwordGrip, GripMetal>("Grip"),
            end: new WeaponComponent<SwordPommel, EndMetal>("Pommel")) {
            Game = new GameWeapons {
                Base = "SwordIron",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "SwordBronze" }, { Metal.Iron, "SwordIron" }, { Metal.Silver, "SwordSilver" },
                    { Metal.BlackMetal, "SwordBlackmetal" }, { Metal.Mistlands, "SwordMistwalker" },
                    { Metal.Flametal, "SwordNiedhogg" }, { Metal.Embersteel, "SwordNiedhogg" }, { Metal.Gold, "SwordGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SwordNiedhoggBlood" }, { Gem.Iolite, "SwordNiedhoggLightning" }, { Gem.Jade, "SwordNiedhoggNature" },
                },
                WithoutGem = "SwordNiedhogg",
            },
            Joints = new Joints { Lead = "blade", To = "tip", GemPart = 1 },
            Cast = new GoldCast { Item = "VAE_GoldBlade", Looks = "SwordGoldUncooked", Name = "Blade", Weapon = "a sword", Mould = "MoldSword" },
        };
    }
}
