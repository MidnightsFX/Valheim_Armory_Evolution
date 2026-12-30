using HarmonyLib;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // The game forgets that a crossbow is loaded once it leaves the hand. One whose spanner holds the string has it noted on the
    // item, which keeps it through being put away, dropped or stored, and through leaving the game.
    internal static class KeptLoad {
        private const string DataKey = "vae_loaded";
        // On a player: whether the crossbow on the back is loaded, for everyone who sees it.
        private static readonly int onBack = "vae_loaded_back".GetStableHashCode();

        internal static bool IsLoaded(ItemDrop.ItemData item) => item?.m_customData != null && item.m_customData.ContainsKey(DataKey);

        private static bool Keeps(ItemDrop.ItemData item) => WeaponItems.TryGetBuild(item, out WeaponBuild build) && WeaponCompiler.Get(build).Style.KeepsLoaded;

        // Another spanner lets go of the string.
        internal static void Check(ItemDrop.ItemData item) {
            if (IsLoaded(item) && Keeps(item) == false) { item.m_customData.Remove(DataKey); }
        }

        internal static void Sync(VisEquipment player, ItemDrop.ItemData back) {
            ZDO zdo = player.m_nview.GetZDO();
            bool loaded = IsLoaded(back);
            if (zdo != null && player.m_nview.IsOwner() && zdo.GetBool(onBack) != loaded) { zdo.Set(onBack, loaded); }
        }

        // Nobody for a crossbow that lies on the ground or hangs on a stand.
        internal static bool IsOnBack(VisEquipment player) => player != null && player.m_isPlayer && player.m_nview != null && player.m_nview.GetZDO()?.GetBool(onBack) == true;

        [HarmonyPatch(typeof(Player), nameof(Player.SetWeaponLoaded))]
        private static class Player_SetWeaponLoaded {
            private static void Postfix(ItemDrop.ItemData weapon) {
                if (weapon != null && Keeps(weapon)) { weapon.m_customData[DataKey] = "1"; }
            }
        }

        // The game would start to reload here.
        [HarmonyPatch(typeof(Player), nameof(Player.UpdateWeaponLoading))]
        private static class Player_UpdateWeaponLoading {
            private static void Prefix(Player __instance, ItemDrop.ItemData weapon) {
                if (weapon != null && __instance.m_weaponLoaded != weapon && IsLoaded(weapon) && Keeps(weapon)) { __instance.SetWeaponLoaded(weapon); }
            }
        }

        // The game unloads a weapon both when it shoots and when it is taken off, so only a shot may clear the note.
        [HarmonyPatch(typeof(Attack), nameof(Attack.OnAttackTrigger))]
        private static class Attack_OnAttackTrigger {
            private static void Postfix(Attack __instance) {
                if (__instance.m_requiresReload && __instance.m_character is Player player && player.m_weaponLoaded == null && IsLoaded(__instance.m_weapon)) { __instance.m_weapon.m_customData.Remove(DataKey); }
            }
        }
    }
}
