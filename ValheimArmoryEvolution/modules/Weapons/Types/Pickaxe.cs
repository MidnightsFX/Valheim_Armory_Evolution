using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum PickaxeHead { Miner, Mattock, Breaker, Beak, Antler, Dragon, Tusked }
    internal enum PickaxeCollar { Band, Langets, Straps, Knotwork, Wolf, Dragon }
    internal enum PickaxeHaft { Straight, Wrapped, Banded, Twisted, Boned }
    internal enum PickaxeCap { Cap, Knob, Spike, Ring, Raven, Skull }

    internal static class Pickaxe {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Pickaxe,
            lead: new WeaponComponent<PickaxeHead, LeadStats>("Head", plain: PickaxeHead.Miner)
                .Of(PickaxeHead.Breaker, MaterialSlot.Metal, MaterialSlot.Binding).Of(PickaxeHead.Antler, MaterialSlot.Metal, MaterialSlot.Bones, MaterialSlot.Binding)
                .On("PickaxeBiomeMetal", PickaxeHead.Tusked),
            guard: new WeaponComponent<PickaxeCollar, GuardStats>("Collar").Of(PickaxeCollar.Straps, MaterialSlot.Metal, MaterialSlot.Binding),
            grip: new WeaponComponent<PickaxeHaft, GripStats>("Haft")
                .Of(PickaxeHaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(PickaxeHaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(PickaxeHaft.Banded, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings).Of(PickaxeHaft.Twisted, MaterialSlot.Metal, MaterialSlot.Binding)
                .Of(PickaxeHaft.Boned, MaterialSlot.Wrap, MaterialSlot.Bones, MaterialSlot.Fittings),
            end: new WeaponComponent<PickaxeCap, EndStats>("Cap").Of(PickaxeCap.Skull, MaterialSlot.Metal, MaterialSlot.Bones)) {
            // The game has pickaxes of bronze, iron and black metal, and none with a gem.
            Game = new GameWeapons {
                Base = "PickaxeIron",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "PickaxeBronze" }, { PartMaterial.Iron, "PickaxeIron" }, { PartMaterial.Silver, "PickaxeIron" },
                    { PartMaterial.BlackMetal, "PickaxeBlackMetal" }, { PartMaterial.Mistlands, "PickaxeBlackMetal" },
                    { PartMaterial.Flametal, "PickaxeBlackMetal" }, { PartMaterial.Embersteel, "PickaxeBlackMetal" }, { PartMaterial.Gold, "PickaxeBlackMetal" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "AxeBerzerkrBlood" }, { Gem.Iolite, "AxeBerzerkrLightning" }, { Gem.Jade, "AxeBerzerkrNature" },
                },
                WithoutGem = "AxeBerzerkr",
                Bloodlit = "BattleaxeGold",
            },
            Joints = new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 0, Headed = true, Across = true, GemSize = 1.2f, Neck = -0.2f },
            Icon = _ => IconView.AxeHead,
            // The game hangs it where battleaxes go, which puts the haft over the head. This is down the back until it ends at the shoulder, and a little out from it and to the left.
            BackOffset = new Vector3(0.00155f, 0.0008f, 0.0045f),
            Works = new[] { ("$vae_stat_mines_silver", 2), ("$vae_stat_mines_flametal", 3), ("$vae_stat_mines_gold", 5) },
            // The game has no mould for one.
            Cast = new GoldCast { Item = "VAE_GoldPickaxeHead", Looks = "BattleaxeGoldUncooked", Name = "Pickaxe Head", Weapon = "a pickaxe", Mould = "MoldAxe2H" },
        };
    }
}
