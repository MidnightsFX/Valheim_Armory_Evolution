using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // One line of the forge window's part list: arrows through the part's shapes, and a button per metal. The gem's and
    // the paint's lines have only the buttons. Laid out in VAEUnity (VAE_ForgeWindow).
    internal class PartRow : MonoBehaviour {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button previous;
        [SerializeField] private Button next;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text effect;
        [SerializeField] private Button[] options;
        [SerializeField] private Image[] icons;
        [SerializeField] private GameObject[] marks;

        internal void Listen(Action<int> step, Action<int> pick) {
            if (previous != null) {
                previous.onClick.AddListener(() => step(-1));
                next.onClick.AddListener(() => step(1));
            }
            for (int i = 0; i < options.Length; i++) {
                int option = i;
                options[i].onClick.AddListener(() => pick(option));
            }
        }

        internal int Options => options.Length;

        internal void SetText(string kind, string name, string text) {
            label.text = Localization.instance.Localize(kind);
            title.text = Localization.instance.Localize(name);
            effect.text = Localization.instance.Localize(text);
        }

        // A null icon leaves the one in the prefab.
        internal void SetOption(int option, Sprite icon, bool known, bool chosen, string tooltip) {
            if (icon != null) { icons[option].sprite = icon; }
            options[option].interactable = known;
            icons[option].color = known ? Color.white : new Color(0f, 0f, 0f, 0.7f);
            marks[option].SetActive(chosen);
            UiStyle.Tooltip(options[option].gameObject, known ? tooltip : "$vae_forge_unknown");
        }
    }
}
