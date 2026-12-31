using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ValheimArmoryEvolution.modules.Forging {

    // Tells when the pointer is over a button or a controller has it selected, as one thing.
    internal class Over : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler {
        internal Action<bool> Changed;
        private bool pointed, selected;

        private void Set(bool point, bool select) {
            bool was = pointed || selected;
            (pointed, selected) = (point, select);
            if (was != (point || select)) { Changed?.Invoke(point || select); }
        }

        public void OnPointerEnter(PointerEventData data) => Set(true, selected);
        public void OnPointerExit(PointerEventData data) => Set(false, selected);
        // A click selects too, which would leave the button lit once the pointer is gone.
        public void OnSelect(BaseEventData data) => Set(pointed, ZInput.IsGamepadActive());
        public void OnDeselect(BaseEventData data) => Set(pointed, false);
        private void OnDisable() => (pointed, selected) = (false, false);
    }
}
