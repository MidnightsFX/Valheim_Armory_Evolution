using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;

namespace ValheimArmoryEvolution.modules.Visuals {

    // What a spell shows that the game has nothing for.
    internal abstract class WandEffect : MonoBehaviour {
        [SerializeField] internal Element Element;
        [SerializeField] internal Color Color;
        [SerializeField] internal float Seconds;
        protected float Age { get; private set; }
        private static Material bright;
        internal static Material Bright => bright != null ? bright : bright = new Material(Shader.Find("Sprites/Default")) { name = "VAE_wand" };
        private readonly List<Tubes> tubes = new List<Tubes>();

        protected LineRenderer Line(float width, Color color, int points) => Line(transform, width, color, points);

        internal static LineRenderer Line(Transform parent, float width, Color color, int points) {
            LineRenderer line = new GameObject("line").AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.useWorldSpace = true;
            line.sharedMaterial = Bright;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.numCapVertices = 2;
            line.startColor = line.endColor = color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        // Of the element as a liquid, laid out in the world.
        protected Tubes Liquid() {
            GameObject held = new GameObject("liquid");
            held.transform.SetParent(transform, false);
            held.transform.rotation = Quaternion.identity;
            held.transform.position = Vector3.zero;
            Tubes made = Tubes.On(held, Blood.Liquid(Blood.Of(Element)));
            tubes.Add(made);
            return made;
        }

        protected Light Lamp(float range) {
            Light lamp = new GameObject("light").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            (lamp.color, lamp.range, lamp.intensity) = (Color, range, 2.5f);
            return lamp;
        }

        // Whoever stands where it was made: only the place is sent along.
        protected Player Caster() => Player.GetAllPlayers().Where(one => Vector3.Distance(one.transform.position, transform.position) < 4f).OrderBy(one => Vector3.Distance(one.transform.position, transform.position)).FirstOrDefault();

        protected Color Pale => Color.Lerp(Color, Color.white, 0.7f);
        protected static Color Faded(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        internal static string Impact(Element element) => element switch {
            Element.Fire => "sfx_imp_fireball_explode", Element.Spirit => "sfx_ghosts_melee_attack_impact", Element.Lightning => "sfx_weapons_lightning_impact", Element.Poison => "sfx_oozebomb_explode", _ => "sfx_ice_hit",
        };

        protected virtual void Update() => Age += Time.deltaTime;

        protected virtual void OnDestroy() { foreach (Tubes one in tubes) { Destroy(one.Mesh); } }

        // Drawn anew each frame, so it is not made anew as well.
        private static readonly Vector3[] fang = new Vector3[8];

        // A tooth or thorn from its root to its point, bent toward a third place.
        internal static void Fang(Tubes tubes, Vector3 root, Vector3 point, Vector3 bend, float width) {
            for (int i = 0; i < fang.Length; i++) {
                float s = i / (fang.Length - 1f);
                fang[i] = Vector3.Lerp(root, point, s) + bend * 4f * s * (1f - s);
            }
            tubes.Add(fang, s => s <= 0f ? 0f : width * Mathf.Pow(1f - s, 0.75f), 7);
        }
    }

    // A whip of the element that cracks from one side to the other, jointed like a scorpion's tail and with its sting at the end.
    internal sealed class Lash : WandEffect {
        private const int Points = 44, Joints = 11;
        private const float Sweep = 0.24f;
        [SerializeField] internal float Range, Angle;
        private Tubes tail;
        private Light lamp;
        private Player caster;
        private readonly Vector3[] path = new Vector3[Points];

        private void Start() {
            caster = Caster();
            tail = Liquid();
            lamp = Lamp(6f);
            Draw();
        }

        protected override void Update() {
            base.Update();
            Draw();
        }

        private void Draw() {
            // A wide one would else fold over on itself.
            float trail = 48f / Angle;
            float swept = Age / Sweep, left = Mathf.Clamp01(1f - (Age - Sweep) / 0.24f);
            Vector3 hand = caster != null ? WandAssembler.TipOf(caster) : transform.position + Vector3.up * 1.1f;
            for (int i = 0; i < Points; i++) {
                float along = i / (Points - 1f);
                float turned = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((swept - along * trail) / (1f - trail * 0.5f)));
                Vector3 way = Quaternion.Euler(0f, Mathf.Lerp(Angle / 2f, -Angle / 2f, turned), 0f) * Vector3.forward;
                Vector3 at = way * Range * along * Mathf.Clamp01(0.35f + swept) + Vector3.up * (1.1f + Mathf.Sin(along * 7f - Age * 22f) * 0.16f * along);
                path[i] = Vector3.Lerp(hand, transform.position + transform.rotation * at, Mathf.Clamp01(along * 5f));
                if (left > 0.4f && Random.value < Time.deltaTime * 3f) { Blood.Mote(path[i], Random.insideUnitSphere, 0.05f, 0.5f, Color); }
            }
            lamp.transform.position = path[Points * 2 / 3];
            lamp.intensity = 2f * left;
            if (left > 0f) {
                float girth = 0.10f * Mathf.Sqrt(left);
                tail.Add(path, s => s >= 1f ? 0f : girth * (1.25f - 0.75f * s) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(s * Joints * Mathf.PI))), 8);
                Vector3 end = path[Points - 1], ahead = (end - path[Points - 4]).normalized, side = Vector3.Cross(ahead, Vector3.up);
                Fang(tail, end - ahead * 0.1f, end + ahead * 0.35f - side * 0.3f, ahead * 0.12f, 0.11f * Mathf.Sqrt(left));
            }
            tail.Draw();
        }
    }

    // A jagged arc between two places, which jumps about while it lasts. A pair of them bow out and close on the end as pincers do.
    internal sealed class ForkBolt : WandEffect {
        internal static readonly int End = "VAE_end".GetStableHashCode();
        private const float Step = 0.35f, Again = 0.05f;
        private readonly List<LineRenderer> arcs = new List<LineRenderer>();
        // Pincers is how far to each side they bow. Branches fork off on the way.
        [SerializeField] internal float Thick = 1f, Pincers;
        [SerializeField] internal int Branches;
        private Vector3 end;
        private float next;
        private int points;
        private Light lamp;

        private int Mains => Pincers > 0f ? 2 : 1;

        private void Start() {
            end = GetComponent<ZNetView>().GetZDO()?.GetVec3(End, transform.position + transform.forward) ?? transform.position + transform.forward;
            points = Mathf.Max(5, Mathf.CeilToInt(Vector3.Distance(transform.position, end) / Step));
            for (int i = 0; i < Mains; i++) {
                arcs.Add(Line(0.3f * Thick, Faded(Color, 0.4f), points));
                arcs.Add(Line(0.09f * Thick, Pale, points));
            }
            for (int i = 0; i < Branches; i++) { arcs.Add(Line(0.07f * Thick, i % 2 == 0 ? Pale : Color, 5)); }
            lamp = Lamp(8f);
            lamp.transform.position = end;
            for (int i = 0; i < 14; i++) { Blood.Mote(end, Random.insideUnitSphere * 4f, 0.05f, 0.45f, Color); }
            Jump();
        }

        protected override void Update() {
            base.Update();
            if (Age >= next) { Jump(); next = Age + Again; }
            float left = Mathf.Clamp01(1f - (Age - Seconds * 0.4f) / (Seconds * 0.6f));
            for (int i = 0; i < arcs.Count; i++) { arcs[i].widthMultiplier = (i >= Mains * 2 ? 0.07f : i % 2 == 0 ? 0.3f : 0.09f) * Thick * left; }
            lamp.intensity = 3f * Mathf.Min(Thick, 1f) * left;
        }

        private void Jump() {
            Vector3 way = end - transform.position, side = Vector3.Cross(way, Vector3.up).normalized;
            for (int k = 0; k < Mains; k++) {
                for (int i = 0; i < points; i++) {
                    float along = i / (points - 1f), loose = Mathf.Sqrt(Mathf.Sin(Mathf.PI * along));
                    Vector3 at = transform.position + way * along + Vector3.ProjectOnPlane(Random.insideUnitSphere, way) * 0.24f * loose + side * (k * 2 - 1) * Pincers * Mathf.Sin(Mathf.PI * Mathf.Pow(along, 1.6f));
                    arcs[k * 2].SetPosition(i, at);
                    arcs[k * 2 + 1].SetPosition(i, at);
                }
            }
            for (int k = Mains * 2; k < arcs.Count; k++) {
                Vector3 at = arcs[1].GetPosition(Random.Range(points / 5, points - 1)), off = (way.normalized * 0.7f + Vector3.ProjectOnPlane(Random.onUnitSphere, way)).normalized * Mathf.Min(Thick * 0.3f, 0.5f);
                for (int i = 0; i < 5; i++) { arcs[k].SetPosition(i, at + off * i + Random.insideUnitSphere * 0.12f * (i > 0 ? 1f : 0f)); }
            }
        }
    }

    // Where a fang strikes: two rings of teeth that snap shut.
    internal sealed class FangBite : WandEffect {
        [SerializeField] internal float Radius = 0.4f;
        private Tubes teeth;
        private Light lamp;

        private void Start() {
            teeth = Liquid();
            lamp = Lamp(Radius * 6f);
            RelicEffects.Sound(Impact(Element), transform.position);
            Draw();
        }

        protected override void Update() {
            base.Update();
            Draw();
        }

        private void Draw() {
            bool was = Age - Time.deltaTime < 0.1f;
            float open = 1f - Mathf.SmoothStep(0f, 1f, Age / 0.1f), left = Mathf.Clamp01((Seconds - Age) / 0.18f);
            if (was && Age >= 0.1f) { for (int i = 0; i < 18; i++) { Blood.Mote(transform.position, Random.onUnitSphere * Radius * Random.Range(3f, 8f), 0.05f, 0.4f, Color); } }
            if (left > 0f) {
                for (int i = 0; i < 12; i++) {
                    float turn = i * 0.5236f, up = i % 2 == 0 ? 1f : -1f;
                    Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), root = transform.position + way * Radius * (0.75f + 0.45f * open) + Vector3.up * up * Radius * (0.7f + 0.6f * open);
                    Fang(teeth, root, transform.position + way * Radius * 0.45f * (1f + open) - Vector3.up * up * Radius * (0.45f - 0.9f * open), way * Radius * 0.25f, Radius * 0.12f * left);
                }
            }
            teeth.Draw();
            lamp.intensity = 2.5f * left;
        }
    }

    // Motes that wind in to the tip of a wand while a charged cast is drawn back.
    internal sealed class Gathering : WandEffect {
        private Player caster;
        private Light lamp;

        private void Start() {
            caster = Caster();
            lamp = Lamp(3.5f);
        }

        protected override void Update() {
            base.Update();
            if (caster == null || Age > Seconds) { lamp.intensity = 0f; return; }
            Vector3 tip = WandAssembler.TipOf(caster);
            lamp.transform.position = tip;
            lamp.intensity = 3f * Age / Seconds;
            for (float due = Time.deltaTime * 110f; due > Random.value; due -= 1f) {
                Vector3 off = Random.onUnitSphere * Random.Range(0.3f, 0.7f);
                Blood.Mote(tip + off, -off / 0.28f + Vector3.Cross(off, Vector3.up) * 3f, 0.045f, 0.28f, Color);
            }
        }
    }

    // A pool that lies on the ground, with rings running over it and bubbles that swell and burst.
    internal sealed class LiquidPool : MonoBehaviour {
        private const int Around = 72, Rings = 18;
        [SerializeField] internal Element Element;
        [SerializeField] internal float Radius, Seconds;
        private GameObject drawn;
        private Mesh mesh;
        private Tubes bubbles;
        private float age, seed;
        private Light lamp;
        private readonly Vector3[] vertices = new Vector3[Around * Rings + 1];
        private readonly Color[] swirls = new Color[Around * Rings + 1];
        private readonly Vector3[] bubble = new Vector3[7];
        private Color color, vein;
        private readonly (Vector3 At, float Born, float Size)[] swelling = new (Vector3, float, float)[9];

        private void Start() {
            Vector3 at = Targeting.Floor(transform.position, 0.3f, 12f);
            (color, vein) = (Spells.ColorOf(Element), Blood.Bright(Blood.Of(Element)));
            seed = at.x * 3.1f + at.z * 1.7f;
            drawn = new GameObject("VAE_pool");
            drawn.transform.position = at + Vector3.up * 0.02f;
            mesh = new Mesh { name = "VAE_pool" };
            mesh.MarkDynamic();
            List<int> corners = new List<int>();
            for (int i = 0; i < Around; i++) {
                int next = (i + 1) % Around;
                corners.AddRange(new[] { 0, 1 + next, 1 + i });
                for (int ring = 0; ring < Rings - 1; ring++) {
                    int a = 1 + ring * Around + i, b = 1 + ring * Around + next;
                    corners.AddRange(new[] { a, b, a + Around, b, b + Around, a + Around });
                }
            }
            mesh.vertices = vertices;
            mesh.uv = Enumerable.Range(0, vertices.Length).Select(i => i == 0 ? Vector2.zero : new Vector2(Mathf.Cos((i - 1) % Around * 6.283f / Around), Mathf.Sin((i - 1) % Around * 6.283f / Around)) * ((i - 1) / Around + 1f) / Rings * Radius * 0.7f).ToArray();
            mesh.triangles = corners.ToArray();
            drawn.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = drawn.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = Blood.Pool(Blood.Of(Element));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObject over = new GameObject("bubbles");
            over.transform.SetParent(drawn.transform, false);
            bubbles = Tubes.On(over, Blood.Liquid(Blood.Of(Element)));
            lamp = new GameObject("light").AddComponent<Light>();
            lamp.transform.SetParent(drawn.transform, false);
            lamp.transform.localPosition = Vector3.up * 0.6f;
            (lamp.color, lamp.range) = (color, Radius * 2f);
            for (int i = 0; i < swelling.Length; i++) { swelling[i] = (Spot(), -Random.value * 0.8f, Random.Range(0.1f, 0.24f)); }
            for (int i = 0; i < 26; i++) { Blood.Mote(at + Vector3.up * 0.2f, (Random.insideUnitSphere + Vector3.up) * Radius * 1.6f, 0.06f, 0.5f, color); }
            RelicEffects.Sound(WandEffect.Impact(Element), at);
            LateUpdate();
        }

        private Vector3 Spot() { Vector2 off = Random.insideUnitCircle * Radius * 0.75f; return new Vector3(off.x, 0f, off.y); }

        // Bright veins that drift and fold into each other, and a bright rim.
        private Color Swirl(Vector3 at, float share, float left) {
            float x = at.x * 0.9f + seed, z = at.z * 0.9f - seed;
            float fold = Mathf.PerlinNoise(x * 0.8f + age * 0.35f + 50f, z * 0.8f + 50f) * 2.4f;
            float noise = Mathf.PerlinNoise(x + fold + 90f, z + fold * 0.7f - age * 0.3f + 90f);
            float bright = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(noise * 2f - 1f) * 1.3f), 4f), rim = Mathf.SmoothStep(0f, 1f, (share - 0.86f) / 0.1f);
            Color swirl = Color.Lerp(color, vein, bright);
            swirl.a = Mathf.Max(bright * 0.75f, rim * 0.6f) * left;
            return swirl;
        }

        private void LateUpdate() {
            age += Time.deltaTime;
            float whole = Mathf.Clamp01(age / 0.25f), left = Mathf.Clamp01((Seconds - age) / 0.6f), wide = Radius * Mathf.Sqrt(whole) * Mathf.Sqrt(left);
            vertices[0] = Vector3.up * 0.05f * left;
            swirls[0] = Swirl(Vector3.zero, 0f, left);
            for (int i = 0; i < Around; i++) {
                float turn = i * 6.283185f / Around;
                Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                float edge = wide * (0.82f + 0.36f * Mathf.PerlinNoise(seed + way.x * 1.6f + 9f, seed + way.z * 1.6f + 9f) + 0.03f * Mathf.Sin(turn * 5f + age * 3f));
                for (int ring = 0; ring < Rings; ring++) {
                    float share = (ring + 1f) / Rings;
                    // Round at its rim, as what is thick lies.
                    float high = ring == Rings - 1 ? -0.03f : (0.06f + 0.022f * Mathf.Sin(share * 14f - age * 7f)) * left;
                    Vector3 at = way * edge * share + Vector3.up * high;
                    vertices[1 + ring * Around + i] = at;
                    swirls[1 + ring * Around + i] = Swirl(at, share, left);
                }
            }
            mesh.vertices = vertices;
            mesh.colors = swirls;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            for (int i = 0; i < swelling.Length; i++) {
                (Vector3 at, float born, float size) = swelling[i];
                float grown = (age - born) / 0.8f;
                if (grown >= 1f) {
                    if (left >= 1f) { for (int k = 0; k < 5; k++) { Blood.Mote(drawn.transform.position + at + Vector3.up * size, (Random.insideUnitSphere + Vector3.up * 1.4f) * 1.1f, 0.04f, 0.4f, color); } }
                    swelling[i] = (Spot(), age + Random.value * 0.4f, Random.Range(0.1f, 0.24f) * Mathf.Sqrt(Radius / 2f));
                    continue;
                }
                if (grown <= 0f || left < 1f) { continue; }
                float round = size * Mathf.Sqrt(grown);
                for (int k = 0; k < bubble.Length; k++) { bubble[k] = at + Vector3.up * round * (1f - Mathf.Cos(k / 6f * Mathf.PI / 1.02f)) * 0.85f; }
                bubbles.Add(bubble, s => round * Mathf.Sin(Mathf.PI * Mathf.Clamp(s, 0f, 0.999f)), 9);
            }
            bubbles.Draw();
            lamp.intensity = 1.2f * left;
        }

        private void OnDestroy() {
            if (drawn == null) { return; }
            Destroy(mesh);
            Destroy(bubbles.Mesh);
            Destroy(drawn);
        }
    }

    internal enum Missile { Fang, Glob, Hornet, Soul, Thread }

    // What flies: drawn along the way it moves, which every game sees for itself.
    internal sealed class MissileShape : MonoBehaviour {
        [SerializeField] internal Element Element;
        [SerializeField] internal Missile Kind;
        [SerializeField] internal float Size = 1f;
        private GameObject drawn;
        private Tubes tubes;
        private Mesh wings;
        private Vector3 last, ahead;
        private float age, seed;
        private readonly List<Vector3> trail = new List<Vector3>();
        private readonly Vector3[] glob = new Vector3[14], hornet = new Vector3[19], corners = new Vector3[8];

        private void Start() {
            drawn = new GameObject("VAE_missile");
            tubes = Tubes.On(drawn, Blood.Liquid(Blood.Of(Element)));
            (last, ahead, seed) = (transform.position, transform.forward, Random.value * 10f);
            if (Kind == Missile.Hornet) {
                GameObject beating = new GameObject("wings");
                beating.transform.SetParent(drawn.transform, false);
                wings = new Mesh { name = "VAE_wings", vertices = new Vector3[8] };
                wings.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
                Color color = Color.Lerp(Spells.ColorOf(Element), Color.white, 0.6f);
                wings.colors = Enumerable.Repeat(new Color(color.r, color.g, color.b, 0.55f), 8).ToArray();
                beating.AddComponent<MeshFilter>().sharedMesh = wings;
                beating.AddComponent<MeshRenderer>().sharedMaterial = WandEffect.Bright;
            }
        }

        private void LateUpdate() {
            if (Time.deltaTime <= 0f) { return; }
            age += Time.deltaTime;
            Vector3 at = transform.position, moved = at - last;
            if (moved.sqrMagnitude > 1e-6f) { ahead = Vector3.Slerp(ahead, moved.normalized, 0.6f).normalized; }
            last = at;
            Vector3 side = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, side);
            Color color = Spells.ColorOf(Element);
            switch (Kind) {
                case Missile.Fang:
                    Quaternion spin = Quaternion.AngleAxis(age * 420f + seed * 36f, ahead);
                    for (int i = 0; i < (Size > 1.5f ? 3 : 1); i++) {
                        Vector3 off = spin * Quaternion.AngleAxis(i * 120f, ahead) * up;
                        Vector3 root = at - ahead * 0.34f * Size + off * (Size > 1.5f ? 0.16f * Size : 0.02f);
                        WandEffect.Fang(tubes, root, at + ahead * 0.34f * Size, off * 0.10f * Size, 0.085f * Size);
                    }
                    if (Random.value < Time.deltaTime * 50f) { Blood.Mote(at - ahead * 0.3f * Size, Random.insideUnitSphere * 0.5f, 0.04f, 0.4f, color); }
                    break;
                case Missile.Glob:
                    float r = 0.15f * Size;
                    for (int i = 0; i < glob.Length; i++) { glob[i] = at + ahead * r * (1.1f - i * 0.33f) + (side * Mathf.Sin(age * 11f + i * 0.6f) + up * Mathf.Cos(age * 9f + i * 0.5f)) * r * 0.05f * i; }
                    tubes.Add(glob,
                        s => s >= 1f ? 0f : r * (s < 0.35f ? Mathf.Sin(Mathf.PI * s / 0.7f) : 0.98f * Mathf.Pow((1f - s) / 0.65f, 1.3f)) * (1f + 0.08f * Mathf.Sin(age * 25f + s * 9f)), 10);
                    if (Random.value < Time.deltaTime * 35f) { Blood.Mote(at - ahead * r * 2f, Random.insideUnitSphere * 0.6f + Vector3.down, 0.05f, 0.5f, color); }
                    break;
                case Missile.Hornet:
                    float h = 0.17f * Size;
                    // Its rear hangs, as a wasp's does.
                    for (int i = 0; i < hornet.Length; i++) {
                        float s = i / 18f;
                        hornet[i] = at + ahead * h * (1.2f - s * 3.2f) - up * h * 1.1f * s * s;
                    }
                    tubes.Add(hornet,
                        s => h * (s < 0.22f ? 0.42f * Mathf.Sin(Mathf.PI * s / 0.22f) : s < 0.44f ? 0.52f * Mathf.Sin(Mathf.PI * (s - 0.22f) / 0.22f) : 0.62f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp((s - 0.44f) / 0.56f, 0f, 0.999f), 0.75f)), 0.8f)) + 0.006f * (1f - s), 7);
                    float beat = Mathf.Sin(age * 95f + seed) * 0.8f;
                    for (int w = 0; w < 2; w++) {
                        Vector3 outward = (side * (w * 2 - 1) * Mathf.Cos(beat) + up * (0.35f + Mathf.Sin(beat))).normalized, foot = at + ahead * h * 0.2f + up * h * 0.35f;
                        (corners[w * 4], corners[w * 4 + 1], corners[w * 4 + 2], corners[w * 4 + 3]) = (foot, foot + outward * h * 1.5f + ahead * h * 0.3f, foot + outward * h * 2.2f - ahead * h * 0.9f, foot + outward * h * 0.9f - ahead * h * 1.1f);
                    }
                    wings.vertices = corners;
                    wings.RecalculateBounds();
                    break;
                case Missile.Thread:
                    float ball = 0.17f * Size;
                    Soul(tubes, trail, at, ball * 0.6f, 0.35f);
                    // Wound every way round.
                    for (int i = 0; i < 6; i++) {
                        Quaternion turned = Quaternion.AngleAxis(age * 500f, side) * Quaternion.Euler(i * 53f, i * 97f, 0f);
                        for (int k = 0; k < glob.Length; k++) {
                            float turn = k * Mathf.PI * 2f / glob.Length;
                            glob[k] = at + turned * new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0.25f) * ball;
                        }
                        tubes.Add(glob, _ => ball * 0.2f, 6, closed: true);
                    }
                    if (Random.value < Time.deltaTime * 35f) { Blood.Mote(at, Random.insideUnitSphere * 0.6f, 0.04f, 0.5f, color); }
                    break;
                case Missile.Soul:
                    Soul(tubes, trail, at, 0.11f * Size, 0.4f);
                    if (Random.value < Time.deltaTime * 25f) { Blood.Mote(at, Random.insideUnitSphere * 0.4f, 0.04f, 0.6f, color); }
                    break;
            }
            tubes.Draw();
        }

        private static readonly List<Vector3> soul = new List<Vector3>();

        // A round head that pulls a thin tail along the way it came.
        internal static void Soul(Tubes tubes, List<Vector3> trail, Vector3 at, float size, float seconds) {
            trail.Insert(0, at);
            int keep = Mathf.Max(4, Mathf.CeilToInt(seconds / Mathf.Max(Time.deltaTime, 0.004f)));
            if (trail.Count > keep) { trail.RemoveRange(keep, trail.Count - keep); }
            if (trail.Count < 3) { return; }
            float length = 0f;
            for (int i = 1; i < trail.Count; i++) { length += Vector3.Distance(trail[i], trail[i - 1]); }
            if (length < 0.02f) { return; }
            Vector3 nose = (trail[0] - trail[1]).normalized;
            soul.Clear();
            for (int i = 0; i < 4; i++) { soul.Add(at + nose * size * (1f - i * 0.33f)); }
            for (int i = 1; i < trail.Count; i++) { soul.Add(trail[i]); }
            int count = soul.Count;
            tubes.Add(soul, s => {
                float i = s * (count - 1f);
                return i < 3f ? size * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(1f - i / 3f, 2f))) : size * Mathf.Pow(1f - (i - 3f) / (count - 4f), 1.4f);
            }, 8);
        }

        private void OnDestroy() {
            if (drawn == null) { return; }
            Destroy(tubes.Mesh);
            if (wings != null) { Destroy(wings); }
            Destroy(drawn);
        }
    }
}
