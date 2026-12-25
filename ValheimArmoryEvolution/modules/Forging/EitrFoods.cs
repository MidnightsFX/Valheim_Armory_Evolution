using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // Foods that give eitr before the Mistlands. Their recipes come and go with the setting; the foods themselves stay in the
    // game, so that what has been cooked is never lost.
    internal static class EitrFoods {
        private static readonly Food[] foods = {
            new Food("GlowcapSoup", 1, 14, 6, 40, "MushroomYellow:2, Thistle:1, Carrot:1", hot: true),
            new Food("SeersJelly", 1, 14, 6, 40, "Blueberries:4, GreydwarfEye:2, Honey:1"),
            new Food("BogBroth", 2, 16, 8, 46, "Turnip:2, MushroomYellow:2, Guck:1", hot: true),
            new Food("CandiedGuck", 2, 16, 8, 46, "Guck:2, Raspberry:3, Honey:1"),
            new Food("FrostrootStew", 3, 20, 9, 56, "Onion:2, Thistle:2, FreezeGland:1"),
            new Food("FrozenBerries", 3, 20, 9, 56, "Blueberries:4, FreezeGland:1, Honey:1"),
            new Food("GoldenPorridge", 4, 23, 11, 66, "Barley:3, Cloudberry:2, MushroomYellow:1", hot: true),
            new Food("CloudberrySeedcake", 4, 23, 11, 66, "BarleyFlour:3, Cloudberry:3, AncientSeed:1"),
        };

        private static readonly List<CustomRecipe> recipes = new List<CustomRecipe>();

        internal static void Create() {
            foreach (Food food in foods) { Create(food); }
            ValConfig.EitrFoods.SettingChanged += (_, _) => {
                foreach (CustomRecipe recipe in recipes) { recipe.Recipe.m_enabled = ValConfig.EitrFoods.Value; }
                if (Player.m_localPlayer != null) { Player.m_localPlayer.UpdateKnownRecipesList(); }
            };
        }

        private static void Create(Food food) {
            string name = "VAE_" + food.Key;
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, "DeerStew");
            Mesh mesh = Load<GameObject>(food.Key + ".fbx").GetComponentInChildren<MeshFilter>(true).sharedMesh;
            Material material = Look(food.Key);
            // One lies on the ground and the other is held while it is eaten.
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true)) {
                filter.sharedMesh = mesh;
                filter.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            GameObject attach = prefab.transform.Find("attach").gameObject;
            BoxCollider box = attach.GetComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;
            if (food.Hot == false) { Object.DestroyImmediate(prefab.transform.Find("fx_FoodSteam_Small").gameObject); }

            ItemDrop.ItemData.SharedData shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
            shared.m_name = "$" + name.ToLowerInvariant();
            shared.m_description = shared.m_name + "_description";
            shared.m_food = food.Health;
            shared.m_foodStamina = food.Stamina;
            shared.m_foodEitr = food.Eitr;
            WeaponIcons.RequestItem(shared, attach, IconView.Food);
            ItemManager.Instance.AddItem(new CustomItem(prefab, fixReference: false));

            CustomRecipe recipe = new CustomRecipe(new RecipeConfig {
                Item = name,
                CraftingStation = "piece_cauldron",
                MinStationLevel = food.CauldronLevel,
                Enabled = ValConfig.EitrFoods.Value,
            });
            recipe.Recipe.m_resources = ItemCosts.Read(food.Cost);
            ItemManager.Instance.AddRecipe(recipe);
            recipes.Add(recipe);
        }

        private static Material Look(string key) {
            Material material = new Material(PartModels.ItemShader) { name = key, mainTexture = Load<Texture2D>(key + ".png") };
            material.SetTexture("_MetallicGlossMap", Load<Texture2D>(key + "_m.png"));
            material.SetTexture("_BumpMap", Load<Texture2D>(key + "_n.png"));
            material.SetFloat("_UseGlossmap", 1f);
            material.SetFloat("_Glossiness", 0.5f);
            Texture2D glow = Load<Texture2D>(key + "_e.png");
            if (glow != null) {
                material.SetTexture("_EmissionMap", glow);
                material.SetColor("_EmissionColor", Color.white * 0.35f);
            }
            return material;
        }

        private static T Load<T>(string asset) where T : Object => ValheimArmoryEvolution.EmbeddedResourceBundle.LoadAsset<T>(asset);

        private sealed class Food {
            internal readonly string Key, Cost;
            internal readonly int CauldronLevel;
            internal readonly float Health, Stamina, Eitr;
            internal readonly bool Hot;

            internal Food(string key, int cauldronLevel, float health, float stamina, float eitr, string cost, bool hot = false) {
                Key = key;
                CauldronLevel = cauldronLevel;
                Health = health;
                Stamina = stamina;
                Eitr = eitr;
                Cost = cost;
                Hot = hot;
            }
        }
    }
}
