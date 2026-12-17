using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum BattleaxeHead { Bearded, Dane, Double, Moon }
    internal enum BattleaxeCollar { Band, Langets, Rivets, Knotwork, Wolf, Dragon }
    internal enum BattleaxeHaft { Straight, Wrapped, Carved, Banded }
    internal enum BattleaxeCap { Cap, Spike, Knob, Ring, Wolf, Raven }

    internal static class Battleaxe {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Battleaxe,
            lead: new WeaponComponent<BattleaxeHead, LeadMetal>("Head", plain: BattleaxeHead.Dane),
            guard: new WeaponComponent<BattleaxeCollar, GuardMetal>("Collar"),
            grip: new WeaponComponent<BattleaxeHaft, GripMetal>("Haft"),
            end: new WeaponComponent<BattleaxeCap, EndMetal>("Cap")) {
            // The game has no battleaxe of bronze or flametal.
            Game = new GameWeapons {
                Base = "Battleaxe",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "Battleaxe" }, { Metal.Iron, "Battleaxe" }, { Metal.Silver, "BattleaxeCrystal" },
                    { Metal.BlackMetal, "BattleaxeBlackmetal" }, { Metal.Mistlands, "BattleaxeSkullSplittur" },
                    { Metal.Flametal, "BattleaxeSkullSplittur" }, { Metal.Embersteel, "BattleaxeSkullSplittur" }, { Metal.Gold, "BattleaxeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "AxeBerzerkrBlood" }, { Gem.Iolite, "AxeBerzerkrLightning" }, { Gem.Jade, "AxeBerzerkrNature" },
                },
                WithoutGem = "AxeBerzerkr",
            },
            Joints = new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 0, Headed = true, GemSize = 1.2f, Neck = -0.2f },
            Hold = Hold.Straight,
            Icon = _ => IconView.AxeHead,
            Cast = new GoldCast { Item = "VAE_GoldBattleaxeHead", Looks = "BattleaxeGoldUncooked", Name = "Battleaxe Head", Weapon = "a battleaxe", Mould = "MoldAxe2H" },
        };
    }
}
