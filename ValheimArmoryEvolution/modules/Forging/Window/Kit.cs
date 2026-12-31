using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // The colors of the design and the pieces the window is put together from.
    internal static class Kit {
        internal static readonly Color Orange = Hex("FFB75C"), Words = Hex("F4ECDF"), Soft = Hex("D0C5B4"), Faint = Hex("C6BAA8"), Better = Hex("93E06C"), Worse = Hex("FF8A6B"), Missing = Hex("FF9478");
        internal static readonly Color Dark = new Color(0.059f, 0.043f, 0.031f, 0.88f), Rim = new Color(1f, 0.88f, 0.73f, 0.32f), Warm = Hex("33230F"), Clear = new Color(0f, 0f, 0f, 0f);
        internal static readonly Color Row = new Color(1f, 0.92f, 0.8f, 0.07f), Hot = new Color(1f, 0.92f, 0.8f, 0.17f), Open = new Color(1f, 0.72f, 0.36f, 0.17f), Well = new Color(0f, 0f, 0f, 0.42f);

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.white;

        internal static RectTransform Box(Transform parent, string name, float x, float y, float width, float height, Vector2? corner = null) {
            RectTransform box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            box.gameObject.layer = parent.gameObject.layer;
            box.SetParent(parent, false);
            At(box, x, y, width, height, corner);
            return box;
        }

        // From a corner of what it is in, by default the top left: across to the right and down, or in from the other sides.
        internal static void At(RectTransform box, float x, float y, float width, float height, Vector2? corner = null) {
            Vector2 of = corner ?? new Vector2(0f, 1f);
            box.anchorMin = box.anchorMax = box.pivot = of;
            box.anchoredPosition = new Vector2(of.x > 0.9f ? -x : x, of.y > 0.9f ? -y : y);
            box.sizeDelta = new Vector2(width, height);
        }

        internal static Plate Plate(Transform parent, string name, float x, float y, float width, float height, Color fill, Color edge = default, float thick = 0f, Vector2? corner = null, bool blocks = true) {
            Plate plate = Box(parent, name, x, y, width, height, corner).gameObject.AddComponent<Plate>().Paint(fill, edge, thick);
            plate.raycastTarget = blocks;
            return plate;
        }

        internal static TMP_Text Text(Transform parent, string name, float x, float y, float width, float height, float size, Color color, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Left) {
            // One that wakes up without a font looks for a default the game does not have, and logs that every time.
            GameObject box = Box(parent, name, x, y, width, height).gameObject;
            box.SetActive(false);
            TextMeshProUGUI text = box.AddComponent<TextMeshProUGUI>();
            SetFont(text, bold ? "Valheim-AveriaSerifLibre" : "Valheim-AveriaSansLibre");
            text.text = "";
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            (text.enableAutoSizing, text.fontSizeMin, text.fontSizeMax, text.fontSize) = (true, Mathf.Min(size, 13f), size, size);
            (text.color, text.alignment, text.raycastTarget) = (color, align, false);
            // The font of the bold ones has no "…".
            (text.textWrappingMode, text.overflowMode) = (TextWrappingModes.NoWrap, bold ? TextOverflowModes.Truncate : TextOverflowModes.Ellipsis);
            box.SetActive(true);
            return text;
        }

        internal static Image Picture(Transform parent, string name, float x, float y, float size) {
            Image image = Box(parent, name, x, y, size, size).gameObject.AddComponent<Image>();
            (image.raycastTarget, image.preserveAspect) = (false, true);
            return image;
        }

        internal static RawImage Drawn(Transform parent, string name, float x, float y, float size) {
            RawImage image = Box(parent, name, x, y, size, size).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        internal static Button Press(Plate plate, Action click, Action<bool> hover = null) {
            Button button = plate.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = plate;
            button.onClick.AddListener(() => click());
            if (hover != null) { plate.gameObject.AddComponent<Over>().Changed = hover; }
            GamePieces.Loud(button);
            return button;
        }

        internal static void Empty(Transform box) {
            for (int i = box.childCount - 1; i >= 0; i--) {
                box.GetChild(i).gameObject.SetActive(false);
                UnityEngine.Object.Destroy(box.GetChild(i).gameObject);
            }
        }

        // words: what goes in the places of $1, $2 and so on.
        internal static string Say(string text, params string[] words) => Localization.instance.Localize(text ?? "", words);

        internal static void Tooltip(GameObject target, string topic, string text = "") {
            if (target.TryGetComponent(out UITooltip tooltip) == false) {
                tooltip = target.AddComponent<UITooltip>();
                tooltip.m_tooltipPrefab = InventoryGui.instance.m_playerGrid.m_elementPrefab.GetComponent<UITooltip>().m_tooltipPrefab;
            }
            tooltip.Set(topic, text);
        }

        private static readonly Dictionary<string, TMP_FontAsset> fonts = new Dictionary<string, TMP_FontAsset>();
        private static readonly Dictionary<string, Material> outlines = new Dictionary<string, Material>();

        // Other mods ship copies of the game's fonts and materials under the same names, and a font drawn with another
        // copy's material comes out as garbage, so the outlined material has to share the font's own atlas.
        internal static void SetFont(TMP_Text text, string name) {
            if (fonts.TryGetValue(name, out TMP_FontAsset font) == false || font == null) {
                font = fonts[name] = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(candidate => candidate.name == name && candidate.material != null);
                outlines.Remove(name);
            }
            if (font == null) { return; }
            text.font = font;
            if (outlines.TryGetValue(name, out Material outlined) == false || outlined == null) {
                outlined = outlines[name] = Resources.FindObjectsOfTypeAll<Material>()
                    .FirstOrDefault(material => material.name == name + " - Outline" && material.HasProperty(ShaderUtilities.ID_MainTex) && material.GetTexture(ShaderUtilities.ID_MainTex) == font.atlasTexture);
            }
            if (outlined != null) { text.fontSharedMaterial = outlined; }
        }

    }
}
