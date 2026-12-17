using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum FistHead { Knuckles, Claws, PunchBlade, Gauntlet }
    internal enum FistPlate { Band, Scales, Studded, Knotwork, Wolf, Dragon }
    internal enum FistGrip { Leather, Linen, Fur, Mail }
    internal enum FistCuff { Strap, Plated, Fur, Spiked, Wolf, Raven }

    internal static class Fist {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Fist,
            lead: new WeaponComponent<FistHead, LeadMetal>("Head", plain: FistHead.Claws),
            guard: new WeaponComponent<FistPlate, GuardMetal>("Plate"),
            grip: new WeaponComponent<FistGrip, GripMetal>("Grip"),
            end: new WeaponComponent<FistCuff, EndMetal>("Cuff")) {
            // The game's fist weapons are a pair in one item, worn as part of the body. Ours are one a hand, made like a knife.
            Game = new GameWeapons {
                Base = "KnifeCopper",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "FistBjornClaw" }, { Metal.Iron, "FistBjornClaw" }, { Metal.Silver, "FistFenrirClaw" },
                    { Metal.BlackMetal, "FistBjornUndeadClaw" }, { Metal.Mistlands, "FistBjornUndeadClaw" },
                    { Metal.Flametal, "FistBjornUndeadClaw" }, { Metal.Embersteel, "FistBjornUndeadClaw" }, { Metal.Gold, "FistGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SwordNiedhoggBlood" }, { Gem.Iolite, "SwordNiedhoggLightning" }, { Gem.Jade, "SwordNiedhoggNature" },
                },
                WithoutGem = "SwordNiedhogg",
            },
            Joints = new Joints { Lead = "head", From = "base", To = "tip", GemPart = 1, Headed = true, Round = true, GemSize = 0.85f, Worn = true, Neck = -0.15f },
            ItemType = ItemDrop.ItemData.ItemType.OneHandedWeapon,
            Icon = _ => IconView.Fist,
            // Knuckles up, the back of the hand to the viewer.
            Upright = Quaternion.LookRotation(Vector3.left, Vector3.back),
            // From the hand. The other weapons are much longer than they are wide.
            Girth = 0.13f,
            Cast = new GoldCast { Item = "VAE_GoldFistHead", Looks = "FistGoldUncooked", Name = "Fist Heads", Weapon = "a fist weapon", Mould = "MoldFistweapon", Gold = 12, Number = "two", Made = 2 },
        };
    }
}
