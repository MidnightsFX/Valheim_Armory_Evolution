namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum GreatbowLimb { Laminated, Heavy, Boned, Bladed }

    internal static class Greatbow {
        internal static readonly BowWeapon Definition = new BowWeapon(WeaponType.Greatbow,
            limb: new WeaponComponent<GreatbowLimb, LimbMetal>("Limb", plain: GreatbowLimb.Heavy)) {
            StringWidth = 0.0055f,
            Cast = new GoldCast { Item = "VAE_GoldGreatbowLimb", Looks = "BowGoldUncooked", Name = "Greatbow Limbs", Weapon = "a greatbow", Mould = "MoldBow", Gold = 24, Number = "the" },
        };
    }
}
