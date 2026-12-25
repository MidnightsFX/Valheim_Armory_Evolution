using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Bends a held bow and pulls its string to the drawing hand. The game's hand is at full pull as soon as aiming starts,
    // whatever the draw, so the bend is the one that keeps the string as long as when braced with the hand where it is.
    internal class BowDraw : StringedWeapon {
        private static readonly int aiming = Animator.StringToHash("bow_aim");
        // The fingers hold the string this far from the bone of the hand, towards the bow.
        private const float Fingers = 0.06f;

        // Each end's points from the grip outwards, the nock last, braced and at full draw. Where a limb curls back into the
        // string's way, as a recurve's tips do, the string lies over them.
        [SerializeField] private Vector3[] upper, upperDrawn, lower, lowerDrawn;
        [SerializeField] private Vector3 up, back;
        [SerializeField] private float braced;
        private readonly List<Vector2> chain = new List<Vector2>(), other = new List<Vector2>();
        // How far the drawing hand is to one side of the bow, where the string's middle goes with it.
        private Vector3 aside;
        private float bend;
        private bool rested;

        protected override Vector2 Sinew => new Vector2(0.602f, 0.539f);

        // 0 braced to 1 at full draw.
        internal float Bent => bend;

        internal void Show(float width, PartModel tips, Material grip, MeshFilter[] glow) {
            Show(width, grip, glow);
            (upper, upperDrawn) = (Points(tips, "top", ""), Points(tips, "top", "_drawn"));
            (lower, lowerDrawn) = (Points(tips, "bottom", ""), Points(tips, "bottom", "_drawn"));
            // The bow's middle is the frame's origin, and braced its nocks are straight behind it.
            Vector3 top = upper[upper.Length - 1], bottom = lower[lower.Length - 1];
            up = (top - bottom).normalized;
            Vector3 middle = (top + bottom) / 2f;
            back = (middle - up * Vector3.Dot(middle, up)).normalized;
            bend = 0f;
            rested = false;
            aside = Vector3.zero;
            Vector2 rest = Rest();
            braced = Length(rest, 1f) + Length(rest, -1f);
            Pull(rest);
            Bend(0f);
        }

        private static Vector3[] Points(PartModel tips, string end, string drawn) {
            List<Vector3> points = new List<Vector3>();
            for (int i = 0; tips.HasMark($"belly_{end}_{i}"); i++) { points.Add(tips.Mark($"belly_{end}_{i}{drawn}")); }
            points.Add(tips.Mark($"nock_{end}{drawn}"));
            return points.ToArray();
        }

        private void LateUpdate() {
            if (IsHeld == false) { enabled = false; return; }
            if (HolderAnimator.GetBool(aiming)) {
                rested = false;
                Vector3 at = frame.InverseTransformPoint(Holder.m_rightHand.position + frame.up * Fingers);
                Vector2 pull = new Vector2(Vector3.Dot(at, up), Vector3.Dot(at, back));
                aside = at - Place(pull, 1f);
                bend = Mathf.MoveTowards(bend, Stretch(pull), 6f * Time.deltaTime);
                Pull(pull);
            } else {
                if (rested) { return; }
                bend = Mathf.MoveTowards(bend, 0f, 20f * Time.deltaTime);
                aside = Vector3.MoveTowards(aside, Vector3.zero, 2f * Time.deltaTime);
                Pull(Rest());
                rested = bend == 0f && aside == Vector3.zero;
            }
            Bend(bend);
        }

        // Where the string's middle is with the bow at rest: level with the middle, as far back as it is held by the limbs.
        private Vector2 Rest() {
            float most = float.MinValue;
            for (int i = 0; i < upper.Length; i++) {
                most = Mathf.Max(most, Vector3.Dot(Vector3.LerpUnclamped(upper[i], upperDrawn[i], bend), back));
                most = Mathf.Max(most, Vector3.Dot(Vector3.LerpUnclamped(lower[i], lowerDrawn[i], bend), back));
            }
            return new Vector2(0f, most);
        }

        // The string from its middle at pull out to one end's nock, as (along the bow towards that end, back), taut over
        // whatever points of the limb are behind the straight line.
        private void Chain(Vector2 pull, float side, List<Vector2> into) {
            Vector3[] rest = side > 0f ? upper : lower, drawn = side > 0f ? upperDrawn : lowerDrawn;
            into.Clear();
            into.Add(new Vector2(pull.x * side, pull.y));
            for (int i = 0; i < rest.Length; i++) {
                Vector3 p = Vector3.LerpUnclamped(rest[i], drawn[i], bend);
                into.Add(new Vector2(Vector3.Dot(p, up) * side, Vector3.Dot(p, back)));
                while (into.Count >= 3) {
                    Vector2 a = into[into.Count - 3], b = into[into.Count - 2], c = into[into.Count - 1];
                    if ((b.y - a.y) * (c.x - a.x) - (b.x - a.x) * (c.y - a.y) > 0f) { break; }
                    into.RemoveAt(into.Count - 2);
                }
            }
        }

        private float Length(Vector2 pull, float side) {
            Chain(pull, side, chain);
            float length = Mathf.Sqrt((chain[1] - chain[0]).sqrMagnitude + aside.sqrMagnitude);
            for (int i = 2; i < chain.Count; i++) { length += (chain[i] - chain[i - 1]).magnitude; }
            return length;
        }

        // How far the bow bends to keep its string's length with the middle of it here.
        private float Stretch(Vector2 pull) {
            float kept = bend;
            float At(float w) {
                bend = w;
                return Length(pull, 1f) + Length(pull, -1f);
            }
            float found;
            if (At(0f) <= braced) { found = 0f; }
            else if (At(1f) >= braced) { found = 1f; }
            else {
                float low = 0f, high = 1f;
                for (int i = 0; i < 12; i++) {
                    float middle = (low + high) / 2f;
                    if (At(middle) > braced) { low = middle; } else { high = middle; }
                }
                found = low;
            }
            bend = kept;
            return found;
        }

        private Vector3 Place(Vector2 point, float side) => up * (point.x * side) + back * point.y;

        private void Pull(Vector2 middle) {
            Chain(middle, 1f, chain);
            Chain(middle, -1f, other);
            int used = 0;
            for (int i = 1; i < chain.Count; i++) { Lay(ref used, Place(chain[i - 1], 1f) + (i == 1 ? aside : Vector3.zero), Place(chain[i], 1f)); }
            for (int i = 1; i < other.Count; i++) { Lay(ref used, Place(other[i - 1], -1f) + (i == 1 ? aside : Vector3.zero), Place(other[i], -1f)); }
            HideFrom(used);
        }
    }
}
