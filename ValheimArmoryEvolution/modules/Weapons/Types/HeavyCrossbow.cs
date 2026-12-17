namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum HeavyCrossbowProd { Laminated, Steel, Boxed, Winged }
    internal enum HeavyCrossbowStock { Tiller, Braced, Plated, Bone }
    internal enum HeavyCrossbowSpanner { Windlass, DoubleWindlass, Cranequin, Ratchet, Screw, GearedWinch }

    internal static class HeavyCrossbow {
        internal static readonly CrossbowWeapon Definition = new CrossbowWeapon(WeaponType.HeavyCrossbow,
            prod: new WeaponComponent<HeavyCrossbowProd, ProdMetal>("Prod", plain: HeavyCrossbowProd.Steel) { Sheet = "HeavyCrossbowProdMetal" },
            stock: new WeaponComponent<HeavyCrossbowStock, RimMetal>("Stock") { Sheet = "HeavyCrossbowStockMetal" },
            spanner: new WeaponComponent<HeavyCrossbowSpanner, FittingMetal>("Spanner")) {
            // Sized to its stock, as GEM_SIZE in ArtSource/crossbow_parts.py has it.
            GemSize = 1.9f,
            StringWidth = 0.006f,
            Cast = new GoldCast { Item = "VAE_GoldHeavyCrossbowProd", Looks = "CrossbowGoldUncooked", Name = "Heavy Crossbow Prod", Weapon = "a heavy crossbow", Mould = "MoldCrossbow", Gold = 24 },
        };
    }
}
