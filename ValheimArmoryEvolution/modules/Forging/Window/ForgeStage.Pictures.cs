using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // The pictures of the parts and of the shapes they can have, which are taken of the weapon itself.
    internal partial class ForgeStage {
        // Milliseconds of a frame that the pictures of shapes may take.
        private const long FrameShare = 8;
        private const int Fine = 128;
        private const float IconMargin = 1.08f, PieceGap = 0.2f;

        private static readonly Color iconBack = new Color(0.2f, 0.12f, 0.07f, 0f);

        private readonly Dictionary<string, (Vector3 Middle, float Half)> seen = new Dictionary<string, (Vector3, float)>();
        private (RenderTexture[] Targets, WeaponBuild Build)? partsAsked;
        private readonly Queue<(WeaponBuild Build, RenderTexture Target)> shapesAsked = new Queue<(WeaponBuild, RenderTexture)>();
        private (int Part, WeaponBuild[] Builds) shapes;

        internal void DrawParts(WeaponBuild build, RenderTexture[] targets) => partsAsked = (targets, build);

        // Those of a part with many shapes come over a few frames.
        internal void DrawShapes(int part, WeaponBuild[] builds, RenderTexture[] targets) {
            if (shapes.Part == part && shapes.Builds != null && shapes.Builds.SequenceEqual(builds)) { return; }
            shapes = (part, builds);
            shapesAsked.Clear();
            for (int i = 0; i < builds.Length; i++) {
                Blank(targets[i]);
                shapesAsked.Enqueue((builds[i], targets[i]));
            }
        }

        private static void Blank(RenderTexture picture) {
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = picture;
            GL.Clear(true, true, iconBack);
            RenderTexture.active = before;
        }

        private void DrawAsked() {
            if (partsAsked == null && shapesAsked.Count == 0) { return; }
            if (partsAsked is (RenderTexture[] pictures, WeaponBuild whole)) {
                partsAsked = null;
                weapon.Show(whole);
                foreach (int part in whole.Parts) { DrawPart(whole, part, pictures[part]); }
            }
            Stopwatch watch = Stopwatch.StartNew();
            while (shapesAsked.Count > 0 && watch.ElapsedMilliseconds < FrameShare) {
                (WeaponBuild build, RenderTexture target) = shapesAsked.Dequeue();
                weapon.Show(build);
                DrawPart(build, shapes.Part, target);
            }
            weapon.Show(shown.Value);
        }

        private void DrawPart(WeaponBuild build, int part, RenderTexture picture) {
            Transform model = weapon.transform;
            Quaternion rotation = model.localRotation;
            model.rotation = transform.rotation * Quaternion.Euler(0f, 180f, 0f) * build.Definition.Icon(build.Lead.Style).Pose;
            Renderer[] all = model.GetComponentsInChildren<Renderer>();
            bool[] on = all.Select(each => each.enabled).ToArray();
            MeshRenderer[] meshes = weapon.Meshes(part);
            for (int i = 0; i < all.Length; i++) { all[i].enabled = on[i] && meshes.Contains(all[i]); }
            lens.targetTexture = picture;
            meshes = meshes.Where(mesh => mesh.enabled).ToArray();
            if (meshes.Length > 0) {
                (Vector3 middle, float half) = Seen(meshes, build.Type is not (WeaponType.Buckler or WeaponType.RoundShield or WeaponType.KiteShield or WeaponType.TowerShield));
                lens.transform.position = Eye(middle, half * IconMargin);
                lens.Render();
            } else {
                Blank(picture);
            }
            for (int i = 0; i < all.Length; i++) { all[i].enabled = on[i]; }
            model.localRotation = rotation;
        }

        // Where the camera sees this much to each side of the middle.
        private static Vector3 Eye(Vector3 middle, float half) => middle + Vector3.back * (half / Mathf.Tan(FieldOfView / 2f * Mathf.Deg2Rad));

        // The middle, in the world, of what can be seen of these from the front, and how far it goes to the sides of it. The boxes
        // of the meshes are far too wide for one that lies slanted in them or is bent. pieces: only the largest of those that lie
        // far apart, like the tips of a bow.
        private (Vector3 Middle, float Half) Seen(MeshRenderer[] meshes, bool pieces) {
            Vector3 origin = weapon.transform.position;
            string key = pieces + string.Join(" ", meshes.Select(mesh => $"{mesh.GetComponent<MeshFilter>().sharedMesh.GetInstanceID()} {(mesh.bounds.center - origin) * 100f:0.0} {mesh.transform.lossyScale.x:0.00}"));
            if (seen.TryGetValue(key, out (Vector3 Middle, float Half) known)) { return (origin + known.Middle, known.Half); }
            Bounds box = Enclose(Corners(meshes).ToList());
            Vector3 middle = new Vector3(box.center.x, box.center.y, box.min.z);
            float half = Mathf.Max(box.extents.x, box.extents.y);
            // Closer by, what is nearer looks larger, so that it takes a few to get there.
            for (int pass = 0; pass < 4; pass++) {
                float wide = half * 1.1f;
                bool[,] at = Silhouette(meshes, middle, wide, box.size.z);
                float gap = pieces && pass == 0 ? PieceGap : 2f;
                if (Run(x => Enumerable.Range(0, Fine).Any(y => at[x, y]), gap) is not (int left, int right)) { break; }
                if (Run(y => Enumerable.Range(left, right - left).Any(x => at[x, y]), gap) is not (int low, int high)) { break; }
                if (Run(x => x >= left && x < right && Enumerable.Range(low, high - low).Any(y => at[x, y]), 2f) is (int from, int to)) { (left, right) = (from, to); }
                middle += new Vector3((left + right) / (float)Fine - 1f, (low + high) / (float)Fine - 1f, 0f) * wide;
                half = Mathf.Max(right - left, high - low) / (float)Fine * wide;
            }
            seen[key] = (middle - origin, half);
            return (middle, half);
        }

        // The longest stretch that is filled but for gaps smaller than this share of the whole.
        private static (int From, int To)? Run(System.Func<int, bool> filled, float gap) {
            List<int> on = Enumerable.Range(0, Fine).Where(filled).ToList();
            if (on.Count == 0) { return null; }
            float most = gap * (on[on.Count - 1] + 1 - on[0]);
            (int From, int To) best = (0, 0), now = (on[0], on[0] + 1);
            foreach (int i in on) {
                if (i - now.To > most) { now = (i, i); }
                now.To = i + 1;
                if (now.To - now.From > best.To - best.From) { best = now; }
            }
            return best;
        }

        private bool[,] Silhouette(MeshRenderer[] meshes, Vector3 middle, float half, float deep) {
            Vector3 eye = Eye(middle, half);
            RenderTexture sheet = RenderTexture.GetTemporary(Fine, Fine, 0, RenderTextureFormat.ARGB32);
            CommandBuffer draw = new CommandBuffer();
            draw.SetRenderTarget(sheet);
            draw.ClearRenderTarget(true, true, Color.clear);
            draw.SetViewProjectionMatrices(Matrix4x4.TRS(eye, Quaternion.identity, new Vector3(1f, 1f, -1f)).inverse, Matrix4x4.Perspective(FieldOfView, 1f, 0.01f, middle.z - eye.z + deep + 1f));
            foreach (MeshRenderer mesh in meshes) { for (int part = 0; part < mesh.sharedMaterials.Length; part++) { draw.DrawRenderer(mesh, Flat, part); } }
            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();
            Texture2D read = new Texture2D(Fine, Fine, TextureFormat.RGBA32, false);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = sheet;
            read.ReadPixels(new Rect(0f, 0f, Fine, Fine), 0, 0, false);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(sheet);
            Color32[] pixels = read.GetPixels32();
            Destroy(read);
            bool[,] at = new bool[Fine, Fine];
            for (int i = 0; i < pixels.Length; i++) { at[i % Fine, i / Fine] = pixels[i].a > 0; }
            return at;
        }

    }
}
