using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // The Weapon Forge with its add-ons, and what the black forge makes for it: embersteel, and the casts that Nord gold
    // weapons start from.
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

            StationModel looks = new StationModel(PrefabManager.Instance.CreateClonedPrefab(PrefabName, "forge"), "WeaponForge");
            CraftingStation forge = looks.Prefab.GetComponent<CraftingStation>();
            forge.m_name = StationName;
            forge.m_connectionPoint.localPosition = looks.Mark("connection");
            // The game's fire, smoke, light and warmth keep their places around its flames.
            Transform fire = forge.m_inUseObject.transform;
            fire.localPosition += looks.Mark("fire") - fire.Find("flames").localPosition;
            AddPiece(looks, StationName, "forge", ValConfig.WeaponForgeCost);
            foreach (ForgeAddon addon in ForgeAddon.All) { addon.Create(forge); }

            AddEmbersteel();
            AddBlackForgeRecipe(Embersteel, 3, ValConfig.EmbersteelCost);
            foreach (GoldCast part in WeaponCatalog.All.Select(weapon => weapon.Cast).Where(part => part != null)) { AddCast(part); }
            WeaponCompiler.RefillRecipes();
        }

        internal static void AddPiece(StationModel looks, string name, string station, ConfigEntry<string> cost) {
            CustomPiece piece = new CustomPiece(looks.Prefab, fixReference: false, new PieceConfig {
                Name = name,
                Description = name + "_description",
                PieceTable = "Hammer",
                Category = PieceCategories.Crafting,
                CraftingStation = station,
                Requirements = Requirements(cost.Value),
            });
            PieceManager.Instance.AddPiece(piece);
            cost.SettingChanged += (_, _) => piece.Piece.m_resources = Resolved(cost.Value);
            WeaponIcons.RequestPiece(looks.Prefab, looks.Looks);
        }

        // A gold part as it comes out of the mould, and as it comes out of the frost foundry. Both look like the game's own cast.
        private static void AddCast(GoldCast part) {
            string cast = part.Item + "Cast";
            foreach (string name in new[] { cast, part.Item }) { AddPart(name, part.Looks); }
            AddBlackForgeRecipe(cast, 4, part.Cost, part.Made);
            ItemManager.Instance.AddItemConversion(new CustomItemConversion(new CookingConversionConfig {
                Station = "piece_FrostFoundry",
                FromItem = cast,
                ToItem = part.Item,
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
            WeaponIcons.RequestItem(shared, bar.gameObject);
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
            List<Piece.Requirement> resolved = new List<Piece.Requirement>();
            foreach (RequirementConfig config in Requirements(text)) {
                ItemDrop item = PrefabManager.Instance.GetPrefab(config.Item)?.GetComponent<ItemDrop>();
                if (item == null) { Logger.LogWarning($"There is no item '{config.Item}', so '{text}' leaves it out."); }
                else { resolved.Add(new Piece.Requirement { m_resItem = item, m_amount = config.Amount }); }
            }
            return resolved.ToArray();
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
