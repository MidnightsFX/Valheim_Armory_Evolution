using System.Collections.Generic;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum KnifeBlade { Hooked, Dagger, Seax, Kris }
    internal enum KnifeGuard { Band, Oval, Cross, Horned, Wolf, Dragon }
    internal enum KnifeHandle { Leather, Wood, Antler, Wire }
    internal enum KnifePommel { Flat, Knob, Ring, Beak, Wolf, Raven }

    internal static class Knife {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Knife,
            lead: new WeaponComponent<KnifeBlade, LeadMetal>("Blade", plain: KnifeBlade.Dagger),
            guard: new WeaponComponent<KnifeGuard, GuardMetal>("Guard"),
            grip: new WeaponComponent<KnifeHandle, GripMetal>("Handle"),
            end: new WeaponComponent<KnifePommel, EndMetal>("Pommel")) {
            // The game has no one-handed knife of iron, the Mistlands or flametal, nor any with a gem.
            Game = new GameWeapons {
                Base = "KnifeCopper",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "KnifeCopper" }, { Metal.Iron, "KnifeChitin" }, { Metal.Silver, "KnifeSilver" },
                    { Metal.BlackMetal, "KnifeBlackMetal" }, { Metal.Mistlands, "KnifeBlackMetal" },
                    { Metal.Flametal, "KnifeBlackMetal" }, { Metal.Embersteel, "KnifeBlackMetal" }, { Metal.Gold, "KnifeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SwordNiedhoggBlood" }, { Gem.Iolite, "SwordNiedhoggLightning" }, { Gem.Jade, "SwordNiedhoggNature" },
                },
                WithoutGem = "SwordNiedhogg",
            },
            Joints = new Joints { Lead = "blade", To = "tip", GemPart = 1, GemSize = 0.75f },
            Cast = new GoldCast { Item = "VAE_GoldKnifeBlade", Looks = "KnifeGoldUncooked", Name = "Knife Blade", Weapon = "a knife", Mould = "MoldKnife" },
        };
    }
}
