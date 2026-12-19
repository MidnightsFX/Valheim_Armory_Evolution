namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum GreatbowLimb { Heavy, Boned, Twin, Rooted, Ribbed, Scrolled, Clubbed }

    internal static class Greatbow {
        internal static readonly BowWeapon Definition = new BowWeapon(WeaponType.Greatbow,
            limb: new WeaponComponent<GreatbowLimb, LimbStats>("Limb", plain: GreatbowLimb.Heavy)
                .Of(GreatbowLimb.Boned, MaterialSlot.Metal, MaterialSlot.Bones).Of(GreatbowLimb.Ribbed, MaterialSlot.Metal, MaterialSlot.Bones)) {
            StringWidth = 0.0055f,
            Cast = new GoldCast { Item = "VAE_GoldGreatbowLimb", Looks = "BowGoldUncooked", Name = "Greatbow Limbs", Weapon = "a greatbow", Mould = "MoldBow", Gold = 24, Number = "the" },
        };
    }
}
