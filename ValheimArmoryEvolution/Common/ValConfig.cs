using BepInEx.Configuration;
using System.IO;
using UnityEngine;
using ValheimArmoryEvolution.Common;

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
        public static ConfigEntry<string> CastBladeCost;
        public static ConfigEntry<string> CastAxeHeadCost;
        public static ConfigEntry<string> CastMaceHeadCost;
        public static ConfigEntry<string> CastKnifeBladeCost;
        public static ConfigEntry<string> CastFistHeadCost;
        public static ConfigEntry<string> CastSpearHeadCost;
        public static ConfigEntry<string> CastAtgeirHeadCost;
        public static ConfigEntry<string> CastGreatswordBladeCost;
        public static ConfigEntry<string> CastBattleaxeHeadCost;
        public static ConfigEntry<string> CastSledgeHeadCost;
        public static ConfigEntry<string> CastBucklerFaceCost;
        public static ConfigEntry<string> CastRoundShieldFaceCost;
        public static ConfigEntry<string> CastKiteShieldFaceCost;
        public static ConfigEntry<string> CastTowerShieldFaceCost;
        public static ConfigEntry<string> CastShortbowLimbCost;
        public static ConfigEntry<string> CastLongbowLimbCost;
        public static ConfigEntry<string> CastGreatbowLimbCost;
        public static ConfigEntry<string> CastLightCrossbowProdCost;
        public static ConfigEntry<string> CastCrossbowProdCost;
        public static ConfigEntry<string> CastHeavyCrossbowProdCost;
        public static ConfigEntry<float> StationRange;
        public static ConfigEntry<float> PartRefund;

        public static ConfigEntry<bool> DualWielding;
        public static ConfigEntry<KeyCode> OffHandKey;
        public static ConfigEntry<bool> FillOffHand;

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

        private static ConfigEntry<string> BindCast(string part, string mould, string weapon, int gold = 13, string number = "a") => BindServerConfig("Weapon Forge", $"Cast Nord Gold {part} Cost", $"Gold:{gold}, {mould}:1",
            $"What casting {number} Nord gold {part.ToLowerInvariant()} at the black forge takes, as Item:amount, separated by commas. The cast is hardened in a frost foundry before it goes into {weapon}.");

        private void CreateConfigValues(ConfigFile Config) {
            EnableDebugMode = Config.Bind("Client config", "EnableDebugMode", false,
                new ConfigDescription("Enables Debug logging.", null, new ConfigurationManagerAttributes { IsAdvanced = true }));
            EnableDebugMode.SettingChanged += Logger.EnableDebugLogging;

            EnableTerminalColors = Config.Bind("Client config", "EnableTerminalColors", true, "Colours this mod's console command output by severity.");

            WeaponForgeCost = BindServerConfig("Weapon Forge", "Build Cost", "Stone:6, Wood:10, Bronze:4", "What building a Weapon Forge takes, as Item:amount, separated by commas.");
            EmbersteelCost = BindServerConfig("Weapon Forge", "Embersteel Cost", "FlametalNew:1, FrozenFuel:1", "What one bar of embersteel takes at the black forge, as Item:amount, separated by commas.");
            CastBladeCost = BindCast("Blade", "MoldSword", "a sword");
            CastAxeHeadCost = BindCast("Axe Head", "MoldAxe", "an axe");
            CastMaceHeadCost = BindCast("Mace Head", "MoldMace", "a mace");
            CastKnifeBladeCost = BindCast("Knife Blade", "MoldKnife", "a knife");
            CastFistHeadCost = BindCast("Fist Heads", "MoldFistweapon", "a fist weapon", 12, "two");
            CastSpearHeadCost = BindCast("Spear Head", "MoldSpear", "a spear");
            CastAtgeirHeadCost = BindCast("Atgeir Head", "MoldAtgeir", "an atgeir");
            CastGreatswordBladeCost = BindCast("Greatsword Blade", "MoldSword2H", "a greatsword");
            CastBattleaxeHeadCost = BindCast("Battleaxe Head", "MoldAxe2H", "a battleaxe");
            CastSledgeHeadCost = BindCast("Sledge Head", "MoldMace2H", "a sledge");
            CastBucklerFaceCost = BindCast("Buckler Face", "MoldShieldBuckler", "a buckler", 7);
            CastRoundShieldFaceCost = BindCast("Round Shield Face", "MoldShieldRound", "a round shield", 11);
            CastKiteShieldFaceCost = BindCast("Kite Shield Face", "MoldShieldTower", "a kite shield", 15);
            CastTowerShieldFaceCost = BindCast("Tower Shield Face", "MoldShieldTower", "a tower shield", 15);
            CastShortbowLimbCost = BindCast("Shortbow Limbs", "MoldBow", "a shortbow", 11, "the");
            CastLongbowLimbCost = BindCast("Longbow Limbs", "MoldBow", "a longbow", 16, "the");
            CastGreatbowLimbCost = BindCast("Greatbow Limbs", "MoldBow", "a greatbow", 24, "the");
            CastLightCrossbowProdCost = BindCast("Light Crossbow Prod", "MoldCrossbow", "a light crossbow", 11);
            CastCrossbowProdCost = BindCast("Crossbow Prod", "MoldCrossbow", "a crossbow", 16);
            CastHeavyCrossbowProdCost = BindCast("Heavy Crossbow Prod", "MoldCrossbow", "a heavy crossbow", 24);
            StationRange = BindServerConfig("Weapon Forge", "Station Range", 20f, "How close, in metres, the forge or black forge that a metal needs has to be to the Weapon Forge.", new AcceptableValueRange<float>(5f, 100f));
            PartRefund = BindServerConfig("Weapon Forge", "Part Refund", 0.5f, "Share of an old part's materials that comes back when it is replaced, rounded down. Gems always come back.", new AcceptableValueRange<float>(0f, 1f));

            DualWielding = BindServerConfig("Dual Wielding", "Enable Dual Wielding", true, "Lets players hold a one-handed sword, axe, mace, knife or fist weapon in each hand. Off while another dual wielding mod is installed.");
            OffHandKey = Config.Bind("Client config", "Off Hand Key", KeyCode.LeftAlt, "Held while using a one-handed weapon, puts it in the off hand beside the one already held. On the weapon in the main hand, swaps the two. On a gamepad this is the game's own alternate button.");
            FillOffHand = Config.Bind("Client config", "Fill Off Hand", false, "Using a second one-handed weapon puts it in the off hand when that is free, as a second fist weapon always does. The Off Hand Key then replaces the main weapon instead.");

            ConfigApplyDelay = BindServerConfig("Config", "Config Apply Delay", 1f, "Delay in seconds before a changed config entry is applied in-game. Coalesces a burst of rapid edits (typing, file reloads, server sync) into a single apply. Set to 0 to apply instantly.", new AcceptableValueRange<float>(0f, 10f), advanced: true);

            ConfigPollIntervalSeconds = BindServerConfig("Config", "Config Poll Interval", 30f, "Seconds between checks for edits to this mod's yaml config files and its BepInEx config file. Lower reacts faster to a hand edit, higher does less disk work.", new AcceptableValueRange<float>(1f, 300f), advanced: true);
        }

        // IsAdminOnly is what makes Jotunn push the server's value to every client. Use cfg.Bind directly for anything that
        // belongs to one machine, such as keys and logging.
        private static ConfigEntry<T> BindServerConfig<T>(string category, string key, T value, string description, AcceptableValueBase acceptableValues = null, bool advanced = false) {
            return cfg.Bind(category, key, value,
                new ConfigDescription(description, acceptableValues, new ConfigurationManagerAttributes { IsAdminOnly = true, IsAdvanced = advanced }));
        }
    }
}
