using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // Lets one swing flow into the next. The game blends into most of its swings within 0.1 s, less when they play fast, which is
    // enough between swings made for each other but makes the arms jump between any others.
    //
    // Runs for every player nearby, as the game sends them all the same trigger.
    internal static class SwingBlend {
        // By animation trigger: the animator's state, and how long to blend into it, in seconds of the animation. That is about a
        // quarter of a second as it is seen, as some animations start slower or faster than they are, and less for one that hits
        // sooner.
        // Pace: the speed an animation sets for itself in its first moment, which a blend that is asked for by script skips.
        private static readonly Dictionary<string, (int State, float Seconds, float Pace)> swings = new Dictionary<string, (int, float, float)>();

        static SwingBlend() {
            void Add(string trigger, string state, float seconds, float pace = 1f) => swings.Add(trigger, (Animator.StringToHash(state), seconds, pace));
            Add("swing_longsword0", "swing_sword 0", 0.25f);
            Add("swing_longsword1", "swing_sword 1", 0.23f);
            Add("swing_longsword2", "swing_sword 2", 0.2f);
            // 0.2 in the game, which only slows it down after a first picture at full speed.
            Add("sword_secondary", "sword_secondary", 0.06f, 0.24f);
            Add("swing_axe0", "swing_axe 0", 0.25f);
            Add("swing_axe1", "swing_axe 1", 0.25f);
            Add("swing_axe2", "swing_axe 2", 0.25f);
            Add("axe_secondary", "axe_secondary", 0.25f);
            Add("mace_secondary", "mace_secondary", 0.25f);
            Add("knife_stab0", "knife slash 1", 0.19f);
            Add("knife_stab1", "knife slash 2", 0.16f);
            Add("knife_stab2", "knife slash 3", 0.25f);
            Add("knife_secondary", "knife secondary", 0.13f, 0.5f);
            Add("unarmed_attack0", "Unarmed punch 1", 0.5f, 2f);
            Add("unarmed_attack1", "Unarmed punch 2", 0.5f, 2f);
            Add("unarmed_kick", "Unarmed kick", 0.25f);
            Add("spear_poke", "spear_poke", 0.21f, 0.8f);
            Add("atgeir_attack0", "atgeir_attack 0", 0.25f);
            Add("atgeir_attack1", "atgeir_attack 1", 0.25f);
            Add("atgeir_attack2", "atgeir_attack 2", 0.25f);
            Add("atgeir_secondary", "atgeir_secondary", 0.5f, 2f);
            Add("greatsword0", "swing_greatsword 0", 0.25f);
            Add("greatsword1", "swing_greatsword 1", 0.37f);
            Add("greatsword2", "swing_greatsword 2", 0.25f);
            Add("greatsword_secondary", "greatsword_secondary", 0.25f);
            Add("battleaxe_attack0", "battleaxe_attack 0", 0.3f);
            Add("battleaxe_secondary", "battleaxe_powerattack", 0.25f);
            Add("swing_sledge", "swing_sledge", 0.25f);
            Add("dual_knives0", "dual knives slash 1", 0.15f);
            Add("dual_knives1", "dual knives slash 2", 0.15f);
            Add("dual_knives2", "dual knives slash 3", 0.15f);
            Add("dualaxes0", "DualAxes 0", 0.19f);
            Add("dualaxes1", "DualAxes 1", 0.25f);
            Add("dualaxes2", "DualAxes 2", 0.25f);
            Add("dualaxes3", "DualAxes 3", 0.25f);
            Add("dualaxes_secondary", "DualAxes_secondary", 0.25f);
        }

        internal static float Pace(string animation) => swings.TryGetValue(animation, out (int State, float Seconds, float Pace) swing) ? swing.Pace : 1f;

        [HarmonyPatch(typeof(ZSyncAnimation), nameof(ZSyncAnimation.RPC_SetTrigger))]
        private static class ZSyncAnimation_RPC_SetTrigger {
            private static bool Prefix(ZSyncAnimation __instance, string name) {
                if (swings.TryGetValue(name, out (int State, float Seconds, float Pace) swing) == false || __instance.TryGetComponent(out Player player) == false
                    || IsOurs(player.m_visEquipment) == false || __instance.m_animator.HasState(0, swing.State) == false) { return true; }
                __instance.m_animator.CrossFadeInFixedTime(swing.State, swing.Seconds, 0, 0f);
                // The others get the speed from the player's own game.
                if (player.IsOwner()) { player.m_animEvent.Speed(swing.Pace); }
                return false;
            }
        }

        private static bool IsOurs(VisEquipment equipment) {
            int right = equipment.m_currentRightItemHash;
            return (right != 0 && WeaponItems.IsOurs(ObjectDB.instance.GetItemPrefab(right))) || DualWield.Shows(equipment);
        }
    }
}
