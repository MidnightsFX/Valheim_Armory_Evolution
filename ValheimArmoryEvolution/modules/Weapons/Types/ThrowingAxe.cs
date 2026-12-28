using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum ThrowingAxeHead { Francisca, Hatchet, Hurlbat, Crescent, Raven, Ringed, Cinder }
    internal enum ThrowingAxeHaft { Straight, Curved, Wrapped, Banded }

    // A light axe with a spear's throw as its secondary. Its collars and caps are the axe's.
    internal static class ThrowingAxe {
        internal static readonly MeleeWeapon Definition = new MeleeWeapon(WeaponType.ThrowingAxe,
            lead: new WeaponComponent<ThrowingAxeHead, LeadStats>("Head")
                .On("ThrowingAxeBiomeMetal", ThrowingAxeHead.Ringed, ThrowingAxeHead.Cinder).WithBody("EmberBody", ThrowingAxeHead.Cinder),
            guard: new WeaponComponent<AxeCollar, GuardStats>("Collar").DrawnAs(WeaponType.Axe),
            grip: new WeaponComponent<ThrowingAxeHaft, GripStats>("Haft")
                .Of(ThrowingAxeHaft.Straight, MaterialSlot.Timber, MaterialSlot.Fittings).Of(ThrowingAxeHaft.Curved, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(ThrowingAxeHaft.Wrapped, MaterialSlot.Wrap, MaterialSlot.Timber, MaterialSlot.Fittings)
                .Of(ThrowingAxeHaft.Banded, MaterialSlot.Timber, MaterialSlot.Binding, MaterialSlot.Fittings),
            end: new WeaponComponent<AxeCap, EndStats>("Cap").DrawnAs(WeaponType.Axe)) {
            Game = Axe.Definition.Game,
            Joints = new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 0, Headed = true },
            Icon = _ => IconView.AxeHead,
            Throwing = Spear.Definition.Game,
            Tumbles = true,
            // An axe's swing is weaker than a spear's thrust, which a throw goes by.
            ThrowDamage = 1.1f,
            MadeAt = Station.BowyerBench,
            Works = Axe.Definition.Works,
            Cast = new GoldCast { Item = "VAE_GoldThrowingAxeHead", Looks = "AxeGoldUncooked", Name = "Throwing Axe Head", Weapon = "a throwing axe", Mould = "MoldAxe", Gold = 9 },
        };
    }
}
