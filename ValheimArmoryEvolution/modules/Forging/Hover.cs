using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ValheimArmoryEvolution.modules.Forging {

    // Tells when the pointer is over a button or a gamepad has it selected. An EventTrigger would do the same, but it takes
    // every kind of event, so a list under it would no longer scroll.
    internal class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler {
        internal Action<bool> Changed;

        public void OnPointerEnter(PointerEventData data) => Changed?.Invoke(true);
        public void OnPointerExit(PointerEventData data) => Changed?.Invoke(false);
        public void OnSelect(BaseEventData data) => Changed?.Invoke(true);
        public void OnDeselect(BaseEventData data) => Changed?.Invoke(false);
    }
}
