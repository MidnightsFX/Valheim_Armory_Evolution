using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum KiteShieldFace { Leather, Banded, Plated, Scaled }

    internal static class KiteShield {
        internal static readonly ShieldWeapon Definition = new ShieldWeapon(WeaponType.KiteShield,
            strap: new Strap { Out = new Vector3(0.37f, -0.929f, 0f), Up = new Vector3(0f, 0f, 1f), Hand = new Vector3(-0.07f, -0.095f, 0.34f) },
            face: new WeaponComponent<KiteShieldFace, FaceMetal>("Face", plain: KiteShieldFace.Banded),
            rim: new WeaponComponent<ShieldRim, RimMetal>("Rim")) {
            // The game has no kite shield but the Serpentscale, so the others are its tower shields.
            Game = new GameWeapons {
                Base = "ShieldSerpentscale",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "ShieldBoneTower" }, { Metal.Iron, "ShieldIronTower" }, { Metal.Silver, "ShieldSerpentscale" },
                    { Metal.BlackMetal, "ShieldBlackmetalTower" }, { Metal.Mistlands, "ShieldBlackmetalTower" },
                    { Metal.Flametal, "ShieldFlametalTower" }, { Metal.Embersteel, "ShieldFlametalTower" }, { Metal.Gold, "ShieldGoldTower" },
                },
            },
            Cast = new GoldCast { Item = "VAE_GoldKiteShieldFace", Looks = "ShieldTowerGoldUncooked", Name = "Kite Shield Face", Weapon = "a kite shield", Mould = "MoldShieldTower", Gold = 15 },
        };
    }
}
