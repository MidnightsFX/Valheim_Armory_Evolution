namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum LongbowLimb { Selfbow, Carapace, Knotwork, Twisted, Braided, Tendril, Spine }

    internal static class Longbow {
        internal static readonly BowWeapon Definition = new BowWeapon(WeaponType.Longbow,
            limb: new WeaponComponent<LongbowLimb, LimbStats>("Limb", plain: LongbowLimb.Selfbow)
                .Of(LongbowLimb.Carapace, MaterialSlot.Metal, MaterialSlot.Shell).Of(LongbowLimb.Spine, MaterialSlot.Metal, MaterialSlot.Bones)) {
            StringWidth = 0.0043f,
            LeadsGroup = true,
            Cast = new GoldCast { Item = "VAE_GoldLongbowLimb", Looks = "BowGoldUncooked", Name = "Longbow Limbs", Weapon = "a longbow", Mould = "MoldBow", Gold = 16, Number = "the" },
        };
    }
}
