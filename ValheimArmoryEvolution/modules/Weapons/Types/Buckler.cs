using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum BucklerFace { Ribbed, Plate, Ringed, Fluted }
    internal enum BucklerRim { Band, Rolled, Studded, Notched }

    internal static class Buckler {
        internal static readonly ShieldWeapon Definition = new ShieldWeapon(WeaponType.Buckler,
            strap: new Strap { Out = new Vector3(0.49f, -0.87f, -0.06f), Up = new Vector3(-0.16f, -0.157f, 0.974f), Hand = new Vector3(0f, -0.095f, 0f) },
            face: new WeaponComponent<BucklerFace, FaceMetal>("Face", plain: BucklerFace.Plate),
            rim: new WeaponComponent<BucklerRim, RimMetal>("Rim")) {
            // The game has no buckler of silver, black metal or flametal: those block like its round shield of that metal.
            Game = new GameWeapons {
                Base = "ShieldIronBuckler",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "ShieldBronzeBuckler" }, { Metal.Iron, "ShieldIronBuckler" }, { Metal.Silver, "ShieldSilver" },
                    { Metal.BlackMetal, "ShieldBlackmetal" }, { Metal.Mistlands, "ShieldCarapaceBuckler" },
                    { Metal.Flametal, "ShieldFlametal" }, { Metal.Embersteel, "ShieldFlametal" }, { Metal.Gold, "ShieldGoldBuckler" },
                },
            },
            Cast = new GoldCast { Item = "VAE_GoldBucklerFace", Looks = "ShieldBucklerGoldUncooked", Name = "Buckler Face", Weapon = "a buckler", Mould = "MoldShieldBuckler", Gold = 7 },
        };
    }
}
