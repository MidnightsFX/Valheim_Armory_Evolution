using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // The turning weapon in the forge window, drawn far below the world by a camera of its own. It shows the whole weapon,
    // and draws close to a part while that part is being chosen, turning round that part so it stays in the middle. It
    // stops turning while paused or held, and a drag turns and tilts it. A second camera draws each part alone, in the pose
    // of the weapon's icon, for the window's part rows and for its list of a part's shapes.
    internal class WeaponPreview : MonoBehaviour {
        // The layer Jotunn draws item icons on; nothing in the world uses it.
        private const int Layer = 31;
        private const float FieldOfView = 12f, TurnSpeed = 40f, Margin = 1.08f;
        // How much room a part has around it, the least a close view takes in, so a small part keeps what it sits on in
        // view and its texture does not break into pixels, and how quickly the camera moves to its next view.
        private const float PartMargin = 1.35f, Closest = 0.18f, Ease = 7f;
        private const float MostTilt = 60f;
        // The room round a part's picture, and the gap that parts a part into pieces, of its length.
        private const float IconMargin = 1.15f, PieceGap = 0.2f;

        // The shade of the window's panels. The glow of a gem writes no opacity, so on a clear background it would not show.
        private static readonly Color background = new Color(0.2f, 0.14f, 0.1f);

        private Camera view, lens;
        private RenderTexture[] icons;
        private Light[] lamps;
        private Transform table;
        private WeaponAssembler weapon;
        private WeaponType type;
        private Vector3 goal, offset;
        private bool jump;
        private float turn, tilt;
        // The build whose parts the pictures show.
        private WeaponBuild? drawn, shown;
        private (int Part, WeaponBuild[] Builds, RenderTexture[] Targets)? asked;

        internal bool Paused { get; set; }
        internal bool Held { get; set; }

        // A picture for each part, or null for a part that needs none.
        internal static WeaponPreview Create(RenderTexture target, RenderTexture[] icons) {
            GameObject stage = new GameObject("VAE_ForgePreview");
            stage.transform.position = new Vector3(0f, -5000f, 0f);
            WeaponPreview preview = stage.AddComponent<WeaponPreview>();
            preview.view = Camera(stage.transform, target);
            preview.lens = Camera(stage.transform, null);
            // A gem's picture is taken from closer than a camera's usual near plane.
            preview.lens.nearClipPlane = 0.01f;
            preview.icons = icons;
            preview.table = new GameObject("table").transform;
            preview.table.SetParent(stage.transform, false);

            preview.lamps = new[] { new Vector3(30f, 25f, 0f), new Vector3(-10f, 200f, 0f) }.Select(direction => {
                GameObject lamp = new GameObject("light", typeof(Light));
                lamp.transform.SetParent(stage.transform, false);
                lamp.transform.rotation = Quaternion.Euler(direction);
                Light light = lamp.GetComponent<Light>();
                light.type = LightType.Directional;
                light.cullingMask = 1 << Layer;
                light.intensity = 0.9f;
                light.enabled = false;
                return light;
            }).ToArray();
            return preview;
        }

        private static Camera Camera(Transform stage, RenderTexture target) {
            Camera camera = new GameObject("camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(stage, false);
            camera.targetTexture = target;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.cullingMask = 1 << Layer;
            camera.fieldOfView = FieldOfView;
            camera.enabled = false;
            return camera;
        }

        internal void Drag(Vector2 degrees) {
            turn -= degrees.x;
            tilt = Mathf.Clamp(tilt + degrees.y, -MostTilt, MostTilt);
        }

        private void Place(WeaponBuild build) {
            if (weapon != null && type == build.Type) { return; }
            if (weapon != null) {
                // It would be gone only at the end of the frame, after the new one's parts are drawn.
                weapon.gameObject.SetActive(false);
                Destroy(weapon.gameObject);
            }
            type = build.Type;
            GameObject model = Instantiate(WeaponItems.Prefab(build).transform.Find("attach").gameObject, table);
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true)) { part.gameObject.layer = Layer; }
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = build.Definition.Upright;
            weapon = model.GetComponent<WeaponAssembler>();
            jump = true;
            drawn = null;
        }

        internal void Show(WeaponBuild build, int quality, int? part) {
            Place(build);
            weapon.Show(build);
            shown = build;
            // Shields have no upgrade glow.
            weapon.GetComponentInChildren<ParticleIntensityScaler>()?.SetQuality(quality);
            (Bounds box, float girth) = Measure(weapon.GetComponentsInChildren<MeshRenderer>());
            float reach = Reach(box, build.Definition.Girth ?? girth) * Margin;
            // The parts of a fist weapon are nearly as big as all of it, and are never seen from farther away.
            if (part is int one) {
                (box, girth) = Measure(weapon.Meshes(one));
                reach = Mathf.Min(reach, Mathf.Max(Reach(box, girth) * PartMargin, Closest));
            }
            offset = new Vector3(-box.center.x, 0f, -box.center.z);
            goal = new Vector3(0f, box.center.y, -reach / Mathf.Tan(FieldOfView / 2f * Mathf.Deg2Rad));
            if (jump) { (weapon.transform.localPosition, view.transform.localPosition) = (offset, goal); }
            jump = false;
        }

        private float Reach(Bounds box, float girth) => Mathf.Max(box.extents.y, girth / view.aspect);

        // Where the meshes are on the turning table, as if the weapon stood at its middle, and how far they reach out from
        // the upright through their own middle, which stays the same as the table turns.
        private (Bounds box, float girth) Measure(MeshRenderer[] meshes) {
            List<Vector3> corners = Corners(meshes).Select(corner => table.InverseTransformPoint(corner) - weapon.transform.localPosition).ToList();
            Bounds box = Enclose(corners);
            return (box, corners.Max(corner => new Vector2(corner.x - box.center.x, corner.z - box.center.z).magnitude));
        }

        private static IEnumerable<Vector3> Corners(MeshRenderer[] meshes) {
            foreach (MeshRenderer mesh in meshes) {
                Bounds local = mesh.localBounds;
                for (int corner = 0; corner < 8; corner++) {
                    yield return mesh.transform.TransformPoint(new Vector3((corner & 1) == 0 ? local.min.x : local.max.x, (corner & 2) == 0 ? local.min.y : local.max.y, (corner & 4) == 0 ? local.min.z : local.max.z));
                }
            }
        }

        private void Update() {
            if (weapon == null) { return; }
            float eased = 1f - Mathf.Exp(-Ease * Time.deltaTime);
            if (Paused == false && Held == false) { turn = Mathf.Repeat(turn + TurnSpeed * Time.deltaTime, 360f); }
            weapon.transform.localPosition = Vector3.Lerp(weapon.transform.localPosition, offset, eased);
            view.transform.localPosition = Vector3.Lerp(view.transform.localPosition, goal, eased);
            // Tilts about the point the camera looks at, so a part seen from close stays in the middle.
            Quaternion tilted = Quaternion.Euler(tilt, 0f, 0f);
            Vector3 middle = Vector3.up * view.transform.localPosition.y;
            table.localRotation = tilted * Quaternion.Euler(0f, turn, 0f);
            table.localPosition = middle - tilted * middle;
        }

        // The game's camera draws the world deferred, where a light's culling mask does not keep it off the other layers:
        // lamps left on would light the whole world. So they are on only while this camera draws.
        private void LateUpdate() {
            foreach (Light lamp in lamps) { lamp.enabled = true; }
            view.Render();
            if (weapon != null && drawn != shown) {
                drawn = shown;
                for (int part = 0; part < icons.Length; part++) {
                    if (icons[part] != null) { Draw(shown.Value, part, icons[part]); }
                }
            }
            if (weapon != null && asked is (int shaped, WeaponBuild[] builds, RenderTexture[] targets)) {
                asked = null;
                for (int i = 0; i < builds.Length; i++) {
                    weapon.Show(builds[i]);
                    Draw(builds[i], shaped, targets[i]);
                }
                weapon.Show(shown.Value);
            }
            foreach (Light lamp in lamps) { lamp.enabled = false; }
        }

        // Pictures of one part as it is in each of the builds, drawn after the next view.
        internal void DrawShapes(int part, WeaponBuild[] builds, RenderTexture[] targets) => asked = (part, builds, targets);

        // The part alone and turned as in the weapon's icon, which shows its flat side, and the camera brought up to it.
        private void Draw(WeaponBuild build, int part, RenderTexture target) {
            Transform model = weapon.transform;
            Quaternion rotation = model.localRotation;
            // The icon camera looks along -Z, this one along +Z.
            model.rotation = transform.rotation * Quaternion.Euler(0f, 180f, 0f) * build.Definition.Icon(build.Lead.Style).Pose;
            Renderer[] all = model.GetComponentsInChildren<Renderer>();
            bool[] on = all.Select(each => each.enabled).ToArray();
            MeshRenderer[] meshes = weapon.Meshes(part);
            for (int i = 0; i < all.Length; i++) { all[i].enabled = on[i] && meshes.Contains(all[i]); }
            lens.targetTexture = target;
            List<Vector3> points = Points(meshes);
            if (points.Count > 0) {
                Bounds box = Enclose(points);
                float across = Mathf.Max(box.size.x, box.size.y) * IconMargin;
                lens.transform.localPosition = new Vector3(box.center.x, box.center.y, box.min.z - across / 2f / Mathf.Tan(FieldOfView / 2f * Mathf.Deg2Rad));
                lens.Render();
            } else {
                RenderTexture before = RenderTexture.active;
                RenderTexture.active = target;
                GL.Clear(true, true, background);
                RenderTexture.active = before;
            }
            for (int i = 0; i < all.Length; i++) { all[i].enabled = on[i]; }
            model.localRotation = rotation;
        }

        // Where the meshes are, as the second camera sees them. A part in pieces far apart, such as a bow's two tips, is
        // framed by its largest piece, or each would be a speck. Only the meshes of bows and crossbows can be read, and
        // only those come in pieces.
        private List<Vector3> Points(MeshRenderer[] meshes) {
            List<Vector3> points = new List<Vector3>();
            bool read = true;
            foreach (MeshRenderer renderer in meshes) {
                if (renderer.GetComponent<MeshFilter>() is not MeshFilter filter || filter.sharedMesh == null) { continue; }
                read &= filter.sharedMesh.isReadable;
                IEnumerable<Vector3> where = filter.sharedMesh.isReadable ? filter.sharedMesh.vertices.Select(renderer.transform.TransformPoint) : Corners(new[] { renderer });
                points.AddRange(where.Select(transform.InverseTransformPoint));
            }
            if (read == false || points.Count == 0) { return points; }
            // Along the part itself: in the slanted picture of a bow, the gaps at one end of its curve look shorter than they are.
            Vector3 size = meshes[0].localBounds.size;
            Vector3 along = meshes[0].transform.TransformDirection(size.x > size.y && size.x > size.z ? Vector3.right : size.y > size.z ? Vector3.up : Vector3.forward);
            float Along(Vector3 point) => Vector3.Dot(point, along);
            List<Vector3> sorted = points.OrderBy(Along).ToList();
            float gap = (Along(sorted[sorted.Count - 1]) - Along(sorted[0])) * PieceGap;
            List<Vector3> largest = new List<Vector3>(), piece = new List<Vector3>();
            for (int i = 0; i <= sorted.Count; i++) {
                if (i == sorted.Count || (piece.Count > 0 && Along(sorted[i]) - Along(piece[piece.Count - 1]) > gap)) {
                    if (largest.Count == 0 || Along(piece[piece.Count - 1]) - Along(piece[0]) > Along(largest[largest.Count - 1]) - Along(largest[0])) { largest = piece; }
                    piece = new List<Vector3>();
                }
                if (i < sorted.Count) { piece.Add(sorted[i]); }
            }
            return largest;
        }

        private static Bounds Enclose(List<Vector3> points) {
            Bounds box = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 point in points) { box.Encapsulate(point); }
            return box;
        }
    }
}
