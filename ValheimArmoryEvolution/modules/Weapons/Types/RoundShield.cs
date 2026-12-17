using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum RoundShieldFace { Planked, Banded, Plated, Spoked }

    internal static class RoundShield {
        internal static readonly ShieldWeapon Definition = new ShieldWeapon(WeaponType.RoundShield,
            strap: new Strap { Out = new Vector3(0.298f, -0.954f, -0.02f), Up = new Vector3(-0.185f, -0.078f, 0.98f), Hand = new Vector3(0f, -0.095f, 0f) },
            face: new WeaponComponent<RoundShieldFace, FaceMetal>("Face", plain: RoundShieldFace.Banded),
            rim: new WeaponComponent<ShieldRim, RimMetal>("Rim")) {
            // The game has no round shield of bronze.
            Game = new GameWeapons {
                Base = "ShieldBanded",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "ShieldBronzeBuckler" }, { Metal.Iron, "ShieldBanded" }, { Metal.Silver, "ShieldSilver" },
                    { Metal.BlackMetal, "ShieldBlackmetal" }, { Metal.Mistlands, "ShieldCarapace" },
                    { Metal.Flametal, "ShieldFlametal" }, { Metal.Embersteel, "ShieldFlametal" }, { Metal.Gold, "ShieldGold" },
                },
            },
            LeadsGroup = true,
            Cast = new GoldCast { Item = "VAE_GoldRoundShieldFace", Looks = "ShieldRoundGoldUncooked", Name = "Round Shield Face", Weapon = "a round shield", Mould = "MoldShieldRound", Gold = 11 },
        };
    }
}
