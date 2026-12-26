using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // Lets the game's tooltip box scroll once a weapon's text is taller than the screen. The box moves into a view that clips it.
    internal class TooltipScroll : MonoBehaviour {
        // ZInput reads a notch of the wheel as 0.15, which is about three lines.
        private const float WheelSpeed = 400f, StickSpeed = 1000f, StickDeadzone = 0.3f, BarWidth = 8f;

        private RectTransform view, box, bar, handle;
        private float scrolled;

        [HarmonyPatch(typeof(UITooltip), nameof(UITooltip.LateUpdate))]
        private static class UITooltip_LateUpdate {
            private static void Postfix(UITooltip __instance) {
                GameObject tooltip = UITooltip.m_tooltip;
                if (UITooltip.m_current != __instance || tooltip == null || tooltip.activeSelf == false || WeaponTooltip.IsIn(__instance.m_text) == false) { return; }
                TooltipScroll scroll = tooltip.GetComponentInChildren<TooltipScroll>();
                if (scroll == null) {
                    // Epic Loot and Auga scroll in boxes of their own, which have no such child.
                    RectTransform box = tooltip.transform.Find("Bkg") as RectTransform;
                    if (box == null || box.rect.height <= Room(box)) { return; }
                    scroll = Around(box);
                }
                scroll.Fit();
            }
        }

        // The height of the screen in the box's own units, which the GUI scale changes.
        private static float Room(RectTransform box) => Screen.height / box.lossyScale.y;

        private static TooltipScroll Around(RectTransform box) {
            // Epic Loot leaves a tooltip alone that has a child of this name.
            TooltipScroll scroll = new GameObject("Scroll View", typeof(RectTransform), typeof(RectMask2D), typeof(LayoutElement)).AddComponent<TooltipScroll>();
            scroll.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform view = scroll.view = (RectTransform)scroll.transform;
            scroll.box = box;
            view.SetParent(box.parent, false);
            // The game keeps the first child on the screen.
            view.SetSiblingIndex(box.GetSiblingIndex());
            view.anchorMin = box.anchorMin;
            view.anchorMax = box.anchorMax;
            view.pivot = box.pivot;
            view.anchoredPosition = box.anchoredPosition;
            box.SetParent(view, false);
            box.anchorMin = box.anchorMax = box.pivot = Vector2.up;

            Image back = box.GetComponent<Image>();
            scroll.bar = Strip("Scrollbar", view, back == null ? Color.black : back.color);
            scroll.bar.anchorMin = Vector2.right;
            scroll.bar.offsetMin = new Vector2(-BarWidth, 0f);
            scroll.handle = Strip("Handle", scroll.bar, GUIManager.Instance.ValheimScrollbarHandleColorBlock.normalColor);
            return scroll;
        }

        private static RectTransform Strip(string name, RectTransform parent, Color color) {
            Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            return image.rectTransform;
        }

        private void Fit() {
            float height = box.rect.height, shown = Mathf.Min(height, Room(box)), stick = ZInput.GetJoyRightStickY();
            float moved = -ZInput.GetMouseScrollWheel() * WheelSpeed + (Mathf.Abs(stick) > StickDeadzone ? stick * StickSpeed * Time.unscaledDeltaTime : 0f);
            scrolled = Mathf.Clamp(scrolled + moved, 0f, height - shown);
            bool scrolls = height > shown;
            bar.gameObject.SetActive(scrolls);
            view.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, box.rect.width + (scrolls ? BarWidth : 0f));
            view.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, shown);
            box.anchoredPosition = new Vector2(0f, scrolled);
            handle.anchorMin = new Vector2(0f, 1f - (scrolled + shown) / height);
            handle.anchorMax = new Vector2(1f, 1f - scrolled / height);
            Utils.ClampUIToScreen(view);
        }
    }
}
