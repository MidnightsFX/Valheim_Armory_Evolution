namespace ValheimArmoryEvolution.modules.Weapons {

    // Two for each creature, in the order of the biomes they come from.
    internal enum SummonIdol { Helmed, Barrow, Shroud, Reaching, Howling, Trophy, Roaring, Paw, Mandibles, Husk, Three, Pyre, Crowned, Strider }

    internal static class SummonStaff {
        private const string SecondBody = "SummonStaffSecondBody";
        private static readonly SummonIdol[] second = { SummonIdol.Barrow, SummonIdol.Reaching, SummonIdol.Trophy, SummonIdol.Paw, SummonIdol.Husk, SummonIdol.Pyre, SummonIdol.Strider };

        internal static readonly SummonWeapon Definition = new SummonWeapon(WeaponType.SummonStaff,
            idol: new WeaponComponent<SummonIdol, IdolStats>("Idol") { Body = "SummonStaffBody" }.On("SummonStaffSecondMetal", second).WithBody(SecondBody, second),
            binding: Staff.NewBinding().DrawnAs(WeaponType.Staff),
            stock: Staff.NewStock().DrawnAs(WeaponType.Staff, Staff.StockSheet));
    }
}
