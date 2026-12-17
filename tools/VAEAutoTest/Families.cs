using System.Linq;
using ValheimArmoryEvolution.modules.Weapons;

namespace VAEAutoTest {

    // The weapon types of each family, in the forge's order.
    internal static class Families {
        internal static readonly WeaponType[] Melee = Of<MeleeWeapon>(), Shields = Of<ShieldWeapon>(), Bows = Of<BowWeapon>(), Crossbows = Of<CrossbowWeapon>();

        private static WeaponType[] Of<T>() where T : WeaponDefinition => WeaponCatalog.All.OfType<T>().Select(weapon => weapon.Type).ToArray();
    }
}
