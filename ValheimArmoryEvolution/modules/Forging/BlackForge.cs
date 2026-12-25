using BepInEx.Configuration;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // What the game's black forge makes for our stations: embersteel, and the casts that Nord gold weapons start from.
    internal static class BlackForge {
        private const string Embersteel = "VAE_Embersteel";
        private const float HardeningSeconds = 50f;

        internal static void Create() {
            AddEmbersteel();
            AddRecipe(Embersteel, 3, ValConfig.EmbersteelCost);
            foreach (GoldCast part in WeaponCatalog.Casts) { AddCast(part); }
        }

        // A gold part as it comes out of the mould, and as it comes out of the frost foundry. Both look like the game's own cast.
        private static void AddCast(GoldCast part) {
            string cast = part.Item + "Cast";
            foreach (string name in new[] { cast, part.Item }) { AddPart(name, part.Looks); }
            AddRecipe(cast, 4, part.Cost, part.Made);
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

        private static void AddRecipe(string item, int level, ConfigEntry<string> cost, int made = 1) {
            CustomRecipe recipe = new CustomRecipe(new RecipeConfig {
                Item = item,
                Amount = made,
                CraftingStation = "blackforge",
                MinStationLevel = level,
            });
            ItemManager.Instance.AddRecipe(recipe);
            ItemCosts.Follow(cost, price => recipe.Recipe.m_resources = price);
        }

        private static void AddPart(string name, string vanilla) {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, vanilla);
            ItemDrop.ItemData.SharedData shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
            shared.m_name = "$" + name.ToLowerInvariant();
            shared.m_description = shared.m_name + "_description";
            shared.m_maxStackSize = 10;
            ItemManager.Instance.AddItem(new CustomItem(prefab, fixReference: false));
        }
    }
}
