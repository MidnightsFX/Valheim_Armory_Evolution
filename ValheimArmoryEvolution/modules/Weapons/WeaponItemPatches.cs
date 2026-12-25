using HarmonyLib;
using System.Linq;
using System.Text;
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
                StringBuilder text = new StringBuilder(__result).Append(WeaponStats.InTooltip(WeaponCompiler.Get(build), qualityLevel)).Append('\n');
                foreach (int i in build.Parts) {
                    WeaponComponent component = build.Component(i);
                    PartChoice part = build[i];
                    text.Append($"\n{component.NameToken}: <color=orange>{part.Material.NameToken} {component.ShapeToken(part.Style)}</color>");
                    // What else it is made of, after the material that names it.
                    if (part[1] != null) { text.Append($" ({string.Join(", ", part.Materials.Skip(1).Select(material => material.NameToken))})"); }
                }
                if (build.Gem != Gem.None) {
                    text.Append($"\n$vae_gem: <color=orange>{WeaponCatalog.NameToken(build.Gem)}</color> {WeaponCatalog.NameToken(build.Gem)}_effect");
                }
                if (WeaponItems.IsUnreadable(item)) { text.Append("\n<color=red>$vae_forge_unreadable</color>"); }
                __result = text.ToString();
            }
        }
    }
}
