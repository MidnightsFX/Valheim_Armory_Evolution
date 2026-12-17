using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // An item picture with a text: a weapon or a type of weapon in the forge window's lists, or a material in its price.
    internal class ItemSlot : MonoBehaviour {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text text;
        [SerializeField] private GameObject mark;

        internal Button Button => button;

        internal void Set(Sprite sprite, string label, Color color, string tooltip, bool chosen = false) {
            icon.enabled = sprite != null;
            icon.sprite = sprite;
            text.text = Localization.instance.Localize(label);
            text.color = color;
            if (mark != null) { mark.SetActive(chosen); }
            UiStyle.Tooltip(gameObject, tooltip);
        }
    }
}
