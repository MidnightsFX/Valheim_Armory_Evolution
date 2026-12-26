using HarmonyLib;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // A forged weapon in flight: the game's thrown spear of its tier, with the parts and gem of the one that left the hand.
    // Where it lands the game drops the item itself, so nothing about it is lost.
    internal class ThrownWeapon : MonoBehaviour {
        private static readonly int key = "VAE_thrown".GetStableHashCode();
        // The tip goes this far into what it hits, as the game's do.
        private const float Depth = 0.2f;
        // Degrees a second an axe turns end over end.
        private const float Turning = 1440f;

        private static readonly Dictionary<(WeaponType, PartMaterial), GameObject> prefabs = new Dictionary<(WeaponType, PartMaterial), GameObject>();

        // Level for an axe thrown from the side: the head goes round from the right.
        private const string Sidearm = "throw_sidearm";
        private static readonly Quaternion level = Quaternion.AngleAxis(-90f, Vector3.forward);
        // The game starts every throw at the height of the shoulders. This one is seen to leave the lower hand, and to rise from
        // there within so many seconds.
        private const float Lower = 0.35f, Rising = 0.15f;

        private Transform turned;
        private Quaternion lie = Quaternion.identity;
        private float angle, low;

        internal static GameObject Prefab(WeaponBuild build) => prefabs[(build.Type, build.Lead.Material)];

        internal static void Create(MeleeWeapon weapon, PartMaterial tier, GameObject vanilla, Transform attach) {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab($"VAE_{weapon.Type}Thrown{tier}", vanilla);
            foreach (MeshRenderer model in prefab.GetComponentsInChildren<MeshRenderer>(true).ToArray()) { DestroyImmediate(model.gameObject); }
            GameObject flying = Instantiate(attach.gameObject, prefab.transform);
            foreach (Collider collider in flying.GetComponentsInChildren<Collider>(true)) { collider.enabled = false; }
            prefab.AddComponent<ThrownWeapon>();
            // A spear's lies a spear's length behind what it hit.
            if (weapon.ThrowsAs != null) { prefab.GetComponent<Projectile>().m_spawnOffset = new Vector3(0f, 0f, -0.35f); }
            PrefabManager.Instance.AddPrefab(prefab);
            prefabs[(weapon.Type, tier)] = prefab;
        }

        private void Start() {
            ZNetView view = GetComponent<ZNetView>();
            if (view.IsValid() == false || WeaponBuild.TryParse(view.GetZDO().GetString(key), out WeaponBuild build) == false) { return; }
            MeleeAssembler weapon = GetComponentInChildren<MeleeAssembler>();
            weapon.Show(build);
            weapon.transform.SetLocalPositionAndRotation(Vector3.forward * (Depth - weapon.Tip), Quaternion.identity);
            if (((MeleeWeapon)build.Definition).ThrowsAs == null) { return; }
            // Head up and edge ahead, turning round a point just below the head.
            turned = new GameObject("turned").transform;
            turned.SetParent(transform, false);
            if (MovesetSettings.Of(build)?.Secondary.Animation == Sidearm) { (lie, low) = (level, Lower); }
            weapon.transform.SetParent(turned, false);
            Quaternion upright = Quaternion.LookRotation(Vector3.up, Vector3.right);
            weapon.transform.SetLocalPositionAndRotation(upright * Vector3.forward * -(weapon.Tip * 0.75f), upright);
        }

        private void Update() {
            if (turned == null) { return; }
            angle += Turning * Time.deltaTime;
            low = Mathf.MoveTowards(low, 0f, Lower / Rising * Time.deltaTime);
            turned.localPosition = Vector3.down * low;
            turned.localRotation = lie * Quaternion.AngleAxis(angle, Vector3.right);
        }

        // Only the thrower's game runs this, before the first frame it is seen in.
        [HarmonyPatch(typeof(Projectile), nameof(Projectile.Setup))]
        private static class Projectile_Setup {
            private static void Postfix(Projectile __instance, ItemDrop.ItemData item) {
                if (__instance.TryGetComponent(out ThrownWeapon _) == false || WeaponItems.TryGetBuild(item, out WeaponBuild build) == false) { return; }
                __instance.m_nview.GetZDO().Set(key, build.ToText());
                __instance.m_hitEffects = item.m_shared.m_secondaryAttack.m_hitEffect;
            }
        }
    }
}
