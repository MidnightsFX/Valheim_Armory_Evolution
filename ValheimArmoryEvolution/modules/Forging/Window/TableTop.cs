using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // What is on the table itself: a slot for each part with its name, a groove from there to the weapon, and the weapon types,
    // burnt into the front edge and framed. It only shows; the window has a clear button over each.
    internal class TableTop : MonoBehaviour {
        private static readonly Color burnt = new Color(0.055f, 0.032f, 0.018f, 0.92f), scorched = new Color(0.12f, 0.062f, 0.03f, 1f), lip = new Color(1f, 0.9f, 0.72f, 0.3f);

        internal sealed class Hollow {
            internal RectTransform Box;
            internal WoodSlot Slot;
            internal RawImage Picture;
            internal Image Icon;
            internal TMP_Text Label, Shape, Of;
            internal Rect Place;
        }

        private sealed class Brand {
            internal WoodSlot Slot;
            internal Image Light, Dark, Lit;
            internal TMP_Text Count;
            internal Rect Place;
        }

        private TableSet set;
        private RectTransform top, air;
        private CanvasGroup partsFade, kindsFade;
        private RectTransform partsBox, kindsBox;
        private Lines grooves, lips;
        internal readonly Hollow[] Hollows = new Hollow[ForgeStage.Extra + 1];
        private Brand[] brands = new Brand[0];
        // The place of the type that is worked on.
        private int now;

        // Millimeters for a unit of the layout.
        private float K => set.Unit * 1000f;

        internal static TableTop Create(TableSet set, Transform stage, Camera view, int layer) {
            TableTop made = new GameObject("carving") { layer = layer }.AddComponent<TableTop>();
            made.transform.SetParent(stage, false);
            made.set = set;
            made.air = made.Sheet("air", set.Lie + 0.002f, view, 0);
            made.top = made.Sheet("top", set.Top + 0.003f, view, 1);
            (made.lips, made.grooves) = (made.Strokes("lips"), made.Strokes("grooves"));
            made.partsBox = Kit.Box(made.top, "Parts", 0f, 0f, 0f, 0f, Vector2.one / 2f);
            made.kindsBox = Kit.Box(made.top, "Kinds", 0f, 0f, 0f, 0f, Vector2.one / 2f);
            made.partsFade = made.partsBox.gameObject.AddComponent<CanvasGroup>();
            made.kindsFade = made.kindsBox.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < made.Hollows.Length; i++) { made.Hollows[i] = made.Dig(i); }
            return made;
        }

        // A sheet lying on the table, in millimeters from the middle of it.
        private RectTransform Sheet(string name, float high, Camera view, int order) {
            GameObject made = new GameObject(name, typeof(RectTransform), typeof(Canvas)) { layer = gameObject.layer };
            RectTransform box = (RectTransform)made.transform;
            box.SetParent(transform, false);
            Canvas canvas = made.GetComponent<Canvas>();
            (canvas.renderMode, canvas.worldCamera, canvas.sortingOrder) = (RenderMode.WorldSpace, view, order);
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            box.sizeDelta = Vector2.zero;
            box.localScale = Vector3.one * 0.001f;
            box.localPosition = new Vector3(set.Across, high, 0f);
            box.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return box;
        }

        private Lines Strokes(string name) {
            Lines made = Kit.Box(air, name, 0f, 0f, 0f, 0f, Vector2.one / 2f).gameObject.AddComponent<Lines>();
            made.Bare = true;
            return made;
        }

        private Hollow Dig(int i) {
            float size = set.Socket * 1000f, rim = 11f * K, inside = size - rim * 2f;
            Hollow made = new Hollow { Box = Kit.Box(partsBox, "Hollow" + i, 0f, 0f, 0f, 0f, Vector2.one / 2f) };
            RectTransform slot = Kit.Box(made.Box, "Slot", 0f, 0f, size, size, Vector2.one / 2f);
            made.Picture = Kit.Drawn(slot, "Picture", 0f, 0f, inside);
            made.Icon = Kit.Picture(slot, "Icon", 0f, 0f, inside * 0.8f);
            foreach (RectTransform one in new[] { made.Picture.rectTransform, made.Icon.rectTransform }) { Kit.At(one, 0f, 0f, one.sizeDelta.x, one.sizeDelta.y, Vector2.one / 2f); }
            made.Slot = new WoodSlot(slot, rim, backed: true, shadow: 3f * K);
            made.Label = Kit.Text(made.Box, "Label", 0f, 0f, 10f, 24f * K, 17f * K, set.Burnt ? scorched : set.Glow, bold: true);
            made.Shape = Kit.Text(made.Box, "Shape", 0f, 0f, 10f, 30f * K, 22f * K, set.Burnt ? burnt : Kit.Words, bold: true);
            made.Of = Kit.Text(made.Box, "Of", 0f, 0f, 10f, 24f * K, 17f * K, set.Burnt ? scorched : Kit.Soft);
            // The outline the game's words have smudges dark ones.
            if (set.Burnt) { foreach (TMP_Text text in new[] { made.Label, made.Shape, made.Of }) { text.fontSharedMaterial = text.font.material; } }
            return made;
        }

        // parts: those there are, from left to right.
        internal void PlaceParts(IList<int> parts) {
            float size = set.Socket * 1000f, step = Mathf.Min(set.PartsWide * 1000f / Mathf.Max(1, parts.Count), set.Beside ? 330f : 290f), high = 78f * K;
            for (int i = 0; i < Hollows.Length; i++) {
                Hollow one = Hollows[i];
                int place = parts.IndexOf(i);
                one.Box.gameObject.SetActive(place >= 0);
                if (place < 0) { continue; }
                float x = (place - (parts.Count - 1) / 2f) * step, y = set.PartsAt * 1000f, words = set.Beside ? step - size - 26f : step - 12f;
                if (set.Beside) { x -= (step - size) / 2f - 6f; }
                one.Box.anchoredPosition = new Vector2(x, y);
                TextAlignmentOptions way = set.Beside ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
                Vector2 corner = set.Beside ? new Vector2(size / 2f + 9f, high / 2f) : new Vector2(-words / 2f, size / 2f + set.Above + high);
                foreach ((TMP_Text text, float down, float tall) in new[] { (one.Label, 0f, 24f), (one.Shape, 23f, 30f), (one.Of, 53f, 24f) }) {
                    RectTransform box = text.rectTransform;
                    (box.anchorMin, box.anchorMax, box.pivot) = (Vector2.one / 2f, Vector2.one / 2f, new Vector2(0f, 1f));
                    box.anchoredPosition = corner - new Vector2(0f, down * K);
                    box.sizeDelta = new Vector2(words, tall * K);
                    text.alignment = way;
                }
                one.Place = set.Beside ? new Rect(x - size / 2f, y - size / 2f, size + 9f + words, size) : new Rect(x - Mathf.Max(size, words) / 2f, y - size / 2f, Mathf.Max(size, words), size + set.Above + high);
            }
        }

        internal void ShowKinds(Sprite[] icons, int[] counts, int now) {
            this.now = now;
            Kit.Empty(kindsBox);
            float step = Mathf.Min(set.KindsWide * 1000f / icons.Length, set.KindSize * 1300f), size = Mathf.Min(set.KindSize * 1000f, step * 0.94f), y = set.KindsAt * 1000f;
            brands = new Brand[icons.Length];
            for (int i = 0; i < icons.Length; i++) {
                float x = (i - (icons.Length - 1) / 2f) * step;
                RectTransform box = Kit.Box(kindsBox, "Brand" + i, x, y, size, size, Vector2.one / 2f);
                Brand one = brands[i] = new Brand { Place = new Rect(x - step / 2f, y - size / 2f, step, size) };
                Image Icon(string name, Color color, float off) {
                    Image image = Kit.Picture(box, name, 0f, 0f, size * 0.7f);
                    Kit.At(image.rectTransform, off, -off, size * 0.7f, size * 0.7f, Vector2.one / 2f);
                    (image.sprite, image.color) = (icons[one == null ? 0 : System.Array.IndexOf(brands, one)], color);
                    return image;
                }
                (one.Light, one.Dark, one.Lit) = (Icon("Light", lip, 1.6f), Icon("Dark", burnt, 0f), Icon("Lit", set.Glow, 0f));
                // With nothing behind it, light needs a dark edge to show on the wood.
                Outline edge = one.Lit.gameObject.AddComponent<Outline>();
                (edge.effectColor, edge.effectDistance) = (new Color(0.055f, 0.032f, 0.018f, 0.9f), new Vector2(2.2f, 2.2f) * K);
                one.Slot = new WoodSlot(box, 4.5f * K, backed: false, shadow: 2.5f * K);
                if (counts[i] > 0) {
                    one.Count = Kit.Text(box, "Count", 0f, 0f, size, 22f * K, 16f * K, set.Burnt ? burnt : Kit.Words, bold: true, TextAlignmentOptions.Right);
                    if (set.Burnt) { one.Count.fontSharedMaterial = one.Count.font.material; }
                    Kit.At(one.Count.rectTransform, -10f * K, -size / 2f + 17f * K, size, 22f * K, Vector2.one / 2f);
                    one.Count.text = counts[i].ToString();
                }
            }
            PointKind(null);
        }

        internal void PointKind(int? at) {
            for (int i = 0; i < brands.Length; i++) {
                bool on = i == now, over = i == at;
                brands[i].Slot.Light(on ? set.Glow : over ? Kit.Words : null);
                brands[i].Lit.enabled = on || over;
                brands[i].Lit.color = on ? set.Glow : new Color(1f, 0.95f, 0.86f);
                brands[i].Light.enabled = brands[i].Dark.enabled = on == false && over == false;
            }
        }

        // Both as places in the stage: low and high corners.
        internal (Vector3 Low, Vector3 High) KindAt(int i) => At(brands[i].Place);
        internal (Vector3 Low, Vector3 High) PartAt(int i) => At(Hollows[i].Place);
        internal Vector3 Foot(int i) {
            Vector2 at = Hollows[i].Box.anchoredPosition;
            return On(new Vector2(at.x, at.y - set.Socket * 500f));
        }

        private (Vector3, Vector3) At(Rect place) => (On(place.min), On(place.max));
        private Vector3 On(Vector2 at) => new Vector3(set.Across + at.x / 1000f, set.Top + 0.003f, at.y / 1000f);

        internal void Clear() { grooves.All.Clear(); lips.All.Clear(); }

        // from and to are where the groove runs at the height weapons lie at.
        internal void Groove(Vector3 from, Vector3 to, float drop, bool lit, bool others) {
            Vector2 a = new Vector2((from.x - set.Across) * 1000f, from.z * 1000f), b = new Vector2((to.x - set.Across) * 1000f, to.z * 1000f), bend = a - new Vector2(0f, drop * 1000f), off = new Vector2(1.7f, -1.7f) * K;
            float fade = partsFade.alpha * (others ? 0.35f : 1f);
            Color dark = lit ? set.Glow : burnt, light = lip;
            (dark.a, light.a) = (dark.a * fade, light.a * fade);
            grooves.All.Add(new Lines.Line { From = b, Bend = bend, To = a, Color = dark, Width = (lit ? 4.5f : 4f) * K });
            if (lit == false) { lips.All.Add(new Lines.Line { From = b + off, Bend = bend + off, To = a + off, Color = light, Width = 3f * K }); }
        }

        internal void Finish(float parts, float kinds) {
            (partsFade.alpha, kindsFade.alpha) = (parts, kinds);
            grooves.SetVerticesDirty();
            lips.SetVerticesDirty();
        }

        internal void Light(int part, bool lit) => Hollows[part].Slot.Light(lit ? set.Glow : null);
    }
}
