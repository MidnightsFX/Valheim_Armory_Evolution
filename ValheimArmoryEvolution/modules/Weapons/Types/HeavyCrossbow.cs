namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum HeavyCrossbowProd { Laminated, Steel, Boxed, Winged }
    internal enum HeavyCrossbowStock { Tiller, Braced, Plated, Bone }
    internal enum HeavyCrossbowSpanner { Windlass, DoubleWindlass, Cranequin, Ratchet, Screw, GearedWinch }

    internal static class HeavyCrossbow {
        internal static readonly CrossbowWeapon Definition = new CrossbowWeapon(WeaponType.HeavyCrossbow,
            prod: new WeaponComponent<HeavyCrossbowProd, ProdStats>("Prod", plain: HeavyCrossbowProd.Steel) { Sheet = "HeavyCrossbowProdMetal" },
            stock: new WeaponComponent<HeavyCrossbowStock, RimStats>("Stock") { Sheet = "HeavyCrossbowStockMetal" }
                .Of(HeavyCrossbowStock.Tiller, MaterialSlot.Timber, MaterialSlot.Fittings).Of(HeavyCrossbowStock.Braced, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(HeavyCrossbowStock.Plated, MaterialSlot.Timber, MaterialSlot.Fittings).Of(HeavyCrossbowStock.Bone, MaterialSlot.Bone, MaterialSlot.Fittings),
            spanner: new WeaponComponent<HeavyCrossbowSpanner, FittingStats>("Spanner")) {
            // Sized to its stock, as GEM_SIZE in ArtSource/crossbow_parts.py has it.
            GemSize = 1.9f,
            StringWidth = 0.006f,
            Cast = new GoldCast { Item = "VAE_GoldHeavyCrossbowProd", Looks = "CrossbowGoldUncooked", Name = "Heavy Crossbow Prod", Weapon = "a heavy crossbow", Mould = "MoldCrossbow", Gold = 24 },
        };
    }
}
