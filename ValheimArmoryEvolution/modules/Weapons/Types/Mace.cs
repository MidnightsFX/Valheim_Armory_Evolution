using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum MaceHead { Knobbed, Flanged, Spiked, WarHammer, Rooted, Grinder, Censer, Crystal }
    internal enum MaceCollar { Band, Langets, Socket, Knotwork, Wolf, Dragon, Rooted, Chained, Skulls }
    internal enum MaceHaft { Straight, Wrapped, Iron, Long, Rooted, Braided, Boned }
    internal enum MaceCap { Flat, Knob, Ring, Spike, Wolf, Raven, Diamond, Peaked, Skull }

    internal static class Mace {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Mace,
            lead: new WeaponComponent<MaceHead, LeadStats>("Head", plain: MaceHead.Flanged)
                .Of(MaceHead.Rooted, MaterialSlot.Metal, MaterialSlot.Timber).On("MaceArmoryMetal", MaceHead.Rooted, MaceHead.Grinder)
                .On("MaceBiomeMetal", MaceHead.Censer, MaceHead.Crystal).WithBody("EmberBody", MaceHead.Censer),
            guard: new WeaponComponent<MaceCollar, GuardStats>("Collar")
                .Of(MaceCollar.Rooted, MaterialSlot.Metal, MaterialSlot.Timber).Of(MaceCollar.Skulls, MaterialSlot.Metal, MaterialSlot.Bones),
            grip: new WeaponComponent<MaceHaft, GripStats>("Haft")
                .Of(MaceHaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(MaceHaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(MaceHaft.Iron, MaterialSlot.Metal, MaterialSlot.Binding).Of(MaceHaft.Long, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings)
                .Of(MaceHaft.Rooted, MaterialSlot.Timber).Of(MaceHaft.Braided, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(MaceHaft.Boned, MaterialSlot.Wrap, MaterialSlot.Bones, MaterialSlot.Fittings),
            end: new WeaponComponent<MaceCap, EndStats>("Cap").Of(MaceCap.Skull, MaterialSlot.Metal, MaterialSlot.Bones)) {
            // The game has no mace of the Mistlands.
            Game = new GameWeapons {
                Base = "MaceIron",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "MaceBronze" }, { PartMaterial.Iron, "MaceIron" }, { PartMaterial.Silver, "MaceSilver" },
                    { PartMaterial.BlackMetal, "MaceNeedle" }, { PartMaterial.Mistlands, "MaceNeedle" },
                    { PartMaterial.Flametal, "MaceEldner" }, { PartMaterial.Embersteel, "MaceEldner" }, { PartMaterial.Gold, "MaceGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "MaceEldnerBlood" }, { Gem.Iolite, "MaceEldnerLightning" }, { Gem.Jade, "MaceEldnerNature" },
                },
                WithoutGem = "MaceEldner",
            },
            ComesDual = true,
            Joints = new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 3, Headed = true, Round = true, GemBand = true, GemSize = 1.2f },
            Icon = head => head == (int)MaceHead.Spiked ? IconView.SpikedHead : IconView.BluntHead,
            Cast = new GoldCast { Item = "VAE_GoldMaceHead", Looks = "MaceGoldUncooked", Name = "Mace Head", Weapon = "a mace", Mould = "MoldMace" },
        };
    }
}
