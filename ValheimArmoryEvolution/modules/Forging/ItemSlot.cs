using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    internal class ItemSlot : MonoBehaviour {
        private static readonly Color dimmed = new Color(0f, 0f, 0f, 0.7f), dimmedPicture = new Color(0.4f, 0.4f, 0.4f);

        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text text;
        [SerializeField] private GameObject mark;
        [SerializeField] private RawImage render;
        [SerializeField] private GameObject unknown;

        internal Button Button => button;

        internal void Set(Sprite sprite, string label, Color color, string tooltip, bool chosen = false, Texture picture = null, bool dim = false) {
            icon.enabled = sprite != null;
            icon.sprite = sprite;
            icon.color = dim ? dimmed : Color.white;
            if (button != null) { button.interactable = true; }
            if (unknown != null) { unknown.SetActive(false); }
            text.text = Localization.instance.Localize(label);
            text.color = color;
            if (mark != null) { mark.SetActive(chosen); }
            if (render != null) {
                render.texture = picture;
                render.color = dim ? dimmedPicture : Color.white;
                render.enabled = picture != null;
            }
            UiStyle.Tooltip(gameObject, tooltip);
        }

        internal void SetUnknown(Color color) {
            Set(null, "?", color, "");
            unknown.SetActive(true);
            button.interactable = false;
        }
    }
}
