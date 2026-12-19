using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // A list that moves one row for each notch of the mouse wheel. How far a notch scrolls a plain ScrollRect depends on the
    // size of the steps the input system reports, which differs between mice and setups.
    internal class StepScroll : ScrollRect {
        [SerializeField] private float step = 50f;

        public override void OnScroll(PointerEventData data) {
            if (IsActive() == false || data.scrollDelta.y == 0f) { return; }
            float room = content.rect.height - viewport.rect.height;
            if (room <= 0f) { return; }
            StopMovement();
            verticalNormalizedPosition = Mathf.Clamp01(verticalNormalizedPosition + Mathf.Sign(data.scrollDelta.y) * step / room);
        }
    }
}
