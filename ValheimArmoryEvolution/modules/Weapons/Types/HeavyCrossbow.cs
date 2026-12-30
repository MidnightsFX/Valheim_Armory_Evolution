namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum HeavyCrossbowProd { Laminated, Steel, Wheeled, Winged, Skeletal, Chained, Scythed }
    internal enum HeavyCrossbowStock { Tiller, Braced, Plated, Bone, Beast, Boar }
    internal enum HeavyCrossbowSpanner { Windlass, DoubleWindlass, Cranequin, Ratchet, Screw, GearedWinch, Mandibles }

    internal static class HeavyCrossbow {
        internal static readonly CrossbowWeapon Definition = new CrossbowWeapon(WeaponType.HeavyCrossbow,
            prod: new WeaponComponent<HeavyCrossbowProd, ProdStats>("Prod", plain: HeavyCrossbowProd.Steel) { Sheet = "HeavyCrossbowProdMetal" }
                .Of(HeavyCrossbowProd.Laminated, MaterialSlot.Metal, MaterialSlot.Timber, MaterialSlot.Horn, MaterialSlot.Binding)
                .Of(HeavyCrossbowProd.Steel, MaterialSlot.Metal, MaterialSlot.Timber, MaterialSlot.Binding)
                .Of(HeavyCrossbowProd.Skeletal, MaterialSlot.Fittings, MaterialSlot.Bones)
                .Of(HeavyCrossbowProd.Scythed, MaterialSlot.Metal, MaterialSlot.Timber),
            stock: new WeaponComponent<HeavyCrossbowStock, RimStats>("Stock") { Sheet = "HeavyCrossbowStockMetal" }.All(MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(HeavyCrossbowStock.Bone, MaterialSlot.Bone, MaterialSlot.Fittings, MaterialSlot.Wrap),
            spanner: new WeaponComponent<HeavyCrossbowSpanner, FittingStats>("Spanner")
                .Of(HeavyCrossbowSpanner.Windlass, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord)
                .Of(HeavyCrossbowSpanner.DoubleWindlass, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord)
                .Of(HeavyCrossbowSpanner.Ratchet, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord)
                .Of(HeavyCrossbowSpanner.GearedWinch, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord)
                .Of(HeavyCrossbowSpanner.Cranequin, MaterialSlot.Metal, MaterialSlot.Handle)
                .Of(HeavyCrossbowSpanner.Screw, MaterialSlot.Metal, MaterialSlot.Handle)
                .Of(HeavyCrossbowSpanner.Mandibles, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord).On("CrossbowBiomeMetal", HeavyCrossbowSpanner.Mandibles)) {
            GemSize = 1.9f,
            StringWidth = 0.006f,
            Cast = new GoldCast { Item = "VAE_GoldHeavyCrossbowProd", Looks = "CrossbowGoldUncooked", Name = "Heavy Crossbow Prod", Weapon = "a heavy crossbow", Mould = "MoldCrossbow", Gold = 24 },
        };
    }
}
