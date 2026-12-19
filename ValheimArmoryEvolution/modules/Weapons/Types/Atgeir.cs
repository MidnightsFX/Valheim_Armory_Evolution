using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum AtgeirHead { Lucerne, Atgeir, Glaive, Halberd }
    internal enum AtgeirCollar { Band, Langets, Rondel, Tassel, Wolf, Dragon }
    internal enum AtgeirShaft { Straight, Wrapped, Carved, Banded }
    internal enum AtgeirButt { Cap, Spike, Knob, Ring, Wolf, Raven }

    internal static class Atgeir {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Atgeir,
            lead: new WeaponComponent<AtgeirHead, LeadStats>("Head", plain: AtgeirHead.Atgeir),
            guard: new WeaponComponent<AtgeirCollar, GuardStats>("Collar"),
            grip: new WeaponComponent<AtgeirShaft, GripStats>("Shaft")
                .Of(AtgeirShaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(AtgeirShaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(AtgeirShaft.Carved, MaterialSlot.Timber, MaterialSlot.Fittings).Of(AtgeirShaft.Banded, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings),
            end: new WeaponComponent<AtgeirButt, EndStats>("Butt")) {
            // The game has no atgeir of silver or flametal, or with an Ashlands gem.
            Game = new GameWeapons {
                Base = "AtgeirIron",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "AtgeirBronze" }, { PartMaterial.Iron, "AtgeirIron" }, { PartMaterial.Silver, "AtgeirIron" },
                    { PartMaterial.BlackMetal, "AtgeirBlackmetal" }, { PartMaterial.Mistlands, "AtgeirHimminAfl" },
                    { PartMaterial.Flametal, "AtgeirBlackmetal" }, { PartMaterial.Embersteel, "AtgeirBlackmetal" }, { PartMaterial.Gold, "AtgeirGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SpearSplitner_Blood" }, { Gem.Iolite, "SpearSplitner_Lightning" }, { Gem.Jade, "SpearSplitner_Nature" },
                },
                WithoutGem = "SpearSplitner",
            },
            Joints = new Joints { Lead = "head", To = "tip", GemPart = 1, Headed = true, GemSize = 1.2f, Neck = -0.25f },
            Hold = Hold.Leaning,
            Icon = _ => IconView.Point,
            Cast = new GoldCast { Item = "VAE_GoldAtgeirHead", Looks = "AtgeirGoldUncooked", Name = "Atgeir Head", Weapon = "an atgeir", Mould = "MoldAtgeir" },
        };
    }
}
