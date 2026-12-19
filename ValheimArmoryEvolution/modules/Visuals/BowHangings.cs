using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Swings what hangs from a bow's wrap: charms, ribbons and chains. Each is a mesh of its own about the point it hangs from,
    // which goes with the limb as the bow is drawn, and it trails behind that point as a weight on a cord would.
    internal class BowHangings : MonoBehaviour {
        // The cord is longer than the things themselves, which would swing too fast to look as if they weighed anything.
        private const float Cord = 0.3f, Drag = 3f;

        // Kept when the game copies the bow from the item's.
        [SerializeField] private Transform wrap;
        [SerializeField] private List<Transform> pieces = new List<Transform>();
        [SerializeField] private Vector3[] braced = new Vector3[0], drawn = new Vector3[0];
        // The way they hang in the model.
        [SerializeField] private Vector3 down;
        private Vector3[] weights, before;
        private BowDraw draw;

        internal void Set(Transform wrapPart) => wrap = wrapPart;

        // After the assembler has put a build's meshes in place.
        internal void Show(PartModel model, Material[] materials) {
            int count = model.Hangs.Length;
            while (pieces.Count < count) {
                GameObject piece = new GameObject("hanging", typeof(MeshFilter), typeof(MeshRenderer)) { layer = wrap.gameObject.layer };
                piece.transform.SetParent(wrap, false);
                pieces.Add(piece.transform);
            }
            (braced, drawn) = (new Vector3[count], new Vector3[count]);
            for (int i = 0; i < pieces.Count; i++) {
                pieces[i].gameObject.SetActive(i < count);
                if (i >= count) { continue; }
                pieces[i].GetComponent<MeshFilter>().sharedMesh = model.Hangs[i];
                pieces[i].GetComponent<MeshRenderer>().sharedMaterial = materials[0];
                (braced[i], drawn[i]) = (model.Mark($"hang_{i}"), model.Mark($"hang_{i}_drawn"));
            }
            if (count > 0) { down = model.Mark("hang_down").normalized; }
            enabled = count > 0;
            Settle();
        }

        // Hangs everything straight down at once, for a picture taken before the first frame.
        internal void Settle() {
            weights = null;
            Swing(0f);
        }

        private void LateUpdate() => Swing(Mathf.Min(Time.deltaTime, 0.05f));

        private void Swing(float step) {
            int count = braced.Length;
            if (count == 0 || wrap == null) { return; }
            if (draw == null) { draw = GetComponent<BowDraw>(); }
            float bend = draw != null ? draw.Bent : 0f;
            bool still = weights == null || weights.Length != count;
            if (still) { (weights, before) = (new Vector3[count], new Vector3[count]); }
            Quaternion turned = wrap.rotation;
            Vector3 hung = turned * down;
            for (int i = 0; i < count; i++) {
                pieces[i].localPosition = Vector3.Lerp(braced[i], drawn[i], bend);
                Vector3 from = pieces[i].position, weight = weights[i];
                // A bow that was moved at once, into a hand or onto a back, starts at rest there.
                if (still || (weight - from).sqrMagnitude > 4f * Cord * Cord) { weight = before[i] = from + Vector3.down * Cord; }
                else {
                    Vector3 moved = (weight - before[i]) * Mathf.Exp(-Drag * step);
                    before[i] = weight;
                    weight += moved + Physics.gravity * (step * step);
                }
                weights[i] = weight = from + (weight - from).normalized * Cord;
                pieces[i].rotation = Quaternion.FromToRotation(hung, weight - from) * turned;
            }
        }
    }
}
