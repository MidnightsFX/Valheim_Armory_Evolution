using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Pulls a held crossbow's string back as it reloads, with a bolt in it while it is loaded. Only the holder's game knows
    // how far a reload has got: others see the reload animation start and, once it is done, that the crossbow is loaded. So
    // the holder stores on the player how long its reload takes, and other games pull the string at that pace.
    internal class CrossbowLoad : StringedWeapon {
        internal static readonly int ReloadTime = "vae_reload_time".GetStableHashCode();
        // Every crossbow of the game's and Valheim Armory's reloads with this.
        private static readonly int reloading = Animator.StringToHash("reload_crossbow");
        // How quickly the string goes back when shot, in whole draws a second.
        private const float Snap = 14f;
        // The part that pulls the string back. It ends a reload as it was drawn, at rest, so it rests again once loaded.
        private const int Spanner = 3;
        // The game's Arbalest's bolt, placed in its attach as (tail, tip, height), which ours is fitted from.
        private static Mesh boltMesh;
        private static Material[] boltMaterials;
        private static Matrix4x4 boltPlace;
        private static Vector3 boltSpan;

        // An X-bow's four nocks are strung in pairs to a yoke on either side, from which cords run to a bar at the middle.
        [SerializeField] private Vector3[] nocks, nocksDrawn, yokes, yokesDrawn;
        [SerializeField] private Vector3 rest, nut;
        [SerializeField] private float bar, caught;
        [SerializeField] private Transform bolt;
        private Humanoid shooter;
        private float load, started = -1f;
        // As the string was last laid.
        private (float, float) laid;

        protected override Vector2 Sinew => new Vector2(0.848f, 0.875f);

        internal void Show(float width, PartModel prod, PartModel stock, PartModel winder, Material grip, MeshFilter[] glow) {
            Show(width, grip, glow);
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
            FitBolt(stock.Mark("bolt_tip"));
            load = 0f;
            Pull(0f, 0f);
            laid = (0f, 0f);
            enabled = true;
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
            if (IsHeld == false) {
                if (KeptLoad.IsOnBack(Holder)) {
                    load = 1f;
                    bolt.gameObject.SetActive(true);
                    Pull(load, 0f);
                }
                enabled = false;
                return;
            }
            if (shooter == null) { shooter = Holder.GetComponent<Humanoid>(); }
            if (shooter == null) { return; }
            bool loaded = shooter.IsWeaponLoaded();
            float target = loaded ? 1f : Progress();
            bool pulling = loaded == false && target >= load;
            load = target >= load ? target : Mathf.MoveTowards(load, target, Snap * Time.deltaTime);
            bolt.gameObject.SetActive(loaded);
            (float, float) now = (load, pulling ? load : 0f);
            if (now == laid) { return; }
            laid = now;
            Pull(load, now.Item2);
        }

        private float Progress() {
            if (shooter is Player player && player == Player.m_localPlayer) {
                if (player.m_actionQueue.Count == 0) { return 0f; }
                Player.MinorActionData first = player.m_actionQueue[0];
                return first.m_type == Player.MinorActionData.ActionType.Reload && first.m_duration > 0f ? Mathf.Clamp01(first.m_time / first.m_duration) : 0f;
            }
            if (HolderAnimator.GetBool(reloading) == false) {
                started = -1f;
                return 0f;
            }
            if (started < 0f) { started = Time.time; }
            ZDO zdo = shooter.m_nview != null && shooter.m_nview.IsValid() ? shooter.m_nview.GetZDO() : null;
            float duration = zdo?.GetFloat(ReloadTime, 3.5f) ?? 3.5f;
            return duration > 0f ? Mathf.Clamp01((Time.time - started) / duration) : 1f;
        }

        private void Pull(float amount, float spanner) {
            amount = Mathf.Clamp01((amount - caught) / (1f - caught));
            Vector3 middle = Vector3.Lerp(rest, nut, amount);
            Vector3 across = new Vector3(bar, 0f, 0f);
            Vector3 Yoke(int side) => Vector3.Lerp(yokes[side], yokesDrawn[side], amount);
            int used = 0;
            for (int i = 0; i < nocks.Length; i++) {
                Lay(ref used, Vector3.Lerp(nocks[i], nocksDrawn[i], amount), yokes.Length == 0 ? middle : Yoke(Side(nocks[i])));
            }
            if (yokes.Length > 0) {
                for (int side = 0; side < 2; side++) { Lay(ref used, Yoke(side), middle + across * Mathf.Sign(yokes[side].x - rest.x)); }
                Lay(ref used, middle - across, middle + across, thickness: 2f);
            }
            HideFrom(used);
            Bend(amount, Spanner, spanner);
        }

        // Which yoke a point on one side of the crossbow is strung to.
        private int Side(Vector3 point) => (point.x - rest.x < 0f) == (yokes[0].x - rest.x < 0f) ? 0 : 1;
    }
}
