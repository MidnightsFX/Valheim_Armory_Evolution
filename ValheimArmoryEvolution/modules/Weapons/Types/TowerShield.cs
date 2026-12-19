using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum TowerShieldFace { Plain, Bound, Plated, Studded, Waisted, Crowned }
    internal enum TowerShieldRim { Capped, Framed, Bones, Chained, Vined, Winged }
    internal enum TowerShieldEmblem { Rivets, Ring, Knot, Raven }

    internal static class TowerShield {
        internal static readonly ShieldWeapon Definition = new ShieldWeapon(WeaponType.TowerShield,
            // Turned 15 degrees further out about its length than the game's: its sides curve back, and the inner one cut
            // into the upper arm at rest.
            strap: new Strap { Out = new Vector3(0.47f, -0.882f, -0.012f), Up = new Vector3(-0.161f, -0.099f, 0.982f), Hand = new Vector3(-0.098f, -0.08f, 0.081f) },
            // A face of metal, of boards or of scales, each on a layout of its own.
            face: new WeaponComponent<TowerShieldFace, FaceStats>("Face", plain: TowerShieldFace.Bound, kinds: MaterialKind.Metal | MaterialKind.Wood | MaterialKind.Scale) {
                Sheet = "TowerShieldFaceMetal", KindSheets = { [MaterialKind.Wood] = "TowerShieldBoards", [MaterialKind.Scale] = "TowerShieldScales" },
            },
            rim: ShieldWeapon.RimWithBones(TowerShieldRim.Bones),
            emblem: new WeaponComponent<TowerShieldEmblem, FittingStats>("Emblem")) {
            // The game has no tower shield of silver or the Mistlands, and its bronze one is of bone.
            Game = new GameWeapons {
                Base = "ShieldIronTower",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "ShieldBoneTower" }, { PartMaterial.Iron, "ShieldIronTower" }, { PartMaterial.Silver, "ShieldIronTower" },
                    { PartMaterial.BlackMetal, "ShieldBlackmetalTower" }, { PartMaterial.Mistlands, "ShieldBlackmetalTower" },
                    { PartMaterial.Flametal, "ShieldFlametalTower" }, { PartMaterial.Embersteel, "ShieldFlametalTower" }, { PartMaterial.Gold, "ShieldGoldTower" },
                    { PartMaterial.Wood, "ShieldWoodTower" }, { PartMaterial.Corewood, "ShieldWoodTower" }, { PartMaterial.Finewood, "ShieldWoodTower" }, { PartMaterial.AncientBark, "ShieldWoodTower" },
                    { PartMaterial.TarredWood, "ShieldWoodTower" }, { PartMaterial.YggdrasilWood, "ShieldWoodTower" }, { PartMaterial.Ashwood, "ShieldWoodTower" }, { PartMaterial.Timberwood, "ShieldWoodTower" },
                    { PartMaterial.SerpentScale, "ShieldSerpentscale" },
                },
            },
            Cast = new GoldCast { Item = "VAE_GoldTowerShieldFace", Looks = "ShieldTowerGoldUncooked", Name = "Tower Shield Face", Weapon = "a tower shield", Mould = "MoldShieldTower", Gold = 15 },
        };
    }
}
