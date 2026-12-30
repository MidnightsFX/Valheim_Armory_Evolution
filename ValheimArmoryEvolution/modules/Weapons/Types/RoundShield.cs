using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum RoundShieldFace { Plain, Banded, Whorled, Spoked, Branching, Coiled, Star, Rooted, Shelled }
    internal enum RoundShieldRim { Band, Rawhide, Studded, Double, Chained, Vined, Winged, Bolted, Clamped }
    internal enum RoundShieldEmblem { Rivets, Ring, Knot, Raven }

    internal static class RoundShield {
        internal static readonly ShieldWeapon Definition = new ShieldWeapon(WeaponType.RoundShield,
            strap: new Strap { Out = new Vector3(0.298f, -0.954f, -0.02f), Up = new Vector3(-0.185f, -0.078f, 0.98f), Hand = new Vector3(0f, -0.095f, 0f) },
            face: ShieldWeapon.FaceOf(WeaponType.RoundShield, RoundShieldFace.Banded)
                .Of(RoundShieldFace.Banded, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .Of(RoundShieldFace.Whorled, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .Of(RoundShieldFace.Spoked, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .Of(RoundShieldFace.Branching, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .Of(RoundShieldFace.Coiled, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .Of(RoundShieldFace.Star, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .Of(RoundShieldFace.Rooted, MaterialSlot.Face, MaterialSlot.Roots, MaterialSlot.Backing)
                .Of(RoundShieldFace.Shelled, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .On("RoundShieldBiomeMetal", RoundShieldFace.Branching, RoundShieldFace.Coiled, RoundShieldFace.Star)
                .On("RoundShieldVanillaMetal", RoundShieldFace.Rooted, RoundShieldFace.Shelled),
            rim: new WeaponComponent<RoundShieldRim, RimStats>("Rim").Only(RoundShieldRim.Rawhide, MaterialKind.Leather)
                // It asked for a metal once.
                .Was("Rawhide", RoundShieldRim.Rawhide),
            emblem: new WeaponComponent<RoundShieldEmblem, FittingStats>("Emblem")) {
            // The game has no round shield of bronze, and its only wooden ones are the first two.
            Game = new GameWeapons {
                Base = "ShieldBanded",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "ShieldBronzeBuckler" }, { PartMaterial.Iron, "ShieldBanded" }, { PartMaterial.Silver, "ShieldSilver" },
                    { PartMaterial.BlackMetal, "ShieldBlackmetal" }, { PartMaterial.Mistlands, "ShieldCarapace" },
                    { PartMaterial.Flametal, "ShieldFlametal" }, { PartMaterial.Embersteel, "ShieldFlametal" }, { PartMaterial.Gold, "ShieldGold" },
                    { PartMaterial.Wood, "ShieldWood" }, { PartMaterial.Corewood, "ShieldWood" }, { PartMaterial.Finewood, "ShieldBanded" }, { PartMaterial.AncientBark, "ShieldBanded" }, { PartMaterial.WrithanRoots, "ShieldBanded" },
                    { PartMaterial.TarredWood, "ShieldBanded" }, { PartMaterial.YggdrasilWood, "ShieldBanded" }, { PartMaterial.Ashwood, "ShieldBanded" }, { PartMaterial.Timberwood, "ShieldBanded" },
                    { PartMaterial.SerpentScale, "ShieldSerpentscale" },
                },
            },
            LeadsGroup = true,
            Cast = new GoldCast { Item = "VAE_GoldRoundShieldFace", Looks = "ShieldRoundGoldUncooked", Name = "Round Shield Face", Weapon = "a round shield", Mould = "MoldShieldRound", Gold = 11 },
        };
    }
}
