using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;
using ValheimArmoryEvolution.modules.Parts;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Pulls a held crossbow's string back as it reloads and bends its prod, lays a bolt in it while it is loaded, and lets
    // the string go when it shoots. Only the holder's game knows how far a reload has got: others see the reload animation
    // start and, once it is done, that the crossbow is loaded. So the holder stores on the player how long its reload takes,
    // and other games pull the string at that pace from when the animation starts. On backs and stands a crossbow is empty.
    // The string runs from each nock of the prod to its middle; an X-bow's four nocks are strung in pairs to a yoke on
    // either side, from which cords run to a crossbar at its middle. A spanner works through each reload and ends it as it
    // was drawn, at rest, so it rests again as soon as the crossbow is loaded.
    internal class CrossbowLoad : MonoBehaviour {
        internal static readonly int ReloadTime = "vae_reload_time".GetStableHashCode();
        // Every crossbow of the game's and Valheim Armory's reloads with this.
        private static readonly int reloading = Animator.StringToHash("reload_crossbow");
        // How quickly the string goes back when shot, in whole draws a second.
        private const float Snap = 14f;
        // The spanner among the parts, which pulls the string back and then lets go of it.
        private const int Spanner = 3;
        private static readonly Dictionary<WeaponType, float> thickness = new Dictionary<WeaponType, float> {
            { WeaponType.LightCrossbow, 0.004f }, { WeaponType.Crossbow, 0.005f }, { WeaponType.HeavyCrossbow, 0.006f },
        };
        // The game's Arbalest's bolt, placed in its attach as (tail, tip, height), which ours is fitted from.
        private static Mesh boltMesh;
        private static Material[] boltMaterials;
        private static Matrix4x4 boltPlace;
        private static Vector3 boltSpan;

        // Kept when the game copies the held crossbow from the item's.
        [SerializeField] private MeshFilter[] parts;
        [SerializeField] private Transform frame;
        [SerializeField] private List<Transform> strands = new List<Transform>();
        [SerializeField] private Mesh[] shown;
        [SerializeField] private Vector3[] nocks, nocksDrawn, yokes, yokesDrawn;
        [SerializeField] private Vector3 rest, nut;
        [SerializeField] private float bar, gauge, caught;
        [SerializeField] private Material material;
        [SerializeField] private Transform bolt;
        // A gem's glow over the prod, which bends with it.
        [SerializeField] private MeshFilter[] shells = new MeshFilter[0];
        [SerializeField] private Mesh[] shellsShown = new Mesh[0];
        private Mesh[] bent, shellsBent;
        private Humanoid holder;
        private Animator animator;
        private bool looked;
        private float load, spanner, applied = -1f, appliedSpanner = -1f, started = -1f;

        internal void Set(MeshFilter[] crossbowParts) {
            parts = crossbowParts;
            frame = parts[0].transform.parent;
        }

        // After the assembler has put a build's meshes in place.
        internal void Show(WeaponType type, PartModel prod, PartModel stock, PartModel winder, Material grip, MeshFilter[] glow) {
            Release();
            shells = glow ?? new MeshFilter[0];
            shellsShown = new Mesh[shells.Length];
            for (int i = 0; i < shells.Length; i++) { shellsShown[i] = shells[i].sharedMesh; }
            gauge = thickness[type];
            shown = new Mesh[parts.Length];
            for (int i = 0; i < parts.Length; i++) { shown[i] = parts[i].sharedMesh; }
            List<Vector3> at = new List<Vector3>(), atDrawn = new List<Vector3>();
            for (int i = 0; prod.HasMark($"nock_{i}"); i++) {
                at.Add(prod.Mark($"nock_{i}"));
                atDrawn.Add(prod.Mark($"nock_{i}_drawn"));
            }
            (nocks, nocksDrawn) = (at.ToArray(), atDrawn.ToArray());
            bool yoked = prod.HasMark("yoke_0");
            yokes = yoked ? new[] { prod.Mark("yoke_0"), prod.Mark("yoke_1") } : new Vector3[0];
            yokesDrawn = yoked ? new[] { prod.Mark("yoke_0_drawn"), prod.Mark("yoke_1_drawn") } : new Vector3[0];
            rest = prod.Mark("string_rest");
            bar = prod.HasMark("string_bar") ? Mathf.Abs(prod.Mark("string_bar").x - rest.x) : 0f;
            nut = stock.Mark("nut");
            // A claw that slides out along the groove for the string, past a prod whose ends sweep back behind where it
            // starts, reaches the string only part way through the reload; the string waits for it.
            float reach = winder.HasMark("reach") ? winder.Mark("reach").z : rest.z;
            caught = reach > rest.z ? (reach - rest.z) / (reach - nut.z) : 0f;
            material = grip;
            foreach (Transform piece in strands) { piece.GetComponent<MeshRenderer>().sharedMaterial = grip; }
            FitBolt(stock.Mark("bolt_tip"));
            load = spanner = 0f;
            applied = appliedSpanner = -1f;
            Pull(0f);
        }

        private void FitBolt(Vector3 tip) {
            if (boltMesh == null) {
                Transform attach = PrefabManager.Instance.GetPrefab("CrossbowArbalest").transform.Find("attach");
                Transform source = attach.Find("Loaded/default");
                boltMesh = source.GetComponent<MeshFilter>().sharedMesh;
                boltMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
                boltPlace = attach.worldToLocalMatrix * source.localToWorldMatrix;
                Bounds bounds = boltMesh.bounds;
                float tail = float.MaxValue, front = float.MinValue, height = 0f;
                for (int corner = 0; corner < 8; corner++) {
                    Vector3 point = boltPlace.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, new Vector3(corner & 1, (corner >> 1) & 1, corner >> 2) * 2f - Vector3.one));
                    (tail, front) = (Mathf.Min(tail, point.z), Mathf.Max(front, point.z));
                    height += point.y / 8f;
                }
                boltSpan = new Vector3(tail, front, height);
            }
            if (bolt == null) {
                bolt = new GameObject("bolt").transform;
                bolt.gameObject.layer = frame.gameObject.layer;
                bolt.SetParent(frame, false);
                GameObject shaft = new GameObject("shaft", typeof(MeshFilter), typeof(MeshRenderer)) { layer = frame.gameObject.layer };
                shaft.transform.SetParent(bolt, false);
                shaft.transform.SetLocalPositionAndRotation(boltPlace.GetPosition() - new Vector3(0f, boltSpan.z, boltSpan.x), boltPlace.rotation);
                shaft.transform.localScale = boltPlace.lossyScale;
                shaft.GetComponent<MeshFilter>().sharedMesh = boltMesh;
                shaft.GetComponent<MeshRenderer>().sharedMaterials = boltMaterials;
            }
            bolt.localPosition = nut;
            bolt.localScale = new Vector3(1f, 1f, (tip.z - nut.z) / (boltSpan.y - boltSpan.x));
            bolt.gameObject.SetActive(false);
        }

        private void LateUpdate() {
            if (parts == null || shown == null || shown.Length == 0) { return; }
            if (looked == false) {
                looked = true;
                VisEquipment equipment = GetComponentInParent<VisEquipment>();
                if (equipment != null && equipment.m_leftHand != null && transform.parent == equipment.m_leftHand) {
                    holder = equipment.GetComponent<Humanoid>();
                    animator = equipment.m_visual.GetComponentInChildren<Animator>();
                }
            }
            if (holder == null) { return; }
            bool loaded = holder.IsWeaponLoaded();
            float target = loaded ? 1f : Progress();
            // A reload pulls the string back as it goes; a shot lets it fly forward within a few frames.
            bool pulling = loaded == false && target >= load;
            load = target >= load ? target : Mathf.MoveTowards(load, target, Snap * Time.deltaTime);
            spanner = pulling ? load : 0f;
            bolt.gameObject.SetActive(loaded);
            Pull(load);
        }

        private float Progress() {
            if (holder is Player player && player == Player.m_localPlayer) {
                if (player.m_actionQueue.Count == 0) { return 0f; }
                Player.MinorActionData first = player.m_actionQueue[0];
                return first.m_type == Player.MinorActionData.ActionType.Reload && first.m_duration > 0f ? Mathf.Clamp01(first.m_time / first.m_duration) : 0f;
            }
            if (animator == null || animator.GetBool(reloading) == false) {
                started = -1f;
                return 0f;
            }
            if (started < 0f) { started = Time.time; }
            ZDO zdo = holder.m_nview != null && holder.m_nview.IsValid() ? holder.m_nview.GetZDO() : null;
            float duration = zdo?.GetFloat(ReloadTime, 3.5f) ?? 3.5f;
            return duration > 0f ? Mathf.Clamp01((Time.time - started) / duration) : 1f;
        }

        private void Pull(float amount) {
            amount = Mathf.Clamp01((amount - caught) / (1f - caught));
            Vector3 middle = Vector3.Lerp(rest, nut, amount);
            Vector3 across = new Vector3(bar, 0f, 0f);
            int count = nocks.Length + (yokes.Length > 0 ? 3 : 0);
            while (strands.Count < count) {
                GameObject piece = new GameObject("string", typeof(MeshFilter), typeof(MeshRenderer)) { layer = frame.gameObject.layer };
                piece.transform.SetParent(frame, false);
                piece.GetComponent<MeshFilter>().sharedMesh = BowDraw.Strand(BowDraw.CrossbowSinew);
                piece.GetComponent<MeshRenderer>().sharedMaterial = material;
                strands.Add(piece.transform);
            }
            int used = 0;
            Vector3 Yoke(int side) => Vector3.Lerp(yokes[side], yokesDrawn[side], amount);
            for (int i = 0; i < nocks.Length; i++) {
                Vector3 nock = Vector3.Lerp(nocks[i], nocksDrawn[i], amount);
                Vector3 to = yokes.Length == 0 ? middle : Yoke(Side(nocks[i]));
                BowDraw.Lay(strands[used++], nock, to, gauge);
            }
            if (yokes.Length > 0) {
                BowDraw.Lay(strands[used++], Yoke(0), middle + across * Mathf.Sign(yokes[0].x - rest.x), gauge);
                BowDraw.Lay(strands[used++], Yoke(1), middle + across * Mathf.Sign(yokes[1].x - rest.x), gauge);
                BowDraw.Lay(strands[used++], middle - across, middle + across, gauge * 2f);
            }
            for (int i = 0; i < strands.Count; i++) { strands[i].gameObject.SetActive(i < used); }
            Bend(amount);
        }

        // Which yoke a point on one side of the crossbow is strung to.
        private int Side(Vector3 point) => (point.x - rest.x < 0f) == (yokes[0].x - rest.x < 0f) ? 0 : 1;

        private void Bend(float amount) {
            if (Mathf.Abs(amount - applied) < 0.002f && Mathf.Abs(spanner - appliedSpanner) < 0.002f) { return; }
            (applied, appliedSpanner) = (amount, spanner);
            bent ??= new Mesh[parts.Length];
            for (int i = 0; i < parts.Length; i++) { BowDraw.Bend(parts[i], shown[i], ref bent[i], i == Spanner ? spanner : amount); }
            shellsBent ??= new Mesh[shells.Length];
            for (int i = 0; i < shells.Length; i++) {
                if (shells[i] != null) { BowDraw.Bend(shells[i], shellsShown[i], ref shellsBent[i], amount); }
            }
        }

        private void Release() {
            foreach (Mesh mesh in (bent ?? new Mesh[0]).Concat(shellsBent ?? new Mesh[0])) {
                if (mesh != null) { Destroy(mesh); }
            }
            bent = shellsBent = null;
        }

        private void OnDestroy() => Release();
    }
}
