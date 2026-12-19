using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum KiteShieldFace { Plain, Banded, Plated, Spined }
    internal enum KiteShieldRim { Band, Notched, Cornered, Bones, Spiked, Segmented, Chained, Vined, Winged }
    internal enum KiteShieldEmblem { Rivets, Ring, Knot, Raven }

    internal static class KiteShield {
        internal static readonly ShieldWeapon Definition = new ShieldWeapon(WeaponType.KiteShield,
            strap: new Strap { Out = new Vector3(0.37f, -0.929f, 0f), Up = new Vector3(0f, 0f, 1f), Hand = new Vector3(-0.07f, -0.095f, 0.34f) },
            // A face of metal, of boards or of scales, each on a layout of its own.
            face: new WeaponComponent<KiteShieldFace, FaceStats>("Face", plain: KiteShieldFace.Banded, kinds: MaterialKind.Metal | MaterialKind.Wood | MaterialKind.Scale) {
                Sheet = "KiteShieldFaceMetal", KindSheets = { [MaterialKind.Wood] = "KiteShieldBoards", [MaterialKind.Scale] = "KiteShieldScales" },
            },
            rim: ShieldWeapon.RimWithBones(KiteShieldRim.Bones),
            emblem: new WeaponComponent<KiteShieldEmblem, FittingStats>("Emblem")) {
            // The game has no kite shield but the Serpentscale, so the others are its tower shields.
            Game = new GameWeapons {
                Base = "ShieldSerpentscale",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "ShieldBoneTower" }, { PartMaterial.Iron, "ShieldIronTower" }, { PartMaterial.Silver, "ShieldSerpentscale" },
                    { PartMaterial.BlackMetal, "ShieldBlackmetalTower" }, { PartMaterial.Mistlands, "ShieldBlackmetalTower" },
                    { PartMaterial.Flametal, "ShieldFlametalTower" }, { PartMaterial.Embersteel, "ShieldFlametalTower" }, { PartMaterial.Gold, "ShieldGoldTower" },
                    { PartMaterial.Wood, "ShieldWoodTower" }, { PartMaterial.Corewood, "ShieldWoodTower" }, { PartMaterial.Finewood, "ShieldWoodTower" }, { PartMaterial.AncientBark, "ShieldWoodTower" },
                    { PartMaterial.TarredWood, "ShieldWoodTower" }, { PartMaterial.YggdrasilWood, "ShieldWoodTower" }, { PartMaterial.Ashwood, "ShieldWoodTower" }, { PartMaterial.Timberwood, "ShieldWoodTower" },
                    { PartMaterial.SerpentScale, "ShieldSerpentscale" },
                },
            },
            Cast = new GoldCast { Item = "VAE_GoldKiteShieldFace", Looks = "ShieldTowerGoldUncooked", Name = "Kite Shield Face", Weapon = "a kite shield", Mould = "MoldShieldTower", Gold = 15 },
        };
    }
}
