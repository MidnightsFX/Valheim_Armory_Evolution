namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum LightCrossbowProd { Horn, Wooden, Recurve, Steel, Fanged, Antler, Forked }
    internal enum LightCrossbowStock { Straight, Thick, Carved, Forged, Bone, Raven }
    internal enum LightCrossbowSpanner { ThumbLever, BeltHook, GoatsFoot, PushLever, CordPulley, SlidingRack }

    internal static class LightCrossbow {
        internal static readonly CrossbowWeapon Definition = new CrossbowWeapon(WeaponType.LightCrossbow,
            prod: new WeaponComponent<LightCrossbowProd, ProdStats>("Prod", plain: LightCrossbowProd.Wooden)
                .Of(LightCrossbowProd.Antler, MaterialSlot.Fittings, MaterialSlot.PlainBone).Of(LightCrossbowProd.Forked, MaterialSlot.Fittings, MaterialSlot.Timber),
            // Its spanner's metal is on the stock; the forged one is all of its own.
            stock: new WeaponComponent<LightCrossbowStock, RimStats>("Stock")
                .Of(LightCrossbowStock.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(LightCrossbowStock.Thick, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(LightCrossbowStock.Carved, MaterialSlot.Timber, MaterialSlot.Fittings).Of(LightCrossbowStock.Forged, MaterialSlot.Metal)
                .Of(LightCrossbowStock.Bone, MaterialSlot.Timber, MaterialSlot.PlainBone, MaterialSlot.Fittings).Of(LightCrossbowStock.Raven, MaterialSlot.Timber, MaterialSlot.Fittings),
            spanner: new WeaponComponent<LightCrossbowSpanner, FittingStats>("Spanner")) {
            // Sized to its stock, as GEM_SIZE in ArtSource/crossbow_parts.py has it.
            GemSize = 0.8f,
            StringWidth = 0.004f,
            Cast = new GoldCast { Item = "VAE_GoldLightCrossbowProd", Looks = "CrossbowGoldUncooked", Name = "Light Crossbow Prod", Weapon = "a light crossbow", Mould = "MoldCrossbow", Gold = 11 },
        };
    }
}
