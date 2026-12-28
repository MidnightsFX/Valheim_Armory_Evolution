using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum SpearHead { OxTongue, Rooted, Winged, Hewing, Ranseur, Dragon, Jotun }
    internal enum SpearCollar { Band, Langets, Rings, Feathers, Wolf, Dragon }
    internal enum SpearShaft { Straight, Wrapped, Carved, Long }
    internal enum SpearButt { Cap, Knob, Ring, Spike, Wolf, Raven }

    internal static class Spear {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Spear,
            lead: new WeaponComponent<SpearHead, LeadStats>("Head").On("SpearForgeMetal", SpearHead.OxTongue, SpearHead.Rooted, SpearHead.Jotun)
                .Was("Leaf", SpearHead.OxTongue).Was("Javelin", SpearHead.Rooted).Was("Gungnir", SpearHead.Jotun),
            guard: new WeaponComponent<SpearCollar, GuardStats>("Collar").Of(SpearCollar.Feathers, MaterialSlot.Metal, MaterialSlot.Binding),
            grip: new WeaponComponent<SpearShaft, GripStats>("Shaft")
                .Of(SpearShaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(SpearShaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(SpearShaft.Carved, MaterialSlot.Timber, MaterialSlot.Fittings).Of(SpearShaft.Long, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings),
            end: new WeaponComponent<SpearButt, EndStats>("Butt")) {
            // The game has no spear of black metal.
            Game = new GameWeapons {
                Base = "SpearWolfFang",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "SpearBronze" }, { PartMaterial.Iron, "SpearElderbark" }, { PartMaterial.Silver, "SpearWolfFang" },
                    { PartMaterial.BlackMetal, "SpearElderbark" }, { PartMaterial.Mistlands, "SpearCarapace" },
                    { PartMaterial.Flametal, "SpearSplitner" }, { PartMaterial.Embersteel, "SpearSplitner" }, { PartMaterial.Gold, "SpearGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SpearSplitner_Blood" }, { Gem.Iolite, "SpearSplitner_Lightning" }, { Gem.Jade, "SpearSplitner_Nature" },
                },
                WithoutGem = "SpearSplitner",
            },
            Joints = new Joints { Lead = "head", To = "tip", GemPart = 1, Headed = true, Neck = -0.22f },
            Lunges = true,
            Hold = Hold.PointForward,
            Icon = _ => IconView.Point,
            Cast = new GoldCast { Item = "VAE_GoldSpearHead", Looks = "SpearGoldUncooked", Name = "Spear Head", Weapon = "a spear", Mould = "MoldSpear" },
        };
    }
}
