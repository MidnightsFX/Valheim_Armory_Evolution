using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using System.Reflection;
using UnityEngine;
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
        public const string PluginGUID = API.PluginGUID;
        public const string PluginName = "ValheimArmoryEvolution";
        public const string PluginVersion = "1.3.0";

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

            EmbeddedResourceBundle = EmbeddedBundle.Load(typeof(ValheimArmoryEvolution).Assembly, "ValheimArmoryEvolution.Assets.vae");
            LocalizationLoader.AddLocalizations();

            TerminalManager.Init();
            gameObject.AddComponent<ConfigFileWatcher>();

            PartModels.Open(EmbeddedResourceBundle);
            WeaponSettings.Load();
            Conversions.Load();
            MovesetSettings.Load();
            // The first to hear that the game's items are there: the rest make weapons of what has been added by then.
            PartRegistry.Register();
            GemMarks.Register();
            WeaponCompiler.Register();
            WeaponTooltip.Register();
            Digging.Register();
            WeaponItems.Register();
            Earthspirit.Register();
            Station.Register();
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
