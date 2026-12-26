using HarmonyLib;
using ValheimArmoryEvolution.modules.Forging;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal static class WeaponItemPatches {

        // Every path that loads an item into an inventory ends here, with its custom data already set.
        [HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.EnsureValid))]
        private static class ItemDrop_EnsureValid {
            private static void Postfix(ItemDrop __instance) => WeaponItems.Refresh(__instance.m_itemData);
        }

        // Items on the ground, and on item and armor stands.
        [HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.LoadFromZDO))]
        private static class ItemDrop_LoadFromZDO {
            private static void Postfix(ItemDrop.ItemData itemData) => WeaponItems.Refresh(itemData);
        }

        [HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetTooltip), typeof(ItemDrop.ItemData), typeof(int), typeof(bool), typeof(float), typeof(int), typeof(bool))]
        private static class ItemData_GetTooltip {
            private static void Postfix(ItemDrop.ItemData item, int qualityLevel, ref string __result) {
                if (WeaponItems.Ready == false || WeaponItems.TryGetBuild(item, out WeaponBuild build) == false) { return; }
                __result = WeaponTooltip.Add(__result, build, qualityLevel);
                if (WeaponItems.IsUnreadable(item)) { __result += "\n<color=red>$vae_forge_unreadable</color>"; }
            }
        }
    }
}
