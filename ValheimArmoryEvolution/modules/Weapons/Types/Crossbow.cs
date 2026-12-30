namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum CrossbowProd { Composite, Wooden, Recurved, Steel, Rooted, Jagged, Bladed }
    internal enum CrossbowStock { Straight, Tiller, Carved, Plated, Bone, Wolf }
    internal enum CrossbowSpanner { GoatsFoot, BeltClaw, Lever, Pulley, Windlass, Cranequin, Mandibles }

    internal static class Crossbow {
        internal static readonly CrossbowWeapon Definition = new CrossbowWeapon(WeaponType.Crossbow,
            prod: new WeaponComponent<CrossbowProd, ProdStats>("Prod", plain: CrossbowProd.Wooden) { Sheet = "CrossbowProdMetal" }
                .Of(CrossbowProd.Composite, MaterialSlot.Metal, MaterialSlot.Timber, MaterialSlot.Bones, MaterialSlot.Binding)
                .Of(CrossbowProd.Wooden, MaterialSlot.Metal, MaterialSlot.Timber, MaterialSlot.Binding)
                .Of(CrossbowProd.Recurved, MaterialSlot.Metal, MaterialSlot.Timber, MaterialSlot.Horn)
                .Of(CrossbowProd.Rooted, MaterialSlot.Fittings, MaterialSlot.Timber)
                .Of(CrossbowProd.Bladed, MaterialSlot.Fittings, MaterialSlot.Timber, MaterialSlot.Binding),
            stock: new WeaponComponent<CrossbowStock, RimStats>("Stock").All(MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(CrossbowStock.Tiller, MaterialSlot.Timber, MaterialSlot.Fittings, MaterialSlot.Bones)
                .Of(CrossbowStock.Bone, MaterialSlot.Timber, MaterialSlot.Bones, MaterialSlot.Fittings, MaterialSlot.Wrap),
            spanner: new WeaponComponent<CrossbowSpanner, FittingStats>("Spanner")
                .Of(CrossbowSpanner.GoatsFoot, MaterialSlot.Metal, MaterialSlot.Cord)
                .Of(CrossbowSpanner.BeltClaw, MaterialSlot.Metal, MaterialSlot.Cord)
                .Of(CrossbowSpanner.Lever, MaterialSlot.Metal, MaterialSlot.Cord)
                .Of(CrossbowSpanner.Pulley, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord)
                .Of(CrossbowSpanner.Windlass, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord)
                .Of(CrossbowSpanner.Cranequin, MaterialSlot.Metal, MaterialSlot.Handle)
                .Of(CrossbowSpanner.Mandibles, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord).On("CrossbowBiomeMetal", CrossbowSpanner.Mandibles)) {
            GemSize = 1.4f,
            StringWidth = 0.005f,
            Cast = new GoldCast { Item = "VAE_GoldCrossbowProd", Looks = "CrossbowGoldUncooked", Name = "Crossbow Prod", Weapon = "a crossbow", Mould = "MoldCrossbow", Gold = 16 },
        };
    }
}
