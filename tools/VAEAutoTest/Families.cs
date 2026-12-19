using System.Linq;
using ValheimArmoryEvolution.modules.Weapons;

namespace VAEAutoTest {

    // The weapon types of each family, in the forge's order, and the materials every part comes in.
    internal static class Families {
        internal static readonly PartMaterial[] Metals = WeaponCatalog.Materials.Where(material => WeaponCatalog.KindOf(material) == MaterialKind.Metal).ToArray();
        internal static readonly WeaponType[] Melee = Of<MeleeWeapon>(), Shields = Of<ShieldWeapon>(), Bows = Of<BowWeapon>(), Crossbows = Of<CrossbowWeapon>();

        private static WeaponType[] Of<T>() where T : WeaponDefinition => WeaponCatalog.All.OfType<T>().Select(weapon => weapon.Type).ToArray();

        // A weapon from the shape of each part, written "Shape" or "Shape:Material". A part that does not come in the material
        // is of the first that it does come in.
        internal static WeaponBuild Mixed(WeaponType type, PartMaterial material, params string[] parts) {
            WeaponBuild build = WeaponBuild.Default(type, material);
            foreach (int part in WeaponBuild.Parts) {
                WeaponComponent component = build.Component(part);
                string[] halves = parts[part].Split(':');
                int shape = component.Find(halves[0]);
                PartMaterial of = halves.Length > 1 ? (PartMaterial)System.Enum.Parse(typeof(PartMaterial), halves[1]) : material;
                build = build.With(part, new PartChoice(shape, component.Takes(shape, of) ? of : WeaponCatalog.Materials.First(one => component.Takes(shape, one))));
            }
            return build;
        }

        // The same weapon, with each part that does not come in its material made of what lies beside that material.
        internal static WeaponBuild Sound(WeaponBuild build) {
            foreach (int part in WeaponBuild.Parts) {
                WeaponComponent component = build.Component(part);
                if (component.Takes(build[part].Style, build[part].Material) == false) {
                    build = build.With(part, new PartChoice(build[part].Style, WeaponCatalog.Beside(build[part].Material, component.SlotsOf(build[part].Style)[0].Kinds)));
                }
            }
            return build;
        }
    }
}
