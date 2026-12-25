namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum ShortbowLimb { Horn, Recurve, Reflex, Hunter, Winged, Ram, Shard }

    internal static class Shortbow {
        internal static readonly BowWeapon Definition = new BowWeapon(WeaponType.Shortbow,
            limb: new WeaponComponent<ShortbowLimb, LimbStats>("Limb", plain: ShortbowLimb.Recurve)
                .Of(ShortbowLimb.Horn, MaterialSlot.Metal, MaterialSlot.Horn)
                .Of(ShortbowLimb.Recurve, MaterialSlot.Metal, MaterialSlot.Timber, MaterialSlot.Horn)
                .Of(ShortbowLimb.Reflex, MaterialSlot.Metal, MaterialSlot.Timber)
                .Of(ShortbowLimb.Hunter, MaterialSlot.Metal, MaterialSlot.Timber)
                .Of(ShortbowLimb.Winged, MaterialSlot.Metal, MaterialSlot.Timber)
                .Of(ShortbowLimb.Ram, MaterialSlot.Metal, MaterialSlot.Horn)) {
            StringWidth = 0.0035f,
            Cast = new GoldCast { Item = "VAE_GoldShortbowLimb", Looks = "BowGoldUncooked", Name = "Shortbow Limbs", Weapon = "a shortbow", Mould = "MoldBow", Gold = 11, Number = "the" },
        };
    }
}
