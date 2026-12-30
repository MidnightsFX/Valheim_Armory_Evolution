using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum AxeHead { Hand, Bearded, Broad, Double, Poll, Cleaver, Toothed, Beaked, Pronged }
    internal enum AxeCollar { Band, Langets, Socket, Knotwork, Wolf, Dragon }
    internal enum AxeHaft { Straight, Curved, Wrapped, Long }
    internal enum AxeCap { Flat, Knob, Ring, Spike, Wolf, Raven }

    internal static class Axe {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Axe,
            lead: new WeaponComponent<AxeHead, LeadStats>("Head", plain: AxeHead.Bearded)
                .On("AxeBiomeMetal", AxeHead.Poll, AxeHead.Cleaver, AxeHead.Toothed)
                .On("AxeVanillaMetal", AxeHead.Beaked, AxeHead.Pronged),
            guard: new WeaponComponent<AxeCollar, GuardStats>("Collar"),
            grip: new WeaponComponent<AxeHaft, GripStats>("Haft")
                .Of(AxeHaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(AxeHaft.Curved, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(AxeHaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings).Of(AxeHaft.Long, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings),
            end: new WeaponComponent<AxeCap, EndStats>("Cap")) {
            // The game has no one-handed axe of silver or flametal.
            Game = new GameWeapons {
                Base = "AxeIron",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "AxeBronze" }, { PartMaterial.Iron, "AxeIron" }, { PartMaterial.Silver, "AxeIron" },
                    { PartMaterial.BlackMetal, "AxeBlackMetal" }, { PartMaterial.Mistlands, "AxeJotunBane" },
                    { PartMaterial.Flametal, "AxeBlackMetal" }, { PartMaterial.Embersteel, "AxeBlackMetal" }, { PartMaterial.Gold, "AxeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "AxeBerzerkrBlood" }, { Gem.Iolite, "AxeBerzerkrLightning" }, { Gem.Jade, "AxeBerzerkrNature" },
                },
                WithoutGem = "AxeBerzerkr",
            },
            ComesDual = true,
            Joints = new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 0, Headed = true },
            Icon = _ => IconView.AxeHead,
            Works = new[] { ("$vae_stat_fells", 4) },
            Cast = new GoldCast { Item = "VAE_GoldAxeHead", Looks = "AxeGoldUncooked", Name = "Axe Head", Weapon = "an axe", Mould = "MoldAxe" },
        };
    }
}
