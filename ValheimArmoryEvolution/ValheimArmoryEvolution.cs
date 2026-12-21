using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using System.Reflection;
using UnityEngine;
using ValheimArmoryEvolution.Api;
using ValheimArmoryEvolution.Common;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution {
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    // Patched by DualWield, which needs it to be loaded first.
    [BepInDependency(DualWield.PathOfValheiman, BepInDependency.DependencyFlags.SoftDependency)]
    // The weapons are mod items, and every game works out their stats from the build saved in the item, so
    // players on different versions would disagree about the same weapon.
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    internal class ValheimArmoryEvolution : BaseUnityPlugin {
        public const string PluginGUID = "MidnightsFX.ValheimArmoryEvolution";
        public const string PluginName = "ValheimArmoryEvolution";
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Log;
        internal ValConfig cfg;
        // Set in Awake, not here: a static initialiser can run before BepInEx has registered this plugin, and Jotunn
        // then attributes the whole mod - its RPC names included - to Jotunn itself for the rest of the session.
        public static CustomLocalization Localization;
        // Null until VAEUnity has built the bundle into Assets/.
        public static AssetBundle EmbeddedResourceBundle;

        public void Awake() {
            Log = this.Logger;
            cfg = new ValConfig(Config);
            Localization = LocalizationManager.Instance.GetLocalization();

            if (typeof(ValheimArmoryEvolution).Assembly.GetManifestResourceInfo("ValheimArmoryEvolution.Assets.vae") != null) {
                EmbeddedResourceBundle = AssetUtils.LoadAssetBundleFromResources("ValheimArmoryEvolution.Assets.vae", typeof(ValheimArmoryEvolution).Assembly);
            }
            LocalizationLoader.AddLocalizations();

            // Registered here rather than from a Terminal hook so the commands also exist on a dedicated server.
            TerminalManager.Init();
            YamlConfigManager.Init();

            PartModels.Open(EmbeddedResourceBundle);
            WeaponSettings.Load();
            MovesetSettings.Load();
            // The first to hear that the game's items are there: the rest make weapons of what has been added by then.
            ArmoryParts.Register();
            GemMarks.Register();
            WeaponCompiler.Register();
            WeaponItems.Register();
            Earthspirit.Register();
            WeaponForge.Register();
            gameObject.AddComponent<WeaponIcons>();

            Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), PluginGUID);

            ValConfig.Save();
            ValConfig.EnableDeferredSave();
        }

        public void OnDestroy() {
            ValConfig.SavePending();
        }
    }
}
