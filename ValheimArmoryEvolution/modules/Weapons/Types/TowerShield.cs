using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum TowerShieldFace { Planked, Bound, Plated, Studded }

    internal static class TowerShield {
        internal static readonly ShieldWeapon Definition = new ShieldWeapon(WeaponType.TowerShield,
            // Turned 15 degrees further out about its length than the game's: its sides curve back, and the inner one cut
            // into the upper arm at rest.
            strap: new Strap { Out = new Vector3(0.47f, -0.882f, -0.012f), Up = new Vector3(-0.161f, -0.099f, 0.982f), Hand = new Vector3(-0.098f, -0.08f, 0.081f) },
            face: new WeaponComponent<TowerShieldFace, FaceMetal>("Face", plain: TowerShieldFace.Bound),
            rim: new WeaponComponent<ShieldRim, RimMetal>("Rim")) {
            // The game has no tower shield of silver or the Mistlands, and its bronze one is of bone.
            Game = new GameWeapons {
                Base = "ShieldIronTower",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "ShieldBoneTower" }, { Metal.Iron, "ShieldIronTower" }, { Metal.Silver, "ShieldIronTower" },
                    { Metal.BlackMetal, "ShieldBlackmetalTower" }, { Metal.Mistlands, "ShieldBlackmetalTower" },
                    { Metal.Flametal, "ShieldFlametalTower" }, { Metal.Embersteel, "ShieldFlametalTower" }, { Metal.Gold, "ShieldGoldTower" },
                },
            },
            Cast = new GoldCast { Item = "VAE_GoldTowerShieldFace", Looks = "ShieldTowerGoldUncooked", Name = "Tower Shield Face", Weapon = "a tower shield", Mould = "MoldShieldTower", Gold = 15 },
        };
    }
}
