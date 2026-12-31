using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // A list longer than its room, down or sideways, that moves by whole entries. How far a notch of the wheel moves a plain
    // ScrollRect differs between mice.
    internal class Steps : ScrollRect {
        internal float Step;
        private Plate thumb;

        internal static Steps Add(Plate on, RectTransform port, RectTransform content, float step, bool sideways, Plate track) {
            Steps list = on.gameObject.AddComponent<Steps>();
            (list.viewport, list.content, list.horizontal, list.vertical, list.movementType, list.inertia, list.Step) = (port, content, sideways, sideways == false, MovementType.Clamped, false, step);
            float share = sideways ? port.sizeDelta.x / content.sizeDelta.x : port.sizeDelta.y / content.sizeDelta.y;
            Vector2 whole = track.rectTransform.sizeDelta;
            list.thumb = Kit.Plate(track.transform, "Thumb", 0f, 0f, sideways ? whole.x * share : whole.x, sideways ? whole.y : whole.y * share, Kit.Soft, blocks: false);
            list.onValueChanged.AddListener(_ => list.Mark());
            return list;
        }

        internal float Room => Mathf.Max(0f, horizontal ? content.sizeDelta.x - viewport.sizeDelta.x : content.sizeDelta.y - viewport.sizeDelta.y);

        internal float At {
            get => horizontal ? -content.anchoredPosition.x : content.anchoredPosition.y;
            set {
                float at = Mathf.Clamp(value, 0f, Room);
                content.anchoredPosition = horizontal ? new Vector2(-at, 0f) : new Vector2(0f, at);
                Mark();
            }
        }

        private void Mark() {
            RectTransform track = (RectTransform)thumb.transform.parent;
            float at = Room <= 0f ? 0f : At / Room;
            thumb.rectTransform.anchoredPosition = horizontal ? new Vector2(at * (track.sizeDelta.x - thumb.rectTransform.sizeDelta.x), 0f) : new Vector2(0f, -at * (track.sizeDelta.y - thumb.rectTransform.sizeDelta.y));
        }

        public override void OnScroll(PointerEventData data) {
            if (data.scrollDelta.y != 0f) { At = (Mathf.Round(At / Step) - Mathf.Sign(data.scrollDelta.y)) * Step; }
        }

        // Moves no further than it takes to have all of an entry in view.
        internal void Reveal(RectTransform entry) {
            float from = horizontal ? entry.anchoredPosition.x : -entry.anchoredPosition.y, size = horizontal ? entry.sizeDelta.x : entry.sizeDelta.y, port = horizontal ? viewport.sizeDelta.x : viewport.sizeDelta.y;
            if (from < At) { At = from; } else if (from + size > At + port) { At = from + size - port; }
        }
    }
}
