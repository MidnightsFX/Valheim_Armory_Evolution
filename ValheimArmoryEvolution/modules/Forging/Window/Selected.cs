using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // What a controller has selected, with a frame around it. The window is put together anew after nearly every press, so the
    // place is remembered by name.
    internal class Selected {
        private readonly RectTransform root;
        private readonly Plate frame;
        private string at;
        private GameObject last;

        internal Selected(RectTransform root) {
            this.root = root;
            frame = Kit.Plate(root, "Selected", 0f, 0f, 0f, 0f, Kit.Clear, Color.white, 3f, blocks: false);
            frame.gameObject.SetActive(false);
        }

        // Where to go next, once that is there.
        internal string Next { set { at = value; EventSystem.current.SetSelectedGameObject(null); } }

        internal void Keep(params string[] others) {
            GameObject now = EventSystem.current.currentSelectedGameObject;
            bool ours = now != null && now.activeInHierarchy && now.transform.IsChildOf(root), pad = ZInput.IsGamepadActive();
            if (pad == false) {
                if (ours) { EventSystem.current.SetSelectedGameObject(null); }
                frame.gameObject.SetActive(false);
                last = null;
                return;
            }
            if (ours == false) {
                now = others.Prepend(at).Select(Find).FirstOrDefault(found => found != null);
                EventSystem.current.SetSelectedGameObject(now);
            }
            frame.gameObject.SetActive(now != null);
            if (now == null) { return; }
            RectTransform box = (RectTransform)now.transform;
            if (now != last) {
                (last, at) = (now, PathOf(box));
                Steps list = box.GetComponentInParent<Steps>();
                if (list != null && box.parent == list.content) { list.Reveal(box); }
            }
            Vector3[] corners = new Vector3[4];
            box.GetWorldCorners(corners);
            Vector2 low = root.InverseTransformPoint(corners[0]), high = root.InverseTransformPoint(corners[2]);
            Kit.At(frame.rectTransform, low.x + root.sizeDelta.x / 2f - 4f, root.sizeDelta.y / 2f - high.y - 4f, high.x - low.x + 8f, high.y - low.y + 8f);
            frame.transform.SetAsLastSibling();
        }

        // Of those with the same name the one in that place, such as "Panel/Options/Viewport/Content/Option:3".
        private GameObject Find(string path) {
            if (path == null) { return null; }
            Transform found = root;
            foreach (string step in path.Split('/')) {
                string[] name = step.Split(':');
                found = found.Cast<Transform>().Where(child => child.gameObject.activeSelf && child.name == name[0]).ElementAtOrDefault(name.Length > 1 ? int.Parse(name[1]) : 0);
                if (found == null) { return null; }
            }
            return found.TryGetComponent(out Button _) ? found.gameObject : null;
        }

        private string PathOf(Transform found) {
            string path = "";
            for (; found != root; found = found.parent) {
                string name = found.name;
                int place = found.parent.Cast<Transform>().Where(child => child.gameObject.activeSelf && child.name == name).TakeWhile(child => child != found).Count();
                path = $"{name}:{place}{(path == "" ? "" : "/")}{path}";
            }
            return path;
        }
    }
}
