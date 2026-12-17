#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    internal static partial class YamlConfigManager {

        // Called from Init().
        private static void RegisterConfigFiles() {
            modules.Weapons.WeaponSettings.Register();
        }
    }
}
