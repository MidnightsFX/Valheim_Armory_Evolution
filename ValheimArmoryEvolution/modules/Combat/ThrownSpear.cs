using HarmonyLib;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // A forged spear in flight: the game's thrown spear of its tier, with the parts and gem of the one that left the hand.
    // Where it lands the game drops the item itself, so nothing about it is lost.
    internal class ThrownSpear : MonoBehaviour {
        private static readonly int key = "VAE_thrown".GetStableHashCode();
        // The tip goes this far into what it hits, as the game's do.
        private const float Depth = 0.2f;

        private static readonly Dictionary<PartMaterial, GameObject> prefabs = new Dictionary<PartMaterial, GameObject>();

        internal static GameObject Prefab(PartMaterial tier) => prefabs[tier];

        internal static void Create(PartMaterial tier, GameObject vanilla, Transform attach) {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab($"VAE_SpearThrown{tier}", vanilla);
            foreach (MeshRenderer model in prefab.GetComponentsInChildren<MeshRenderer>(true).ToArray()) { DestroyImmediate(model.gameObject); }
            GameObject spear = Instantiate(attach.gameObject, prefab.transform);
            foreach (Collider collider in spear.GetComponentsInChildren<Collider>(true)) { collider.enabled = false; }
            prefab.AddComponent<ThrownSpear>();
            PrefabManager.Instance.AddPrefab(prefab);
            prefabs[tier] = prefab;
        }

        private void Start() {
            ZNetView view = GetComponent<ZNetView>();
            if (view.IsValid() == false || WeaponBuild.TryParse(view.GetZDO().GetString(key), out WeaponBuild build) == false) { return; }
            MeleeAssembler spear = GetComponentInChildren<MeleeAssembler>();
            spear.Show(build);
            spear.transform.SetLocalPositionAndRotation(Vector3.forward * (Depth - spear.Tip), Quaternion.identity);
        }

        // Only the thrower's game runs this, before the first frame the spear is seen in.
        [HarmonyPatch(typeof(Projectile), nameof(Projectile.Setup))]
        private static class Projectile_Setup {
            private static void Postfix(Projectile __instance, ItemDrop.ItemData item) {
                if (__instance.TryGetComponent(out ThrownSpear _) == false || WeaponItems.TryGetBuild(item, out WeaponBuild build) == false) { return; }
                __instance.m_nview.GetZDO().Set(key, build.ToText());
                __instance.m_hitEffects = item.m_shared.m_secondaryAttack.m_hitEffect;
            }
        }
    }
}
