using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum SledgeHead { Rune, Maul, Beaked, Spiked }
    internal enum SledgeCollar { Band, Langets, Straps, Studs, Wolf, Dragon }
    internal enum SledgeHaft { Straight, Wrapped, Banded, Carved }
    internal enum SledgeCap { Knob, Ring, Spike, Stone, Wolf, Raven }

    internal static class Sledge {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Sledge,
            lead: new WeaponComponent<SledgeHead, LeadMetal>("Head", plain: SledgeHead.Maul) { Sheet = "SledgeHeadMetal" },
            guard: new WeaponComponent<SledgeCollar, GuardMetal>("Collar"),
            grip: new WeaponComponent<SledgeHaft, GripMetal>("Haft"),
            end: new WeaponComponent<SledgeCap, EndMetal>("Cap")) {
            // The game has no sledge of bronze, silver, black metal or flametal.
            Game = new GameWeapons {
                Base = "SledgeIron",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "SledgeIron" }, { Metal.Iron, "SledgeIron" }, { Metal.Silver, "SledgeIron" },
                    { Metal.BlackMetal, "SledgeDemolisher" }, { Metal.Mistlands, "SledgeDemolisher" },
                    { Metal.Flametal, "SledgeDemolisher" }, { Metal.Embersteel, "SledgeDemolisher" }, { Metal.Gold, "SledgeGold" },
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
