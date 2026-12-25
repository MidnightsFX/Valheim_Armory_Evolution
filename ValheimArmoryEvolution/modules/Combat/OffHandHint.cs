using HarmonyLib;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // Rows in the game's key hints: for the off hand key or button, shown while using a weapon with it held would do something,
    // and for the relic key, while one is held that does something with it.
    [HarmonyPatch(typeof(KeyHints), nameof(KeyHints.UpdateHints))]
    internal static class OffHandHint {
        internal const string RowName = "VAE_OffHand", RelicRowName = "VAE_Relic";

        private sealed class Row {
            internal GameObject Keys, Pad;
            internal TMP_Text Label, Key, Use, PadText;
            internal string UseKey;
            internal (DualWield.KeyUse use, int slot, KeyCode key, ValConfig.PadButton button, bool pad) Showing;
            internal (bool focus, KeyCode key, bool pad)? ShowingRelic;
        }

        private static readonly Dictionary<(GameObject, string), Row> rows = new Dictionary<(GameObject, string), Row>();
        private static HotkeyBar bar;

        private static void Postfix(KeyHints __instance) {
            Set(__instance.m_combatHints, "Dodge", "Text - Block", inventory: false);
            SetRelic(__instance.m_combatHints);
            Set(__instance.m_inventoryHints, "Split", "Text - Use", inventory: true);
            Set(__instance.m_inventoryWithContainerHints, "Split", "Text - Split", inventory: true);
        }

        private static void Set(GameObject hints, string like, string padLike, bool inventory) {
            if (hints == null || hints.activeSelf == false) { return; }
            Row row = Of(hints, RowName, like, padLike);
            if (row == null) { return; }
            Player player = Player.m_localPlayer;
            bool pad = ZInput.IsGamepadActive();
            ValConfig.PadButton button = ValConfig.OffHandButton.Value;
            DualWield.KeyUse use = DualWield.KeyUse.None;
            ItemDrop.ItemData weapon = null;
            if (player != null && pad && button != ValConfig.PadButton.None) {
                // A controller uses the one item it has chosen, in the bags or on the bar.
                weapon = inventory ? InventoryGui.instance.m_playerGrid.GetGamepadSelectedItem() : player.GetInventory().GetItemAt(Bar().m_selected, 0);
                use = DualWield.UseWithKey(player, weapon);
            } else if (player != null && pad == false) {
                // The keyboard uses any on the bar by its number, and any in the bags with the mouse.
                foreach (ItemDrop.ItemData item in player.GetInventory().GetAllItems()) {
                    if (inventory == false && (item.m_gridPos.y != 0 || item.m_gridPos.x >= 8)) { continue; }
                    use = DualWield.UseWithKey(player, item);
                    if (use != DualWield.KeyUse.None) {
                        weapon = item;
                        break;
                    }
                }
            }
            row.Keys.SetActive(use != DualWield.KeyUse.None && pad == false);
            row.Pad.SetActive(use != DualWield.KeyUse.None && pad);
            var showing = (use, inventory || pad ? -1 : weapon?.m_gridPos.x ?? -1, ValConfig.OffHandKey.Value, button, pad);
            if (use == DualWield.KeyUse.None || showing == row.Showing) { return; }
            row.Showing = showing;
            string label = use switch {
                DualWield.KeyUse.Swap => "$vae_hint_swaphands",
                DualWield.KeyUse.MainHand => "$vae_hint_mainhand",
                _ => "$vae_hint_offhand",
            };
            if (pad) {
                // The game writes a controller's hint as one text, its buttons as pictures in it.
                string held = ZInput.instance.GetBoundKeyString(ValConfig.PadButtonName(button));
                string used = ZInput.instance.GetBoundKeyString(inventory ? "JoyButtonX" : "JoyHotbarUse");
                row.PadText.text = Localization.instance.Localize($"{label} <mspace=0.6em> {held} + {used}</mspace>");
                return;
            }
            row.Label.text = Localization.instance.Localize(label);
            row.Key.text = ZInput.KeyCodeToDisplayName(showing.Item3);
            row.Use.text = inventory ? row.UseKey : ZInput.instance.GetBoundKeyString($"Hotbar{showing.Item2 + 1}");
        }

        private static void SetRelic(GameObject hints) {
            if (hints == null || hints.activeSelf == false) { return; }
            Row row = Of(hints, RelicRowName, "Dodge", "Text - Block");
            if (row == null) { return; }
            RelicHead? held = Player.m_localPlayer == null ? null : Relics.Held(Player.m_localPlayer);
            bool focus = Player.m_localPlayer != null && Foci.Held(Player.m_localPlayer) != null, shown = focus || (held is RelicHead head && Relics.All[head].Ward == false), pad = ZInput.IsGamepadActive();
            row.Keys.SetActive(shown && pad == false);
            row.Pad.SetActive(shown && pad);
            if (shown == false || row.ShowingRelic == (focus, ValConfig.RelicKey.Value, pad)) { return; }
            row.ShowingRelic = (focus, ValConfig.RelicKey.Value, pad);
            // The game's row for two keys, of which this needs the first.
            foreach (Transform part in row.Keys.transform) { part.gameObject.SetActive(part.name is "Text" or "key_bkg"); }
            string label = focus ? "$vae_hint_focus" : "$vae_hint_relic";
            row.Label.text = Localization.instance.Localize(label);
            row.Key.text = ZInput.KeyCodeToDisplayName(ValConfig.RelicKey.Value);
            row.PadText.text = Localization.instance.Localize($"{label} <mspace=0.6em> {ZInput.instance.GetBoundKeyString(Relics.PadWith)} + {ZInput.instance.GetBoundKeyString(Relics.PadKey)}</mspace>");
        }

        private static HotkeyBar Bar() => bar != null ? bar : bar = Hud.instance.GetComponentInChildren<HotkeyBar>(true);

        // Copies of the game's own rows, so that they look as those do under any mod that restyles them.
        private static Row Of(GameObject hints, string name, string like, string padLike) {
            // Null for hints another mod has changed too much to copy from.
            if (rows.TryGetValue((hints, name), out Row row) && (row == null || (row.Keys != null && row.Pad != null))) { return row; }
            rows[(hints, name)] = null;
            Transform keyboard = hints.transform.Find("Keyboard"), gamepad = hints.transform.Find("Gamepad");
            Transform original = keyboard == null ? null : keyboard.Find(like), padOriginal = gamepad == null ? null : gamepad.Find(padLike);
            if (original == null || padOriginal == null) { return null; }
            GameObject keys = Object.Instantiate(original.gameObject, keyboard), pad = Object.Instantiate(padOriginal.gameObject, gamepad);
            keys.name = pad.name = name;
            row = new Row {
                Keys = keys,
                Pad = pad,
                Label = keys.transform.Find("Text")?.GetComponent<TMP_Text>(),
                Key = keys.transform.Find("key_bkg/Key")?.GetComponent<TMP_Text>(),
                Use = keys.transform.Find("key_bkg (2)/Key")?.GetComponent<TMP_Text>(),
                UseKey = keyboard.Find("Use/key_bkg/Key")?.GetComponent<TMP_Text>()?.text,
                PadText = pad.GetComponent<TMP_Text>(),
            };
            if (row.Label == null || row.Key == null || row.Use == null || row.PadText == null) {
                Object.Destroy(keys);
                Object.Destroy(pad);
                return null;
            }
            rows[(hints, name)] = row;
            return row;
        }
    }
}
