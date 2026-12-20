using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // Gives UI from the bundle the look of the game's own panels. The prefabs use stand-in sprites named like the game's,
    // which are swapped here for the real ones, so no game art ships with the mod. Texts that start with $ are localized.
    // A text named Title gets the game's heading font, bold ones its label font and the rest its body font.
    internal static class UiStyle {
        private static readonly Dictionary<string, TMP_FontAsset> fonts = new Dictionary<string, TMP_FontAsset>();
        private static readonly Dictionary<string, Material> outlines = new Dictionary<string, Material>();

        internal static void Apply(GameObject root) {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true)) {
                SetFont(text, text.name == "Title" ? "Valheim-Norsebold" : (text.fontStyle & FontStyles.Bold) != 0 ? "Valheim-AveriaSerifLibre" : "Valheim-AveriaSansLibre");
                if (text.text.StartsWith("$")) { text.text = Localization.instance.Localize(text.text); }
            }
            foreach (Image image in root.GetComponentsInChildren<Image>(true)) {
                Sprite sprite = image.sprite == null ? null : GUIManager.Instance.GetSprite(image.sprite.name);
                if (sprite == null) { continue; }
                image.sprite = sprite;
                // Panels and buttons darken at night like the game's.
                string material = sprite.name.StartsWith("woodpanel") ? "litpanel" : sprite.name == "button" ? "lithud" : null;
                if (material != null) { image.material = PrefabManager.Cache.GetPrefab<Material>(material); }
            }
            foreach (Scrollbar scrollbar in root.GetComponentsInChildren<Scrollbar>(true)) { GUIManager.Instance.ApplyScrollbarStyle(scrollbar); }
            foreach (Button button in root.GetComponentsInChildren<Button>(true)) {
                button.gameObject.AddComponent<ButtonSfx>().m_sfxPrefab = PrefabManager.Cache.GetPrefab<GameObject>("sfx_gui_button");
                if (button.image == null || button.image.sprite == null || button.image.sprite.name != "button") { continue; }
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState {
                    highlightedSprite = GUIManager.Instance.GetSprite("button_highlight"),
                    pressedSprite = GUIManager.Instance.GetSprite("button_pressed"),
                    selectedSprite = GUIManager.Instance.GetSprite("button_highlight"),
                    disabledSprite = GUIManager.Instance.GetSprite("button_disabled"),
                };
                if (button.GetComponentInChildren<TMP_Text>(true) != null) {
                    button.gameObject.AddComponent<ButtonTextColor>().m_disabledColor = new Color(0.616f, 0.616f, 0.616f);
                }
            }
        }

        // Other mods ship copies of the game's fonts and materials under the same names, and a font drawn with another
        // copy's material comes out as garbage, so the outlined material has to share the font's own atlas.
        private static void SetFont(TMP_Text text, string name) {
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

        internal static void Tooltip(GameObject target, string text) {
            UITooltip tooltip = target.GetComponent<UITooltip>();
            if (tooltip == null) {
                tooltip = target.AddComponent<UITooltip>();
                tooltip.m_tooltipPrefab = InventoryGui.instance.m_pvp.GetComponent<UITooltip>().m_tooltipPrefab;
            }
            tooltip.Set("", text);
        }
    }
}
