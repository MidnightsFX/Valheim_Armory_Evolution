namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum CrossbowProd { Composite, Wooden, Recurved, Steel, Rooted, Jagged, Bladed }
    internal enum CrossbowStock { Straight, Tiller, Carved, Plated, Bone, Wolf }
    internal enum CrossbowSpanner { GoatsFoot, BeltClaw, Lever, Pulley, Windlass, Cranequin }

    internal static class Crossbow {
        internal static readonly CrossbowWeapon Definition = new CrossbowWeapon(WeaponType.Crossbow,
            prod: new WeaponComponent<CrossbowProd, ProdStats>("Prod", plain: CrossbowProd.Wooden) { Sheet = "CrossbowProdMetal" }
                .Of(CrossbowProd.Rooted, MaterialSlot.Fittings, MaterialSlot.Timber).Of(CrossbowProd.Bladed, MaterialSlot.Fittings, MaterialSlot.Timber),
            stock: new WeaponComponent<CrossbowStock, RimStats>("Stock")
                .Of(CrossbowStock.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(CrossbowStock.Tiller, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(CrossbowStock.Carved, MaterialSlot.Timber, MaterialSlot.Fittings).Of(CrossbowStock.Plated, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(CrossbowStock.Bone, MaterialSlot.Timber, MaterialSlot.PlainBone, MaterialSlot.Fittings).Of(CrossbowStock.Wolf, MaterialSlot.Timber, MaterialSlot.Fittings),
            spanner: new WeaponComponent<CrossbowSpanner, FittingStats>("Spanner")) {
            // Sized to its stock, as GEM_SIZE in ArtSource/crossbow_parts.py has it.
            GemSize = 1.4f,
            StringWidth = 0.005f,
            LeadsGroup = true,
            Cast = new GoldCast { Item = "VAE_GoldCrossbowProd", Looks = "CrossbowGoldUncooked", Name = "Crossbow Prod", Weapon = "a crossbow", Mould = "MoldCrossbow", Gold = 16 },
        };
    }
}
