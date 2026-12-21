using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Gems {

    // The mod's own orb of the Deep North: the game's frostfire orb made green, found wherever the game's two orbs are.
    internal static class Earthspirit {
        private const string PrefabName = "VAE_OrbEarthspirit", Frostfire = "OrbFrostFire", Thunderblood = "OrbThunderBlood";

        private static GameObject prefab;

        internal static void Register() {
            PrefabManager.OnVanillaPrefabsAvailable += Create;
        }

        private static void Create() {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            if (WeaponItems.Ready == false) { return; }

            prefab = PrefabManager.Instance.CreateClonedPrefab(PrefabName, Frostfire);
            MeshRenderer ball = prefab.transform.Find("attach/default").GetComponent<MeshRenderer>();
            ball.sharedMaterial = new Material(ball.sharedMaterial);
            ball.sharedMaterial.SetTexture("_FoamTex", PartModels.EarthspiritOrb);
            ball.sharedMaterial.SetColor("_Color", new Color(0.3f, 0.8f, 0.15f));
            ball.sharedMaterial.SetColor("_EmissionColor", new Color(0.01f, 0.36f, 0.05f));
            Transform fire = ball.transform.Find("Burny vfx");
            foreach (string flames in new[] { "fx_Torch_Basic", "flames" }) { Pieces.GreenFire(fire.Find(flames).GetComponent<ParticleSystem>()); }
            ParticleSystem.MainModule flare = fire.Find("flare").GetComponent<ParticleSystem>().main;
            flare.startColor = new Color(0.1f, 1f, 0.25f, flare.startColor.color.a);
            fire.Find("Point light").GetComponent<Light>().color = Pieces.GreenLight;

            ItemDrop item = prefab.GetComponent<ItemDrop>();
            ItemDrop.ItemData.SharedData shared = item.m_itemData.m_shared;
            shared.m_name = "$vae_orbearthspirit";
            shared.m_description = shared.m_name + "_description";
            WeaponIcons.RequestItem(shared, ball.gameObject);
            ItemManager.Instance.AddItem(new CustomItem(prefab, fixReference: false));
            foreach (string stand in new[] { "itemstand", "itemstandh" }) { PrefabManager.Instance.GetPrefab(stand).GetComponent<ItemStand>().m_supportedItems.Add(item); }
        }

        // On each creature rather than on its prefab: those that places in the world come with have drops of their own.
        [HarmonyPatch(typeof(CharacterDrop), nameof(CharacterDrop.Start))]
        private static class CharacterDrop_Start {
            private static void Postfix(CharacterDrop __instance) {
                CharacterDrop.Drop beside = __instance.m_drops.FirstOrDefault(drop => drop.m_prefab != null && (drop.m_prefab.name == Frostfire || drop.m_prefab.name == Thunderblood));
                if (beside == null || prefab == null) { return; }
                __instance.m_drops.Add(new CharacterDrop.Drop {
                    m_prefab = prefab,
                    m_amountMin = beside.m_amountMin,
                    m_amountMax = beside.m_amountMax,
                    m_chance = beside.m_chance,
                    m_onePerPlayer = beside.m_onePerPlayer,
                    m_levelMultiplier = beside.m_levelMultiplier,
                    m_levelMultiplierNotAmount = beside.m_levelMultiplierNotAmount,
                    m_dontScale = beside.m_dontScale,
                });
            }
        }
    }
}
