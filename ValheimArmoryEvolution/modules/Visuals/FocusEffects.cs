using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Goes along with the one it is about.
    internal abstract class FocusAura : WandEffect {
        internal const string On = "VAE_on";
        protected Character Who { get; private set; }

        protected override void Update() {
            base.Update();
            if (Who == null) { Who = ZNetScene.instance.FindInstance(GetComponent<ZNetView>().GetZDO()?.GetZDOID(On) ?? ZDOID.None)?.GetComponent<Character>(); }
            if (Who != null) { transform.position = Who.transform.position; }
        }
    }

    internal sealed class FocusRing : WandEffect {
        private const int Flames = 16;
        private readonly List<GameObject> rings = new List<GameObject>();
        private readonly List<ParticleSystem> fires = new List<ParticleSystem>();
        private Light lamp;

        private void Start() {
            Transform like = ZNetScene.instance.GetPrefab("bonfire").transform.Find("_enabled_low/fx_BonfireFlames_Low");
            for (int i = 0; i < Flames; i++) {
                GameObject fire = Instantiate(like.gameObject, transform);
                fire.transform.localPosition = Quaternion.Euler(0f, i * 360f / Flames, 0f) * Vector3.forward * Foci.RingRadius;
                fire.transform.localScale = Vector3.one * 0.42f;
                foreach (ParticleSystem particles in fire.GetComponentsInChildren<ParticleSystem>(true)) {
                    if (particles.name.Contains("Smoke")) { particles.gameObject.SetActive(false); continue; }
                    ParticleSystem.MainModule main = particles.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    fires.Add(particles);
                }
                fire.SetActive(false);
                rings.Add(fire);
            }
            lamp = Lamp(9f);
            lamp.transform.localPosition = Vector3.up * 1.2f;
            RelicEffects.Sound("sfx_FireAddFuel", transform.position);
        }

        protected override void Update() {
            base.Update();
            // It runs round from behind on both sides and meets in front.
            for (int i = 0; i < rings.Count; i++) { if (rings[i].activeSelf == false && Age >= 0.35f * Mathf.Abs(i - Flames / 2f) / (Flames / 2f)) { rings[i].SetActive(true); } }
            lamp.intensity = 2.2f * Mathf.Clamp01(Seconds - Age) * Random.Range(0.85f, 1f);
            if (Age > Seconds - 0.7f && fires.Count > 0) {
                foreach (ParticleSystem fire in fires) { fire.Stop(false, ParticleSystemStopBehavior.StopEmitting); }
                fires.Clear();
            }
        }
    }

    // The game's own sparks about one that lightning has struck, for as long as it lasts, and a glow on the body itself.
    internal sealed class StormSkin : FocusAura {
        private ParticleSystem sparks;
        private Light lamp;
        private BodyGlow glow;
        private Material violet;
        private float next;

        protected override void OnDestroy() {
            base.OnDestroy();
            glow?.Clear();
            Destroy(violet);
        }

        private void LateUpdate() => glow?.Lift();

        private void Start() {
            sparks = Instantiate(PrefabManager.Instance.GetPrefab("fx_Lightning").GetComponentsInChildren<ParticleSystem>(true).First(one => one.name == "Sparcs").gameObject, transform).GetComponent<ParticleSystem>();
            sparks.transform.localPosition = Vector3.up * 0.95f;
            ParticleSystem.MainModule main = sparks.main;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(Color, Color.white, 0.15f), Color.Lerp(Color, Color.white, 0.7f));
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            // Its color is in its glow, which the particles' own does not change.
            violet = sparks.GetComponent<ParticleSystemRenderer>().material;
            violet.SetColor("_EmissionColor", new Color(1f, 0.95f, 2.6f));
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.rateOverTime = 42f;
            lamp = Lamp(3.5f);
            lamp.transform.localPosition = Vector3.up;
            RelicEffects.Sound("sfx_weapons_lightning_enable", transform.position);
        }

        protected override void Update() {
            base.Update();
            float power = Mathf.Clamp01(Age / 0.2f) * Mathf.Clamp01((Seconds - Age) * 2f);
            lamp.intensity = Random.Range(0.2f, 0.45f) * power;
            if (glow == null && Who is Humanoid body && body != null) { glow = BodyGlow.On(body, Color, transform); }
            glow?.Show(power * (0.045f + 0.015f * Mathf.Sin(Age * 9f)));
            if (Age > Seconds - 0.25f) { sparks.Stop(false, ParticleSystemStopBehavior.StopEmitting); return; }
            if (Age < next) { return; }
            next = Age + 0.05f;
            Vector3 way = Random.insideUnitSphere;
            Blood.Mote(transform.position + Vector3.up * Random.Range(0.3f, 1.7f) + way * 0.35f, way * 2.4f, 0.035f, 0.35f, Color);
        }
    }

    // A second, faint layer over someone's skin and clothes: the game's shader for players has no glow of its own.
    internal sealed class BodyGlow {
        private readonly Material light;
        private readonly Color color;
        private readonly List<(SkinnedMeshRenderer Worn, SkinnedMeshRenderer Over)> layers = new List<(SkinnedMeshRenderer, SkinnedMeshRenderer)>();

        private readonly Dictionary<Transform, Transform> lifted = new Dictionary<Transform, Transform>();

        private BodyGlow(Color color) => (this.color, light) = (color, new Material(Shader.Find("Sprites/Default")) { name = "VAE_body_glow" });

        internal static BodyGlow On(Humanoid who, Color color, Transform owner) {
            BodyGlow glow = new BodyGlow(color);
            // Cloth moves by itself, which a second layer would not follow.
            foreach (SkinnedMeshRenderer worn in who.m_visEquipment.m_visual.GetComponentsInChildren<SkinnedMeshRenderer>().Where(one => one.enabled && one.sharedMesh != null && one.GetComponent<Cloth>() == null)) {
                SkinnedMeshRenderer over = new GameObject("VAE_body_glow") { layer = worn.gameObject.layer }.AddComponent<SkinnedMeshRenderer>();
                over.transform.SetParent(owner, false);
                (over.sharedMesh, over.bones, over.rootBone, over.localBounds) = (worn.sharedMesh, worn.bones.Select(glow.Above).ToArray(), worn.rootBone, worn.localBounds);
                over.sharedMaterials = Enumerable.Repeat(glow.light, worn.sharedMesh.subMeshCount).ToArray();
                (over.shadowCastingMode, over.receiveShadows) = (UnityEngine.Rendering.ShadowCastingMode.Off, false);
                glow.layers.Add((worn, over));
            }
            return glow;
        }

        private Transform Above(Transform bone) {
            if (bone == null) { return null; }
            if (lifted.TryGetValue(bone, out Transform made) == false) {
                made = lifted[bone] = new GameObject("VAE_glow_bone").transform;
                made.SetParent(bone, false);
            }
            return made;
        }

        // A little nearer to the eye than the body, which would else show through in patches.
        internal void Lift() {
            Camera camera = Utils.GetMainCamera();
            if (camera == null) { return; }
            foreach (KeyValuePair<Transform, Transform> pair in lifted) { if (pair.Value != null) { pair.Value.position = pair.Key.position + (camera.transform.position - pair.Key.position).normalized * 0.02f; } }
        }

        internal void Clear() {
            foreach (Transform bone in lifted.Values) { if (bone != null) { Object.Destroy(bone.gameObject); } }
            Object.Destroy(light);
        }

        internal void Show(float strength) {
            light.color = new Color(color.r, color.g, color.b, strength);
            // What is taken off stops glowing.
            foreach ((SkinnedMeshRenderer worn, SkinnedMeshRenderer over) in layers) { if (over != null) { over.enabled = strength > 0.01f && worn != null && worn.enabled && worn.gameObject.activeInHierarchy; } }
        }
    }

    // Three souls that circle the head.
    internal sealed class WispCircle : FocusAura {
        internal static readonly int Left = "VAE_wisps".GetStableHashCode();
        private readonly Light[] lamps = new Light[3];
        private readonly Tubes[] souls = new Tubes[3];
        private readonly List<Vector3>[] trails = { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };

        // Where one of them is.
        internal Vector3 At(int i) {
            float turn = Age * 2.6f + i * 2.094f;
            return transform.position + new Vector3(Mathf.Cos(turn) * 0.95f, 1.45f + Mathf.Sin(Age * 3f + i * 1.7f) * 0.18f, Mathf.Sin(turn) * 0.95f);
        }

        private void Start() {
            for (int i = 0; i < 3; i++) {
                souls[i] = Liquid();
                lamps[i] = Lamp(2.5f);
            }
            RelicEffects.Sound("sfx_ghosts_idle", transform.position);
        }

        protected override void Update() {
            base.Update();
            int left = GetComponent<ZNetView>().GetZDO()?.GetInt(Left, 3) ?? 0;
            for (int i = 0; i < 3; i++) {
                bool there = i < left && Age < Seconds;
                lamps[i].transform.position = At(i);
                lamps[i].intensity = there ? 1.4f : 0f;
                if (there) {
                    MissileShape.Soul(souls[i], trails[i], At(i), 0.12f * Mathf.Clamp01(Age / 0.3f), 0.42f);
                    if (Random.value < Time.deltaTime * 14f) { Blood.Mote(At(i), Random.insideUnitSphere * 0.35f, 0.04f, 0.6f, Color); }
                }
                souls[i].Draw();
            }
        }
    }

    // Black flies, each a short dark streak that never keeps still.
    internal sealed class Flies {
        private readonly LineRenderer[] flies;
        private readonly Vector4[] ways;

        internal Flies(Transform parent, int count) {
            flies = Enumerable.Range(0, count).Select(_ => WandEffect.Line(parent, 0.045f, new Color(0.02f, 0.05f, 0.01f, 0.95f), 2)).ToArray();
            ways = flies.Select(_ => new Vector4(Random.value * 6.28f, Random.Range(2.5f, 6f) * (Random.value < 0.5f ? -1f : 1f), Random.value, Random.value * 10f)).ToArray();
        }

        // reach: how far out and how high they fly.
        internal void Fly(Vector3 middle, float reach, float height, float age, bool shown) {
            for (int i = 0; i < flies.Length; i++) {
                flies[i].enabled = shown;
                if (shown == false) { continue; }
                Vector3 At(float t) {
                    float turn = ways[i].x + ways[i].y * t;
                    return middle + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * reach * (0.55f + 0.45f * Mathf.Sin(t * 5f + ways[i].w)) + Vector3.up * height * Mathf.PingPong(ways[i].z + 0.18f * Mathf.Sin(t * 3.7f + ways[i].w), 1f);
                }
                flies[i].SetPosition(0, At(age));
                flies[i].SetPosition(1, At(age - 0.022f));
            }
        }
    }

    internal sealed class PlagueAir : FocusAura {
        private Flies flies;
        private Light lamp;

        private void Start() {
            flies = new Flies(transform, 34);
            lamp = Lamp(4f);
            lamp.transform.localPosition = Vector3.up;
            RelicEffects.Sound("sfx_Poison_Start", transform.position);
        }

        protected override void Update() {
            base.Update();
            flies.Fly(transform.position + Vector3.up * 0.15f, 0.95f * Mathf.Clamp01(Age / 0.3f), 1.75f, Age, Age < Seconds);
            lamp.intensity = 0.9f * Mathf.Clamp01(Seconds - Age);
            if (Age > Seconds) { return; }
            for (float due = Time.deltaTime * 30f; due > Random.value; due -= 1f) {
                float turn = Random.value * 6.28f;
                Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                Blood.Mote(transform.position + way * Random.Range(0.35f, 0.7f) + Vector3.up * Random.Range(0.1f, 1.4f), Vector3.Cross(way, Vector3.up) * 0.9f + Vector3.up * 0.4f, Random.Range(0.03f, 0.06f), 0.9f, Color);
            }
        }
    }

    // The flies go from one that is poisoned to one that will be, in a smear of poison.
    internal sealed class PlagueLeap : WandEffect {
        private Vector3 end;
        private Flies flies;

        private void Start() {
            end = GetComponent<ZNetView>().GetZDO()?.GetVec3(ForkBolt.End, transform.position) ?? transform.position;
            flies = new Flies(transform, 18);
            Vector3 from = transform.position, to = end;
            BloodStream.Along(BloodStream.Bow(() => from, () => to, 0.35f, 0.2f), Flow.Poison, 0.07f, Seconds * 0.7f);
        }

        protected override void Update() {
            base.Update();
            float along = Age / (Seconds * 0.7f);
            Vector3 at = Vector3.Lerp(transform.position, end, along) + Vector3.up * Mathf.Sin(Mathf.Clamp01(along) * Mathf.PI) * 0.35f * 4f / Mathf.PI;
            flies.Fly(at - Vector3.up * 0.3f, 0.45f, 0.6f, Age, Age < Seconds);
            if (along < 1f) { for (int i = 0; i < 2; i++) { Blood.Mote(at + Random.insideUnitSphere * 0.25f, Random.insideUnitSphere * 0.5f, 0.05f, 0.5f, Color); } }
        }
    }

    // Tongues of the element that wind outward out of a dragon's mouth.
    internal sealed class Tongues : WandEffect {
        [SerializeField] internal float Range = 6.2f;
        [SerializeField] internal int Count = 16;

        private void Start() {
            Vector3 from = transform.position, way = transform.forward, side = transform.right, up = transform.up;
            Flow flow = Blood.Of(Element);
            float first = Random.value * 6.28f;
            for (int i = 0; i < Count; i++) {
                float turn = first + i * 2.4f, out0 = 0.35f + 0.65f * (i % 4) / 3f, seed = i * 1.3f;
                BloodStream.Along(s => {
                    float at = turn + s * 2.2f, wide = s * Range * 0.36f * out0;
                    return from + way * s * Range + (side * Mathf.Cos(at) + up * Mathf.Sin(at) * 0.6f) * wide + up * (0.5f * s * s + 0.12f * Mathf.Sin(s * 12f + seed));
                }, flow, 0.03f * Range, 0.42f, i * Seconds * 0.6f / Count, 0.7f);
            }
            if (Element == Element.Fire && Count > 8) { RelicEffects.Sound("sfx_fader_firebreath_out", from); }
        }
    }

    // Ice that breaks out of the ground, ring after ring.
    internal sealed class IceBurst : WandEffect {
        private const float Speed = 11f;
        private Tubes ice;
        private readonly Vector3[] spike = new Vector3[3];
        private Light lamp;
        private readonly List<(Vector3 Foot, Vector3 Way, float High, float When)> spikes = new List<(Vector3, Vector3, float, float)>();

        private void Start() {
            ice = Liquid();
            GetComponentInChildren<MeshRenderer>().sharedMaterials = new[] { Foci.IceStuff };
            for (int ring = 0; ring < 4; ring++) {
                float far = 1.3f + ring * 1.15f;
                int count = 7 + ring * 5;
                for (int i = 0; i < count; i++) {
                    float turn = (i + ring * 0.5f + Random.Range(-0.25f, 0.25f)) * 6.283f / count;
                    Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), foot = transform.position + way * (far + Random.Range(-0.25f, 0.25f));
                    if (Physics.Raycast(foot + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 4f, Targeting.Solid)) { foot = hit.point; }
                    spikes.Add((foot - Vector3.up * 0.08f, (way * Random.Range(0.15f, 0.5f) + Vector3.up).normalized, Random.Range(0.8f, 1.6f) * (1.05f - ring * 0.08f), far / Speed));
                }
            }
            lamp = Lamp(Foci.NovaRadius * 1.6f);
            lamp.transform.localPosition = Vector3.up;
            RelicEffects.Sound("sfx_dverger_ice_aoe_start", transform.position);
        }

        protected override void Update() {
            base.Update();
            foreach ((Vector3 foot, Vector3 way, float high, float when) in spikes) {
                float grown = Mathf.Clamp01(Mathf.Min((Age - when) / 0.08f, (Seconds - Age) / 0.35f));
                if (grown <= 0f) { continue; }
                if (Age - when < Time.deltaTime) { for (int i = 0; i < 3; i++) { Blood.Mote(foot + way * high, (way + Random.insideUnitSphere * 0.6f) * 2f, 0.04f, 0.6f, Color); } }
                (spike[0], spike[1], spike[2]) = (foot, foot + way * high * 0.55f * grown, foot + way * high * grown);
                ice.Add(spike, s => s >= 1f ? 0f : high * (s > 0f ? 0.11f : 0.17f), 5);
            }
            ice.Draw();
            lamp.intensity = 2f * Mathf.Clamp01((Seconds - Age) * 1.5f);
        }
    }

    // A low wave of light that runs outward, with souls that rise out of the ground behind it and one about each friend it frees.
    internal sealed class CleansingWave : WandEffect {
        private const int Souls = 9;
        [SerializeField] internal float Radius = Foci.CleanseRadius;
        private Light lamp;
        private readonly Tubes[] souls = new Tubes[Souls];
        private readonly List<Vector3>[] trails = Enumerable.Range(0, Souls).Select(_ => new List<Vector3>()).ToArray();

        private void Start() {
            BloodWave.Run(transform.position, 0.3f, Radius, 0.85f, 0.38f, Flow.Spirit);
            Vector3 middle = transform.position;
            RelicEffects.Later(0.12f, () => BloodWave.Run(middle, 0.3f, Radius * 0.75f, 0.8f, 0.22f, Flow.Spirit));
            for (int i = 0; i < Souls; i++) { souls[i] = Liquid(); }
            foreach (Character friend in Character.GetAllCharacters().Where(one => (one.IsPlayer() || one.IsTamed()) && Vector3.Distance(one.transform.position, middle) <= Radius)) {
                float wide = one(friend);
                for (int k = 0; k < 2; k++) {
                    float half = k * Mathf.PI;
                    BloodStream.Along(s => (friend == null ? middle : friend.transform.position) + new Vector3(Mathf.Cos(s * 9f + half) * wide, 0.1f + s * 1.9f, Mathf.Sin(s * 9f + half) * wide), Flow.Spirit, 0.045f, 0.75f, 0.1f, 0.6f);
                }
            }
            lamp = Lamp(Radius);
            lamp.transform.localPosition = Vector3.up * 1.5f;
            RelicEffects.Sound("sfx_Potion_health_Start", transform.position);
            float one(Character who) => who.GetRadius() + 0.25f;
        }

        protected override void Update() {
            base.Update();
            for (int i = 0; i < Souls; i++) {
                float out0 = (0.3f + 0.6f * (i * 0.618f % 1f)) * Radius, begun = out0 / Radius * 0.7f, age = (Age - begun) / (Seconds - begun);
                if (age > 0f && age < 1f) {
                    float turn = i * 2.4f + age * 1.6f;
                    MissileShape.Soul(souls[i], trails[i], transform.position + new Vector3(Mathf.Cos(turn) * out0, 0.1f + 2.4f * age * age, Mathf.Sin(turn) * out0), 0.13f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(age)), 0.4f);
                }
                souls[i].Draw();
            }
            lamp.intensity = 2.2f * Mathf.Clamp01((Seconds - Age) * 1.5f);
        }
    }

    internal sealed class MiasmaCloud : WandEffect {
        private ParticleSystem smoke;
        private Tubes caps;
        private Light lamp;
        private readonly Vector3[] stem = new Vector3[3], cap = new Vector3[6];
        private readonly List<(Vector3 At, Vector3 Lean, float High, float When)> toadstools = new List<(Vector3, Vector3, float, float)>();

        private void Start() {
            ZNetView view = GetComponent<ZNetView>();
            // It breaks on whatever it hits, and lies on the ground below that.
            transform.position = Targeting.Floor(transform.position, 0.3f, 12f);
            transform.rotation = Quaternion.identity;
            if (view.IsOwner()) { Foci.Poison(transform.position); }
            Transform like = Spells.Of("vfx_BombBlob_explode_poison", Element.Poison).transform.Find("Splash/Smoke");
            smoke = Instantiate(like.gameObject, transform).GetComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            smoke.transform.localPosition = Vector3.up * 0.5f;
            ParticleSystem.MainModule main = smoke.main;
            (main.loop, main.playOnAwake, main.maxParticles) = (true, true, 200);
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3f);
            main.startColor = new ParticleSystem.MinMaxGradient(Faded(Color, 0.35f), Faded(Color * 0.6f, 0.5f));
            ParticleSystem.ShapeModule shape = smoke.shape;
            (shape.enabled, shape.shapeType, shape.radius, shape.scale) = (true, ParticleSystemShapeType.Sphere, Foci.CloudRadius * 0.8f, new Vector3(1f, 0.3f, 1f));
            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
            emission.rateOverTime = 26f;
            smoke.Play();
            lamp = Lamp(6f);
            lamp.transform.localPosition = Vector3.up;
            caps = Liquid();
            for (int i = 0; i < 9; i++) {
                Vector3 way = Quaternion.Euler(0f, i * 40f + Random.Range(-12f, 12f), 0f) * Vector3.forward;
                toadstools.Add((transform.position + way * Foci.CloudRadius * Random.Range(0.35f, 0.9f), way, Random.Range(0.3f, 0.7f), 0.1f + i * 0.05f));
            }
        }

        protected override void Update() {
            base.Update();
            // Toadstools shoot up in it, and shrivel as it thins.
            foreach ((Vector3 at, Vector3 lean, float high, float when) in toadstools) {
                float grown = Mathf.Clamp01(Mathf.Min((Age - when) / 0.3f, (Seconds - Age) / 0.5f));
                if (grown <= 0f) { continue; }
                float tall = high * (1f + 0.15f * Mathf.Sin(Mathf.PI * grown)) * grown;
                Vector3 top = at + (Vector3.up + lean * 0.3f).normalized * tall;
                (stem[0], stem[1], stem[2]) = (at, Vector3.Lerp(at, top, 0.5f) + lean * 0.04f, top);
                caps.Add(stem, _ => 0.09f * high, 6);
                Vector3 up = (top - at).normalized;
                for (int i = 0; i < cap.Length; i++) { cap[i] = top + up * high * (i * 0.085f - 0.1f); }
                caps.Add(cap, s => high * 0.46f * grown * Mathf.Sqrt(Mathf.Clamp01(1f - s * s)), 10);
            }
            caps.Draw();
            if (Age > Seconds - 1.6f && smoke.isEmitting) { smoke.Stop(false, ParticleSystemStopBehavior.StopEmitting); }
            lamp.intensity = 1.2f * Mathf.Clamp01(Seconds - Age);
            if (Age < Seconds - 1f && Random.value < Time.deltaTime * 25f) {
                Vector2 off = Random.insideUnitCircle * Foci.CloudRadius;
                Blood.Mote(transform.position + new Vector3(off.x, Random.Range(0.1f, 1f), off.y), Vector3.up * 0.5f, 0.1f, 1.2f, Color);
            }
        }
    }

    // Ice that shoots up out of the ground and shatters when it is over.
    internal sealed class IceGrowth : MonoBehaviour {
        // Frost gathers where a wall is about to rise.
        private const float Gather = 0.5f, Rise = 0.2f;
        [SerializeField] internal float Seconds;
        [SerializeField] internal bool Wall;
        private float age;
        private bool broken, risen;
        private Vector3 whole;
        private ParticleSystem snow;

        // The tallest piece speaks for a whole wall.
        private bool Speaks => Wall == false || whole.y > 1.2f;

        private void Start() {
            whole = transform.localScale;
            Grow(0.02f);
            if (Wall) {
                snow = Snow();
                if (Speaks) { RelicEffects.Sound("sfx_Frost_Start", transform.position); }
            }
        }

        private void Update() {
            if (broken) { return; }
            age += Time.deltaTime;
            float since = age - (Wall ? Gather : 0f);
            if (since > 0f && risen == false) {
                risen = true;
                if (Speaks) { RelicEffects.Sound("sfx_dverger_ice_aoe_start", transform.position); }
                if (Wall) { snow.Emit(10); }
            }
            Grow(Mathf.Clamp(since / Rise, 0.02f, 1f));
            if (age > Seconds - 0.3f) { Break(); }
        }

        // Its owner may take it away before it is over in this game.
        private void OnDestroy() {
            if (gameObject.scene.isLoaded && ZNetScene.instance != null && whole != Vector3.zero) { Break(); }
            if (snow != null) {
                snow.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                Destroy(snow.gameObject, 3f);
            }
        }

        private void Break() {
            if (broken) { return; }
            broken = true;
            foreach (Renderer part in GetComponentsInChildren<Renderer>()) { part.enabled = false; }
            foreach (Collider part in GetComponentsInChildren<Collider>()) { part.enabled = false; }
            foreach (Light part in GetComponentsInChildren<Light>()) { part.enabled = false; }
            GameObject burst = RelicEffects.Borrow("vfx_iceblocker_destroyed", transform.position + Vector3.up * whole.y * 0.7f, 5f);
            foreach (ParticleSystem part in burst.GetComponentsInChildren<ParticleSystem>()) {
                ParticleSystemRenderer drawn = part.GetComponent<ParticleSystemRenderer>();
                // Nine clouds of its dust in one place hide the ice, and the sun turns them orange.
                if (drawn.renderMode != ParticleSystemRenderMode.Mesh) { drawn.enabled = false; continue; }
                drawn.sharedMaterial = Foci.IceStuff;
                ParticleSystem.MainModule main = part.main;
                if (main.startSize3D) {
                    main.startSizeXMultiplier *= 0.45f;
                    main.startSizeYMultiplier *= 0.45f;
                    main.startSizeZMultiplier *= 0.45f;
                } else { main.startSizeMultiplier *= 0.5f; }
                main.startSpeedMultiplier *= 0.5f;
            }
            for (int i = 0; i < 10; i++) { Blood.Mote(transform.position + Vector3.up * Random.Range(0.1f, 1.8f) * whole.y + Random.insideUnitSphere * 0.4f, Random.insideUnitSphere * 2.5f, 0.05f, 0.9f, Spells.ColorOf(Element.Frost)); }
            if (Speaks) { RelicEffects.Sound("sfx_ice_destroyed", transform.position); }
            if (snow != null) {
                snow.Emit(8);
                snow.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void Grow(float by) => transform.localScale = new Vector3(whole.x * Mathf.Lerp(0.6f, 1f, by), whole.y * by, whole.z * Mathf.Lerp(0.6f, 1f, by));

        // Low, cold mist with flakes in it. It stands by itself: the ice it is about changes size.
        private ParticleSystem Snow() {
            ParticleSystem mist = Puffs("fx_fenring_icenova", "ground_poof", null, new Vector2(0.5f, 1.2f), new Vector2(1.1f, 2f), new Color(0.85f, 0.95f, 1f, 0.6f), 15f, 0.6f);
            Puffs("fx_fenring_icenova", "poff sparks", mist.transform, new Vector2(0.025f, 0.06f), new Vector2(0.7f, 1.6f), new Color(0.88f, 0.97f, 1f, 1f), 24f, 1.5f);
            return mist;
        }

        private ParticleSystem Puffs(string prefab, string child, Transform under, Vector2 size, Vector2 life, Color color, float rate, float speed) {
            ParticleSystem made = new GameObject("VAE_snow").AddComponent<ParticleSystem>();
            made.Stop();
            made.transform.position = transform.position + Vector3.up * 0.12f;
            made.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            if (under != null) { made.transform.SetParent(under, true); }
            ParticleSystem.MainModule main = made.main;
            (main.simulationSpace, main.maxParticles, main.gravityModifier) = (ParticleSystemSimulationSpace.World, 90, under == null ? 0f : 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = color;
            ParticleSystem.EmissionModule emission = made.emission;
            emission.rateOverTime = rate;
            // Most of it before the ice comes up.
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(rate * 0.8f)), new ParticleSystem.Burst(Gather * 0.5f, (short)(rate * 0.8f)) });
            ParticleSystem.ShapeModule shape = made.shape;
            (shape.shapeType, shape.angle, shape.radius) = (ParticleSystemShapeType.Cone, 62f, 0.8f);
            ParticleSystem.ColorOverLifetimeModule fade = made.colorOverLifetime;
            fade.enabled = true;
            Gradient seen = new Gradient();
            seen.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = seen;
            made.GetComponent<ParticleSystemRenderer>().sharedMaterial = PrefabManager.Instance.GetPrefab(prefab).GetComponentsInChildren<ParticleSystemRenderer>(true).First(one => one.name == child).sharedMaterial;
            made.Play();
            return made;
        }
    }
}
