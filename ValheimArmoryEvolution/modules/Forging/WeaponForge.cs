using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Parts;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Forging {

    // The Weapon Forge, and what the black forge makes for it: embersteel, and the casts that Nord gold weapons start from.
    internal static class WeaponForge {
        internal const string PrefabName = "VAE_WeaponForge";
        private const string StationName = "$vae_weaponforge";
        private const string Embersteel = "VAE_Embersteel";
        private const float HardeningSeconds = 50f;

        internal static void Register() {
            PrefabManager.OnVanillaPrefabsAvailable += Create;
        }

        private static void Create() {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            if (WeaponItems.Ready == false) { return; }

            GameObject forge = PrefabManager.Instance.CreateClonedPrefab(PrefabName, "forge");
            CraftingStation station = forge.GetComponent<CraftingStation>();
            station.m_name = StationName;
            CustomPiece piece = new CustomPiece(forge, fixReference: false, new PieceConfig {
                Name = StationName,
                Description = "$vae_weaponforge_description",
                PieceTable = "Hammer",
                Category = PieceCategories.Crafting,
                CraftingStation = "forge",
                Requirements = Requirements(ValConfig.WeaponForgeCost.Value),
            });
            PieceManager.Instance.AddPiece(piece);
            ValConfig.WeaponForgeCost.SettingChanged += (_, _) => piece.Piece.m_resources = Resolved(ValConfig.WeaponForgeCost.Value);

            AddEmbersteel();
            AddBlackForgeRecipe(Embersteel, 3, ValConfig.EmbersteelCost);
            AddCast("VAE_GoldBlade", "SwordGoldUncooked", ValConfig.CastBladeCost);
            AddCast("VAE_GoldAxeHead", "AxeGoldUncooked", ValConfig.CastAxeHeadCost);
            AddCast("VAE_GoldMaceHead", "MaceGoldUncooked", ValConfig.CastMaceHeadCost);
            AddCast("VAE_GoldKnifeBlade", "KnifeGoldUncooked", ValConfig.CastKnifeBladeCost);
            AddCast("VAE_GoldFistHead", "FistGoldUncooked", ValConfig.CastFistHeadCost, made: 2);
            AddCast("VAE_GoldSpearHead", "SpearGoldUncooked", ValConfig.CastSpearHeadCost);
            AddCast("VAE_GoldAtgeirHead", "AtgeirGoldUncooked", ValConfig.CastAtgeirHeadCost);
            AddCast("VAE_GoldGreatswordBlade", "THSwordGoldUncooked", ValConfig.CastGreatswordBladeCost);
            AddCast("VAE_GoldBattleaxeHead", "BattleaxeGoldUncooked", ValConfig.CastBattleaxeHeadCost);
            AddCast("VAE_GoldSledgeHead", "SledgeGoldUncooked", ValConfig.CastSledgeHeadCost);
            AddCast("VAE_GoldBucklerFace", "ShieldBucklerGoldUncooked", ValConfig.CastBucklerFaceCost);
            AddCast("VAE_GoldRoundShieldFace", "ShieldRoundGoldUncooked", ValConfig.CastRoundShieldFaceCost);
            AddCast("VAE_GoldKiteShieldFace", "ShieldTowerGoldUncooked", ValConfig.CastKiteShieldFaceCost);
            AddCast("VAE_GoldTowerShieldFace", "ShieldTowerGoldUncooked", ValConfig.CastTowerShieldFaceCost);
            AddCast("VAE_GoldShortbowLimb", "BowGoldUncooked", ValConfig.CastShortbowLimbCost);
            AddCast("VAE_GoldLongbowLimb", "BowGoldUncooked", ValConfig.CastLongbowLimbCost);
            AddCast("VAE_GoldGreatbowLimb", "BowGoldUncooked", ValConfig.CastGreatbowLimbCost);
            AddCast("VAE_GoldLightCrossbowProd", "CrossbowGoldUncooked", ValConfig.CastLightCrossbowProdCost);
            AddCast("VAE_GoldCrossbowProd", "CrossbowGoldUncooked", ValConfig.CastCrossbowProdCost);
            AddCast("VAE_GoldHeavyCrossbowProd", "CrossbowGoldUncooked", ValConfig.CastHeavyCrossbowProdCost);
            WeaponCompiler.RefillRecipes();
        }

        // A gold part as it comes out of the mould, and as it comes out of the frost foundry. Both look like the game's own cast.
        private static void AddCast(string hard, string vanilla, ConfigEntry<string> cost, int made = 1) {
            string cast = hard + "Cast";
            foreach (string name in new[] { cast, hard }) { AddPart(name, vanilla); }
            AddBlackForgeRecipe(cast, 4, cost, made);
            ItemManager.Instance.AddItemConversion(new CustomItemConversion(new CookingConversionConfig {
                Station = "piece_FrostFoundry",
                FromItem = cast,
                ToItem = hard,
                CookTime = HardeningSeconds,
            }));
        }

        private static void AddEmbersteel() {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(Embersteel, "FlametalNew");
            MeshRenderer bar = prefab.GetComponentInChildren<MeshRenderer>(true);
            bar.sharedMaterial = PartModels.Embersteel;
            ItemDrop.ItemData.SharedData shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
            shared.m_name = "$" + Embersteel.ToLowerInvariant();
            shared.m_description = shared.m_name + "_description";
            WeaponIcons.RequestBar(shared, bar.gameObject);
            ItemManager.Instance.AddItem(new CustomItem(prefab, fixReference: false));
        }

        private static void AddBlackForgeRecipe(string item, int level, ConfigEntry<string> cost, int made = 1) {
            CustomRecipe recipe = new CustomRecipe(new RecipeConfig {
                Item = item,
                Amount = made,
                CraftingStation = "blackforge",
                MinStationLevel = level,
                Requirements = Requirements(cost.Value),
            });
            ItemManager.Instance.AddRecipe(recipe);
            cost.SettingChanged += (_, _) => recipe.Recipe.m_resources = Resolved(cost.Value);
        }

        private static void AddPart(string name, string vanilla) {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, vanilla);
            ItemDrop.ItemData.SharedData shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
            shared.m_name = "$" + name.ToLowerInvariant();
            shared.m_description = shared.m_name + "_description";
            // One that comes back from a changed weapon falls to the ground when the inventory is full, but only if it stacks.
            shared.m_maxStackSize = 10;
            ItemManager.Instance.AddItem(new CustomItem(prefab, fixReference: false));
        }

        // "Item:amount, Item:amount"
        private static RequirementConfig[] Requirements(string text) {
            List<RequirementConfig> requirements = new List<RequirementConfig>();
            foreach (string entry in text.Split(',')) {
                string[] parts = entry.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1].Trim(), out int amount) && amount > 0) {
                    requirements.Add(new RequirementConfig(parts[0].Trim(), amount, recover: true));
                } else {
                    Logger.LogWarning($"'{entry.Trim()}' is not a cost; write it as Item:amount, such as Iron:4.");
                }
            }
            return requirements.ToArray();
        }

        private static Piece.Requirement[] Resolved(string text) {
            return Requirements(text)
                .Select(config => new Piece.Requirement { m_resItem = PrefabManager.Instance.GetPrefab(config.Item)?.GetComponent<ItemDrop>(), m_amount = config.Amount })
                .Where(requirement => requirement.m_resItem != null)
                .ToArray();
        }

        // The highest level of the stations with this name around a point, 0 when there is none.
        internal static int StationLevelNear(Vector3 point, string station) {
            List<CraftingStation> stations = new List<CraftingStation>();
            CraftingStation.FindStationsInRange(station, point, ValConfig.StationRange.Value, stations);
            return stations.Count == 0 ? 0 : stations.Max(near => near.GetLevel());
        }

        [HarmonyPatch(typeof(CraftingStation), nameof(CraftingStation.Interact))]
        private static class CraftingStation_Interact {
            private static bool Prefix(CraftingStation __instance, Humanoid user, bool repeat) {
                if (__instance.m_name != StationName) { return true; }
                if (repeat == false && user == Player.m_localPlayer && __instance.InUseDistance(user) && __instance.CheckUsable(Player.m_localPlayer, showMessage: true)) {
                    ForgeWindow.Open(__instance);
                }
                return false;
            }
        }
    }
}
