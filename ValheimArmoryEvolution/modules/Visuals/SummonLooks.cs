using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using ValheimArmoryEvolution.modules.Combat;
using Object = UnityEngine.Object;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Repaints the game's own creatures as the game loads, so that nothing of the game's art is shipped with the mod.
    internal static class SummonLooks {
        private static readonly Color friend = new Color(1f, 0.12f, 0.08f);

        internal static void Dress(Summon kind, GameObject creature) {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { return; }
            switch (kind) {
                case Summon.Ulv: Rot(creature); break;
                case Summon.Seeker: Husk(creature); break;
                case Summon.Barka: Crystal(creature); break;
            }
            Shrink(creature, Summons.All[kind].Scale);
            Glow(creature);
        }

        // Smoke, flies and frost keep their size when a creature is made smaller, and so do the bursts under its feet.
        private static void Shrink(GameObject creature, float scale) {
            if (scale == 1f) { return; }
            foreach (ParticleSystem particles in creature.GetComponentsInChildren<ParticleSystem>(true)) {
                ParticleSystem.MainModule main = particles.main;
                if (main.scalingMode == ParticleSystemScalingMode.Hierarchy) { continue; }
                main.startSizeMultiplier *= scale;
                main.startSpeedMultiplier *= scale;
            }
            GameObject step = PrefabManager.Cache.GetPrefab<GameObject>("fx_seeker_footstep_default");
            foreach (FootStep feet in creature.GetComponentsInChildren<FootStep>(true)) {
                foreach (FootStep.StepEffect effect in feet.m_effects) {
                    effect.m_effectPrefabs = effect.m_effectPrefabs.Select(made => made != null && made.name.StartsWith("fx_seekerbrute") ? step : made).Distinct().ToArray();
                }
            }
        }

        // What bursts from a blow, for a creature made smaller. Sparks and sounds stay as they are.
        internal static void Resize(EffectList.EffectData effect, float scale) {
            GameObject from = effect.m_prefab;
            if (from == null || from.name.StartsWith("vfx_HitSparks") || from.GetComponentInChildren<ParticleSystem>(true) == null) { return; }
            string name = "VAE_Small" + from.name;
            GameObject made = PrefabManager.Instance.GetPrefab(name);
            if (made == null) {
                made = PrefabManager.Instance.CreateClonedPrefab(name, from);
                made.transform.localScale *= scale;
                foreach (ParticleSystem particles in made.GetComponentsInChildren<ParticleSystem>(true)) {
                    ParticleSystem.MainModule main = particles.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
                foreach (Light light in made.GetComponentsInChildren<Light>(true)) { light.range *= scale; }
                PrefabManager.Instance.AddPrefab(new CustomPrefab(made, false));
            }
            effect.m_prefab = made;
        }

        // Tells a friend from an enemy of the same kind.
        private static void Glow(GameObject creature) {
            Light light = new GameObject("VAE_friend").AddComponent<Light>();
            light.transform.SetParent(creature.transform, false);
            float scale = creature.transform.localScale.x;
            // Low, as inside the body it would light nothing that can be seen.
            light.transform.localPosition = new Vector3(0f, 0.3f / scale, 0f);
            light.color = friend;
            light.intensity = 1.5f;
            light.range = 3.5f;
            light.shadows = LightShadows.None;
        }

        private static void Rot(GameObject ulv) {
            foreach (IGrouping<Material, Renderer> body in Bodies(ulv)) {
                Material material = new Material(body.Key);
                material.SetTexture("_MainTex", Repaint(material.GetTexture("_MainTex"), 256, (color, u, v) => {
                    float grey = color.grayscale;
                    Color hide = Color.Lerp(new Color(0.10f, 0.12f, 0.10f), new Color(0.50f, 0.54f, 0.46f), grey);
                    float rot = Fractal(u * 5f, v * 5f);
                    float edge = Mathf.InverseLerp(0.52f, 0.56f, rot), open = Mathf.InverseLerp(0.58f, 0.62f, rot);
                    Color flesh = Color.Lerp(new Color(0.20f, 0.05f, 0.05f), new Color(0.42f, 0.13f, 0.10f), Fractal(u * 23f, v * 23f));
                    Color painted = Color.Lerp(Color.Lerp(hide, new Color(0.07f, 0.06f, 0.05f), edge), flesh, open);
                    painted.a = color.a;
                    return painted;
                }));
                material.color = Color.white;
                material.SetColor("_EmissionColor", new Color(1.6f, 3.4f, 3.0f));
                foreach (Renderer renderer in body) { renderer.sharedMaterial = material; }
            }
            Material bone = Plain(new Color(0.66f, 0.62f, 0.50f), Color.black, 0.15f);
            Transform[] back = { Bone(ulv, "Spine"), Bone(ulv, "Spine1"), Bone(ulv, "Spine2") };
            for (int i = 0; i < back.Length; i++) {
                for (int side = -1; side <= 1; side += 2) {
                    Attach(back[i], Rib(), bone, Quaternion.Euler(-12f, side > 0 ? 0f : 180f, 0f), Vector3.one * (0.42f + 0.06f * i));
                }
            }
        }

        private static void Husk(GameObject seeker) {
            foreach (IGrouping<Material, Renderer> body in Bodies(seeker)) {
                Material material = new Material(body.Key);
                material.SetTexture("_MainTex", Repaint(material.GetTexture("_MainTex"), 512, (color, u, v) => {
                    float light = Mathf.Clamp01(color.grayscale * 1.7f);
                    Color shell = Color.Lerp(new Color(0.16f, 0.17f, 0.15f), new Color(0.72f, 0.70f, 0.60f), light);
                    float moss = Mathf.InverseLerp(0.50f, 0.62f, Fractal(u * 6f, v * 6f));
                    shell = Color.Lerp(shell, new Color(0.13f, 0.17f, 0.09f), moss * 0.75f);
                    shell = Color.Lerp(shell, new Color(0.03f, 0.04f, 0.03f), 1f - Mathf.InverseLerp(0.02f, 0.07f, Crack(u * 9f, v * 9f)));
                    shell.a = color.a;
                    return shell;
                }));
                material.SetTexture("_EmissionMap", Repaint(material.GetTexture("_EmissionMap"), 512, (color, u, v) => {
                    float crack = 1f - Mathf.InverseLerp(0.01f, 0.06f, Crack(u * 9f, v * 9f));
                    float where = Mathf.InverseLerp(0.32f, 0.5f, Fractal(u * 3f + 7f, v * 3f));
                    return Color.white * Mathf.Max(crack * where, color.grayscale * 0.7f);
                }));
                material.SetColor("_EmissionColor", new Color(0.7f, 2.4f, 1.4f));
                material.SetColor("_MetalColor", Color.white);
                material.SetFloat("_Glossiness", 0.25f);
                foreach (Renderer renderer in body) { renderer.sharedMaterial = material; }
            }
        }

        private static void Crystal(GameObject barka) {
            Material shard = Plain(new Color(0.55f, 0.86f, 1f), new Color(0.06f, 0.26f, 0.38f), 0.92f);
            Texture2D glint = Repaint(null, 512, (color, u, v) => {
                (float edge, float shade) = Facet(u * 14f, v * 14f);
                return Color.white * (0.25f + 0.5f * shade * shade + 0.5f * (1f - Mathf.InverseLerp(0f, 0.05f, edge)));
            });
            foreach (IGrouping<Material, Renderer> of in Bodies(barka)) {
                Material body = new Material(of.Key);
                body.SetTexture("_MainTex", Repaint(body.GetTexture("_MainTex"), 512, (color, u, v) => {
                    (float edge, float shade) = Facet(u * 14f, v * 14f);
                    Color facet = Color.Lerp(new Color(0.16f, 0.42f, 0.62f), new Color(0.74f, 0.95f, 1f), shade);
                    return Color.Lerp(Color.white, facet, Mathf.InverseLerp(0.01f, 0.06f, edge));
                }));
                body.SetTexture("_EmissionMap", glint);
                body.EnableKeyword("_EMISSION");
                body.color = Color.white;
                body.SetColor("_EmissionColor", new Color(0.05f, 0.24f, 0.36f));
                body.SetFloat("_Glossiness", 0.85f);
                body.SetFloat("_Metallic", 0.3f);
                foreach (Renderer renderer in of) { renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => body).ToArray(); }
            }
            System.Random random = new System.Random(7);
            foreach ((string bone, int count, float length, float spread) in new[] {
                ("head", 7, 1.0f, 55f), ("spine3", 6, 1.05f, 80f), ("spine2", 5, 0.75f, 90f), ("l.upperarm", 5, 0.95f, 80f), ("r.upperarm", 5, 0.95f, 80f),
                ("l.lowerarm", 3, 0.55f, 85f), ("r.lowerarm_B", 3, 0.55f, 85f), ("hip", 5, 0.5f, 95f),
            }) {
                Transform at = Bone(barka, bone);
                for (int i = 0; i < count; i++) {
                    float turn = 360f * (i + (float)random.NextDouble() * 0.6f) / count, lean = spread * (0.55f + 0.45f * (float)random.NextDouble()), size = length * (0.6f + 0.6f * (float)random.NextDouble());
                    Attach(at, Prism(), shard, Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(lean, 0f, 0f), new Vector3(size * 0.34f, size, size * 0.34f));
                }
            }
        }

        // By what they are painted with.
        private static IEnumerable<IGrouping<Material, Renderer>> Bodies(GameObject creature) => creature.GetComponentsInChildren<SkinnedMeshRenderer>(true).GroupBy(one => one.sharedMaterials.Last(), one => (Renderer)one);

        private static Transform Bone(GameObject creature, string name) => creature.GetComponentsInChildren<Transform>(true).First(bone => bone.name == name);

        // In metres, however the creature and its bones are scaled.
        private static void Attach(Transform bone, Mesh mesh, Material material, Quaternion turn, Vector3 size) {
            GameObject piece = new GameObject("VAE_piece");
            piece.layer = bone.gameObject.layer;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial = material;
            piece.transform.SetParent(bone, false);
            float scale = bone.lossyScale.x;
            piece.transform.localPosition = Vector3.zero;
            piece.transform.localRotation = turn;
            piece.transform.localScale = size / scale;
        }

        private static Material Plain(Color color, Color glow, float gloss) {
            Material material = new Material(PrefabManager.Cache.GetPrefab<Material>("crystal")) { color = color };
            material.SetColor("_EmissionColor", glow);
            material.SetFloat("_Glossiness", gloss);
            material.SetColor("_SpecColor", Color.white * gloss * 0.5f);
            return material;
        }

        // The game's textures can't be read, only drawn.
        private static Texture2D Repaint(Texture from, int size, Func<Color, float, float, Color> paint) {
            RenderTexture drawn = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB), before = RenderTexture.active;
            Graphics.Blit(from != null ? from : Texture2D.whiteTexture, drawn);
            RenderTexture.active = drawn;
            Texture2D made = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            made.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(drawn);
            Color[] pixels = made.GetPixels();
            // More than a million pixels in all, while the game loads.
            Parallel.For(0, size, row => {
                for (int i = row * size; i < (row + 1) * size; i++) { pixels[i] = paint(pixels[i], (i % size + 0.5f) / size, (row + 0.5f) / size); }
            });
            made.SetPixels(pixels);
            made.Apply(true, true);
            return made;
        }

        private static float Fractal(float x, float y) => Mathf.PerlinNoise(x, y) * 0.55f + Mathf.PerlinNoise(x * 2.1f + 5f, y * 2.1f) * 0.3f + Mathf.PerlinNoise(x * 4.3f, y * 4.3f + 9f) * 0.15f;

        private static float Crack(float x, float y) => Facet(x + 0.35f * Mathf.PerlinNoise(x * 2f, y * 2f), y + 0.35f * Mathf.PerlinNoise(x * 2f + 4f, y * 2f)).Edge;

        // Cells around scattered points: how far the nearest border is, and the cell's own shade.
        private static (float Edge, float Shade) Facet(float x, float y) {
            float first = 9f, second = 9f, shade = 0f;
            int column = Mathf.FloorToInt(x), row = Mathf.FloorToInt(y);
            for (int i = column - 1; i <= column + 1; i++) {
                for (int j = row - 1; j <= row + 1; j++) {
                    float away = Vector2.Distance(new Vector2(x, y), new Vector2(i + Hash(i, j, 1), j + Hash(i, j, 2)));
                    if (away < first) { (second, first, shade) = (first, away, Hash(i, j, 3)); } else if (away < second) { second = away; }
                }
            }
            return (second - first, shade);
        }

        private static float Hash(int x, int y, int seed) {
            float value = Mathf.Sin(x * 127.1f + y * 311.7f + seed * 74.7f) * 43758.547f;
            return value - Mathf.Floor(value);
        }

        private static Mesh prism, rib;

        // Six sides and a point, a metre long, along y.
        private static Mesh Prism() => prism ??= Tube("VAE_prism", 6, new[] { (new Vector3(0f, -0.1f, 0f), 0.7f), (new Vector3(0f, 0.68f, 0f), 1f), (new Vector3(0.12f, 1f, 0f), 0.02f) }, Vector3.right, 0.5f);

        // Half a hoop to one side, a metre across.
        private static Mesh Rib() => rib ??= Tube("VAE_rib", 6, Enumerable.Range(0, 8).Select(i => {
            float turn = Mathf.Lerp(80f, -55f, i / 7f) * Mathf.Deg2Rad;
            return (new Vector3(Mathf.Cos(turn) * 0.62f, 0f, Mathf.Sin(turn) * 0.62f), Mathf.Lerp(1f, 0.25f, i / 7f));
        }).ToArray(), Vector3.up, 0.07f);

        // Flat sided, so every side catches the light on its own.
        private static Mesh Tube(string name, int sides, (Vector3 At, float Width)[] rings, Vector3 across, float radius) {
            List<Vector3> points = new List<Vector3>();
            Vector3 Point(int ring, int side) {
                Vector3 along = (rings[Mathf.Min(ring + 1, rings.Length - 1)].At - rings[Mathf.Max(ring - 1, 0)].At).normalized;
                Vector3 out1 = Vector3.Cross(along, across).normalized, out2 = Vector3.Cross(along, out1);
                float turn = 2f * Mathf.PI * side / sides;
                return rings[ring].At + (out1 * Mathf.Cos(turn) + out2 * Mathf.Sin(turn)) * radius * rings[ring].Width;
            }
            for (int ring = 0; ring < rings.Length - 1; ring++) {
                for (int side = 0; side < sides; side++) {
                    Vector3 a = Point(ring, side), b = Point(ring, side + 1), c = Point(ring + 1, side), d = Point(ring + 1, side + 1);
                    Vector3 middle = (rings[ring].At + rings[ring + 1].At) / 2f;
                    bool outward = Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - middle) > 0f;
                    points.AddRange(outward ? new[] { a, b, c, b, d, c } : new[] { a, c, b, b, c, d });
                }
            }
            Mesh mesh = new Mesh { name = name, vertices = points.ToArray(), triangles = Enumerable.Range(0, points.Count).ToArray(), uv = points.Select(point => new Vector2(point.x, point.y)).ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
