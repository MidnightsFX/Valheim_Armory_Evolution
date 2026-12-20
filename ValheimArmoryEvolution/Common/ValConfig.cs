using BepInEx.Configuration;
using System.IO;
using UnityEngine;
using ValheimArmoryEvolution.Common;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Weapons;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130
    internal class ValConfig {
        public static ConfigFile cfg;

        public static ConfigEntry<bool> EnableDebugMode;
        public static ConfigEntry<bool> EnableTerminalColors;

        public static ConfigEntry<float> ConfigApplyDelay;
        public static ConfigEntry<float> ConfigPollIntervalSeconds;

        public static ConfigEntry<string> WeaponForgeCost;
        public static ConfigEntry<string> EmbersteelCost;
        public static ConfigEntry<float> PartRefund;

        public static ConfigEntry<bool> DualWielding;
        public static ConfigEntry<KeyCode> OffHandKey;
        public static ConfigEntry<PadButton> OffHandButton;
        public static ConfigEntry<bool> FillOffHand;

        public enum PadButton { None, LeftStick, RightStick, LeftBumper, RightBumper, LeftTrigger, RightTrigger }

        // The game's name for a controller button, whatever the layout gives that button to do.
        public static string PadButtonName(PadButton button) {
            return button switch {
                PadButton.LeftStick => "JoyLStick",
                PadButton.RightStick => "JoyRStick",
                PadButton.LeftBumper => "JoyLBumper",
                PadButton.RightBumper => "JoyRBumper",
                PadButton.LeftTrigger => "JoyLTrigger",
                PadButton.RightTrigger => "JoyRTrigger",
                _ => null,
            };
        }

        public static readonly string cfgFolder = ValheimArmoryEvolution.PluginName;

        // How long a burst of setting changes has to go quiet before the config file is written.
        private const float SaveDelaySeconds = 1f;
        private static bool savePending = false;

        public ValConfig(ConfigFile cf) {
            cfg = cf;
            // Off for the whole session. Binding writes nothing; the plugin writes once when Awake finishes,
            // then EnableDeferredSave batches every later change.
            cfg.SaveOnConfigSet = false;
            CreateConfigValues(cf);
            Logger.SetDebugLogging(EnableDebugMode.Value);

            ConfigFileWatcher.Register(cfg.ConfigFilePath, OnMainConfigFileChanged);
        }

        // A client must not reload: Jotunn has already replaced its in-memory values with the server's,
        // and a reload would clobber them with whatever this machine happens to have on disk.
        //
        // Not routed through ConfigChangeDebouncer -- Reload raises SettingChanged per entry, and those
        // are already debounced individually by whichever handler is attached to them.
        private static void OnMainConfigFileChanged(string _) {
            if (ZNet.instance == null || ZNet.instance.IsServer() == false) { return; }
            Logger.LogInfo("Configuration file has been changed, reloading settings.");
            cfg.Reload();
        }

        // Called once plugin setup has finished binding.
        //
        // With SaveOnConfigSet on, BepInEx rewrites the whole file for each value that changes, and a server's
        // sync changes many in one frame. Changes mark the file dirty instead, and it is written once, after
        // they settle.
        internal static void EnableDeferredSave() {
            cfg.SettingChanged += (_, _) => {
                savePending = true;
                ConfigChangeDebouncer.Schedule(cfg, SavePending, SaveDelaySeconds);
            };
        }

        // Writes the file if anything changed since the last write. The plugin also calls this on shutdown,
        // since a write still waiting on its delay would otherwise be lost when the game closes.
        internal static void SavePending() {
            if (savePending == false) { return; }
            savePending = false;
            try {
                Save();
            } catch (IOException e) {
                // Most likely another program has the file open. Leave it pending for the next change or shutdown.
                savePending = true;
                Logger.LogWarning($"Could not write the config file, will retry: {e.Message}");
            }
        }

        // Writes the file and re-stamps the watcher, so our own write is not taken for an external edit and
        // reloaded on the next poll.
        internal static void Save() {
            cfg.Save();
            ConfigFileWatcher.RefreshStamp(cfg.ConfigFilePath);
        }

        private void CreateConfigValues(ConfigFile Config) {
            EnableDebugMode = Config.Bind("Client config", "EnableDebugMode", false,
                new ConfigDescription("Enables Debug logging.", null, new ConfigurationManagerAttributes { IsAdvanced = true }));
            EnableDebugMode.SettingChanged += Logger.EnableDebugLogging;

            EnableTerminalColors = Config.Bind("Client config", "EnableTerminalColors", true, "Colours this mod's console command output by severity.");

            WeaponForgeCost = BindServerConfig("Weapon Forge", "Build Cost", "Stone:6, Wood:10, Bronze:4", "What building a Weapon Forge takes, as Item:amount, separated by commas.");
            foreach (ForgeAddon addon in ForgeAddon.All) { addon.Bind(); }
            EmbersteelCost = BindServerConfig("Weapon Forge", "Embersteel Cost", "FlametalNew:1, FrozenFuel:1", "What one bar of embersteel takes at the black forge, as Item:amount, separated by commas.");
            foreach (WeaponDefinition weapon in WeaponCatalog.All) { weapon.Cast?.Bind(); }
            PartRefund = BindServerConfig("Weapon Forge", "Part Refund", 0.5f, "Share of an old part's materials that comes back when it is replaced, rounded down. Gems always come back.", new AcceptableValueRange<float>(0f, 1f));

            DualWielding = BindServerConfig("Dual Wielding", "Enable Dual Wielding", true, "Lets players hold a one-handed sword, axe, mace, knife or fist weapon in each hand. Off while another dual wielding mod is installed.");
            OffHandKey = Config.Bind("Client config", "Off Hand Key", KeyCode.LeftAlt, "Held while using a one-handed weapon, puts it in the off hand beside the one already held. On the weapon in the main hand, swaps the two.");
            OffHandButton = Config.Bind("Client config", "Off Hand Button", PadButton.LeftStick, "The Off Hand Key on a controller: held while using a weapon from the inventory or the hotbar. The left stick button is free in both. A button the game holds for its own shortcuts, such as the left trigger, may not work in both. None turns it off.");
            FillOffHand = Config.Bind("Client config", "Fill Off Hand", false, "Using a second one-handed weapon puts it in the off hand when that is free, as a second fist weapon always does. The Off Hand Key then replaces the main weapon instead.");

            ConfigApplyDelay = BindServerConfig("Config", "Config Apply Delay", 1f, "Delay in seconds before a changed config entry is applied in-game. Coalesces a burst of rapid edits (typing, file reloads, server sync) into a single apply. Set to 0 to apply instantly.", new AcceptableValueRange<float>(0f, 10f), advanced: true);

            ConfigPollIntervalSeconds = BindServerConfig("Config", "Config Poll Interval", 30f, "Seconds between checks for edits to this mod's yaml config files and its BepInEx config file. Lower reacts faster to a hand edit, higher does less disk work.", new AcceptableValueRange<float>(1f, 300f), advanced: true);
        }

        // IsAdminOnly is what makes Jotunn push the server's value to every client. Use cfg.Bind directly for anything that
        // belongs to one machine, such as keys and logging.
        internal static ConfigEntry<T> BindServerConfig<T>(string category, string key, T value, string description, AcceptableValueBase acceptableValues = null, bool advanced = false) {
            return cfg.Bind(category, key, value,
                new ConfigDescription(description, acceptableValues, new ConfigurationManagerAttributes { IsAdminOnly = true, IsAdvanced = advanced }));
        }
    }
}
