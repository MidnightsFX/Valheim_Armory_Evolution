using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum FistHead { Rams, Spikes, Talons, Colossus, Stake, Jaws, Hooks }
    internal enum FistPlate { Keeled, Actuators, Dial, Hackles, Winch }
    internal enum FistGrip { Capped, Lamed, Chained }
    internal enum FistCuff { Barrel, Gothic, Cogged, Ruff, Furred }

    internal static class Fist {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.Fist,
            lead: new WeaponComponent<FistHead, LeadStats>("Head", plain: FistHead.Talons) { Sheet = "FistHeadMetal" }
                .All(MaterialSlot.Metal, MaterialSlot.Mechanism)
                .Was("Knuckles", FistHead.Rams).Was("Claws", FistHead.Talons).Was("PunchBlade", FistHead.Stake).Was("Gauntlet", FistHead.Colossus),
            guard: new WeaponComponent<FistPlate, GuardStats>("Plate")
                .Of(FistPlate.Keeled, MaterialSlot.Metal, MaterialSlot.Mechanism).Of(FistPlate.Actuators, MaterialSlot.Metal, MaterialSlot.Mechanism)
                .Of(FistPlate.Dial, MaterialSlot.Metal, MaterialSlot.Gears).Of(FistPlate.Winch, MaterialSlot.Metal, MaterialSlot.Gears)
                .Was("Band", FistPlate.Keeled).Was("Scales", FistPlate.Dial).Was("Studded", FistPlate.Actuators).Was("Knotwork", FistPlate.Winch)
                .Was("Wolf", FistPlate.Hackles).Was("Dragon", FistPlate.Hackles),
            grip: new WeaponComponent<FistGrip, GripStats>("Grip")
                .Of(FistGrip.Capped, MaterialSlot.Wrap, MaterialSlot.Fittings).Of(FistGrip.Lamed, MaterialSlot.Wrap, MaterialSlot.Lames).Of(FistGrip.Chained, MaterialSlot.Wrap, MaterialSlot.Chain)
                .Was("Leather", FistGrip.Capped).Was("Linen", FistGrip.Capped).Was("Mail", FistGrip.Lamed).Was("Fur", FistGrip.Chained),
            end: new WeaponComponent<FistCuff, EndStats>("Cuff")
                .Of(FistCuff.Barrel, MaterialSlot.Metal, MaterialSlot.Binding, MaterialSlot.Mechanism).Of(FistCuff.Gothic, MaterialSlot.Metal, MaterialSlot.Binding, MaterialSlot.Mechanism)
                .Of(FistCuff.Cogged, MaterialSlot.Metal, MaterialSlot.Gears).Of(FistCuff.Furred, new MaterialSlot(MaterialSlot.Whole, MaterialKind.Leather), MaterialSlot.Fittings)
                .Was("Strap", FistCuff.Barrel).Was("Plated", FistCuff.Gothic).Was("Fur", FistCuff.Furred).Was("Spiked", FistCuff.Cogged)
                .Was("Wolf", FistCuff.Ruff).Was("Raven", FistCuff.Ruff)) {
            // The game's fist weapons are a pair in one item, worn as part of the body. Ours are one a hand, made like a knife.
            Game = new GameWeapons {
                Base = "KnifeCopper",
                Tiers = new Dictionary<PartMaterial, string> {
                    { PartMaterial.Bronze, "FistBjornClaw" }, { PartMaterial.Iron, "FistBjornClaw" }, { PartMaterial.Silver, "FistFenrirClaw" },
                    { PartMaterial.BlackMetal, "FistBjornUndeadClaw" }, { PartMaterial.Mistlands, "FistBjornUndeadClaw" },
                    { PartMaterial.Flametal, "FistBjornUndeadClaw" }, { PartMaterial.Embersteel, "FistBjornUndeadClaw" }, { PartMaterial.Gold, "FistGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SwordNiedhoggBlood" }, { Gem.Iolite, "SwordNiedhoggLightning" }, { Gem.Jade, "SwordNiedhoggNature" },
                },
                WithoutGem = "SwordNiedhogg",
            },
            ComesDual = true,
            DualIcon = IconView.Fists,
            Joints = new Joints { Lead = "head", From = "base", To = "tip", GemPart = 1, Headed = true, Round = true, GemSize = 0.85f, Worn = true, Neck = -0.15f },
            ItemType = ItemDrop.ItemData.ItemType.OneHandedWeapon,
            Icon = _ => IconView.Fist,
            // Knuckles up, the back of the hand to the viewer.
            Upright = Quaternion.LookRotation(Vector3.left, Vector3.back),
            // All but those with claws.
            Punches = new[] { (int)FistHead.Rams, (int)FistHead.Spikes, (int)FistHead.Colossus, (int)FistHead.Stake, (int)FistHead.Jaws },
            // From the hand. The other weapons are much longer than they are wide.
            Girth = 0.13f,
            Cast = new GoldCast { Item = "VAE_GoldFistHead", Looks = "FistGoldUncooked", Name = "Fist Heads", Weapon = "a fist weapon", Mould = "MoldFistweapon", Gold = 12, Number = "two", Made = 2 },
        };
    }
}
