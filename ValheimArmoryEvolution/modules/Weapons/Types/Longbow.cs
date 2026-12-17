namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum LongbowLimb { Flatbow, Selfbow, Backed, Warbow }

    internal static class Longbow {
        internal static readonly BowWeapon Definition = new BowWeapon(WeaponType.Longbow,
            limb: new WeaponComponent<LongbowLimb, LimbMetal>("Limb", plain: LongbowLimb.Selfbow)) {
            StringWidth = 0.0043f,
            LeadsGroup = true,
            Cast = new GoldCast { Item = "VAE_GoldLongbowLimb", Looks = "BowGoldUncooked", Name = "Longbow Limbs", Weapon = "a longbow", Mould = "MoldBow", Gold = 16, Number = "the" },
        };
    }
}
