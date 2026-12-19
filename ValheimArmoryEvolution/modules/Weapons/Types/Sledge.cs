using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum SledgeHead { Rune, Maul, Beaked, Spiked }
    internal enum SledgeCollar { Band, Langets, Straps, Studs, Wolf, Dragon }
    internal enum SledgeHaft { Straight, Wrapped, Banded, Carved }
    internal enum SledgeCap { Knob, Ring, Spike, Stone, Wolf, Raven }

    internal static class Sledge {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Sledge,
            lead: new WeaponComponent<SledgeHead, LeadStats>("Head", plain: SledgeHead.Maul) { Sheet = "SledgeHeadMetal" },
            guard: new WeaponComponent<SledgeCollar, GuardStats>("Collar"),
            grip: new WeaponComponent<SledgeHaft, GripStats>("Haft")
                .Of(SledgeHaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(SledgeHaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(SledgeHaft.Banded, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings).Of(SledgeHaft.Carved, MaterialSlot.Timber, MaterialSlot.Fittings),
            end: new WeaponComponent<SledgeCap, EndStats>("Cap")) {
            // The game has no sledge of bronze, silver, black metal or flametal.
            Game = new GameWeapons {
                Base = "SledgeIron",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "SledgeIron" }, { PartMaterial.Iron, "SledgeIron" }, { PartMaterial.Silver, "SledgeIron" },
                    { PartMaterial.BlackMetal, "SledgeDemolisher" }, { PartMaterial.Mistlands, "SledgeDemolisher" },
                    { PartMaterial.Flametal, "SledgeDemolisher" }, { PartMaterial.Embersteel, "SledgeDemolisher" }, { PartMaterial.Gold, "SledgeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "MaceEldnerBlood" }, { Gem.Iolite, "MaceEldnerLightning" }, { Gem.Jade, "MaceEldnerNature" },
                },
                WithoutGem = "MaceEldner",
                Combo = "Battleaxe",
            },
            Joints = new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 1, Headed = true, Round = true, GemSize = 1.5f, Neck = -0.2f },
            Icon = _ => IconView.BluntHead,
            Cast = new GoldCast { Item = "VAE_GoldSledgeHead", Looks = "SledgeGoldUncooked", Name = "Sledge Head", Weapon = "a sledge", Mould = "MoldMace2H" },
        };
    }
}
