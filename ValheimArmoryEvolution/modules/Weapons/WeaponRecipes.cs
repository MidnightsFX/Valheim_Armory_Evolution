using HarmonyLib;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Forging;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What a weapon is made of, as a recipe, for repairs and for mods that ask the game what an item costs. These recipes
    // are never in ObjectDB's list: the game's upgrade tab makes the item anew, which would lose its parts.
    internal static class WeaponRecipes {

        internal static void Fill(CompiledWeapon weapon) {
            WeaponBuild build = weapon.Build;
            Recipe recipe = weapon.Recipe;
            if (recipe == null) {
                recipe = weapon.Recipe = ScriptableObject.CreateInstance<Recipe>();
                recipe.name = $"Recipe_VAE_{build.ToText()}";
                recipe.m_item = WeaponItems.Prefab(build).GetComponent<ItemDrop>();
            }
            recipe.m_craftingStation = PrefabManager.Instance.GetPrefab(WeaponForge.PrefabName)?.GetComponent<CraftingStation>();
            // For repairs, which a forge without add-ons can do: the game counts no station as more than level 4 for them.
            recipe.m_minStationLevel = 1;

            Dictionary<string, PartCost> total = new Dictionary<string, PartCost>();
            foreach (int part in WeaponBuild.Parts) {
                float times = WeaponSettings.Style(build, part).Cost;
                foreach (KeyValuePair<string, PartCost> cost in WeaponSettings.Costs(build, part).SelectMany(costs => costs)) {
                    Add(total, cost.Key, Mathf.RoundToInt(cost.Value.Amount * times), Mathf.RoundToInt(cost.Value.PerLevel * times));
                }
            }
            if (WeaponSettings.Stats(build.Gem) is GemStats gem) { Add(total, gem.Item, 1, 0); }
            recipe.m_resources = total
                .Select(cost => new Piece.Requirement {
                    m_resItem = PrefabManager.Instance.GetPrefab(cost.Key)?.GetComponent<ItemDrop>(),
                    m_amount = cost.Value.Amount,
                    m_amountPerLevel = cost.Value.PerLevel,
                })
                .Where(requirement => requirement.m_resItem != null)
                .ToArray();
        }

        private static void Add(Dictionary<string, PartCost> total, string item, int amount, int perLevel) {
            if (total.TryGetValue(item, out PartCost sum) == false) { total.Add(item, sum = new PartCost()); }
            sum.Amount += amount;
            sum.PerLevel += perLevel;
        }

        [HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.GetRecipe))]
        private static class ObjectDB_GetRecipe {
            private static bool Prefix(ItemDrop.ItemData item, ref Recipe __result) {
                if (WeaponItems.Ready == false || WeaponItems.TryGetBuild(item, out WeaponBuild build) == false) { return true; }
                __result = WeaponCompiler.Get(build).Recipe;
                return false;
            }
        }
    }
}
