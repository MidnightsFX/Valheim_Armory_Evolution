using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // Pieces of the game's own crafting panel, taken from the game so that none of its art ships with the mod.
    internal static class GamePieces {
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        internal static Sprite Sprite(string name) {
            if (sprites.TryGetValue(name, out Sprite sprite) == false || sprite == null) {
                sprite = GUIManager.Instance.GetSprite(name);
                if (sprite == null) { sprite = InventoryGui.instance.GetComponentsInChildren<Image>(true).Select(image => image.sprite).FirstOrDefault(one => one != null && one.name == name); }
                if (sprite == null) { Jotunn.Logger.LogWarning($"No sprite {name} for the station window"); }
                sprites[name] = sprite;
            }
            return sprite;
        }

        internal static Image Image(Transform parent, string name, string sprite, float x, float y, float width, float height, Color? color = null, Vector2? corner = null, bool blocks = false) {
            Image image = Kit.Box(parent, name, x, y, width, height, corner).gameObject.AddComponent<Image>();
            (image.sprite, image.color, image.raycastTarget) = (Sprite(sprite), color ?? Color.white, blocks);
            if (image.sprite != null && image.sprite.border != Vector4.zero) { image.type = UnityEngine.UI.Image.Type.Sliced; }
            // Panels and buttons darken at night like the game's.
            string material = sprite.StartsWith("woodpanel") ? "litpanel" : sprite.StartsWith("button") || sprite == "panel_separator" || sprite == "craft_icon_64" ? "lithud" : null;
            if (material != null) { image.material = PrefabManager.Cache.GetPrefab<Material>(material); }
            return image;
        }

        internal static Image Stretched(Transform parent, string name, string sprite, float left, float top, float right, float bottom, bool blocks = false) {
            Image image = Image(parent, name, sprite, 0f, 0f, 0f, 0f, blocks: blocks);
            (image.rectTransform.anchorMin, image.rectTransform.anchorMax) = (Vector2.zero, Vector2.one);
            (image.rectTransform.offsetMin, image.rectTransform.offsetMax) = (new Vector2(left, bottom), new Vector2(-right, -top));
            return image;
        }

        internal static Button Button(Transform parent, string name, float x, float y, float width, float height, string text, float size, Action click) {
            Image image = Image(parent, name, "button", x, y, width, height, blocks: true);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => click());
            if (text != null) { Kit.Text(image.transform, "Text", 10f, 0f, width - 20f, height, size, Kit.Orange, bold: true, TextAlignmentOptions.Center).text = text; }
            Loud(button);
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { highlightedSprite = Sprite("button_highlight"), pressedSprite = Sprite("button_pressed"), selectedSprite = Sprite("button_highlight"), disabledSprite = Sprite("button_disabled") };
            if (text != null) { image.gameObject.AddComponent<ButtonTextColor>().m_disabledColor = new Color(0.616f, 0.616f, 0.616f); }
            return button;
        }

        internal static void Loud(Button button) => button.gameObject.AddComponent<ButtonSfx>().m_sfxPrefab = PrefabManager.Cache.GetPrefab<GameObject>("sfx_gui_button");

        internal static Button Tab(Transform parent, string name, float x, float y, float width, float height, string text, bool on, Action click) {
            Image image = Image(parent, name, on ? "button_tab_selected" : "button_tab", x, y, width, height, blocks: true);
            Button button = image.gameObject.AddComponent<Button>();
            (button.targetGraphic, button.transition) = (image, Selectable.Transition.SpriteSwap);
            button.spriteState = new SpriteState { highlightedSprite = Sprite(on ? "button_tab_selected" : "button_tab_hover"), pressedSprite = Sprite("button_tab_selected"), selectedSprite = Sprite(on ? "button_tab_selected" : "button_tab_hover") };
            button.onClick.AddListener(() => click());
            Loud(button);
            Kit.Text(image.transform, "Text", 6f, 0f, width - 12f, height, 18f, on ? Kit.Orange : new Color(0.85f, 0.85f, 0.85f), bold: true, TextAlignmentOptions.Center).text = text;
            return button;
        }
    }

    // A square of the game's panels round a picture: their wooden edge, and behind the picture their wood, a little shaded, or
    // nothing.
    internal sealed class WoodSlot {
        private readonly Image frame, glow;

        // The picture is in the box already. rim: how wide the edge is. shadow: how far it throws one on the table it lies on.
        internal WoodSlot(Transform box, float rim, bool backed, float shadow = 0f) {
            if (backed) {
                Image shade = GamePieces.Stretched(box, "Shade", "item_background", rim * 0.6f, rim * 0.6f, rim * 0.6f, rim * 0.6f);
                shade.color = new Color(0f, 0f, 0f, 0.26f);
                shade.transform.SetAsFirstSibling();
                Piece(box, "Wood", "woodpanel_512x512", rim).transform.SetAsFirstSibling();
            }
            frame = Piece(box, "Frame", "woodpanel_512x512", rim);
            frame.fillCenter = false;
            glow = Piece(box, "Glow", "button_glow", rim * 0.8f);
            glow.enabled = false;
            if (shadow <= 0f) { return; }
            // The game's own materials for panels do not draw on the table, whose light is always the same anyway.
            foreach (Image image in box.GetComponentsInChildren<Image>()) { image.material = null; }
            Shadow under = (backed ? box.Find("Wood") : frame.transform).gameObject.AddComponent<Shadow>();
            (under.effectColor, under.effectDistance) = (new Color(0.04f, 0.02f, 0.01f, 0.6f), new Vector2(shadow, -shadow));
        }

        private static Image Piece(Transform box, string name, string sprite, float rim) {
            Image image = GamePieces.Stretched(box, name, sprite, 0f, 0f, 0f, 0f);
            image.pixelsPerUnitMultiplier = image.sprite == null ? 1f : image.sprite.border.x / image.pixelsPerUnit / rim;
            return image;
        }

        internal void Light(Color? color) {
            glow.enabled = color != null;
            if (color is Color lit) { glow.color = lit; }
            frame.color = color == null ? Color.white : Color.Lerp(Color.white, color.Value, 0.35f);
        }
    }

}
