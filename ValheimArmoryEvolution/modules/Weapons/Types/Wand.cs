namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum WandCore { Fang, Whip, Maw, Toad, Swarm, Fork, Thread }
    internal enum WandCollar { Dragon, Ram, Thorns, Hand, Torque }
    internal enum WandHandle { Gnarled, Serpent, Tusk, Ram, Bone, Twisted }

    internal static class Wand {
        internal static readonly WandWeapon Definition = new WandWeapon(WeaponType.Wand,
            core: new WeaponComponent<WandCore, CoreStats>("Core") { Sheet = "WandCoresMetal", Body = "WandCoresBody" }.All(MaterialSlot.Metal, MaterialSlot.Essence)
                .On("WandBiomeMetal", WandCore.Thread).WithBody("WandBiomeBody", WandCore.Thread),
            collar: new WeaponComponent<WandCollar, HolderStats>("Collar", plain: WandCollar.Torque),
            handle: new WeaponComponent<WandHandle, StaffStats>("Handle").All(MaterialSlot.Bone, MaterialSlot.Wrap, MaterialSlot.Fittings)
                .Of(WandHandle.Gnarled, MaterialSlot.Timber, MaterialSlot.Wrap, MaterialSlot.Fittings)
                .Of(WandHandle.Serpent, MaterialSlot.Timber, MaterialSlot.Wrap, MaterialSlot.Fittings)
                .Of(WandHandle.Tusk, MaterialSlot.Bone, MaterialSlot.Fittings));
    }
}
