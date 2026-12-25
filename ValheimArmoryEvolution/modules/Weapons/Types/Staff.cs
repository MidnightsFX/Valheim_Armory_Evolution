using ValheimArmoryEvolution.modules.Combat;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum StaffBinding { Claws, Cage, Roots, Ribs, Antlers, Chains, Dragon }
    internal enum StaffStock { Straight, Gnarled, Twisted, Crook, Serpent, Runed, Spine, Banded }

    internal static class Staff {
        // What it looks like, as other bone does, but it costs antlers.
        private static readonly MaterialSlot antler = new MaterialSlot("Antler", MaterialKind.Bone | MaterialKind.RareBone);

        internal const string StockSheet = "StaffStockMetal";

        internal static readonly StaffWeapon Definition = new StaffWeapon(WeaponType.Staff,
            core: new WeaponComponent<SpellPattern, CoreStats>("Core").All(MaterialSlot.Metal, MaterialSlot.Essence)
                .On("StaffBiomeMetal", SpellPattern.Brooding).WithBody("StaffBiomeBody", SpellPattern.Brooding),
            binding: NewBinding(), stock: NewStock()) {
            Cast = new GoldCast { Item = "VAE_GoldStaffCore", Looks = "StaffOrbofAhriUncooked", Name = "Staff Core", Weapon = "a staff", Mould = "MoldStaffOrbofAhri", Gold = 10 },
        };

        internal static WeaponComponent<StaffBinding, HolderStats> NewBinding() => new WeaponComponent<StaffBinding, HolderStats>("Binding")
            .Of(StaffBinding.Roots, MaterialSlot.Metal, MaterialSlot.Timber)
            .Of(StaffBinding.Ribs, MaterialSlot.Metal, MaterialSlot.Bones)
            .Of(StaffBinding.Antlers, MaterialSlot.Metal, antler, MaterialSlot.Binding);

        internal static WeaponComponent<StaffStock, StaffStats> NewStock() => new WeaponComponent<StaffStock, StaffStats>("Stock") { Sheet = StockSheet }
            .All(MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings)
            .Of(StaffStock.Gnarled, MaterialSlot.Timber, MaterialSlot.Fittings)
            .Of(StaffStock.Spine, MaterialSlot.Timber, MaterialSlot.Bones, MaterialSlot.Fittings, MaterialSlot.Wrap);
    }
}
