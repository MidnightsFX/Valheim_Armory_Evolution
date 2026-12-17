using HarmonyLib;
using System.Text;

namespace ValheimArmoryEvolution.modules.Parts {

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
            private static void Postfix(ItemDrop.ItemData item, ref string __result) {
                if (WeaponItems.Ready == false || WeaponItems.TryGetBuild(item, out WeaponBuild build) == false) { return; }
                StringBuilder text = new StringBuilder(__result).Append('\n');
                foreach (int i in WeaponBuild.Parts) {
                    PartKind kind = build.Kind(i);
                    PartChoice part = build[i];
                    text.Append($"\n{PartCatalog.NameToken(kind)}: <color=orange>{PartCatalog.NameToken(part.Metal)} {PartCatalog.NameToken(kind, part.Style)}</color>");
                }
                if (build.Gem != Gem.None) {
                    text.Append($"\n$vae_gem: <color=orange>{PartCatalog.NameToken(build.Gem)}</color> {PartCatalog.NameToken(build.Gem)}_effect");
                }
                __result = text.ToString();
            }
        }
    }
}
