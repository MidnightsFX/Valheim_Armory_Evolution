namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum LightCrossbowProd { Horn, Wooden, Recurve, Steel }
    internal enum LightCrossbowStock { Straight, Thick, Carved, Forged }
    internal enum LightCrossbowSpanner { ThumbLever, BeltHook, GoatsFoot, PushLever, CordPulley, SlidingRack }

    internal static class LightCrossbow {
        internal static readonly CrossbowWeapon Definition = new CrossbowWeapon(WeaponType.LightCrossbow,
            prod: new WeaponComponent<LightCrossbowProd, ProdMetal>("Prod", plain: LightCrossbowProd.Wooden),
            stock: new WeaponComponent<LightCrossbowStock, RimMetal>("Stock"),
            spanner: new WeaponComponent<LightCrossbowSpanner, FittingMetal>("Spanner")) {
            // Sized to its stock, as GEM_SIZE in ArtSource/crossbow_parts.py has it.
            GemSize = 0.8f,
            StringWidth = 0.004f,
            Cast = new GoldCast { Item = "VAE_GoldLightCrossbowProd", Looks = "CrossbowGoldUncooked", Name = "Light Crossbow Prod", Weapon = "a light crossbow", Mould = "MoldCrossbow", Gold = 11 },
        };
    }
}
