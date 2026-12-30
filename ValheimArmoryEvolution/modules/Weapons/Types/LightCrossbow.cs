namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum LightCrossbowProd { Horn, Wooden, Recurve, Steel, Fanged, Antler, Forked }
    internal enum LightCrossbowStock { Straight, Thick, Carved, Forged, Bone, Raven }
    internal enum LightCrossbowSpanner { ThumbLever, BeltHook, GoatsFoot, PushLever, CordPulley, SlidingRack, Mandibles }

    internal static class LightCrossbow {
        internal static readonly CrossbowWeapon Definition = new CrossbowWeapon(WeaponType.LightCrossbow,
            prod: new WeaponComponent<LightCrossbowProd, ProdStats>("Prod", plain: LightCrossbowProd.Wooden)
                .Of(LightCrossbowProd.Horn, MaterialSlot.Metal, MaterialSlot.Horn, MaterialSlot.Binding)
                .Of(LightCrossbowProd.Wooden, MaterialSlot.Metal, MaterialSlot.Timber, MaterialSlot.Binding)
                .Of(LightCrossbowProd.Recurve, MaterialSlot.Metal, MaterialSlot.Timber, MaterialSlot.Horn)
                .Of(LightCrossbowProd.Antler, MaterialSlot.Fittings, MaterialSlot.Bones, MaterialSlot.Timber, MaterialSlot.Binding)
                .Of(LightCrossbowProd.Forked, MaterialSlot.Fittings, MaterialSlot.Timber, MaterialSlot.Binding),
            stock: new WeaponComponent<LightCrossbowStock, RimStats>("Stock").All(MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(LightCrossbowStock.Forged, MaterialSlot.Metal, MaterialSlot.Wrap)
                .Of(LightCrossbowStock.Bone, MaterialSlot.Timber, MaterialSlot.Bones, MaterialSlot.Fittings, MaterialSlot.Wrap)
                .Of(LightCrossbowStock.Raven, MaterialSlot.Timber, MaterialSlot.Fittings, MaterialSlot.Wrap),
            spanner: new WeaponComponent<LightCrossbowSpanner, FittingStats>("Spanner")
                .Of(LightCrossbowSpanner.BeltHook, MaterialSlot.Metal, MaterialSlot.Cord)
                .Of(LightCrossbowSpanner.GoatsFoot, MaterialSlot.Metal, MaterialSlot.Cord)
                .Of(LightCrossbowSpanner.CordPulley, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord)
                .Of(LightCrossbowSpanner.SlidingRack, MaterialSlot.Metal, MaterialSlot.Handle)
                .Of(LightCrossbowSpanner.Mandibles, MaterialSlot.Metal, MaterialSlot.Handle, MaterialSlot.Cord).On("CrossbowBiomeMetal", LightCrossbowSpanner.Mandibles)) {
            GemSize = 0.8f,
            StringWidth = 0.004f,
            Cast = new GoldCast { Item = "VAE_GoldLightCrossbowProd", Looks = "CrossbowGoldUncooked", Name = "Light Crossbow Prod", Weapon = "a light crossbow", Mould = "MoldCrossbow", Gold = 11 },
        };
    }
}
