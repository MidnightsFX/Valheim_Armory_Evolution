namespace ValheimArmoryEvolution.modules.Weapons {

    // Two for each relic, in the order of the biomes they come from: the Blood Ward, the Leech Jar, the Pulse Heart, the Harvest
    // Bowl, the Stalker's Eye, the Chalice and the Bond of Fate.
    internal enum RelicHead { Briar, Bloodwall, Brood, Flask, Howl, Grasp, Seed, Basin, Mantis, Moth, Pyre, Viper, Fetter, Twins }
    internal enum RelicSetting { Claws, Thorns, Ribs, Curls, Fangs }
    internal enum RelicGrip { Wrapped, Twisted, Spine, Horn, Raven }

    internal static class Relic {
        private static readonly RelicHead[] second = { RelicHead.Bloodwall, RelicHead.Flask, RelicHead.Grasp, RelicHead.Basin, RelicHead.Moth, RelicHead.Viper, RelicHead.Twins };

        internal static readonly RelicWeapon Definition = new RelicWeapon(WeaponType.Relic,
            head: new WeaponComponent<RelicHead, RelicStats>("Head") { Sheet = "RelicFirstMetal", Body = "RelicFirstBody" }.On("RelicSecondMetal", second).WithBody("RelicSecondBody", second),
            setting: new WeaponComponent<RelicSetting, SettingStats>("Setting").Of(RelicSetting.Ribs, MaterialSlot.Metal, MaterialSlot.Bones),
            grip: NewGrip());

        internal static WeaponComponent<RelicGrip, RimStats> NewGrip() => new WeaponComponent<RelicGrip, RimStats>("Grip").All(MaterialSlot.Timber, MaterialSlot.Fittings)
            .Of(RelicGrip.Wrapped, MaterialSlot.Timber, MaterialSlot.Wrap, MaterialSlot.Fittings)
            .Of(RelicGrip.Spine, MaterialSlot.Bone)
            .Of(RelicGrip.Horn, MaterialSlot.Bone, MaterialSlot.Fittings);
    }
}
