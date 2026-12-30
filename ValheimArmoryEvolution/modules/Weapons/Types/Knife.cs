using System.Collections.Generic;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum KnifeBlade { Hooked, Dagger, Seax, Kris, Jagged, Stiletto, Forked, Barbed }
    internal enum KnifeGuard { Band, Oval, Cross, Horned, Wolf, Dragon }
    internal enum KnifeHandle { Leather, Wood, Antler, Wire }
    internal enum KnifePommel { Flat, Knob, Ring, Beak, Wolf, Raven }

    internal static class Knife {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Knife,
            lead: new WeaponComponent<KnifeBlade, LeadStats>("Blade", plain: KnifeBlade.Dagger).Of(KnifeBlade.Barbed, MaterialSlot.Bone)
                .On("KnifeBiomeMetal", KnifeBlade.Jagged, KnifeBlade.Stiletto, KnifeBlade.Forked)
                .On("KnifeVanillaMetal", KnifeBlade.Barbed),
            guard: new WeaponComponent<KnifeGuard, GuardStats>("Guard"),
            grip: new WeaponComponent<KnifeHandle, GripStats>("Handle")
                .Of(KnifeHandle.Leather, MaterialSlot.Wrap, MaterialSlot.Fittings).Of(KnifeHandle.Wood, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(KnifeHandle.Antler, MaterialSlot.Bone, MaterialSlot.Fittings).Of(KnifeHandle.Wire, MaterialSlot.Metal),
            end: new WeaponComponent<KnifePommel, EndStats>("Pommel")) {
            // The game has no one-handed knife of iron, the Mistlands or flametal, nor any with a gem.
            Game = new GameWeapons {
                Base = "KnifeCopper",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "KnifeCopper" }, { PartMaterial.Iron, "KnifeChitin" }, { PartMaterial.Silver, "KnifeSilver" },
                    { PartMaterial.BlackMetal, "KnifeBlackMetal" }, { PartMaterial.Mistlands, "KnifeBlackMetal" },
                    { PartMaterial.Flametal, "KnifeBlackMetal" }, { PartMaterial.Embersteel, "KnifeBlackMetal" }, { PartMaterial.Gold, "KnifeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SwordNiedhoggBlood" }, { Gem.Iolite, "SwordNiedhoggLightning" }, { Gem.Jade, "SwordNiedhoggNature" },
                },
                WithoutGem = "SwordNiedhogg",
            },
            ComesDual = true,
            Joints = new Joints { Lead = "blade", To = "tip", GemPart = 1, GemSize = 0.75f },
            Cast = new GoldCast { Item = "VAE_GoldKnifeBlade", Looks = "KnifeGoldUncooked", Name = "Knife Blade", Weapon = "a knife", Mould = "MoldKnife" },
        };
    }
}
