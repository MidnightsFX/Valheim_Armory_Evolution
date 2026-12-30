using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum BattleaxeHead { Bearded, Dane, Double, Moon, Openwork, Slab, Slanted, Caged, Splitter }
    internal enum BattleaxeCollar { Band, Langets, Rivets, Knotwork, Wolf, Dragon }
    internal enum BattleaxeHaft { Straight, Wrapped, Carved, Banded }
    internal enum BattleaxeCap { Cap, Spike, Knob, Ring, Wolf, Raven }

    internal static class Battleaxe {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Battleaxe,
            lead: new WeaponComponent<BattleaxeHead, LeadStats>("Head", plain: BattleaxeHead.Dane)
                .On("BattleaxeBiomeMetal", BattleaxeHead.Openwork, BattleaxeHead.Slab, BattleaxeHead.Slanted)
                .On("BattleaxeVanillaMetal", BattleaxeHead.Caged, BattleaxeHead.Splitter),
            guard: new WeaponComponent<BattleaxeCollar, GuardStats>("Collar"),
            grip: new WeaponComponent<BattleaxeHaft, GripStats>("Haft")
                .Of(BattleaxeHaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(BattleaxeHaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(BattleaxeHaft.Carved, MaterialSlot.Timber, MaterialSlot.Fittings).Of(BattleaxeHaft.Banded, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings),
            end: new WeaponComponent<BattleaxeCap, EndStats>("Cap")) {
            // The game has no battleaxe of bronze or flametal.
            Game = new GameWeapons {
                Base = "Battleaxe",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "Battleaxe" }, { PartMaterial.Iron, "Battleaxe" }, { PartMaterial.Silver, "BattleaxeCrystal" },
                    { PartMaterial.BlackMetal, "BattleaxeBlackmetal" }, { PartMaterial.Mistlands, "BattleaxeSkullSplittur" },
                    { PartMaterial.Flametal, "BattleaxeSkullSplittur" }, { PartMaterial.Embersteel, "BattleaxeSkullSplittur" }, { PartMaterial.Gold, "BattleaxeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "AxeBerzerkrBlood" }, { Gem.Iolite, "AxeBerzerkrLightning" }, { Gem.Jade, "AxeBerzerkrNature" },
                },
                WithoutGem = "AxeBerzerkr",
            },
            Joints = new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 0, Headed = true, GemSize = 1.2f, Neck = -0.2f },
            Hold = Hold.Straight,
            Icon = _ => IconView.AxeHead,
            Works = new[] { ("$vae_stat_fells", 4) },
            Cast = new GoldCast { Item = "VAE_GoldBattleaxeHead", Looks = "BattleaxeGoldUncooked", Name = "Battleaxe Head", Weapon = "a battleaxe", Mould = "MoldAxe2H" },
        };
    }
}
