using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum MaceHead { Knobbed, Flanged, Spiked, WarHammer }
    internal enum MaceCollar { Band, Langets, Socket, Knotwork, Wolf, Dragon }
    internal enum MaceHaft { Straight, Wrapped, Iron, Long }
    internal enum MaceCap { Flat, Knob, Ring, Spike, Wolf, Raven }

    internal static class Mace {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Mace,
            lead: new WeaponComponent<MaceHead, LeadMetal>("Head", plain: MaceHead.Flanged),
            guard: new WeaponComponent<MaceCollar, GuardMetal>("Collar"),
            grip: new WeaponComponent<MaceHaft, GripMetal>("Haft"),
            end: new WeaponComponent<MaceCap, EndMetal>("Cap")) {
            // The game has no mace of the Mistlands.
            Game = new GameWeapons {
                Base = "MaceIron",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "MaceBronze" }, { Metal.Iron, "MaceIron" }, { Metal.Silver, "MaceSilver" },
                    { Metal.BlackMetal, "MaceNeedle" }, { Metal.Mistlands, "MaceNeedle" },
                    { Metal.Flametal, "MaceEldner" }, { Metal.Embersteel, "MaceEldner" }, { Metal.Gold, "MaceGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "MaceEldnerBlood" }, { Gem.Iolite, "MaceEldnerLightning" }, { Gem.Jade, "MaceEldnerNature" },
                },
                WithoutGem = "MaceEldner",
            },
            Joints = new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 3, Headed = true, Round = true, GemBand = true, GemSize = 1.2f },
            Icon = head => head == (int)MaceHead.Spiked ? IconView.SpikedHead : IconView.BluntHead,
            Cast = new GoldCast { Item = "VAE_GoldMaceHead", Looks = "MaceGoldUncooked", Name = "Mace Head", Weapon = "a mace", Mould = "MoldMace" },
        };
    }
}
