using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Forging {

    // Keeps the player's health, food and Forsaken power, which the game draws under this window, in view above it. They stay
    // the game's own, so they go on counting and stay where the player or another mod has put them.
    internal static class HudIcons {
        // Auga leaves the game's own empty and draws its health and food in these.
        private static readonly string[] ofAuga = { "HealthBar", "FoodPanel0", "FoodPanel1", "FoodPanel2" };
        private static readonly List<Canvas> raised = new List<Canvas>();
        private static int layer, order;

        private static IEnumerable<RectTransform> Shown => raised.Where(canvas => canvas != null && canvas.gameObject.activeInHierarchy).Select(canvas => (RectTransform)canvas.transform);

        internal static void Raise(Canvas over) {
            if (Hud.instance == null) { return; }
            (layer, order) = (over.rootCanvas.sortingLayerID, over.rootCanvas.sortingOrder + 1);
            foreach (RectTransform one in new[] { Hud.instance.m_healthPanel, Hud.instance.m_gpRoot }.Concat(ofAuga.Select(name => Hud.instance.transform.Find("hudroot/" + name) as RectTransform))) {
                if (one == null || one.TryGetComponent(out Canvas _)) { continue; }
                AdditionalCanvasShaderChannels channels = one.GetComponentInParent<Canvas>(true).rootCanvas.additionalShaderChannels;
                Canvas canvas = one.gameObject.AddComponent<Canvas>();
                canvas.additionalShaderChannels = channels;
                raised.Add(canvas);
            }
            Keep();
        }

        // One that is hidden, as the power is until the player has one, does not take the setting.
        internal static void Keep() {
            foreach (RectTransform one in Shown) {
                Canvas canvas = one.GetComponent<Canvas>();
                if (canvas.overrideSorting == false) { (canvas.overrideSorting, canvas.sortingLayerID, canvas.sortingOrder) = (true, layer, order); }
            }
        }

        // At once, or opening the window again in the same frame would find the old ones.
        internal static void Lower() {
            foreach (Canvas canvas in raised) { if (canvas != null) { Object.DestroyImmediate(canvas); } }
            raised.Clear();
        }
    }
}
