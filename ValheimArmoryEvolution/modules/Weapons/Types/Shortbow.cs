namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum ShortbowLimb { Horn, Recurve, Reflex, Hunter, Winged, Ram, Shard }

    internal static class Shortbow {
        internal static readonly BowWeapon Definition = new BowWeapon(WeaponType.Shortbow,
            limb: new WeaponComponent<ShortbowLimb, LimbStats>("Limb", plain: ShortbowLimb.Recurve)) {
            StringWidth = 0.0035f,
            Cast = new GoldCast { Item = "VAE_GoldShortbowLimb", Looks = "BowGoldUncooked", Name = "Shortbow Limbs", Weapon = "a shortbow", Mould = "MoldBow", Gold = 11, Number = "the" },
        };
    }
}
