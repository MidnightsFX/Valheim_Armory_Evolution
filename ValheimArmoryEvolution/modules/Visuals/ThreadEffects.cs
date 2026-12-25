using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Where a ball of thread bursts: strands that whip out and up from it.
    internal sealed class ThreadBurst : WandEffect {
        [SerializeField] internal float Radius;
        private Tubes strands;
        private Light lamp;
        private Vector3[] ways;

        private void Start() {
            strands = Liquid();
            lamp = Lamp(Radius * 3f);
            ways = Enumerable.Range(0, 18).Select(_ => { Vector3 way = Random.onUnitSphere; way.y = Mathf.Abs(way.y) * 0.8f; return way * Radius * Random.Range(0.6f, 1f); }).ToArray();
            for (int i = 0; i < 26; i++) { Blood.Mote(transform.position, Random.onUnitSphere * Radius * Random.Range(1f, 3f), 0.06f, 0.5f, Color); }
            RelicEffects.Sound(Impact(Element), transform.position);
            Draw();
        }

        protected override void Update() {
            base.Update();
            Draw();
        }

        private void Draw() {
            float spread = Mathf.Sqrt(Mathf.Clamp01(Age / 0.16f)), left = Mathf.Clamp01((Seconds - Age) / 0.3f);
            if (left > 0f) { foreach (Vector3 way in ways) { Fang(strands, transform.position + way * 0.1f, transform.position + way * spread + Vector3.down * Age * 1.5f, Vector3.up * 0.12f * Radius, 0.05f * left); } }
            strands.Draw();
            lamp.intensity = 3f * left;
        }
    }

    // An orb web that lies along the ground, with strands up to whatever is caught in it.
    internal sealed class WebShape : MonoBehaviour {
        private const int Spokes = 13, Rings = 7, Between = 3, Most = 6;
        private const float Sheen = 0.05f;
        [SerializeField] internal Element Element;
        [SerializeField] internal float Radius, Seconds;
        private GameObject drawn;
        private Tubes web, strands;
        private Mesh sheen;
        private Light lamp;
        private Color color;
        private float age, shown = -1f;
        private Vector3 middle;
        private readonly Vector3[,] knots = new Vector3[Spokes, Rings + 1];
        private readonly Vector3[] spoke = new Vector3[Rings + 1], ring = new Vector3[Spokes * (Between + 1)], strand = new Vector3[7], loop = new Vector3[14];
        private readonly Vector3[] vertices = new Vector3[Spokes * Rings + 1];
        private readonly Color[] tints = new Color[Spokes * Rings + 1];

        private void Start() {
            color = Spells.ColorOf(Element);
            middle = Targeting.Floor(transform.position, 0.3f, 12f) + Vector3.up * 0.1f;
            for (int i = 0; i < Spokes; i++) {
                float turn = (i + Random.Range(-0.22f, 0.22f)) * Mathf.PI * 2f / Spokes, reach = Radius * Random.Range(0.88f, 1.08f);
                for (int k = 0; k <= Rings; k++) {
                    Vector3 at = middle + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * reach * Mathf.Pow(k / (float)Rings, 0.85f);
                    knots[i, k] = k == 0 ? middle : Targeting.Floor(at, 1.2f, 3f) + Vector3.up * (k == Rings ? 0f : 0.07f);
                }
            }
            drawn = new GameObject("VAE_web");
            web = Layer("web");
            strands = Layer("strands");
            sheen = new Mesh { name = "VAE_web" };
            GameObject under = new GameObject("sheen");
            under.transform.SetParent(drawn.transform, false);
            under.AddComponent<MeshFilter>().sharedMesh = sheen;
            under.AddComponent<MeshRenderer>().sharedMaterial = WandEffect.Bright;
            lamp = new GameObject("light").AddComponent<Light>();
            lamp.transform.SetParent(drawn.transform, false);
            lamp.transform.position = middle + Vector3.up * 0.7f;
            (lamp.color, lamp.range) = (color, Radius * 2f);
            LateUpdate();
        }

        private Tubes Layer(string name) {
            GameObject held = new GameObject(name);
            held.transform.SetParent(drawn.transform, false);
            return Tubes.On(held, Blood.Web(Blood.Of(Element)));
        }

        private void LateUpdate() {
            age += Time.deltaTime;
            float grown = Mathf.Sqrt(Mathf.Clamp01(age / 0.25f)), left = Mathf.Clamp01((Seconds - age) / 0.7f);
            // It lies still in between.
            if (shown != grown * left) { Lay(grown, left); shown = grown * left; }
            Catch(left);
            lamp.intensity = 0.6f * left;
            if (left > 0f && Random.value < Time.deltaTime * 14f) { Blood.Mote(knots[Random.Range(0, Spokes), Random.Range(1, Rings)], Vector3.up * 0.5f, 0.04f, 0.8f, color); }
        }

        private Vector3 Knot(int i, int k, float grown) => Vector3.Lerp(middle, knots[i % Spokes, k], grown);

        private void Lay(float grown, float left) {
            float girth = Mathf.Sqrt(left);
            if (left > 0f) {
                for (int i = 0; i < Spokes; i++) {
                    for (int k = 0; k <= Rings; k++) { spoke[k] = Knot(i, k, grown); }
                    web.Add(spoke, s => 0.03f * girth * (1.15f - 0.5f * s), 5);
                }
                for (int k = 1; k <= Rings; k++) {
                    for (int i = 0; i < Spokes; i++) {
                        Vector3 from = Knot(i, k, grown), to = Knot(i + 1, k, grown);
                        // Drawn in between its spokes, as thread under tension is.
                        for (int b = 0; b <= Between; b++) { float s = b / (Between + 1f); ring[i * (Between + 1) + b] = Vector3.Lerp(Vector3.Lerp(from, to, s), middle, 0.16f * Mathf.Sin(Mathf.PI * s) / Mathf.Sqrt(k)); }
                    }
                    web.Add(ring, _ => 0.017f * girth, 5, closed: true);
                }
            }
            web.Draw();

            Vector3 up = Vector3.up * -0.03f;
            vertices[0] = middle + up;
            tints[0] = new Color(color.r, color.g, color.b, Sheen * left);
            for (int i = 0; i < Spokes; i++) {
                for (int k = 1; k <= Rings; k++) {
                    vertices[1 + i * Rings + k - 1] = Knot(i, k, grown) + up;
                    tints[1 + i * Rings + k - 1] = new Color(color.r, color.g, color.b, Sheen * left * (1f - k / (float)Rings));
                }
            }
            sheen.vertices = vertices;
            sheen.colors = tints;
            if (sheen.triangles.Length == 0) { sheen.triangles = Corners(); }
            sheen.RecalculateBounds();
        }

        private static int[] Corners() {
            List<int> corners = new List<int>();
            for (int i = 0; i < Spokes; i++) {
                int here = 1 + i * Rings, next = 1 + (i + 1) % Spokes * Rings;
                corners.AddRange(new[] { 0, next, here });
                for (int k = 0; k < Rings - 1; k++) { corners.AddRange(new[] { here + k, next + k, here + k + 1, next + k, next + k + 1, here + k + 1 }); }
            }
            return corners.ToArray();
        }

        // Every game sees for itself who stands on it.
        private void Catch(float left) {
            if (left > 0f && age > 0.15f) {
                foreach (Character one in Character.GetAllCharacters().Where(IsCaught).Take(Most)) {
                    float wide = Mathf.Max(one.GetRadius(), 0.3f), high = one.GetHeight();
                    Vector3 foot = one.transform.position, core = one.GetCenterPoint();
                    for (int n = 0; n < 7; n++) {
                        float turn = n * Mathf.PI * 2f / 7f + 0.4f;
                        Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                        Vector3 root = foot + way * (wide + 0.8f + 0.25f * (n % 3)), hold = new Vector3(core.x, foot.y + high * (0.3f + 0.13f * (n % 4)), core.z) + way * wide * 0.7f;
                        root.y = middle.y;
                        for (int i = 0; i < strand.Length; i++) {
                            float s = i / (strand.Length - 1f);
                            strand[i] = Vector3.Lerp(root, hold, s) + Vector3.down * 0.15f * Mathf.Sin(Mathf.PI * s) + way * 0.03f * Mathf.Sin(age * 17f + n * 2f) * Mathf.Sin(Mathf.PI * s);
                        }
                        strands.Add(strand, _ => 0.02f * left, 5);
                    }
                    for (int n = 0; n < 3; n++) { Loop(strands, loop, core + Vector3.up * high * (n - 1.2f) * 0.18f, wide * 0.95f, n * 40f, 0.022f * left); }
                }
            }
            strands.Draw();
        }

        private bool IsCaught(Character one) {
            if (one == null || one.IsPlayer() || one.IsTamed() || one.IsDead()) { return false; }
            Vector3 off = one.transform.position - middle;
            return Mathf.Abs(off.y) < 1.5f && new Vector2(off.x, off.z).magnitude < Radius + one.GetRadius();
        }

        // Of thread, round a body and tilted.
        internal static void Loop(Tubes tubes, Vector3[] points, Vector3 at, float wide, float turned, float girth) {
            Quaternion tilt = Quaternion.Euler(12f, turned, 9f);
            for (int i = 0; i < points.Length; i++) {
                float turn = i * Mathf.PI * 2f / points.Length;
                points[i] = at + tilt * new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * wide;
            }
            tubes.Add(points, _ => girth, 5, closed: true);
        }

        private void OnDestroy() {
            if (drawn == null) { return; }
            Destroy(web.Mesh);
            Destroy(strands.Mesh);
            Destroy(sheen);
            Destroy(drawn);
        }
    }

    // The thread between a wand and what it is tied to. The game of the one who cast it deals its damage and cuts it.
    internal sealed class Tether : WandEffect {
        private const float Fades = 0.35f, Unseen = 1f;
        private static readonly int end = "VAE_end".GetStableHashCode(), cut = "VAE_cut".GetStableHashCode();
        private static readonly KeyValuePair<int, int> tied = ZDO.GetHashZDOID("VAE_tied");
        private static readonly List<Tether> mine = new List<Tether>();

        private Tubes thread;
        private Light lamp;
        private Player caster;
        private Character target;
        private ZNetView view;
        private Attack attack;
        private bool slows;
        private int struck;
        private float unseen, cutAt = -1f;
        private Vector3 last;
        private readonly Vector3[] path = new Vector3[32], loop = new Vector3[16];

        private void Awake() => view = GetComponent<ZNetView>();

        internal static void CutAll() {
            foreach (Tether one in mine.Where(one => one != null)) { one.Cut(); }
            mine.Clear();
        }

        internal void To(Vector3 at) => view.GetZDO().Set(end, at);

        internal void To(Character who, Attack with, bool slows) {
            (target, attack, this.slows) = (who, with, slows);
            To(who.GetCenterPoint());
            view.GetZDO().Set(tied, who.GetZDOID());
            mine.Add(this);
            Strike();
        }

        private void Start() {
            caster = Caster();
            thread = Liquid();
            lamp = Lamp(4f);
            last = view.IsValid() ? view.GetZDO().GetVec3(end, transform.position) : transform.position;
            RelicEffects.Sound(Impact(Element), last);
            Draw();
        }

        protected override void Update() {
            base.Update();
            if (view.IsValid() == false) { return; }
            if (view.IsOwner()) { Hold(); }
            if (cutAt < 0f && view.GetZDO().GetBool(cut)) { cutAt = Age; }
            Draw();
        }

        private void Strike() {
            struck++;
            Vector3 from = WandAssembler.TipOf(attack.m_character);
            Wands.Hit(attack, target, from, 1f);
            if (slows && target != null) { target.GetSEMan()?.AddStatusEffect(Threads.Threaded, resetTime: true); }
        }

        private void Hold() {
            if (cutAt >= 0f) {
                if (Age - cutAt > Fades) { ZNetScene.instance.Destroy(gameObject); }
                return;
            }
            if (attack == null) {
                if (Age > 0.2f) { Cut(); }
                return;
            }
            if (IsBroken()) { Cut(); return; }
            if (Age >= struck) { Strike(); }
            if (struck > Threads.TieLasts) { Cut(); }
        }

        private bool IsBroken() {
            Humanoid holder = attack.m_character;
            if (holder == null || holder.IsDead() || target == null || target.IsDead() || holder.m_rightItem != attack.m_weapon) { return true; }
            unseen = Targeting.Clear(holder.GetEyePoint(), target.GetCenterPoint()) ? 0f : unseen + Time.deltaTime;
            return unseen > Unseen || Vector3.Distance(holder.GetCenterPoint(), target.GetCenterPoint()) > Threads.Snaps;
        }

        private void Cut() { if (view.IsValid()) { view.GetZDO().Set(cut, true); } }

        private void Draw() {
            if (target == null && view.IsValid() && view.GetZDO().GetZDOID(tied) is ZDOID who && who.IsNone() == false) { target = ZNetScene.instance.FindInstance(who)?.GetComponent<Character>(); }
            if (target != null) { last = target.GetCenterPoint(); }
            float left = cutAt < 0f ? 1f : Mathf.Clamp01(1f - (Age - cutAt) / Fades), reach = Mathf.Clamp01(Age / 0.12f);
            Vector3 from = caster != null ? WandAssembler.TipOf(caster) : transform.position + Vector3.up;
            // Cut, it falls back to the wand.
            Vector3 to = Vector3.Lerp(from, last, reach * left);
            float length = Vector3.Distance(from, to);
            if (left > 0f && length > 0.05f) {
                Vector3 side = Vector3.Cross(to - from, Vector3.up).normalized;
                for (int i = 0; i < path.Length; i++) {
                    float s = i / (path.Length - 1f), loose = Mathf.Sin(Mathf.PI * s);
                    path[i] = Vector3.Lerp(from, to, s) + Vector3.down * loose * length * (0.05f + 0.1f * (1f - left)) + (side * Mathf.Sin(s * length * 1.7f - Age * 13f) + Vector3.up * Mathf.Cos(s * length * 1.3f - Age * 11f)) * 0.05f * loose;
                }
                // What runs down it lands as it strikes.
                float bead = target == null || cutAt >= 0f ? -1f : (Age % 1f - 0.45f) / 0.55f;
                thread.Add(path, s => (0.022f + (bead < 0f ? 0f : 0.055f * Mathf.Exp(-Mathf.Pow((s - bead) * length / 0.3f, 2f)))) * Mathf.Sqrt(left), 7);
                if (target != null && reach >= 1f) {
                    float wide = Mathf.Max(target.GetRadius(), 0.3f) * 1.15f, high = target.GetHeight(), tight = 1f + 0.06f * Mathf.Sin(Age * 9f);
                    for (int n = 0; n < 4; n++) { WebShape.Loop(thread, loop, last + Vector3.up * high * (n - 1.5f) * 0.14f, wide * tight, n * 65f + Age * 50f, 0.022f * left); }
                    if (Random.value < Time.deltaTime * 12f) { Blood.Mote(last + Random.insideUnitSphere * wide, Vector3.up * 0.6f, 0.045f, 0.6f, Color); }
                }
            }
            thread.Draw();
            lamp.transform.position = to;
            lamp.intensity = 1.8f * left;
        }

        protected override void OnDestroy() {
            base.OnDestroy();
            mine.Remove(this);
        }
    }
}
