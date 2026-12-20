using HarmonyLib;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Combat {

    // A row in the game's key hints for the off hand key, shown while using a weapon with it held would do something.
    // Keyboard only: with a controller the game gives the same two buttons to moving an item between inventories.
    [HarmonyPatch(typeof(KeyHints), nameof(KeyHints.UpdateHints))]
    internal static class OffHandHint {
        internal const string RowName = "VAE_OffHand";

        private sealed class Row {
            internal GameObject Shown;
            internal TMP_Text Label, Key, Use;
            internal string UseKey;
            internal (DualWield.KeyUse use, int slot, KeyCode key) Showing;
        }

        private static readonly Dictionary<GameObject, Row> rows = new Dictionary<GameObject, Row>();

        private static void Postfix(KeyHints __instance) {
            // In the hand, a weapon is used with the key of its place on the bar; in the inventory, with the mouse.
            Set(__instance.m_combatHints, "Dodge", hotbar: true);
            Set(__instance.m_inventoryHints, "Split", hotbar: false);
            Set(__instance.m_inventoryWithContainerHints, "Split", hotbar: false);
        }

        private static void Set(GameObject hints, string like, bool hotbar) {
            if (hints == null || hints.activeSelf == false) { return; }
            Row row = Of(hints, like);
            if (row == null) { return; }
            DualWield.KeyUse use = DualWield.UseWithKey(Player.m_localPlayer, hotbar, out ItemDrop.ItemData weapon);
            row.Shown.SetActive(use != DualWield.KeyUse.None);
            (DualWield.KeyUse, int, KeyCode) showing = (use, hotbar && weapon != null ? weapon.m_gridPos.x : -1, ValConfig.OffHandKey.Value);
            if (use == DualWield.KeyUse.None || showing == row.Showing) { return; }
            row.Showing = showing;
            row.Label.text = Localization.instance.Localize(use switch {
                DualWield.KeyUse.Swap => "$vae_hint_swaphands",
                DualWield.KeyUse.MainHand => "$vae_hint_mainhand",
                _ => "$vae_hint_offhand",
            });
            row.Key.text = ZInput.KeyCodeToDisplayName(showing.Item3);
            row.Use.text = hotbar ? ZInput.instance.GetBoundKeyString($"Hotbar{showing.Item2 + 1}") : row.UseKey;
        }

        // A copy of one of the game's own rows of two keys, so that it looks as they do under any mod that restyles them.
        private static Row Of(GameObject hints, string like) {
            if (rows.TryGetValue(hints, out Row row) && row.Shown != null) { return row; }
            Transform keyboard = hints.transform.Find("Keyboard");
            Transform original = keyboard == null ? null : keyboard.Find(like);
            if (original == null) { return null; }
            GameObject shown = Object.Instantiate(original.gameObject, keyboard);
            shown.name = RowName;
            row = new Row {
                Shown = shown,
                Label = shown.transform.Find("Text")?.GetComponent<TMP_Text>(),
                Key = shown.transform.Find("key_bkg/Key")?.GetComponent<TMP_Text>(),
                Use = shown.transform.Find("key_bkg (2)/Key")?.GetComponent<TMP_Text>(),
                UseKey = keyboard.Find("Use/key_bkg/Key")?.GetComponent<TMP_Text>()?.text,
            };
            if (row.Label == null || row.Key == null || row.Use == null) {
                Object.Destroy(shown);
                return null;
            }
            rows[hints] = row;
            return row;
        }
    }
}
