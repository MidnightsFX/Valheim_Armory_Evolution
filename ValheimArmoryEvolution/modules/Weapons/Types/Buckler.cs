using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum BucklerFace { Plain, Ribbed, Stepped, Fluted, Waisted, Swirling, Starred, Seeker }
    internal enum BucklerBoss { Flat, Raised, Dome, Cone, Flanged, Wolf, Dragon }
    internal enum BucklerRim { Rolled, Spiked, Notched, Chained, Bones, Vined }
    internal enum BucklerEmblem { Rivets, Ring, Knot, Raven }

    internal static class Buckler {
        internal static readonly ShieldWeapon Definition = new ShieldWeapon(WeaponType.Buckler,
            strap: new Strap { Out = new Vector3(0.49f, -0.87f, -0.06f), Up = new Vector3(-0.16f, -0.157f, 0.974f), Hand = new Vector3(0f, -0.095f, 0f) },
            face: ShieldWeapon.FaceOf<BucklerFace>(WeaponType.Buckler)
                .Of(BucklerFace.Ribbed, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .Of(BucklerFace.Swirling, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .Of(BucklerFace.Starred, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .Of(BucklerFace.Seeker, MaterialSlot.Face, MaterialSlot.Fittings, MaterialSlot.Backing)
                .On("BucklerBiomeMetal", BucklerFace.Swirling, BucklerFace.Starred)
                .On("BucklerVanillaMetal", BucklerFace.Seeker),
            rim: new WeaponComponent<BucklerRim, RimStats>("Rim", kinds: MaterialKind.Metal | MaterialKind.Bone | MaterialKind.RareBone)
                .Only(BucklerRim.Chained, MaterialKind.Metal).Of(BucklerRim.Bones, MaterialSlot.Bone, MaterialSlot.Binding).Only(BucklerRim.Vined, MaterialKind.Metal),
            boss: new WeaponComponent<BucklerBoss, FittingStats>("Boss"),
            emblem: new WeaponComponent<BucklerEmblem, FittingStats>("Emblem")) {
            // The game has no buckler of silver, black metal or flametal: those block like its round shield of that metal. Its
            // only wooden shields are the first two.
            Game = new GameWeapons {
                Base = "ShieldIronBuckler",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "ShieldBronzeBuckler" }, { PartMaterial.Iron, "ShieldIronBuckler" }, { PartMaterial.Silver, "ShieldSilver" },
                    { PartMaterial.BlackMetal, "ShieldBlackmetal" }, { PartMaterial.Mistlands, "ShieldCarapaceBuckler" },
                    { PartMaterial.Flametal, "ShieldFlametal" }, { PartMaterial.Embersteel, "ShieldFlametal" }, { PartMaterial.Gold, "ShieldGoldBuckler" },
                    { PartMaterial.Wood, "ShieldWood" }, { PartMaterial.Corewood, "ShieldWood" }, { PartMaterial.Finewood, "ShieldBanded" },
                    { PartMaterial.AncientBark, "ShieldBanded" }, { PartMaterial.WrithanRoots, "ShieldBanded" }, { PartMaterial.TarredWood, "ShieldBanded" }, { PartMaterial.YggdrasilWood, "ShieldBanded" },
                    { PartMaterial.Ashwood, "ShieldBanded" }, { PartMaterial.Timberwood, "ShieldBanded" },
                    { PartMaterial.SerpentScale, "ShieldSerpentscale" },
                },
            },
            Cast = new GoldCast { Item = "VAE_GoldBucklerFace", Looks = "ShieldBucklerGoldUncooked", Name = "Buckler Face", Weapon = "a buckler", Mould = "MoldShieldBuckler", Gold = 7 },
        };
    }
}
