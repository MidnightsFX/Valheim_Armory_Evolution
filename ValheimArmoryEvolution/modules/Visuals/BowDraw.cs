using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Bends a held bow and pulls its string to the drawing hand. The game's hand is at full pull as soon as aiming starts,
    // whatever the draw, so the bend is the one that keeps the string as long as when braced with the hand where it is. Other
    // players' animators aim the same way, so everyone sees it. A bow's parts carry the shape they take at full draw, which is
    // blended in here: the game's weapons are not skinned. Where a limb curls back into the string's way, as a recurve's tips
    // do, the string lies over the points marked along its belly on the way to the nock.
    internal class BowDraw : MonoBehaviour {
        private static readonly int aiming = Animator.StringToHash("bow_aim");
        // The fingers hold the string this far from the bone of the hand, towards the bow.
        private const float Fingers = 0.06f;
        // The middles of the sinew in the bows' and the crossbows' grip textures (ArtSource/atlas.py, BOW_GRIPS and
        // CROSSBOW_GRIPS), which their strings are coloured by.
        internal static readonly Vector2 BowSinew = new Vector2(0.602f, 0.539f), CrossbowSinew = new Vector2(0.848f, 0.875f);
        private static readonly Dictionary<Vector2, Mesh> rods = new Dictionary<Vector2, Mesh>();

        // A part's moves at even steps from straight to fully drawn, one blend shape each: a lever that swings is drawn at
        // several angles, since moving straight from first to last would shorten it on the way.
        private sealed class Morph {
            internal Vector3[] Vertices, Normals;
            internal Vector3[][] Moves, Turns;
        }

        private static readonly Dictionary<Mesh, Morph> morphs = new Dictionary<Mesh, Morph>();

        // Kept when the game copies the held bow from the item's.
        [SerializeField] private MeshFilter[] parts;
        [SerializeField] private Transform frame;
        [SerializeField] private List<Transform> strands = new List<Transform>();
        [SerializeField] private Mesh[] shown;
        // What a gem lays over the limbs, which bends with them.
        [SerializeField] private MeshFilter[] shells = new MeshFilter[0];
        [SerializeField] private Mesh[] shellsShown = new Mesh[0];
        // Each end's points from the grip outwards, the nock last, braced and at full draw.
        [SerializeField] private Vector3[] upper, upperDrawn, lower, lowerDrawn;
        [SerializeField] private Vector3 up, back;
        [SerializeField] private float gauge, braced;
        [SerializeField] private Material material;
        private readonly List<Vector2> chain = new List<Vector2>(), other = new List<Vector2>();
        // How far the drawing hand is to one side of the bow, where the string's middle goes with it.
        private Vector3 aside;
        private Mesh[] bent, shellsBent;
        private static Vector3[] vertices, normals;
        private Animator animator;
        private Transform hand;
        private bool looked;
        private float bend, applied = -1f;

        // 0 braced to 1 at full draw.
        internal float Bent => bend;

        internal void Set(MeshFilter[] bowParts) {
            parts = bowParts;
            frame = parts[0].transform.parent;
        }

        // After the assembler has put a build's meshes in place.
        internal void Show(float width, PartModel tips, Material grip, MeshFilter[] glow) {
            gauge = width;
            Release(ref bent, ref shellsBent);
            shown = new Mesh[parts.Length];
            for (int i = 0; i < parts.Length; i++) { shown[i] = parts[i].sharedMesh; }
            shells = glow ?? new MeshFilter[0];
            shellsShown = new Mesh[shells.Length];
            for (int i = 0; i < shells.Length; i++) { shellsShown[i] = shells[i].sharedMesh; }
            (upper, upperDrawn) = (Points(tips, "top", ""), Points(tips, "top", "_drawn"));
            (lower, lowerDrawn) = (Points(tips, "bottom", ""), Points(tips, "bottom", "_drawn"));
            // The bow's middle is the frame's origin, and braced its nocks are straight behind it.
            Vector3 top = upper[upper.Length - 1], bottom = lower[lower.Length - 1];
            up = (top - bottom).normalized;
            Vector3 middle = (top + bottom) / 2f;
            back = (middle - up * Vector3.Dot(middle, up)).normalized;
            material = grip;
            foreach (Transform piece in strands) { piece.GetComponent<MeshRenderer>().sharedMaterial = grip; }
            bend = 0f;
            aside = Vector3.zero;
            Vector2 rest = Rest();
            braced = Length(rest, 1f) + Length(rest, -1f);
            applied = -1f;
            Pull(rest);
            Bend(0f);
        }

        // An icon is drawn without smoothing, where a string thinner than a pixel shows whole or not at all.
        internal void Thicken(float least) {
            foreach (Transform piece in strands) {
                Vector3 size = piece.localScale;
                piece.localScale = new Vector3(Mathf.Max(size.x, least), Mathf.Max(size.y, least), size.z);
            }
        }

        private static Vector3[] Points(PartModel tips, string end, string drawn) {
            List<Vector3> points = new List<Vector3>();
            for (int i = 0; tips.HasMark($"belly_{end}_{i}"); i++) { points.Add(tips.Mark($"belly_{end}_{i}{drawn}")); }
            points.Add(tips.Mark($"nock_{end}{drawn}"));
            return points.ToArray();
        }

        private void LateUpdate() {
            if (parts == null || shown == null || shown.Length == 0) { return; }
            if (looked == false) {
                looked = true;
                VisEquipment equipment = GetComponentInParent<VisEquipment>();
                if (equipment != null && equipment.m_leftHand != null && transform.parent == equipment.m_leftHand) {
                    animator = equipment.m_visual.GetComponentInChildren<Animator>();
                    hand = equipment.m_rightHand;
                }
            }
            if (animator == null) { return; }
            if (animator.GetBool(aiming) && hand != null) {
                Vector3 at = frame.InverseTransformPoint(hand.position + frame.up * Fingers);
                Vector2 pull = new Vector2(Vector3.Dot(at, up), Vector3.Dot(at, back));
                aside = at - Place(pull, 1f);
                bend = Mathf.MoveTowards(bend, Stretch(pull), 6f * Time.deltaTime);
                Pull(pull);
            } else {
                bend = Mathf.MoveTowards(bend, 0f, 20f * Time.deltaTime);
                aside = Vector3.MoveTowards(aside, Vector3.zero, 2f * Time.deltaTime);
                Pull(Rest());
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
            int count = chain.Count - 1 + other.Count - 1;
            while (strands.Count < count) { strands.Add(NewStrand(frame, BowSinew, material)); }
            int used = 0;
            for (int i = 1; i < chain.Count; i++) { Lay(strands[used++], Place(chain[i - 1], 1f) + (i == 1 ? aside : Vector3.zero), Place(chain[i], 1f), gauge); }
            for (int i = 1; i < other.Count; i++) { Lay(strands[used++], Place(other[i - 1], -1f) + (i == 1 ? aside : Vector3.zero), Place(other[i], -1f), gauge); }
            for (int i = 0; i < strands.Count; i++) { strands[i].gameObject.SetActive(i < used); }
        }

        internal static Transform NewStrand(Transform frame, Vector2 sinew, Material material) {
            GameObject piece = new GameObject("string", typeof(MeshFilter), typeof(MeshRenderer)) { layer = frame.gameObject.layer };
            piece.transform.SetParent(frame, false);
            piece.GetComponent<MeshFilter>().sharedMesh = Strand(sinew);
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            return piece.transform;
        }

        internal static void Lay(Transform piece, Vector3 from, Vector3 to, float gauge) {
            Vector3 along = to - from;
            piece.SetLocalPositionAndRotation(from, along.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(along) : Quaternion.identity);
            piece.localScale = new Vector3(gauge, gauge, along.magnitude);
        }

        private void Bend(float amount) {
            if (Mathf.Abs(amount - applied) < 0.002f) { return; }
            applied = amount;
            bent ??= new Mesh[parts.Length];
            shellsBent ??= new Mesh[shells.Length];
            for (int i = 0; i < parts.Length; i++) { Bend(parts[i], shown[i], ref bent[i], amount); }
            for (int i = 0; i < shells.Length; i++) {
                if (shells[i] != null) { Bend(shells[i], shellsShown[i], ref shellsBent[i], amount); }
            }
        }

        internal static void Bend(MeshFilter part, Mesh straight, ref Mesh copy, float amount) {
            Morph morph = MorphOf(straight);
            if (morph == null) { return; }
            if (amount <= 0f) {
                part.sharedMesh = straight;
                return;
            }
            if (copy == null) { copy = Instantiate(straight); }
            int count = morph.Vertices.Length, steps = morph.Moves.Length;
            if (vertices == null || vertices.Length < count) { (vertices, normals) = (new Vector3[count], new Vector3[count]); }
            float at = Mathf.Clamp01(amount) * steps;
            int step = Mathf.Min(steps - 1, (int)at);
            float t = at - step;
            Vector3[] moves = morph.Moves[step], turns = morph.Turns[step];
            Vector3[] movedBefore = step > 0 ? morph.Moves[step - 1] : null, turnedBefore = step > 0 ? morph.Turns[step - 1] : null;
            for (int v = 0; v < count; v++) {
                vertices[v] = morph.Vertices[v] + (movedBefore == null ? moves[v] * t : Vector3.LerpUnclamped(movedBefore[v], moves[v], t));
                normals[v] = morph.Normals[v] + (turnedBefore == null ? turns[v] * t : Vector3.LerpUnclamped(turnedBefore[v], turns[v], t));
            }
            copy.SetVertices(vertices, 0, count);
            copy.SetNormals(normals, 0, count);
            copy.RecalculateBounds();
            part.sharedMesh = copy;
        }

        // Null for a part that does not bend.
        private static Morph MorphOf(Mesh mesh) {
            if (mesh == null) { return null; }
            if (morphs.TryGetValue(mesh, out Morph morph)) { return morph; }
            morph = null;
            if (mesh.blendShapeCount > 0 && mesh.isReadable) {
                int count = mesh.vertexCount, steps = mesh.blendShapeCount;
                Vector3[][] moves = new Vector3[steps][], turns = new Vector3[steps][];
                Vector3[] tangents = new Vector3[count];
                float most = 0f;
                for (int step = 0; step < steps; step++) {
                    (moves[step], turns[step]) = (new Vector3[count], new Vector3[count]);
                    mesh.GetBlendShapeFrameVertices(step, 0, moves[step], turns[step], tangents);
                    foreach (Vector3 move in moves[step]) { most = Mathf.Max(most, move.sqrMagnitude); }
                }
                if (most > 1e-8f) { morph = new Morph { Vertices = mesh.vertices, Moves = moves, Normals = mesh.normals, Turns = turns }; }
            }
            morphs[mesh] = morph;
            return morph;
        }

        // A thin round rod one long, from the origin along Z, all of it coloured by one spot of the texture.
        private static Mesh Strand(Vector2 sinew) {
            if (rods.TryGetValue(sinew, out Mesh strand)) { return strand; }
            const int Sides = 6;
            Vector3[] points = new Vector3[Sides * 2];
            Vector3[] facing = new Vector3[Sides * 2];
            int[] triangles = new int[Sides * 6];
            for (int i = 0; i < Sides; i++) {
                float angle = 2f * Mathf.PI * i / Sides;
                Vector3 round = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                points[i] = round;
                points[i + Sides] = round + Vector3.forward;
                facing[i] = facing[i + Sides] = round;
                int next = (i + 1) % Sides;
                int[] quad = { i, next, i + Sides, next, next + Sides, i + Sides };
                quad.CopyTo(triangles, i * 6);
            }
            Vector2[] uvs = new Vector2[points.Length];
            for (int i = 0; i < uvs.Length; i++) { uvs[i] = sinew; }
            strand = new Mesh { name = "VAE_BowString", vertices = points, normals = facing, uv = uvs, triangles = triangles };
            strand.RecalculateBounds();
            rods[sinew] = strand;
            return strand;
        }

        // The copies made to bend are this weapon's own, and the game does not free them with it.
        internal static void Release(ref Mesh[] bent, ref Mesh[] shellsBent) {
            foreach (Mesh mesh in (bent ?? new Mesh[0]).Concat(shellsBent ?? new Mesh[0])) {
                if (mesh != null) { Destroy(mesh); }
            }
            bent = shellsBent = null;
        }

        private void OnDestroy() => Release(ref bent, ref shellsBent);
    }
}
