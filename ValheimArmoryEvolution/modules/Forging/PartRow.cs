using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // One part of the weapon in the forge window: a picture of it, which opens the list of its shapes and materials, its name,
    // its shape, what its shape does and what its material gives. The gem's and the paint's rows show the gem or paint. Laid
    // out in VAEUnity (VAE_ForgeWindow).
    internal class PartRow : MonoBehaviour {
        [SerializeField] private Button open;
        [SerializeField] private RawImage render;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text effect;
        [SerializeField] private TMP_Text stats;

        internal Button Open => open;

        internal void Listen(Action choose) {
            open.onClick.AddListener(() => choose());
            UiStyle.Tooltip(open.gameObject, "$vae_forge_choose");
        }

        internal void SetText(string kind, string name, string shape, string material) {
            label.text = Localization.instance.Localize(kind);
            title.text = Localization.instance.Localize(name);
            effect.text = Localization.instance.Localize(shape);
            stats.text = Localization.instance.Localize(material);
        }

        internal void SetStats(string shape, string material) {
            effect.text = Localization.instance.Localize(shape);
            stats.text = Localization.instance.Localize(material);
        }

        internal void Show(Texture picture) {
            render.texture = picture;
            render.gameObject.SetActive(true);
            icon.gameObject.SetActive(false);
        }

        // Null for none, which leaves the frame empty.
        internal void Show(Sprite picture) {
            icon.sprite = picture;
            icon.gameObject.SetActive(picture != null);
            render.gameObject.SetActive(false);
        }
    }
}
