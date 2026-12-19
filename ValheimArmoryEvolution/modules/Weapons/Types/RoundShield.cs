using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum RoundShieldFace { Plain, Banded, Whorled, Spoked }
    internal enum RoundShieldRim { Band, Rawhide, Studded, Double, Chained, Vined, Winged, Bolted, Clamped }
    internal enum RoundShieldEmblem { Rivets, Ring, Knot, Raven }

    internal static class RoundShield {
        internal static readonly ShieldWeapon Definition = new ShieldWeapon(WeaponType.RoundShield,
            strap: new Strap { Out = new Vector3(0.298f, -0.954f, -0.02f), Up = new Vector3(-0.185f, -0.078f, 0.98f), Hand = new Vector3(0f, -0.095f, 0f) },
            // A face of metal, of boards or of scales, each on a layout of its own.
            face: new WeaponComponent<RoundShieldFace, FaceStats>("Face", plain: RoundShieldFace.Banded, kinds: MaterialKind.Metal | MaterialKind.Wood | MaterialKind.Scale) {
                Sheet = "RoundShieldFaceMetal", KindSheets = { [MaterialKind.Wood] = "RoundShieldBoards", [MaterialKind.Scale] = "RoundShieldScales" },
            },
            rim: new WeaponComponent<RoundShieldRim, RimStats>("Rim"),
            emblem: new WeaponComponent<RoundShieldEmblem, FittingStats>("Emblem")) {
            // The game has no round shield of bronze, and its only wooden ones are the first two.
            Game = new GameWeapons {
                Base = "ShieldBanded",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "ShieldBronzeBuckler" }, { PartMaterial.Iron, "ShieldBanded" }, { PartMaterial.Silver, "ShieldSilver" },
                    { PartMaterial.BlackMetal, "ShieldBlackmetal" }, { PartMaterial.Mistlands, "ShieldCarapace" },
                    { PartMaterial.Flametal, "ShieldFlametal" }, { PartMaterial.Embersteel, "ShieldFlametal" }, { PartMaterial.Gold, "ShieldGold" },
                    { PartMaterial.Wood, "ShieldWood" }, { PartMaterial.Corewood, "ShieldWood" }, { PartMaterial.Finewood, "ShieldBanded" }, { PartMaterial.AncientBark, "ShieldBanded" },
                    { PartMaterial.TarredWood, "ShieldBanded" }, { PartMaterial.YggdrasilWood, "ShieldBanded" }, { PartMaterial.Ashwood, "ShieldBanded" }, { PartMaterial.Timberwood, "ShieldBanded" },
                    { PartMaterial.SerpentScale, "ShieldSerpentscale" },
                },
            },
            LeadsGroup = true,
            Cast = new GoldCast { Item = "VAE_GoldRoundShieldFace", Looks = "ShieldRoundGoldUncooked", Name = "Round Shield Face", Weapon = "a round shield", Mould = "MoldShieldRound", Gold = 11 },
        };
    }
}
