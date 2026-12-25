using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace ValheimArmoryEvolution.modules.Visuals {

    // What runs in a stream: blood, and what the relics draw out of others.
    internal enum Flow { Blood, Fire, Poison, Eye, Spirit, Lightning, Frost }

    // The liquid the relics' powers are made of. All of it is drawn by the mod: the game has splashes of blood, but none that
    // runs from one place to another.
    internal static class Blood {
        private static readonly Dictionary<Flow, (Color Deep, Color Bright, Color Glow)> colors = new Dictionary<Flow, (Color, Color, Color)> {
            { Flow.Blood, (new Color(0.5f, 0.005f, 0.01f), new Color(0.8f, 0.03f, 0.03f), new Color(0.62f, 0.005f, 0.011f)) },
            { Flow.Fire, (new Color(1.5f, 0.4f, 0.02f), new Color(1f, 0.75f, 0.2f), new Color(1.7f, 0.75f, 0.08f)) },
            { Flow.Poison, (new Color(0.5f, 1f, 0.06f), new Color(0.75f, 0.95f, 0.15f), new Color(0.55f, 0.95f, 0.06f)) },
            { Flow.Spirit, (new Color(0.16f, 0.75f, 0.52f), new Color(0.5f, 1f, 0.8f), new Color(0.2f, 0.85f, 0.6f)) },
            { Flow.Lightning, (new Color(0.32f, 0.22f, 1f), new Color(0.75f, 0.7f, 1f), new Color(0.5f, 0.4f, 1.3f)) },
            { Flow.Frost, (new Color(0.12f, 0.5f, 0.85f), new Color(0.7f, 0.92f, 1f), new Color(0.2f, 0.6f, 1f)) },
            { Flow.Eye, (new Color(0.8f, 0.006f, 0.016f), new Color(1f, 0.16f, 0.08f), new Color(0.85f, 0.02f, 0.015f)) },
        };
        private static readonly Dictionary<Flow, Material[]> liquids = new Dictionary<Flow, Material[]>();
        private static Material film, veins;
        private static ParticleSystem drops, motes;

        internal static Flow Of(Combat.Element element) => element switch { Combat.Element.Fire => Flow.Fire, Combat.Element.Spirit => Flow.Spirit, Combat.Element.Lightning => Flow.Lightning, Combat.Element.Poison => Flow.Poison, _ => Flow.Frost };
        internal static Color Bright(Flow flow) => colors[flow].Bright;

        // The eitr that runs through the game's own Mistlands stations, dyed, and drawn as the game draws running water, which can
        // be seen through. That does not glow, so a second layer does, for the dark.
        internal static Material[] Liquid(Flow flow) {
            if (liquids.TryGetValue(flow, out Material[] made) && made[0] != null) { return made; }
            Material liquid = new Material(StationModel.GameMaterial("piece_spinningwheel", "New/low", 1)) { name = "VAE_" + flow };
            liquid.shader = PrefabManager.Instance.GetPrefab("dvergrprops_crate").GetComponentsInChildren<Renderer>(true).SelectMany(renderer => renderer.sharedMaterials).First(material => material != null && material.shader.name == "Custom/Flow").shader;
            liquid.color = Sheer(colors[flow].Deep, 0.4f);
            liquid.SetColor("_FoamColor", Sheer(colors[flow].Bright, 0.5f));
            liquid.SetFloat("_DepthFade", 0.05f);
            liquid.SetFloat("_FoamDepth", 0f);
            // After the sea, which would be drawn over it otherwise.
            liquid.renderQueue = 3001;
            Material glow = new Material(Shader.Find("Sprites/Default")) { name = "VAE_glow_" + flow, color = Sheer(colors[flow].Glow, 0.42f), renderQueue = 3002 };
            return liquids[flow] = new[] { liquid, glow };
        }

        // Lies in a pool: dark, with what swirls in it colored by the mesh. A wide face of the other would be all glow.
        private static readonly Dictionary<Flow, Material[]> pools = new Dictionary<Flow, Material[]>();

        internal static Material[] Pool(Flow flow) {
            if (pools.TryGetValue(flow, out Material[] made) && made[0] != null) { return made; }
            Color deep = colors[flow].Deep * 0.4f;
            Material liquid = new Material(Liquid(flow)[0]) { name = "VAE_pool_" + flow, color = Sheer(deep, 0.85f) };
            liquid.SetColor("_FoamColor", Sheer(colors[flow].Deep, 0.5f));
            return pools[flow] = new[] { liquid, new Material(Veins) { name = "VAE_swirl_" + flow, renderQueue = 3002 } };
        }

        // Clearer than the liquid: a web is many threads over each other, on what has to be seen through it.
        private static readonly Dictionary<Flow, Material[]> webs = new Dictionary<Flow, Material[]>();

        internal static Material[] Web(Flow flow) {
            if (webs.TryGetValue(flow, out Material[] made) && made[0] != null) { return made; }
            Material liquid = new Material(Liquid(flow)[0]) { name = "VAE_web_" + flow, color = Sheer(colors[flow].Deep, 0.04f) };
            liquid.SetColor("_FoamColor", Sheer(colors[flow].Bright, 0.05f));
            return webs[flow] = new[] { liquid, new Material(Liquid(flow)[1]) { name = "VAE_web_glow_" + flow, color = Sheer(colors[flow].Glow, 0.05f) } };
        }

        private static Color Sheer(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        // What the shield of the game's Staff of Protection is made of, which bends what is seen through it.
        internal static Material Film => film != null ? film : film = new Material(PrefabManager.Instance.GetPrefab("vfx_StaffShield").transform.Find("Sphere").GetComponent<MeshRenderer>().sharedMaterial) { name = "VAE_BloodFilm", color = new Color(0.34f, 0f, 0.006f, 0.55f) };
        // Takes its colors from the mesh, or from each drop.
        internal static Material Veins => veins != null ? veins : veins = new Material(Shader.Find("Sprites/Default")) { name = "VAE_BloodVeins" };

        internal static Material Sparks => PrefabManager.Instance.GetPrefab("fx_redlightning_burst").transform.Find("Sparks").GetComponent<ParticleSystemRenderer>().sharedMaterial;

        internal static void Drop(Vector3 at, Vector3 speed, float size, float life) {
            if (drops == null) { drops = Emitter("vfx_BloodHit", "blood_drops", 1.4f); }
            drops.Emit(new ParticleSystem.EmitParams { position = at, velocity = speed, startSize = size, startLifetime = life, startColor = new Color(0.5f, 0.008f, 0.012f, 0.65f), rotation3D = Random.insideUnitSphere * 180f }, 1);
        }

        internal static void Mote(Vector3 at, Vector3 speed, float size, float life, Color color) {
            if (motes == null) { motes = Emitter("fx_redlightning_burst", "Sparks", 0f); }
            motes.Emit(new ParticleSystem.EmitParams { position = at, velocity = speed, startSize = size, startLifetime = life, startColor = color }, 1);
        }

        internal static void Splash(Vector3 at, int count, float speed, float size = 0.06f) {
            for (int i = 0; i < count; i++) { Drop(at, (Random.insideUnitSphere + Vector3.up * 0.5f) * speed * Random.Range(0.4f, 1f), size * Random.Range(0.5f, 1.3f), Random.Range(0.5f, 1.1f)); }
        }

        internal static void Glitter(Vector3 at, int count, float speed, Color color, float spread = 0.2f, float size = 0.05f) {
            for (int i = 0; i < count; i++) { Mote(at + Random.insideUnitSphere * spread, (Random.insideUnitSphere + Vector3.up) * speed * Random.Range(0.4f, 1f), size * Random.Range(0.6f, 1.2f), Random.Range(0.6f, 1.5f), color); }
        }

        // One for the whole world, told where to put each particle.
        private static ParticleSystem Emitter(string prefab, string child, float weight) {
            ParticleSystemRenderer like = PrefabManager.Instance.GetPrefab(prefab).transform.Find(child).GetComponent<ParticleSystemRenderer>();
            ParticleSystem made = new GameObject("VAE_" + child).AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = made.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 2000;
            main.gravityModifier = weight;
            main.startRotation3D = weight > 0f;
            ParticleSystem.EmissionModule emission = made.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = made.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule shrink = made.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.8f), new Keyframe(1f, 0f)));
            ParticleSystemRenderer drawn = made.GetComponent<ParticleSystemRenderer>();
            // The game draws its sparks out into bars.
            drawn.renderMode = weight > 0f ? like.renderMode : ParticleSystemRenderMode.Billboard;
            drawn.mesh = like.mesh;
            drawn.sharedMaterial = weight > 0f ? Veins : like.sharedMaterial;
            return made;
        }
    }

    // A mesh of round tubes, made anew each frame.
    internal sealed class Tubes {
        internal readonly Mesh Mesh = new Mesh { name = "VAE_blood" };
        private readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> corners = new List<int>();

        internal static Tubes On(GameObject what, Material[] materials) {
            Tubes tubes = new Tubes();
            tubes.Mesh.MarkDynamic();
            what.AddComponent<MeshFilter>().sharedMesh = tubes.Mesh;
            MeshRenderer renderer = what.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tubes;
        }

        internal void Add(IReadOnlyList<Vector3> path, Func<float, float> width, int sides = 6, bool closed = false) {
            int first = vertices.Count, count = path.Count;
            float along = 0f;
            Vector3 side = Vector3.zero;
            for (int i = 0; i < count; i++) {
                Vector3 ahead = closed ? path[(i + 1) % count] - path[(i - 1 + count) % count] : path[Mathf.Min(i + 1, count - 1)] - path[Mathf.Max(i - 1, 0)];
                ahead = ahead.sqrMagnitude < 1e-10f ? Vector3.forward : ahead.normalized;
                // Carried on from the last ring, so that the tube does not twist.
                side = Vector3.ProjectOnPlane(side == Vector3.zero ? Mathf.Abs(ahead.y) > 0.9f ? Vector3.right : Vector3.Cross(ahead, Vector3.up) : side, ahead).normalized;
                Vector3 up = Vector3.Cross(side, ahead);
                if (i > 0) { along += Vector3.Distance(path[i], path[i - 1]); }
                float wide = width(count < 2 ? 0f : i / (count - 1f));
                for (int k = 0; k <= sides; k++) {
                    float turn = k * Mathf.PI * 2f / sides;
                    Vector3 way = side * Mathf.Cos(turn) + up * Mathf.Sin(turn);
                    vertices.Add(path[i] + way * wide);
                    normals.Add(way);
                    uvs.Add(new Vector2(k / (float)sides, along * 2.5f));
                }
            }
            int rings = closed ? count : count - 1, step = sides + 1;
            for (int i = 0; i < rings; i++) {
                int here = first + i * step, next = first + (i + 1) % count * step;
                for (int k = 0; k < sides; k++) {
                    corners.Add(here + k);
                    corners.Add(next + k);
                    corners.Add(here + k + 1);
                    corners.Add(here + k + 1);
                    corners.Add(next + k);
                    corners.Add(next + k + 1);
                }
            }
        }

        internal void Draw() {
            Mesh.Clear();
            Mesh.SetVertices(vertices);
            Mesh.SetNormals(normals);
            Mesh.SetUVs(0, uvs);
            Mesh.SetTriangles(corners, 0);
            Mesh.RecalculateTangents();
            vertices.Clear();
            normals.Clear();
            uvs.Clear();
            corners.Clear();
        }
    }

    // A gush of liquid that runs along a path, its head thicker than its tail, or one that keeps running.
    internal sealed class BloodStream : MonoBehaviour {
        private const int Rings = 26;
        // Where it runs, from 0 to 1. The ends may move.
        private Func<float, Vector3> path;
        private Action arrived;
        private Flow flow;
        private float width, length, seconds, began;
        private bool lasting;
        // One that lasts goes with whoever it runs from.
        private Character source;
        private Tubes tubes;
        private readonly List<float> beats = new List<float>();
        private readonly Vector3[] points = new Vector3[Rings];

        internal static BloodStream Along(Func<float, Vector3> path, Flow flow, float width, float seconds, float delay = 0f, float length = 0.55f, Action arrived = null) {
            BloodStream made = new GameObject("VAE_stream").AddComponent<BloodStream>();
            (made.path, made.flow, made.width, made.seconds, made.length, made.arrived) = (path, flow, width, seconds, length, arrived);
            made.began = Time.time + delay;
            made.tubes = Tubes.On(made.gameObject, Blood.Liquid(flow));
            return made;
        }

        internal static BloodStream Lasting(Character source, Func<float, Vector3> path, Flow flow, float width) {
            BloodStream made = Along(path, flow, width, 0.35f);
            (made.lasting, made.source) = (true, source);
            return made;
        }

        // From one place to another in a bow, winding as it goes.
        internal static Func<float, Vector3> Bow(Func<Vector3> from, Func<Vector3> to, float rise, float sway) {
            float seed = Random.value * 6.28f;
            return s => {
                Vector3 a = from(), b = to(), way = b - a, side = Vector3.Cross(way, Vector3.up).normalized;
                float loose = Mathf.Sin(Mathf.PI * s), turn = s * 7f + seed + Time.time * 2.5f;
                return a + way * s + Vector3.up * rise * 4f * s * (1f - s) + (side * Mathf.Sin(turn) + Vector3.up * Mathf.Cos(turn * 0.8f)) * sway * loose;
            };
        }

        // A thicker gush sent down one that keeps running.
        internal void Beat() => beats.Add(Time.time);

        private void LateUpdate() {
            if (lasting && source == null) { Destroy(gameObject); return; }
            float age = (Time.time - began) / seconds;
            if (age < 0f) { return; }
            float head = lasting ? Mathf.Min(age, 1f) : age * (1f + length), from = lasting ? 0f : Mathf.Max(0f, head - length), to = Mathf.Min(1f, head);
            if (arrived != null && head >= 1f) {
                arrived();
                arrived = null;
            }
            if (from >= 1f) { Destroy(gameObject); return; }
            for (int i = 0; i < Rings; i++) { points[i] = path(Mathf.Lerp(from, to, i / (Rings - 1f))); }
            beats.RemoveAll(beat => Time.time - beat > 0.6f);
            tubes.Add(points, x => {
                // Closed at both ends.
                if (x <= 0f || x >= 1f) { return 0f; }
                float s = Mathf.Lerp(from, to, x);
                if (lasting) {
                    float wide = 0.75f + 0.25f * Mathf.Sin(s * 26f - Time.time * 9f);
                    foreach (float beat in beats) { wide += 2.6f * Mathf.Exp(-Mathf.Pow((s - (Time.time - beat) / 0.35f) * 9f, 2f)); }
                    return width * wide;
                }
                // Round in front, drawn out behind.
                float behind = Mathf.Clamp01((head - s) / length);
                return width * Mathf.Sqrt(Mathf.Clamp01(behind * 9f)) * Mathf.Pow(1f - behind, 0.8f) * (0.85f + 0.15f * Mathf.Sin(s * 40f - Time.time * 14f));
            });
            tubes.Draw();
            if (lasting == false && Random.value < Time.deltaTime * 30f) {
                Vector3 at = points[Random.Range(Rings / 2, Rings)];
                if (flow == Flow.Blood) { Blood.Drop(at, Random.insideUnitSphere * 0.6f, 0.035f, 0.6f); } else { Blood.Mote(at, Random.insideUnitSphere * 0.7f, 0.05f, 0.5f, Blood.Bright(flow)); }
            }
        }

        private void OnDestroy() => Destroy(tubes.Mesh);
    }

    // A wall of blood that runs over the ground, out from the middle or in to it.
    internal sealed class BloodWave : MonoBehaviour {
        private const int Around = 72, Felt = 18;
        private float start, end, seconds, height, began, seed;
        private Flow flow;
        private Mesh mesh;
        private readonly Vector3[] vertices = new Vector3[(Around + 1) * 5];
        // How high the floor is every meter out from the middle, one row a direction.
        private float[,] floors;

        internal static void Run(Vector3 middle, float start, float end, float seconds, float height, Flow flow = Flow.Blood) {
            BloodWave made = new GameObject("VAE_wave").AddComponent<BloodWave>();
            made.transform.position = middle;
            made.flow = flow;
            (made.start, made.end, made.seconds, made.height, made.began, made.seed) = (start, end, seconds, height, Time.time, Random.value * 100f);
        }

        private void Start() {
            mesh = new Mesh { name = "VAE_wave" };
            mesh.MarkDynamic();
            List<int> corners = new List<int>();
            for (int i = 0; i < Around; i++) {
                for (int k = 0; k < 4; k++) {
                    int here = i * 5 + k, next = here + 5;
                    // Seen from inside as well.
                    corners.AddRange(new[] { here, here + 1, next, here + 1, next + 1, next });
                }
            }
            mesh.vertices = vertices;
            mesh.uv = Enumerable.Range(0, vertices.Length).Select(i => new Vector2(i / 5 * 14f / Around, i % 5 * 0.35f)).ToArray();
            mesh.triangles = corners.ToArray();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = Blood.Liquid(flow);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Feel();
            LateUpdate();
        }

        // Meter by meter, each from the height of the last, so that a hill does not swallow it and a low roof is not taken for the floor.
        private void Feel() {
            int far = Mathf.CeilToInt(Mathf.Max(start, end)) + 1;
            floors = new float[Felt, far + 1];
            for (int i = 0; i < Felt; i++) {
                for (int meter = 0; meter <= far; meter++) {
                    float last = meter == 0 ? 0f : floors[i, meter - 1];
                    Vector3 over = transform.position + Way(i / (float)Felt) * meter + Vector3.up * (last + 1.5f);
                    floors[i, meter] = Physics.Raycast(over, Vector3.down, out RaycastHit hit, 4f, Combat.Targeting.Solid) ? hit.point.y - transform.position.y : last;
                }
            }
        }

        private float Floor(int direction, float radius) => Mathf.Lerp(floors[direction % Felt, (int)radius], floors[direction % Felt, (int)radius + 1], radius % 1f);

        private void LateUpdate() {
            float age = (Time.time - began) / seconds;
            if (age >= 1f) { Destroy(gameObject); return; }
            bool outward = end > start;
            float radius = Mathf.Lerp(start, end, outward ? 1f - Mathf.Pow(1f - age, 1.8f) : Mathf.Pow(age, 1.4f));
            float tall = height * Mathf.Sin(Mathf.PI * Mathf.Pow(age, outward ? 0.5f : 1.4f)), lean = outward ? 0.35f : -0.35f, wide = 0.25f + tall * 0.6f;
            for (int i = 0; i <= Around; i++) {
                float turn = i % Around / (float)Around, felt = turn * Felt;
                Vector3 way = Way(turn);
                // Peaks as in the crown of a splash.
                float rough = Mathf.PerlinNoise(seed + 20f + Mathf.Cos(turn * 6.283f) * 5f, seed + 20f + Mathf.Sin(turn * 6.283f) * 5f + age * 2f), peak = Mathf.Abs(Mathf.Sin(turn * Mathf.PI * 18f));
                float high = tall * (0.35f + 0.75f * rough + 0.45f * peak * peak * peak), out0 = radius * (1f + 0.07f * (rough - 0.5f)), y = Mathf.Lerp(Floor((int)felt, radius), Floor((int)felt + 1, radius), felt % 1f);
                Set(i, 0, way, out0 + wide * 0.6f, y - 0.03f);
                Set(i, 1, way, out0 + wide * 0.2f + lean * high * 0.4f, y + high * 0.5f);
                Set(i, 2, way, out0 + lean * high, y + high);
                Set(i, 3, way, out0 - wide * 0.2f + lean * high * 0.4f, y + high * 0.45f);
                Set(i, 4, way, out0 - wide * 0.9f, y - 0.03f);
                if (i < Around && Random.value < Time.deltaTime * 5f) {
                    if (flow == Flow.Blood) { Blood.Drop(transform.position + way * out0 + Vector3.up * (y + high), way * (outward ? 4f : -4f) + Vector3.up * Random.Range(1f, 3f), Random.Range(0.04f, 0.1f), 0.9f); } else { Blood.Mote(transform.position + way * out0 + Vector3.up * (y + high), Vector3.up * Random.Range(0.4f, 1.6f), 0.05f, 0.8f, Blood.Bright(flow)); }
                }
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }

        private static Vector3 Way(float turn) => new Vector3(Mathf.Cos(turn * 6.283185f), 0f, Mathf.Sin(turn * 6.283185f));
        private void Set(int i, int k, Vector3 way, float radius, float y) => vertices[i * 5 + k] = way * Mathf.Max(0.02f, radius) + Vector3.up * y;

        private void OnDestroy() => Destroy(mesh);
    }

    // Two bands of blood that turn about a bound creature: with thorns that point at it if it is an enemy, plaited if a friend.
    internal sealed class BloodBond : MonoBehaviour {
        private Character by, bound;
        private bool friend;
        private Tubes tubes;
        private readonly Vector3[] ring = new Vector3[40];

        internal static BloodBond Around(Character by, Character bound, bool friend) {
            BloodBond made = new GameObject("VAE_bound").AddComponent<BloodBond>();
            (made.by, made.bound, made.friend) = (by, bound, friend);
            made.tubes = Tubes.On(made.gameObject, Blood.Liquid(Flow.Blood));
            return made;
        }

        private void LateUpdate() {
            if (by == null || bound == null) { Destroy(gameObject); return; }
            transform.position = bound.GetCenterPoint();
            float wide = bound.GetRadius() * 1.25f + 0.15f, thick = Mathf.Clamp(wide * (friend ? 0.03f : 0.045f), 0.018f, 0.06f), beat = 1f + 0.03f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 4f)), 6f);
            for (int band = 0; band < 2; band++) {
                Quaternion tilt = friend ? Quaternion.Euler(0f, Time.time * 40f, 0f) : Quaternion.Euler(band == 0 ? 24f : -24f, Time.time * (band == 0 ? 35f : -35f), 0f);
                for (int i = 0; i < ring.Length; i++) {
                    float turn = i * Mathf.PI * 2f / ring.Length, plait = friend ? turn * 5f + band * Mathf.PI : 0f, bulge = wide * beat * (1f + (friend ? 0.06f * Mathf.Cos(plait) : 0f));
                    ring[i] = tilt * new Vector3(Mathf.Cos(turn) * bulge, friend ? wide * 0.08f * Mathf.Sin(plait) : 0f, Mathf.Sin(turn) * bulge);
                }
                tubes.Add(ring, x => thick * (0.9f + 0.2f * Mathf.Sin(x * 40f + Time.time * 4f)), 6, closed: true);
                if (friend) { continue; }
                for (int i = band; i < ring.Length; i += 5) { tubes.Add(new[] { ring[i] * 1.03f, ring[i] * 0.9f + Vector3.up * 0.01f, ring[i] * 0.72f }, x => thick * 1.15f * (1f - x), 5); }
            }
            tubes.Draw();
        }

        private void OnDestroy() => Destroy(tubes.Mesh);
    }

    // The shield a ward holds up in anyone's hand: a small round one with thorns, or one as tall as a man, held by ribs.
    internal sealed class BloodShield : MonoBehaviour {
        private const int Around = 48, Rings = 12, Rows = Rings + 1;
        internal bool Tower;
        private Character bearer;
        private RelicAssembler relic;
        private GameObject shield;
        private Tubes tubes;
        private Mesh film, back, veins;
        private float open;
        private readonly Vector3[] vertices = new Vector3[Rows * Around], rim = new Vector3[Around];
        private readonly Color[] colors = new Color[Rows * Around];
        private readonly List<(Vector3 At, float When, float Hard)> blows = new List<(Vector3, float, float)>();

        internal bool Shown => shield != null && shield.activeSelf;

        private void Start() {
            bearer = GetComponentInParent<Character>();
            if (bearer == null) { enabled = false; return; }
            relic = GetComponent<RelicAssembler>();
            shield = new GameObject("VAE_shield");
            tubes = Tubes.On(shield, Blood.Liquid(Flow.Blood));
            film = Layer("film", Blood.Film);
            back = Layer("back", Blood.Film);
            veins = Layer("veins", Blood.Veins);
            shield.SetActive(false);
        }

        private Mesh Layer(string name, Material material) {
            GameObject layer = new GameObject(name);
            layer.transform.SetParent(shield.transform, false);
            Mesh mesh = new Mesh { name = "VAE_" + name, vertices = vertices };
            mesh.MarkDynamic();
            mesh.uv = Enumerable.Range(0, vertices.Length).Select(i => new Vector2(0.5f, 0.5f) + new Vector2(Mathf.Cos(i % Around * 6.283f / Around), Mathf.Sin(i % Around * 6.283f / Around)) * (i / Around * 0.5f / Rings)).ToArray();
            List<int> corners = new List<int>();
            for (int ring = 0; ring < Rings; ring++) {
                for (int i = 0; i < Around; i++) {
                    int a = ring * Around + i, b = ring * Around + (i + 1) % Around, c = a + Around, d = b + Around;
                    // A mesh for either side, as one that has both has no normals. The veins are drawn from both as they are.
                    corners.AddRange(name == "back" ? new[] { a, c, b, b, c, d } : new[] { a, b, c, b, d, c });
                }
            }
            mesh.triangles = corners.ToArray();
            layer.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return mesh;
        }

        // at: in the world.
        internal void Struck(Vector3 at, bool parried) {
            if (shield == null) { return; }
            blows.Add((shield.transform.InverseTransformPoint(at), Time.time, parried ? 2.2f : 1f));
        }

        private Vector3 Edge(float turn) {
            float x = Mathf.Cos(turn), y = Mathf.Sin(turn);
            return Tower ? new Vector3(0.52f * Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.55f), 0.92f * Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), y > 0f ? 0.75f : 0.6f), 0f) : new Vector3(0.46f * x, 0.46f * y, 0f);
        }

        // Bent back at its edges, never still, and rippling where it was struck.
        private Vector3 Shaped(Vector3 flat) {
            float z = 0.10f - (Tower ? flat.x * flat.x * 0.75f + flat.y * flat.y * 0.10f : (flat.x * flat.x + flat.y * flat.y) * 0.9f);
            z += (Mathf.PerlinNoise(flat.x * 4f + 7f, flat.y * 4f - Time.time * 0.9f + 50f) - 0.5f) * 0.05f;
            foreach ((Vector3 at, float when, float hard) in blows) {
                float age = Time.time - when, far = Vector2.Distance(at, flat);
                z += 0.07f * hard * Mathf.Exp(-age * 5f - far * 2.5f) * Mathf.Sin(far * 22f - age * 26f);
            }
            // The tall one rises out of the ground, the small one opens from its middle.
            return Tower ? new Vector3(flat.x * Mathf.Lerp(0.55f, 1f, open), Mathf.Lerp(-0.92f, flat.y, open), z) : new Vector3(flat.x * open, flat.y * open - (1f - open) * 0.12f, z);
        }

        private void LateUpdate() {
            if (bearer == null) { return; }
            bool up = bearer.IsBlocking();
            if (up && open <= 0f) { Raise(); }
            if (up == false && open >= 1f) { Fall(); }
            open = Mathf.MoveTowards(open, up ? 1f : 0f, Time.deltaTime / (up ? 0.14f : 0.22f));
            if (shield.activeSelf != open > 0f) { shield.SetActive(open > 0f); }
            if (open <= 0f) { return; }
            blows.RemoveAll(blow => Time.time - blow.When > 1f);
            Transform body = bearer.transform;
            shield.transform.SetPositionAndRotation(body.position + body.up * (Tower ? 0.98f : 1.15f) + body.forward * (Tower ? 0.75f : 0.68f), body.rotation);

            for (int i = 0; i < Around; i++) {
                Vector3 edge = Edge(i * 6.283185f / Around);
                for (int ring = 0; ring < Rows; ring++) {
                    float share = ring / (float)Rings;
                    Vector3 flat = edge * share;
                    vertices[ring * Around + i] = Shaped(flat);
                    // Veins that creep down, thicker and darker to the edge.
                    float vein = 1f - Mathf.Abs(Mathf.PerlinNoise(flat.x * 7f + 30f, flat.y * 5f + Time.time * 0.55f + 30f) - 0.5f) * 7f, flash = 0f;
                    foreach ((Vector3 at, float when, float hard) in blows) { flash += hard * Mathf.Exp(-(Time.time - when) * 6f - Vector2.Distance(at, flat) * 3f); }
                    float thick = 0.22f + 0.4f * Mathf.Pow(share, 4f) + 0.32f * Mathf.Clamp01(vein);
                    colors[ring * Around + i] = new Color(0.20f + 0.34f * Mathf.Clamp01(vein) + flash * 0.8f, 0.005f + flash * 0.25f, 0.012f + flash * 0.2f, Mathf.Clamp01(thick + flash * 0.4f));
                }
                rim[i] = vertices[Rings * Around + i];
            }
            film.vertices = back.vertices = veins.vertices = vertices;
            film.RecalculateNormals();
            back.RecalculateNormals();
            film.RecalculateBounds();
            back.bounds = veins.bounds = film.bounds;
            veins.colors = colors;

            float beat = 1f + 0.12f * Mathf.Sin(Time.time * 7f), girth = Tower ? 0.030f : 0.022f;
            tubes.Add(rim, x => girth * beat * (0.75f + 0.7f * Mathf.PerlinNoise(x * 24f, Time.time * 1.3f)), 7, closed: true);
            if (Tower) { AddRibs(); } else { AddThorns(); }
            tubes.Draw();
            if (Random.value < Time.deltaTime * (Tower ? 14f : 8f)) {
                Vector3 low = rim[Mathf.RoundToInt(Around * Random.Range(0.55f, 0.95f)) % Around];
                Blood.Drop(shield.transform.TransformPoint(low), Vector3.down * 0.2f, 0.045f, 0.8f);
            }
        }

        private void AddThorns() {
            for (int i = 0; i < 12; i++) {
                Vector3 foot = rim[i * Around / 12], way = new Vector3(foot.x, foot.y, 0f).normalized, across = new Vector3(-way.y, way.x, 0f);
                float reach = 0.13f * open * (i % 2 == 0 ? 1f : 0.7f);
                tubes.Add(new[] { foot - way * 0.01f, foot + way * reach * 0.5f + across * reach * 0.12f + Vector3.forward * reach * 0.1f, foot + way * reach + across * reach * 0.5f + Vector3.forward * reach * 0.25f }, x => 0.024f * (1f - x), 5);
            }
        }

        private void AddRibs() {
            for (int i = 0; i < 8; i++) {
                float y = 0.52f - i / 2 * 0.32f, side = i % 2 == 0 ? 1f : -1f;
                Vector3[] rib = Enumerable.Range(0, 9).Select(k => {
                    float x = k / 8f;
                    return Shaped(new Vector3(side * Mathf.Lerp(0.50f, 0.09f, x), y - 0.16f * x * x, 0f)) + Vector3.forward * (0.02f + 0.05f * Mathf.Sin(x * 3f));
                }).ToArray();
                tubes.Add(rib, x => 0.03f * open * Mathf.Pow(1f - x, 0.6f), 6);
            }
            foreach (float x in new[] { -0.36f, -0.18f, 0f, 0.18f, 0.36f }) {
                Vector3 foot = Shaped(new Vector3(x, 0.92f - x * x * 0.55f, 0f));
                tubes.Add(new[] { foot - Vector3.up * 0.03f, foot + new Vector3(x * 0.12f, (x == 0f ? 0.19f : 0.13f) * open, 0.02f) }, t => 0.034f * (1f - t), 5);
            }
        }

        private Vector3 Source => relic != null ? relic.Heart.position : bearer.GetCenterPoint();

        private void Raise() {
            for (int i = 0; i < 3; i++) {
                float turn = i * 2.1f + 0.5f;
                Vector3 to = shield.transform.position;
                BloodStream.Along(BloodStream.Bow(() => Source, () => shield == null ? to : shield.transform.TransformPoint(Edge(turn) * 0.8f), 0.1f, 0.12f), Flow.Blood, 0.035f, 0.18f);
            }
            RelicEffects.Sound("sfx_weapons_blood_enable", Source);
        }

        // It runs down.
        private void Fall() {
            for (int i = 0; i < (Tower ? 46 : 24); i++) { Blood.Drop(shield.transform.TransformPoint(vertices[Random.Range(0, vertices.Length)]), Vector3.down * Random.Range(0f, 1.2f), Random.Range(0.03f, 0.08f), Random.Range(0.4f, 0.9f)); }
        }

        private void OnDestroy() {
            if (shield == null) { return; }
            Destroy(film);
            Destroy(back);
            Destroy(veins);
            Destroy(tubes.Mesh);
            Destroy(shield);
        }
    }
}
