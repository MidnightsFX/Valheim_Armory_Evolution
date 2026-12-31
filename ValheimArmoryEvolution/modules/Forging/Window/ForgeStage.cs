using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // The weapon on its station's table, on a picture as large as the window, in front of the blurred world. The window says
    // where in it the table is, and asks where the weapon's parts are.
    internal partial class ForgeStage : MonoBehaviour {
        // The place after those of the parts: the gem's, or that of a shield's paint.
        internal const int Extra = WeaponBuild.MostParts;
        // The table has a layer of its own, so that the pictures of the parts leave it out.
        private const int Layer = 31, TableLayer = 30;
        private const float FieldOfView = 12f, Ease = 8f, Closest = 0.16f;
        // How the table is seen, how far down it is looked at, and how far a weapon in the hand is lifted.
        private const float TableField = 42f, Down = 77f, Lift = 0.05f, Largest = 1.5f;
        private const float Dimmed = 0.32f;
        private const int Print = 64;

        private static readonly Color dark = new Color(0.079f, 0.057f, 0.042f);

        private Camera view, lens;
        private Light[] lamps, tableLamps;
        private TableSet set;
        internal TableTop Carved { get; private set; }
        private Transform table;
        private WeaponAssembler weapon;
        private WeaponBuild? shown;
        private WeaponKind kind;
        private RenderTexture target;
        private Backdrop backdrop;
        private Vector3 offset, goal, at, half;
        private bool jump = true, fresh = true;
        // How it lies on the table, how it was turned from that by hand and how much of that shows yet, and its size there.
        private Quaternion lay = Quaternion.identity, turned = Quaternion.identity, turning = Quaternion.identity;
        private float size = 1f, sized = 1f, lifted;
        private readonly Vector3?[] ends = new Vector3?[Extra + 1];
        private (Renderer Mesh, int Owner)[] pieces = new (Renderer, int)[0];
        private readonly float[] lit = Enumerable.Repeat(1f, Extra + 1).ToArray();
        private MaterialPropertyBlock block;
        private Material flat;
        private Texture2D drawn;
        private readonly WeaponAssembler[] bearers = new WeaponAssembler[Extra + 1];

        internal bool Held;
        internal Color Glow => set.Glow;
        internal float Down1080 => set.Down;
        // How far a groove runs straight from its part before it turns to the weapon.
        internal float Drop => set.Beside ? 0.02f : 0.045f;
        // Whether the weapon has its size and place yet, which say in what order its parts are.
        internal string Settled => $"{offset} {lay}";
        internal bool IsTurned => Quaternion.Angle(turned, Quaternion.identity) > 1f;
        // The part that stays lit.
        internal int? Lit;

        internal static ForgeStage Create(Station station) {
            GameObject stage = new GameObject("VAE_ForgeStage");
            stage.transform.position = new Vector3(0f, -5000f, 0f);
            ForgeStage made = stage.AddComponent<ForgeStage>();
            made.block = new MaterialPropertyBlock();
            made.view = made.Camera();
            made.view.clearFlags = CameraClearFlags.Depth;
            made.view.cullingMask = 1 << Layer | 1 << TableLayer;
            made.view.nearClipPlane = 0.05f;
            made.view.farClipPlane = 12f;
            made.set = TableSet.Of(station);
            TableSet.Model(station, stage.transform, TableLayer);
            made.Carved = TableTop.Create(made.set, stage.transform, made.view, TableLayer);
            made.lens = made.Camera();
            made.lens.nearClipPlane = 0.01f;
            made.table = new GameObject("table").transform;
            made.table.SetParent(stage.transform, false);
            made.lamps = new[] { new Vector3(30f, 25f, 0f), new Vector3(-10f, 200f, 0f) }.Select(direction => made.Lamp(Quaternion.Euler(direction), 0.9f)).ToArray();
            // From the far left, so that shadows fall towards the viewer as they do in what is carved.
            Light key = made.Lamp(Quaternion.LookRotation(new Vector3(0.5f, -1f, -0.55f)), 1.05f);
            (key.shadows, key.shadowStrength, key.shadowBias, key.shadowNormalBias) = (LightShadows.Soft, 0.85f, 0.02f, 0.1f);
            made.tableLamps = made.set.Lamps.Select(lamp => {
                Light light = made.Lamp(Quaternion.identity, lamp.Strength);
                (light.type, light.color, light.range) = (LightType.Point, lamp.Color, lamp.Range);
                light.transform.localPosition = lamp.At;
                return light;
            }).Concat(new[] { key, made.Lamp(Quaternion.LookRotation(new Vector3(-0.4f, -1f, 0.6f)), 0.4f) }).ToArray();
            made.backdrop = Backdrop.Add();
            return made;
        }

        private Light Lamp(Quaternion direction, float strength) {
            Light light = new GameObject("light", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localRotation = direction;
            (light.type, light.cullingMask, light.intensity, light.enabled) = (LightType.Directional, 1 << Layer | 1 << TableLayer, strength, false);
            return light;
        }

        private Camera Camera() {
            Camera camera = new GameObject("camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = iconBack;
            camera.cullingMask = 1 << Layer;
            camera.fieldOfView = FieldOfView;
            camera.enabled = false;
            return camera;
        }

        private void OnDestroy() {
            if (backdrop != null) { Destroy(backdrop); }
            if (target != null) { target.Release(); Destroy(target); }
            if (flat != null) { Destroy(flat); }
            if (drawn != null) { Destroy(drawn); }
        }

        // A picture with no opacity of its own: the glow of a gem writes none, and would cut a hole in the window.
        internal Texture Fit() {
            if (target != null && target.width == Screen.width && target.height == Screen.height) { return target; }
            if (target != null) { target.Release(); Destroy(target); }
            return view.targetTexture = target = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.RGB111110Float) { antiAliasing = 4 };
        }

        // As if the hand were on top of it: what is under the pointer goes where the pointer goes. spin: turned like a dial.
        internal void Drag(Vector2 degrees, bool spin) {
            turned = (spin ? Quaternion.AngleAxis(degrees.x, Vector3.up) : Quaternion.AngleAxis(-degrees.x, Vector3.forward) * Quaternion.AngleAxis(degrees.y, Vector3.right)) * turned;
        }

        internal void LayDown() => turned = Quaternion.identity;

        internal void Show(WeaponBuild build, int quality) {
            if (weapon != null && kind.Type != build.Type) {
                weapon.gameObject.SetActive(false);
                Destroy(weapon.gameObject);
                weapon = null;
            }
            if (weapon == null) {
                GameObject model = Instantiate(WeaponItems.Prefab(build).transform.Find("attach").gameObject, table);
                foreach (Transform part in model.GetComponentsInChildren<Transform>(true)) { part.gameObject.layer = Layer; }
                model.transform.localPosition = Vector3.zero;
                weapon = model.GetComponent<WeaponAssembler>();
            }
            if (kind != build.Kind || shown == null) { (kind, jump, turned, turning) = (build.Kind, true, Quaternion.identity, Quaternion.identity); }
            if (shown == build) { return; }
            weapon.Show(build);
            shown = build;
            weapon.transform.localRotation = build.Definition.Upright * (build.Dual && build.Definition.DualIcon == IconView.Crossed ? MeleeAssembler.Upright : Quaternion.identity);
            foreach (ParticleIntensityScaler glow in weapon.GetComponentsInChildren<ParticleIntensityScaler>()) { glow.SetQuality(quality); }
            foreach (ParticleSystem glow in weapon.GetComponentsInChildren<ParticleSystem>(true)) { ParticleSystem.MainModule main = glow.main; main.scalingMode = ParticleSystemScalingMode.Hierarchy; }
            foreach (Transform part in weapon.GetComponentsInChildren<Transform>(true)) { part.gameObject.layer = Layer; }
            string[] names = build.Definition.Components.Select(component => component.Key.ToLowerInvariant()).ToArray();
            pieces = weapon.GetComponentsInChildren<Renderer>().Select(mesh => (mesh, OwnerOf(mesh.transform, names))).ToArray();
            Attach(build);
        }

        // Which of a pair the line of each part goes to, the one on the side its picture is, and where on it that ends.
        private void Attach(WeaponBuild build) {
            (Vector3, Quaternion, Vector3) lying = Straighten();
            WeaponAssembler[] pair = weapon.GetComponentsInChildren<WeaponAssembler>();
            WeaponAssembler On(int part, int side) => pair.OrderBy(one => one.Part(part).bounds.center.x * (LineEnds.Left(build.Type, side) ? 1f : -1f)).First();
            List<(int Part, MeshRenderer[] Meshes, Vector2 Share)> wanted = new List<(int, MeshRenderer[], Vector2)>();
            foreach (int part in build.Parts) {
                bearers[part] = On(part, part);
                wanted.Add((part, Bare(bearers[part].Meshes(part)), LineEnds.Of(build.Type, part)));
            }
            int bears = build.Definition.TakesGem ? build.Definition.GemPartOf(build) : 0;
            bearers[Extra] = On(bears, Extra);
            MeshRenderer[] stones = Stones(bearers[Extra]);
            ends[Extra] = null;
            if (stones.Length > 0) { ends[Extra] = weapon.transform.InverseTransformPoint(stones[0].bounds.center); }
            else { wanted.Add((Extra, Bare(bearers[Extra].Meshes(bears)), build.Definition.TakesGem ? LineEnds.EmptyGem(build.Type) : LineEnds.Of(build.Type, Extra))); }
            Land(wanted);
            Return(lying);
        }

        // Stands the weapon up in the middle, as its parts are measured.
        private (Vector3, Quaternion, Vector3) Straighten() {
            (Vector3, Quaternion, Vector3) was = (table.localPosition, table.localRotation, table.localScale);
            (table.localPosition, table.localRotation, table.localScale) = (Vector3.zero, Quaternion.identity, Vector3.one);
            return was;
        }

        private void Return((Vector3, Quaternion, Vector3) lying) => (table.localPosition, table.localRotation, table.localScale) = lying;

        private static MeshRenderer[] Bare(MeshRenderer[] meshes) => meshes.Where(mesh => mesh.enabled && mesh.name.StartsWith("mount") == false && mesh.name != "gem").ToArray();
        private static MeshRenderer[] Stones(WeaponAssembler of) => of.GetComponentsInChildren<MeshRenderer>().Where(mesh => mesh.enabled && mesh.name == "mount").ToArray();

        private Material Flat {
            get {
                if (flat == null) {
                    flat = new Material(Shader.Find("Hidden/Internal-Colored"));
                    flat.SetInt("_SrcBlend", 1);
                    flat.SetInt("_DstBlend", 0);
                    flat.SetInt("_Cull", 0);
                }
                return flat;
            }
        }

        // Finds the place on each part that is closest to where its line should end. Parts are bent, hollow or in two places,
        // and their meshes cannot be read, so each is drawn small and flat from the front.
        private void Land(List<(int Part, MeshRenderer[] Meshes, Vector2 Share)> wanted) {
            if (drawn == null) { drawn = new Texture2D(Print * (Extra + 1), Print, TextureFormat.RGBA32, false); }
            RenderTexture sheet = RenderTexture.GetTemporary(drawn.width, Print, 0, RenderTextureFormat.ARGB32);
            CommandBuffer draw = new CommandBuffer();
            draw.SetRenderTarget(sheet);
            draw.ClearRenderTarget(true, true, Color.clear);
            Bounds[] boxes = new Bounds[wanted.Count];
            for (int i = 0; i < wanted.Count; i++) {
                ends[wanted[i].Part] = null;
                if (wanted[i].Meshes.Length == 0) { continue; }
                Bounds box = boxes[i] = Enclose(Corners(wanted[i].Meshes).ToList());
                Vector3 eye = new Vector3(box.center.x, box.center.y, box.min.z - 1f);
                draw.SetViewport(new Rect(i * Print, 0f, Print, Print));
                draw.SetViewProjectionMatrices(Matrix4x4.TRS(eye, Quaternion.identity, new Vector3(1f, 1f, -1f)).inverse, Matrix4x4.Ortho(-box.extents.x, box.extents.x, -box.extents.y, box.extents.y, 0.1f, box.size.z + 2f));
                foreach (MeshRenderer mesh in wanted[i].Meshes) { for (int part = 0; part < mesh.sharedMaterials.Length; part++) { draw.DrawRenderer(mesh, Flat, part); } }
            }
            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = sheet;
            drawn.ReadPixels(new Rect(0f, 0f, drawn.width, Print), 0, 0, false);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(sheet);
            Color32[] pixels = drawn.GetPixels32();
            for (int i = 0; i < wanted.Count; i++) {
                if (wanted[i].Meshes.Length == 0) { continue; }
                bool Is(int x, int y) => x >= 0 && y >= 0 && x < Print && y < Print && pixels[y * drawn.width + i * Print + x].a > 0;
                (float Far, Vector2 At) best = (float.MaxValue, wanted[i].Share);
                for (int y = 0; y < Print; y++) {
                    for (int x = 0; x < Print; x++) {
                        if (Is(x, y) == false) { continue; }
                        Vector2 share = new Vector2((x + 0.5f) / Print, (y + 0.5f) / Print), off = Vector2.Scale(share - wanted[i].Share, boxes[i].size);
                        // Rather a little further in than on the very edge.
                        bool edge = (Is(x - 1, y) && Is(x + 1, y) && Is(x, y - 1) && Is(x, y + 1)) == false;
                        float far = off.magnitude + (edge ? boxes[i].size.magnitude * 0.03f : 0f);
                        if (far < best.Far) { best = (far, share); }
                    }
                }
                Bounds of = boxes[i];
                ends[wanted[i].Part] = weapon.transform.InverseTransformPoint(new Vector3(Mathf.Lerp(of.min.x, of.max.x, best.At.x), Mathf.Lerp(of.min.y, of.max.y, best.At.y), of.center.z));
            }
        }

        // The part a mesh belongs to: the nearest above it that has the name of one, or the gem's.
        private int OwnerOf(Transform mesh, string[] names) {
            for (; mesh != null && mesh != table; mesh = mesh.parent) {
                if (mesh.name.StartsWith("mount") || mesh.name == "gem_band") { return Extra; }
                int part = System.Array.IndexOf(names, mesh.name);
                if (part >= 0) { return part; }
            }
            return -1;
        }

        // Where the corners of meshes are in the world, or null where they cannot be read.
        private static List<Vector3> Vertices(MeshRenderer[] meshes) {
            List<Vector3> points = new List<Vector3>();
            foreach (MeshRenderer mesh in meshes) {
                Mesh shape = mesh.GetComponent<MeshFilter>().sharedMesh;
                if (shape == null || shape.isReadable == false) { return null; }
                points.AddRange(shape.vertices.Select(mesh.transform.TransformPoint));
            }
            return points.Count == 0 ? null : points;
        }

        // The upper one of two pieces of a part that stand far apart, like the tips of a bow.
        private static List<Vector3> Upper(List<Vector3> points) {
            List<Vector3> sorted = points.OrderByDescending(point => point.y).ToList();
            float gap = (sorted[0].y - sorted[sorted.Count - 1].y) * 0.4f;
            int end = Enumerable.Range(1, sorted.Count - 1).FirstOrDefault(i => sorted[i - 1].y - sorted[i].y > gap);
            return end == 0 ? sorted : sorted.Take(end).ToList();
        }

        // How large the footprint of a box is once it is turned, to either side of its middle.
        private static Vector3 Turned(Quaternion by, Vector3 extents) {
            Vector3 x = by * Vector3.right * extents.x, y = by * Vector3.up * extents.y, z = by * Vector3.forward * extents.z;
            return new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
        }

        private static readonly Quaternion look = Quaternion.Euler(Down, 0f, 0f);

        // part: what is looked at closely. middle is where that is on the screen, from its middle, and room what it has there,
        // both in units of the layout, of which the screen is tall high.
        internal void Frame(int? part, Vector2 middle, Vector2 room, float tall) {
            if (weapon == null) { return; }
            (Vector3, Quaternion, Vector3) lying = Straighten();
            Bounds box = Measure(weapon.GetComponentsInChildren<MeshRenderer>().Where(mesh => mesh.enabled).ToArray()), close = box;
            if (part is int one) {
                MeshRenderer[] meshes = one == Extra ? Stones(bearers[Extra]) : bearers[one].Meshes(one);
                if (meshes.Length == 0) { meshes = bearers[Extra].Meshes(shown.Value.Definition.TakesGem ? shown.Value.Definition.GemPartOf(shown.Value) : 0); }
                close = Measure(meshes);
                if (Vertices(meshes) is List<Vector3> points && Upper(points) is List<Vector3> upper && upper.Count < points.Count) { close = Enclose(upper.Select(point => table.InverseTransformPoint(point) - weapon.transform.localPosition).ToList()); }
            }
            Return(lying);
            (offset, half) = (-box.center, box.extents);
            // A long one lies across the table, with what points up in the hand to the right.
            Quaternion across = Quaternion.LookRotation(Vector3.down, Vector3.right), upright = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            bool shield = shown.Value.Type is WeaponType.Buckler or WeaponType.RoundShield or WeaponType.KiteShield or WeaponType.TowerShield;
            lay = shield || Fits(across) < Fits(upright) * 1.15f ? upright : across;
            size = Mathf.Min(Fits(lay), Largest);
            float unit = set.Unit * 1080f / tall;
            Vector3 aim = new Vector3(set.Across, set.Top, set.Away);
            if (part != null) {
                Vector3 seen = Turned(turned * lay, close.extents) * size * (1f - Raised());
                unit = Mathf.Clamp(Mathf.Max(2f * seen.x / room.x, 2f * seen.z / room.y, Closest / room.y) * 1.25f, unit * 0.38f, unit * 1.4f);
                aim = Lying() + turned * lay * (close.center + offset) * size * (1f - Raised());
            }
            goal = aim - look * new Vector3(middle.x * unit, middle.y * unit, unit * tall / 2f / Mathf.Tan(TableField / 2f * Mathf.Deg2Rad));
            if (part == null) { wholeEye = goal; }
            if (jump) { (weapon.transform.localPosition, sized) = (offset, size); }
            if (fresh) { at = goal; }
            jump = fresh = false;
        }

        private float Fits(Quaternion way) {
            Vector3 foot = Turned(way, half);
            return Mathf.Min(set.Long / (2f * foot.x), set.Deep / (2f * foot.z));
        }

        // How far towards the eye it is brought for its lowest corner to rest on the table. It shrinks as much as it comes
        // closer, so that it neither grows nor drifts away on the screen while it is turned.
        private float Raised() {
            float low = Turned(turning * lay, half).y * sized + lifted;
            return low / (wholeEye.y - set.Lie + low);
        }

        private Vector3 Lying() => Vector3.Lerp(new Vector3(set.Across, set.Lie, set.WeaponAt), wholeEye, Raised());
        private Vector3 wholeEye = Vector3.up * 3f;

        // Where a place in the stage is on the screen, from the middle of it in shares.
        internal Vector2 Seen(Vector3 place) {
            Vector3 seen = Quaternion.Inverse(view.transform.localRotation) * (place - view.transform.localPosition);
            float high = seen.z * Mathf.Tan(view.fieldOfView / 2f * Mathf.Deg2Rad) * 2f;
            return new Vector2(seen.x / (high * target.width / target.height), seen.y / high);
        }

        // The place behind or before another one as it is seen, at the height weapons lie at.
        internal Vector3 AtRest(Vector3 place) {
            Vector3 eye = view.transform.localPosition, way = place - eye;
            return eye + way * ((set.Lie - eye.y) / way.y);
        }

        // Where a part's line ends, as a place in the stage.
        internal bool EndOf(int part, out Vector3 end) {
            end = Vector3.zero;
            if (weapon == null || ends[part] is not Vector3 point) { return false; }
            end = transform.InverseTransformPoint(weapon.transform.TransformPoint(point));
            return true;
        }

        // How far along the table a part is while the weapon lies as it was laid.
        internal float Along(int part) => ends[part] is Vector3 point ? (lay * (weapon.transform.localRotation * point + offset)).x : 0f;

        internal void Move() {
            if (weapon == null) { return; }
            float eased = 1f - Mathf.Exp(-Ease * Time.deltaTime);
            weapon.transform.localPosition = Vector3.Lerp(weapon.transform.localPosition, offset, eased);
            at = Vector3.Lerp(at, goal, eased);
            sized = Mathf.Lerp(sized, size, eased);
            lifted = Mathf.Lerp(lifted, Held ? Lift : 0f, eased);
            turning = Quaternion.Slerp(turning, turned, 1f - Mathf.Exp(-18f * Time.deltaTime));
            (table.localRotation, table.localScale) = (turning * lay, Vector3.one * sized * (1f - Raised()));
            table.localPosition = Lying();
            TableCamera.Goal = (at, look, TableField);
            (Vector3 eye, Quaternion way, float field) = TableCamera.Seen;
            (view.transform.localPosition, view.transform.localRotation, view.fieldOfView) = (eye, way, field);
            for (int part = 0; part < lit.Length; part++) { lit[part] = Mathf.MoveTowards(lit[part], Lit == null || Lit == part ? 1f : Dimmed, Time.deltaTime * 6f); }
            Shade();
        }

        private void Shade() {
            float least = lit.Take(shown.Value.Parts.Length).Min();
            foreach ((Renderer mesh, int owner) in pieces) {
                if (mesh == null || mesh is ParticleSystemRenderer) { continue; }
                float light = owner < 0 ? least : lit[owner];
                Material[] materials = mesh.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) {
                    if (materials[i] == null) { continue; }
                    if (light >= 0.999f) { mesh.SetPropertyBlock(null, i); continue; }
                    block.Clear();
                    if (materials[i].HasProperty("_Color")) { Color color = materials[i].color; block.SetColor("_Color", new Color(color.r * light, color.g * light, color.b * light, color.a)); }
                    if (materials[i].HasProperty("_EmissionColor")) { block.SetColor("_EmissionColor", materials[i].GetColor("_EmissionColor") * light); }
                    mesh.SetPropertyBlock(block, i);
                }
            }
        }

        internal void Draw() {
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(true, true, dark);
            if (backdrop != null && backdrop.Picture != null) {
                GL.PushMatrix();
                GL.LoadPixelMatrix(0f, target.width, target.height, 0f);
                // Half of white is as it is, for this one.
                Graphics.DrawTexture(new Rect(0f, 0f, target.width, target.height), backdrop.Picture, new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0, new Color(0.5f, 0.5f, 0.5f, 0.5f * backdrop.Share));
                GL.PopMatrix();
            }
            RenderTexture.active = before;
            if (weapon == null) { return; }
            using Daylight day = new Daylight();
            foreach (Light lamp in tableLamps) { lamp.enabled = true; }
            view.Render();
            foreach (Light lamp in tableLamps) { lamp.enabled = false; }
            foreach ((Renderer mesh, _) in pieces) { if (mesh != null) { for (int i = 0; i < mesh.sharedMaterials.Length; i++) { mesh.SetPropertyBlock(null, i); } } }
            // The pictures of the parts are of nothing but the weapon.
            foreach (Light lamp in lamps) { lamp.enabled = true; }
            DrawAsked();
            foreach (Light lamp in lamps) { lamp.enabled = false; }
        }

        private Bounds Measure(MeshRenderer[] meshes) => Enclose(Corners(meshes).Select(corner => table.InverseTransformPoint(corner) - weapon.transform.localPosition).ToList());

        private static IEnumerable<Vector3> Corners(MeshRenderer[] meshes) {
            foreach (MeshRenderer mesh in meshes) {
                Bounds local = mesh.localBounds;
                for (int corner = 0; corner < 8; corner++) {
                    yield return mesh.transform.TransformPoint(new Vector3((corner & 1) == 0 ? local.min.x : local.max.x, (corner & 2) == 0 ? local.min.y : local.max.y, (corner & 4) == 0 ? local.min.z : local.max.z));
                }
            }
        }

        private static Bounds Enclose(List<Vector3> points) {
            Bounds box = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 point in points) { box.Encapsulate(point); }
            return box;
        }
    }
}
