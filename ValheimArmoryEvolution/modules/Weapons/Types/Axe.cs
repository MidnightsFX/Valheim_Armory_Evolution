using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum AxeHead { Hand, Bearded, Broad, Double }
    internal enum AxeCollar { Band, Langets, Socket, Knotwork, Wolf, Dragon }
    internal enum AxeHaft { Straight, Curved, Wrapped, Long }
    internal enum AxeCap { Flat, Knob, Ring, Spike, Wolf, Raven }

    internal static class Axe {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Axe,
            lead: new WeaponComponent<AxeHead, LeadMetal>("Head", plain: AxeHead.Bearded),
            guard: new WeaponComponent<AxeCollar, GuardMetal>("Collar"),
            grip: new WeaponComponent<AxeHaft, GripMetal>("Haft"),
            end: new WeaponComponent<AxeCap, EndMetal>("Cap")) {
            // The game has no one-handed axe of silver or flametal.
            Game = new GameWeapons {
                Base = "AxeIron",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "AxeBronze" }, { Metal.Iron, "AxeIron" }, { Metal.Silver, "AxeIron" },
                    { Metal.BlackMetal, "AxeBlackMetal" }, { Metal.Mistlands, "AxeJotunBane" },
                    { Metal.Flametal, "AxeBlackMetal" }, { Metal.Embersteel, "AxeBlackMetal" }, { Metal.Gold, "AxeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "AxeBerzerkrBlood" }, { Gem.Iolite, "AxeBerzerkrLightning" }, { Gem.Jade, "AxeBerzerkrNature" },
                },
                WithoutGem = "AxeBerzerkr",
            },
            Joints = new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 0, Headed = true },
            Icon = _ => IconView.AxeHead,
            ShowsFelling = true,
            Cast = new GoldCast { Item = "VAE_GoldAxeHead", Looks = "AxeGoldUncooked", Name = "Axe Head", Weapon = "an axe", Mould = "MoldAxe" },
        };
    }
}
