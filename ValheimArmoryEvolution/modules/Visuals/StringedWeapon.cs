using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // A held bow's or crossbow's string and the bend of its parts. The game's weapons are not skinned, so a part carries the
    // shapes it takes as it is drawn, and those are blended in here.
    internal abstract class StringedWeapon : MonoBehaviour {
        // A part's moves at even steps from straight to fully drawn, one blend shape each: a lever that swings is drawn at
        // several angles, since moving straight from first to last would shorten it on the way.
        private sealed class Morph {
            internal Vector3[] Vertices, Normals;
            internal Vector3[][] Moves, Turns;
        }

        private static readonly Dictionary<Mesh, Morph> morphs = new Dictionary<Mesh, Morph>();
        private static readonly Dictionary<Vector2, Mesh> rods = new Dictionary<Vector2, Mesh>();
        private static Vector3[] vertices, normals;

        // Kept when the game copies the held weapon from the item's.
        [SerializeField] protected Transform frame;
        [SerializeField] private MeshFilter[] parts;
        [SerializeField] private Mesh[] shown;
        // What a gem lays over the limbs, which bends with them.
        [SerializeField] private MeshFilter[] shells = new MeshFilter[0];
        [SerializeField] private Mesh[] shellsShown = new Mesh[0];
        [SerializeField] private List<Transform> strands = new List<Transform>();
        [SerializeField] private float gauge;
        [SerializeField] private Material material;
        private Mesh[] bent, shellsBent;
        private float applied, appliedLever;
        private bool looked;

        // The middle of the sinew in the grip texture (ArtSource/atlas.py), which colours the string.
        protected abstract Vector2 Sinew { get; }

        protected VisEquipment Holder { get; private set; }
        protected Animator HolderAnimator { get; private set; }

        // Whether a character has it in hand, rather than on the back or on a stand.
        protected bool IsHeld {
            get {
                if (looked == false) {
                    looked = true;
                    Holder = GetComponentInParent<VisEquipment>();
                    bool inHand = Holder != null && Holder.m_leftHand != null && transform.parent == Holder.m_leftHand;
                    HolderAnimator = inHand ? Holder.m_visual.GetComponentInChildren<Animator>(includeInactive: true) : null;
                }
                return HolderAnimator != null;
            }
        }

        internal void Set(MeshFilter[] weaponParts) {
            parts = weaponParts;
            frame = parts[0].transform.parent;
        }

        // After the assembler has put a build's meshes in place.
        protected void Show(float width, Material grip, MeshFilter[] glow) {
            Release();
            (gauge, material) = (width, grip);
            shown = parts.Select(part => part.sharedMesh).ToArray();
            shells = glow ?? new MeshFilter[0];
            shellsShown = shells.Select(shell => shell.sharedMesh).ToArray();
            foreach (Transform piece in strands) { piece.GetComponent<MeshRenderer>().sharedMaterial = grip; }
            applied = appliedLever = -1f;
        }

        // An icon is drawn without smoothing, where a string thinner than a pixel shows whole or not at all.
        internal void Thicken(float least) {
            foreach (Transform piece in strands) {
                Vector3 size = piece.localScale;
                piece.localScale = new Vector3(Mathf.Max(size.x, least), Mathf.Max(size.y, least), size.z);
            }
        }

        // The next piece of the string, laid between two points of the frame.
        protected void Lay(ref int used, Vector3 from, Vector3 to, float thickness = 1f) {
            if (used == strands.Count) { strands.Add(NewStrand()); }
            Transform piece = strands[used++];
            Vector3 along = to - from;
            piece.SetLocalPositionAndRotation(from, along.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(along) : Quaternion.identity);
            piece.localScale = new Vector3(gauge * thickness, gauge * thickness, along.magnitude);
            piece.gameObject.SetActive(true);
        }

        protected void HideFrom(int used) {
            for (int i = used; i < strands.Count; i++) { strands[i].gameObject.SetActive(false); }
        }

        private Transform NewStrand() {
            GameObject piece = new GameObject("string", typeof(MeshFilter), typeof(MeshRenderer)) { layer = frame.gameObject.layer };
            piece.transform.SetParent(frame, false);
            piece.GetComponent<MeshFilter>().sharedMesh = Strand(Sinew);
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            return piece.transform;
        }

        // lever: a part that bends by an amount of its own.
        protected void Bend(float amount, int lever = -1, float leverAmount = 0f) {
            if (Mathf.Abs(amount - applied) < 0.002f && Mathf.Abs(leverAmount - appliedLever) < 0.002f) { return; }
            (applied, appliedLever) = (amount, leverAmount);
            bent ??= new Mesh[parts.Length];
            shellsBent ??= new Mesh[shells.Length];
            for (int i = 0; i < parts.Length; i++) { Bend(parts[i], shown[i], ref bent[i], i == lever ? leverAmount : amount); }
            for (int i = 0; i < shells.Length; i++) {
                if (shells[i] != null) { Bend(shells[i], shellsShown[i], ref shellsBent[i], amount); }
            }
        }

        private static void Bend(MeshFilter part, Mesh straight, ref Mesh copy, float amount) {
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
            strand = new Mesh { name = "VAE_String", vertices = points, normals = facing, uv = uvs, triangles = triangles };
            strand.RecalculateBounds();
            rods[sinew] = strand;
            return strand;
        }

        // The copies made to bend are this weapon's own, and the game does not free them with it.
        private void Release() {
            foreach (Mesh mesh in (bent ?? new Mesh[0]).Concat(shellsBent ?? new Mesh[0])) {
                if (mesh != null) { Destroy(mesh); }
            }
            bent = shellsBent = null;
        }

        private void OnDestroy() => Release();
    }
}
