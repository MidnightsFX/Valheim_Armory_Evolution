namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum LongbowLimb { Selfbow, Carapace, Knotwork, Twisted, Braided, Tendril, Spine, Ridgeback }

    internal static class Longbow {
        internal static readonly BowWeapon Definition = new BowWeapon(WeaponType.Longbow,
            limb: new WeaponComponent<LongbowLimb, LimbStats>("Limb", plain: LongbowLimb.Selfbow)
                .Of(LongbowLimb.Selfbow, MaterialSlot.Metal, MaterialSlot.Timber, MaterialSlot.Binding)
                .Of(LongbowLimb.Carapace, MaterialSlot.Metal, MaterialSlot.Shell, MaterialSlot.Horn)
                .Of(LongbowLimb.Knotwork, MaterialSlot.Metal, MaterialSlot.Timber)
                .Of(LongbowLimb.Twisted, MaterialSlot.Metal, MaterialSlot.Timber)
                .Of(LongbowLimb.Braided, MaterialSlot.Metal, MaterialSlot.Timber)
                .Of(LongbowLimb.Tendril, MaterialSlot.Metal, MaterialSlot.Timber)
                .Of(LongbowLimb.Spine, MaterialSlot.Metal, MaterialSlot.Bones, MaterialSlot.Horn)
                .Of(LongbowLimb.Ridgeback, MaterialSlot.Metal, MaterialSlot.Bones).On("LongbowVanillaMetal", LongbowLimb.Ridgeback)) {
            StringWidth = 0.0043f,
            Cast = new GoldCast { Item = "VAE_GoldLongbowLimb", Looks = "BowGoldUncooked", Name = "Longbow Limbs", Weapon = "a longbow", Mould = "MoldBow", Gold = 16, Number = "the" },
        };
    }
}
