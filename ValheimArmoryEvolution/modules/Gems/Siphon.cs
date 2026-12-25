using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Gems {

    // Feeds health and stamina to everyone who marked the target. What all marked creatures owe a player is sent as one
    // message per interval: a message per creature would flood the player's connection in a large fight.
    internal class Siphon : GemMark {
        private const string PayMessage = "VAE_Siphon";

        private static readonly List<Siphon> active = new List<Siphon>();
        private static readonly Dictionary<Player, int> owed = new Dictionary<Player, int>();
        private static float nextPayout;

        private static float intervalEnd;
        private static int paidFor;

        // Who marked this target, and when their mark runs out.
        private Dictionary<Player, float> markers;

        private static SiphonStats Stats => WeaponSettings.Stats(Gem.AncientGreen).Siphon;

        protected override float Duration => Stats.Duration;

        public override void Setup(Character character) {
            base.Setup(character);
            markers = new Dictionary<Player, float>();
            character.m_onDeath += OnDeath;
            active.Add(this);
        }

        public override void Stop() {
            base.Stop();
            m_character.m_onDeath -= OnDeath;
            active.Remove(this);
        }

        public override void SetAttacker(Character attacker) {
            attacker = Summoned.Master(attacker);
            // A summoned creature's master may be too far away for this game to know.
            if (attacker == null) { return; }
            base.SetAttacker(attacker);
            Look.Follow(attacker);
            if (attacker is Player player) { markers[player] = Time.time + Duration; }
        }

        public override void UpdateStatusEffect(float dt) {
            base.UpdateStatusEffect(dt);
            if (Time.time >= nextPayout) { PayOut(); }
        }

        private static void PayOut() {
            nextPayout = Time.time + Stats.Interval;
            // A creature that died or moved out of range takes its mark with it without stopping it, and one that another
            // machine has taken over keeps a mark here that no longer counts.
            active.RemoveAll(mark => mark.m_character == null);
            owed.Clear();
            foreach (Siphon mark in active) {
                if (mark.m_character.IsOwner() == false) { continue; }
                foreach (KeyValuePair<Player, float> marker in mark.markers) {
                    if (marker.Key == null || marker.Value < Time.time) { continue; }
                    owed.TryGetValue(marker.Key, out int enemies);
                    owed[marker.Key] = enemies + 1;
                }
            }
            foreach (KeyValuePair<Player, int> debt in owed) { Pay(debt.Key, debt.Value, kills: 0); }
        }

        private void OnDeath() {
            // Poison, fire and spirit kill without naming anyone.
            Player killer = Summoned.Master(m_character.m_lastHit?.GetAttacker()) as Player;
            if (killer == null) { killer = Marker as Player; }
            if (killer != null) { Pay(killer, enemies: 0, kills: 1); }
        }

        private static void Pay(Player player, int enemies, int kills) => player.m_nview.InvokeRPC(PayMessage, enemies, kills);

        // Runs on the player's own machine. Each machine that runs marked creatures counts only its own, so the limit on
        // enemies is kept here.
        private static void Receive(Player player, int enemies, int kills) {
            if (Time.time >= intervalEnd) {
                intervalEnd = Time.time + Stats.Interval * 0.9f;
                paidFor = 0;
            }
            enemies = Mathf.Clamp(Stats.MostEnemies - paidFor, 0, enemies);
            paidFor += enemies;
            if (enemies + kills > 0) { MarkLooks.Drink(player, kills > 0); }
            player.Heal(enemies * Stats.Health);
            player.AddStamina(enemies * Stats.Stamina + kills * Stats.KillStamina);
        }

        public override string GetTooltipString() {
            return Localization.instance.Localize("$vae_siphon_tooltip", $"{Stats.Health:0.#}", $"{Stats.Stamina:0.#}", $"{Stats.Interval:0.#}",
                Stats.MostEnemies.ToString(), $"{Stats.KillStamina:0.#}", $"{Stats.Duration:0.#}");
        }

        [HarmonyPatch(typeof(Player), nameof(Player.Awake))]
        private static class Player_Awake {
            private static void Postfix(Player __instance) {
                // The character on the select screen is not in a world.
                if (__instance.m_nview.GetZDO() == null) { return; }
                __instance.m_nview.Register<int, int>(PayMessage, (_, enemies, kills) => {
                    if (__instance.m_nview.IsOwner()) { Receive(__instance, enemies, kills); }
                });
            }
        }
    }
}
