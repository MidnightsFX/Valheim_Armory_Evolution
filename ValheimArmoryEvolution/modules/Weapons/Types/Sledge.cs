using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum SledgeHead { Rune, Maul, Beaked, Spiked, Rooted, Pierced, Bound }
    internal enum SledgeCollar { Band, Langets, Straps, Studs, Wolf, Dragon, Rooted, Chained, Skulls, Diamond }
    internal enum SledgeHaft { Straight, Wrapped, Banded, Carved, Rooted, Braided, Boned, Caged }
    internal enum SledgeCap { Knob, Ring, Spike, Stone, Wolf, Raven, Diamond, Peaked, Skull, Rooted }

    internal static class Sledge {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Sledge,
            lead: new WeaponComponent<SledgeHead, LeadStats>("Head", plain: SledgeHead.Maul) { Sheet = "SledgeHeadMetal" }
                .Of(SledgeHead.Rooted, MaterialSlot.Metal, MaterialSlot.Timber).Of(SledgeHead.Bound, MaterialSlot.Metal, MaterialSlot.Binding)
                .On("SledgeArmoryMetal", SledgeHead.Rooted, SledgeHead.Pierced, SledgeHead.Bound),
            guard: new WeaponComponent<SledgeCollar, GuardStats>("Collar")
                .Of(SledgeCollar.Straps, MaterialSlot.Metal, MaterialSlot.Binding).Of(SledgeCollar.Rooted, MaterialSlot.Metal, MaterialSlot.Timber).Of(SledgeCollar.Skulls, MaterialSlot.Metal, MaterialSlot.Bones),
            grip: new WeaponComponent<SledgeHaft, GripStats>("Haft")
                .Of(SledgeHaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(SledgeHaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(SledgeHaft.Banded, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings).Of(SledgeHaft.Carved, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(SledgeHaft.Rooted, MaterialSlot.Timber).Of(SledgeHaft.Braided, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(SledgeHaft.Boned, MaterialSlot.Wrap, MaterialSlot.Bones, MaterialSlot.Fittings).Of(SledgeHaft.Caged, MaterialSlot.Metal, MaterialSlot.Binding),
            end: new WeaponComponent<SledgeCap, EndStats>("Cap")
                .Of(SledgeCap.Skull, MaterialSlot.Metal, MaterialSlot.Bones).Of(SledgeCap.Rooted, MaterialSlot.Metal, MaterialSlot.Timber)) {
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
