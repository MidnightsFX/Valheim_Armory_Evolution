namespace ValheimArmoryEvolution.modules.Weapons {

    // Two for each element: fire, lightning, spirit, poison and frost.
    internal enum FocusHead { Brazier, Drake, Fist, Cage, Hands, Lantern, Toadstools, Crow, Star, Entombed }
    internal enum FocusSetting { Wings, Snakes, Roots, Antlers, Crown }

    internal static class Focus {
        private static readonly FocusHead[] second = { FocusHead.Drake, FocusHead.Cage, FocusHead.Lantern, FocusHead.Crow, FocusHead.Entombed };

        internal static readonly FocusWeapon Definition = new FocusWeapon(WeaponType.Focus,
            head: new WeaponComponent<FocusHead, FocusStats>("Head") { Sheet = "FocusFirstMetal", Body = "FocusFirstBody" }.On("FocusSecondMetal", second).WithBody("FocusSecondBody", second),
            setting: new WeaponComponent<FocusSetting, SettingStats>("Setting", plain: FocusSetting.Crown).Of(FocusSetting.Roots, MaterialSlot.Metal, MaterialSlot.Timber).Of(FocusSetting.Antlers, MaterialSlot.Metal, MaterialSlot.Bones),
            grip: Relic.NewGrip().DrawnAs(WeaponType.Relic));
    }
}
