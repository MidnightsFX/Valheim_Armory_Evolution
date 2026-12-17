using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Parts;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Forging {

    // The turning weapon in the forge window, drawn far below the world by a camera of its own. It shows the whole weapon,
    // and draws close to a part while that part is being chosen, turning round that part so it stays in the middle.
    internal class WeaponPreview : MonoBehaviour {
        // The layer Jotunn draws item icons on; nothing in the world uses it.
        private const int Layer = 31;
        private const float FieldOfView = 12f, TurnSpeed = 40f, Margin = 1.08f;
        // How much room a part has around it, the least a close view takes in, so a small part keeps what it sits on in
        // view and its texture does not break into pixels, and how quickly the camera moves to its next view.
        private const float PartMargin = 1.35f, Closest = 0.18f, Ease = 7f;
        // How far a fist weapon reaches from the hand to every side. The others are much longer than they are wide.
        private const float FistGirth = 0.13f;
        private static readonly Quaternion upright = Quaternion.Euler(-90f, 0f, 0f);
        // Knuckles up, the back of the hand to the viewer.
        private static readonly Quaternion fistUpright = Quaternion.LookRotation(Vector3.left, Vector3.back);
        // A crossbow stands on its butt, seen from above and turned about its stock to show the side and the prod's spread.
        private static readonly Quaternion crossbowUpright = Quaternion.AngleAxis(30f, Vector3.up) * Quaternion.Euler(-90f, 0f, 0f);
        // A bow stands on its lower tip, its string to one side.
        private static readonly Quaternion bowUpright = Quaternion.LookRotation(Vector3.up, Vector3.right) * Quaternion.Inverse(WeaponAssembler.BowFrame);

        // The shade of the window's panels. The glow of a gem writes no opacity, so on a clear background it would not show.
        private static readonly Color background = new Color(0.2f, 0.14f, 0.1f);

        private Camera view;
        private Transform table;
        private WeaponAssembler weapon;
        private WeaponType type;
        private Vector3 goal, offset;
        private bool jump;

        internal static WeaponPreview Create(RenderTexture target) {
            GameObject stage = new GameObject("VAE_ForgePreview");
            stage.transform.position = new Vector3(0f, -5000f, 0f);
            WeaponPreview preview = stage.AddComponent<WeaponPreview>();
            preview.view = new GameObject("camera", typeof(Camera)).GetComponent<Camera>();
            preview.view.transform.SetParent(stage.transform, false);
            preview.view.targetTexture = target;
            preview.view.clearFlags = CameraClearFlags.SolidColor;
            preview.view.backgroundColor = background;
            preview.view.cullingMask = 1 << Layer;
            preview.view.fieldOfView = FieldOfView;
            preview.table = new GameObject("table").transform;
            preview.table.SetParent(stage.transform, false);

            foreach (Vector3 direction in new[] { new Vector3(30f, 25f, 0f), new Vector3(-10f, 200f, 0f) }) {
                GameObject lamp = new GameObject("light", typeof(Light));
                lamp.transform.SetParent(stage.transform, false);
                lamp.transform.rotation = Quaternion.Euler(direction);
                Light light = lamp.GetComponent<Light>();
                light.type = LightType.Directional;
                light.cullingMask = 1 << Layer;
                light.intensity = 0.9f;
            }
            return preview;
        }

        private void Place(WeaponBuild build) {
            if (weapon != null && type == build.Type) { return; }
            if (weapon != null) { Destroy(weapon.gameObject); }
            type = build.Type;
            GameObject model = Instantiate(WeaponItems.Prefab(build).transform.Find("attach").gameObject, table);
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true)) { part.gameObject.layer = Layer; }
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = type == WeaponType.Fist ? fistUpright : PartCatalog.IsBow(type) ? bowUpright : PartCatalog.IsCrossbow(type) ? crossbowUpright
                : PartCatalog.IsShield(type) ? Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(WeaponAssembler.Facing(type)) : upright;
            weapon = model.GetComponent<WeaponAssembler>();
            jump = true;
        }

        internal void Show(WeaponBuild build, int quality, int? part) {
            Place(build);
            weapon.Show(build);
            // Shields have no upgrade glow.
            weapon.GetComponentInChildren<ParticleIntensityScaler>()?.SetQuality(quality);
            (Bounds box, float girth) = Measure(weapon.GetComponentsInChildren<MeshRenderer>());
            float reach = Reach(box, type == WeaponType.Fist ? FistGirth : girth) * Margin;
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
            List<Vector3> corners = new List<Vector3>();
            foreach (MeshRenderer mesh in meshes) {
                Bounds local = mesh.localBounds;
                for (int corner = 0; corner < 8; corner++) {
                    Vector3 point = new Vector3((corner & 1) == 0 ? local.min.x : local.max.x, (corner & 2) == 0 ? local.min.y : local.max.y, (corner & 4) == 0 ? local.min.z : local.max.z);
                    corners.Add(table.InverseTransformPoint(mesh.transform.TransformPoint(point)) - weapon.transform.localPosition);
                }
            }
            Bounds box = new Bounds(corners[0], Vector3.zero);
            foreach (Vector3 corner in corners) { box.Encapsulate(corner); }
            return (box, corners.Max(corner => new Vector2(corner.x - box.center.x, corner.z - box.center.z).magnitude));
        }

        private void Update() {
            if (weapon == null) { return; }
            float eased = 1f - Mathf.Exp(-Ease * Time.deltaTime);
            table.Rotate(0f, TurnSpeed * Time.deltaTime, 0f, Space.World);
            weapon.transform.localPosition = Vector3.Lerp(weapon.transform.localPosition, offset, eased);
            view.transform.localPosition = Vector3.Lerp(view.transform.localPosition, goal, eased);
        }
    }
}
