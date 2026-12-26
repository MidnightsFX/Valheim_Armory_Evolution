using HarmonyLib;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // How fast a bow lets its holder move while drawing it, or a crossbow while reloading it, and how much skill shortens the
    // draw or the reload. The game's bows and crossbows stop running and leave walking alone; a shortbow or a light crossbow
    // runs, a little slower, and a greatbow or a heavy crossbow slows a walk to a crawl. Movement is the moving player's own,
    // so others see it.
    internal static class BowHandling {

        private static CompiledWeapon Drawing(Character character) {
            if (character is not Humanoid holder || holder.IsDrawingBow() == false) { return null; }
            return WeaponItems.TryGetBuild(holder.GetCurrentWeapon(), out WeaponBuild build) && build.Definition is BowWeapon ? WeaponCompiler.Get(build) : null;
        }

        // The game cuts every bow's draw to a fifth at full skill, which is quicker than the shot it looses, so a skilled
        // archer would shoot a greatbow as often as any other bow. A bow may keep more of its draw.
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.GetAttackDrawPercentage))]
        private static class Humanoid_GetAttackDrawPercentage {
            private static void Postfix(Humanoid __instance, ref float __result) {
                if (__result <= 0f || Drawing(__instance) is not CompiledWeapon bow || bow.SkilledDraw == 0.2f) { return; }
                ItemDrop.ItemData.SharedData shared = __instance.GetCurrentWeapon().m_shared;
                float draw = Mathf.Lerp(shared.m_attack.m_drawDurationMin, shared.m_attack.m_drawDurationMin * bow.SkilledDraw, __instance.GetSkillFactor(shared.m_skillType));
                __result = Mathf.Clamp01(__instance.m_attackDrawTime / draw);
            }
        }

        // The game adds the arrow or bolt to what the weapon does, which already has the gem's share of the weapon's own. The hit
        // has been weakened by a short draw by now, so the arrow counts for as much of it as it brought. Arrows that split hand
        // the whole hit on to their pieces, which are set up the same way but not by a shot.
        private static bool shooting;

        [HarmonyPatch(typeof(Attack), nameof(Attack.FireProjectileBurst))]
        private static class Attack_FireProjectileBurst {
            private static void Prefix() => shooting = true;
            private static void Finalizer() => shooting = false;
        }

        [HarmonyPatch(typeof(Projectile), nameof(Projectile.Setup))]
        private static class Projectile_Setup {
            private static void Prefix(HitData hitData, ItemDrop.ItemData item, ItemDrop.ItemData ammo) {
                if (shooting == false || hitData == null || ammo == null || WeaponItems.TryGetBuild(item, out WeaponBuild build) == false || build.Gem == Gem.None) { return; }
                if (WeaponSettings.Stats(build.Gem).DamageShare is not Damages share) { return; }
                float arrow = ammo.GetDamage().GetTotalDamage(), whole = arrow + item.GetDamage().GetTotalDamage();
                if (whole > 0f) { hitData.m_damage.Add(share.ToGame(hitData.m_damage.GetTotalDamage() * arrow / whole)); }
            }
        }

        // The game's own reasons not to run, all but the bow.
        private static bool MayRun(Humanoid holder, Vector3 moveDir) {
            return holder.m_run && moveDir.magnitude >= 0.1f && holder.IsCrouching() == false && holder.IsEncumbered() == false && holder.InDodge() == false && holder.IsBlocking() == false;
        }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.CheckRun))]
        private static class Humanoid_CheckRun {
            private static void Postfix(Humanoid __instance, Vector3 moveDir, ref bool __result) {
                if (__result == false && Drawing(__instance) is CompiledWeapon bow && bow.DrawnRun > 0f) { __result = MayRun(__instance, moveDir); }
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.GetJogSpeedFactor))]
        private static class Player_GetJogSpeedFactor {
            private static void Postfix(Player __instance, ref float __result) {
                if (Drawing(__instance) is CompiledWeapon bow) { __result *= bow.DrawnWalk; }
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.GetRunSpeedFactor))]
        private static class Player_GetRunSpeedFactor {
            private static void Postfix(Player __instance, ref float __result) {
                if (Drawing(__instance) is CompiledWeapon bow && bow.DrawnRun > 0f) { __result *= bow.DrawnRun; }
                else if (Reloading(__instance) is CompiledWeapon crossbow && crossbow.ReloadRun > 0f) { __result *= crossbow.ReloadRun; }
            }
        }

        // The crossbow a player is reloading, which is the first of the small actions it has queued.
        private static CompiledWeapon Reloading(Player player) {
            if (player.m_actionQueue.Count == 0 || player.m_actionQueue[0].m_type != Player.MinorActionData.ActionType.Reload) { return null; }
            return WeaponItems.TryGetBuild(player.m_actionQueue[0].m_item, out WeaponBuild build) && build.Definition is CrossbowWeapon ? WeaponCompiler.Get(build) : null;
        }

        // The game always halves a crossbow's reload at full skill. A heavy crossbow keeps more of it.
        [HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetWeaponLoadingTime))]
        private static class ItemData_GetWeaponLoadingTime {
            private static void Postfix(ItemDrop.ItemData __instance, ref float __result) {
                if (WeaponItems.TryGetBuild(__instance, out WeaponBuild build) == false || build.Definition is not CrossbowWeapon) { return; }
                float reload = __instance.m_shared.m_attack.m_reloadTime;
                __result = Mathf.Lerp(reload, reload * WeaponCompiler.Get(build).SkilledReload, Player.m_localPlayer.GetSkillFactor(__instance.m_shared.m_skillType));
            }
        }

        // Only the holder knows how long its reload takes, so others can pull the string back at the same pace.
        [HarmonyPatch(typeof(Player), nameof(Player.QueueReloadAction))]
        private static class Player_QueueReloadAction {
            private static void Postfix(Player __instance) {
                if (Reloading(__instance) == null || __instance.m_nview == null || __instance.m_nview.IsValid() == false) { return; }
                ZDO zdo = __instance.m_nview.GetZDO();
                float duration = __instance.m_actionQueue[0].m_duration;
                if (Mathf.Abs(zdo.GetFloat(CrossbowLoad.ReloadTime) - duration) > 0.01f) { zdo.Set(CrossbowLoad.ReloadTime, duration); }
            }
        }

        // A reload holds its holder to a walk, unless the crossbow may run.
        [HarmonyPatch(typeof(Player), nameof(Player.InMinorActionSlowdown))]
        private static class Player_InMinorActionSlowdown {
            private static void Postfix(Player __instance, ref bool __result) {
                if (__result && Reloading(__instance) is CompiledWeapon crossbow && crossbow.ReloadRun > 0f) { __result = false; }
            }
        }

        // Running clears every small action the player has queued, a reload with them.
        private static bool running;

        [HarmonyPatch(typeof(Player), nameof(Player.CheckRun))]
        private static class Player_CheckRun {
            private static void Prefix() => running = true;
            private static void Finalizer() => running = false;
        }

        [HarmonyPatch(typeof(Player), nameof(Player.ClearActionQueue))]
        private static class Player_ClearActionQueue {
            private static bool Prefix(Player __instance) {
                if (running == false || Reloading(__instance) is not CompiledWeapon crossbow || crossbow.ReloadRun <= 0f) { return true; }
                __instance.m_actionQueue.RemoveRange(1, __instance.m_actionQueue.Count - 1);
                return false;
            }
        }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.GetAttackSpeedFactorMovement))]
        private static class Humanoid_GetAttackSpeedFactorMovement {
            private static void Postfix(Humanoid __instance, ref float __result) {
                if (__instance is Player player && Reloading(player) is CompiledWeapon crossbow) { __result *= crossbow.ReloadWalk; }
            }
        }
    }
}
