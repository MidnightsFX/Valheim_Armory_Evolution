using HarmonyLib;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // The game drops a dose of poison smaller than what is left of the last one, while fire and spirit add up. Spells hit often,
    // so theirs adds up too. This runs in the game of whoever owns the target, which knows of another player only what they hold.
    internal static class StaffPoison {
        private static bool adding;

        private static bool HoldsStaff(Character attacker) {
            if (attacker is Player == false || attacker.m_nview.IsValid() == false) { return false; }
            // A poison focus gives a little with every hit.
            if (EquippedBuilds.LeftOf(attacker.m_nview.GetZDO()) is WeaponBuild { Definition: FocusWeapon focus } left && Foci.ElementOf(focus.HeadOf(left.Lead.Style)) == Element.Poison) { return true; }
            GameObject held = ObjectDB.instance.GetItemPrefab(attacker.m_nview.GetZDO().GetInt(ZDOVars.s_rightItem));
            return WeaponItems.IsOurs(held) && held.GetComponent<ItemDrop>().m_itemData.m_shared.m_skillType == Skills.SkillType.ElementalMagic;
        }

        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class Character_RPC_Damage {
            private static void Prefix(HitData hit) => adding = hit.m_damage.m_poison > 0f && HoldsStaff(hit.GetAttacker());
            private static void Finalizer() => adding = false;
        }

        [HarmonyPatch(typeof(SE_Poison), nameof(SE_Poison.AddDamage))]
        private static class SE_Poison_AddDamage {
            private static void Prefix(SE_Poison __instance, ref float damage) {
                if (adding) { damage += Mathf.Max(0f, __instance.m_damageLeft); }
            }
        }
    }
}
