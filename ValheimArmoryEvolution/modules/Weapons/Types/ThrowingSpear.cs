using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum ThrowingSpearHead { Leaf, Javelin, Fang, Angon, Stinger, Cinder, Gungnir }
    internal enum ThrowingSpearShaft { Straight, Wrapped, Carved, Corded }

    // A light spear that is thrown. Its collars and butts are slimmer ones of the forge's spears, painted on the same sheets.
    internal static class ThrowingSpear {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.ThrowingSpear,
            lead: new WeaponComponent<ThrowingSpearHead, LeadStats>("Head").On("SpearBiomeMetal", ThrowingSpearHead.Gungnir)
                .On("SpearThrowMetal", ThrowingSpearHead.Fang, ThrowingSpearHead.Angon, ThrowingSpearHead.Stinger, ThrowingSpearHead.Cinder).WithBody("EmberBody", ThrowingSpearHead.Cinder),
            guard: new WeaponComponent<SpearCollar, GuardStats>("Collar").Of(SpearCollar.Feathers, MaterialSlot.Metal, MaterialSlot.Binding),
            grip: new WeaponComponent<ThrowingSpearShaft, GripStats>("Shaft")
                .Of(ThrowingSpearShaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(ThrowingSpearShaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(ThrowingSpearShaft.Carved, MaterialSlot.Timber, MaterialSlot.Fittings).Of(ThrowingSpearShaft.Corded, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings),
            end: new WeaponComponent<SpearButt, EndStats>("Butt")) {
            Game = Spear.Definition.Game,
            MetalSheet = Spear.Definition.MetalSheet,
            GripSheet = Spear.Definition.GripSheet,
            Joints = Spear.Definition.Joints,
            Throwing = Spear.Definition.Game,
            Hold = Hold.PointForward,
            Icon = _ => IconView.Point,
            MadeAt = Station.BowyerBench,
            Cast = new GoldCast { Item = "VAE_GoldThrowingSpearHead", Looks = "SpearGoldUncooked", Name = "Throwing Spear Head", Weapon = "a throwing spear", Mould = "MoldSpear" },
        };
    }
}
