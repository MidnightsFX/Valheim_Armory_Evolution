using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // One item per weapon type and tier, the tier being the material of its leading part. Which weapon of that tier it is comes
    // from the build in the item's custom data.
    internal static class WeaponItems {
        private static readonly Dictionary<(WeaponType, PartMaterial), GameObject> prefabs = new Dictionary<(WeaponType, PartMaterial), GameObject>();
        // By the prefab itself: reading a prefab's name copies it, and this is asked every frame for whatever a player holds.
        private static readonly Dictionary<GameObject, WeaponBuild> plain = new Dictionary<GameObject, WeaponBuild>();

        internal static bool Ready => prefabs.Count > 0;

        internal static GameObject Prefab(WeaponType type, PartMaterial tier) => prefabs[(type, tier)];
        internal static GameObject Prefab(WeaponBuild build) => prefabs[(build.Type, build.Lead.Material)];

        internal static ItemDrop.ItemData.SharedData SharedOf(string prefab) {
            return PrefabManager.Instance.GetPrefab(prefab).GetComponent<ItemDrop>().m_itemData.m_shared;
        }

        // Null when Gems.yaml, or another mod's material, names an item that does not exist, or that its mod has yet to add.
        internal static Sprite IconOf(Gem gem) => IconOf(WeaponSettings.Stats(gem).Item);
        internal static Sprite IconOf(PartMaterial material) => IconOf(material.Item) ?? IconOf(material.Like.Item);

        private static Sprite IconOf(string prefab) {
            ItemDrop item = PrefabManager.Instance.GetPrefab(prefab)?.GetComponent<ItemDrop>();
            return item == null ? null : item.m_itemData.m_shared.m_icons.FirstOrDefault();
        }

        internal static void Register() {
            PrefabManager.OnVanillaPrefabsAvailable += Create;
        }

        private static void Create() {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            if (PartModels.Load() == false) { return; }

            foreach (WeaponDefinition weapon in WeaponCatalog.All) {
                foreach (PartMaterial material in WeaponCatalog.Materials.Where(weapon.Components[0].ComesIn)) {
                    WeaponBuild build = WeaponBuild.Default(weapon.Type, material);
                    GameObject prefab = PrefabManager.Instance.CreateClonedPrefab($"VAE_{weapon.Type}{material}", weapon.Game.Base);
                    Transform attach = prefab.transform.Find("attach");
                    // The game's crossbows hold their bolt's model inside the loaded one, so it may already be gone with it.
                    foreach (MeshRenderer vanilla in attach.GetComponentsInChildren<MeshRenderer>(true).ToArray()) {
                        if (vanilla != null) { Object.DestroyImmediate(vanilla.gameObject); }
                    }
                    // The game's painted shields set their paint on every renderer below them, which would wipe out ours.
                    foreach (ItemStyle style in prefab.GetComponentsInChildren<ItemStyle>(true)) { Object.DestroyImmediate(style); }
                    // The game's crossbows swap between the loaded and empty models just removed; CrossbowLoad shows ours.
                    foreach (WeaponLoadState load in prefab.GetComponentsInChildren<WeaponLoadState>(true)) { Object.DestroyImmediate(load); }
                    WeaponAssembler.AddTo(attach, build);
                    if (weapon is MeleeWeapon { Thrown: true }) {
                        // The game's point out of the lower side of the fist and are turned round for the ground. Ours point forward.
                        attach.localRotation = Quaternion.identity;
                        ThrownSpear.Create(material, SharedOf(weapon.Game.Tier(material)).m_secondaryAttack.m_attackProjectile, attach);
                    }
                    // So that it lies on the ground as the game's own does.
                    if (weapon.Hold != null) { attach.localRotation *= weapon.Hold.AtRest; }
                    prefabs[(weapon.Type, material)] = prefab;
                    plain[prefab] = build;
                }
            }
            // After every prefab exists: compiling a weapon needs the prefab of its tier.
            foreach (WeaponBuild build in plain.Values) {
                GameObject prefab = Prefab(build);
                ItemDrop drop = prefab.GetComponent<ItemDrop>();
                drop.m_itemData.m_dropPrefab = prefab;
                Dress(drop.m_itemData, build);
                ItemManager.Instance.AddItem(new CustomItem(prefab, fixReference: false));
            }
        }

        internal static bool IsOurs(GameObject prefab) => prefab != null && plain.ContainsKey(prefab);

        internal static bool TryGetBuild(ItemDrop.ItemData item, out WeaponBuild build) {
            build = default;
            if (item == null) { return false; }
            if (item.m_customData != null && item.m_customData.TryGetValue(WeaponBuild.DataKey, out string text) && WeaponBuild.TryParse(text, out build)) {
                return true;
            }
            return item.m_dropPrefab != null && plain.TryGetValue(item.m_dropPrefab, out build);
        }

        // Gives an item the stats, name and icon of its build. Loading an item makes it from its prefab, so this runs
        // again after every load.
        internal static void Refresh(ItemDrop.ItemData item) {
            if (Ready && TryGetBuild(item, out WeaponBuild build)) {
                Dress(item, build);
            }
        }

        private static void Dress(ItemDrop.ItemData item, WeaponBuild build) {
            CompiledWeapon weapon = WeaponCompiler.Get(build);
            // Epic Loot gives an indestructible weapon a copy of these, and would write in ours if it found them here instead.
            if (item.m_shared?.m_icons != weapon.Shared.m_icons) { item.m_shared = weapon.Shared; }
            WeaponIcons.Request(weapon);
        }

        internal static void SetBuild(ItemDrop.ItemData item, WeaponBuild build) {
            item.m_customData[WeaponBuild.DataKey] = build.ToText();
            item.m_dropPrefab = Prefab(build);
            Dress(item, build);
        }

        internal static ItemDrop.ItemData Make(WeaponBuild build, int quality, long crafterID, string crafterName) {
            ItemDrop.ItemData item = Prefab(build).GetComponent<ItemDrop>().m_itemData.Clone();
            SetBuild(item, build);
            item.m_quality = quality;
            item.m_worldLevel = Game.m_worldLevel;
            item.m_crafterID = crafterID;
            item.m_crafterName = crafterName;
            item.m_durability = item.GetMaxDurability();
            return item;
        }
    }
}
