using HarmonyLib;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Gems;

namespace ValheimArmoryEvolution.modules.Visuals {

    // On every player: the left arm lifts or thrusts out a focus or a relic as it is used, and the weapon beside a focus shows its element.
    internal sealed class FocusHand : MonoBehaviour {
        internal const string Message = "VAE_FocusMove";
        // Until the hand is where the power leaves it.
        internal const float Lead = 0.3f;
        private const float Drawn = 0.13f, Held = 0.45f, Back = 0.35f;
        // Which way the upper arm, the forearm and the focus point, by the player's right, up and forward: drawn back, then where they end.
        private static readonly Vector3[] thrustFrom = { new Vector3(-0.35f, -0.7f, -0.6f), new Vector3(-0.1f, 0.35f, 1f), new Vector3(0f, 0.95f, 0.3f) }, thrustTo = { new Vector3(-0.15f, 0.12f, 1f), new Vector3(0.12f, 0.2f, 1f), new Vector3(0f, 0.6f, 0.8f) };
        private static readonly Vector3[] raiseFrom = { new Vector3(-0.45f, -0.85f, 0.15f), new Vector3(0.05f, 0.35f, 0.9f), new Vector3(0f, 0.7f, 0.7f) }, raiseTo = { new Vector3(-0.4f, 0.95f, 0.35f), new Vector3(0f, 1f, 0.2f), new Vector3(0f, 1f, 0.12f) };

        private Player player;
        private Transform upper, fore, hand;
        private float began = -10f;
        private bool thrust;
        private GameObject weapon, glow;
        private Element glowing;

        internal static FocusHand Of(Player player) => player.TryGetComponent(out FocusHand hand) ? hand : player.gameObject.AddComponent<FocusHand>();

        // Where the focus was last drawn. Read at any other time the arm may be back where the game's animation has it.
        internal Vector3 Heart { get; private set; }

        internal void Move(bool outward) => (began, thrust) = (Time.time, outward);

        private void Awake() => player = GetComponent<Player>();

        private void LateUpdate() {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { return; }
            Glow();
            Pose();
            // Only who casts asks for it.
            if (player == Player.m_localPlayer) { Heart = RelicAssembler.HeartOf(player); }
        }

        private void Pose() {
            float age = Time.time - began;
            if (age > Lead + Held + Back) { return; }
            if (upper == null) {
                Animator animator = player.m_visEquipment.m_visual.GetComponentInChildren<Animator>(includeInactive: true);
                if (animator == null || animator.isHuman == false) { began = -10f; return; }
                (upper, fore, hand) = (animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), animator.GetBoneTransform(HumanBodyBones.LeftHand));
            }
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(age / Drawn, (Lead + Held + Back - age) / Back));
            // It leaves fast and settles.
            float out0 = 1f - Mathf.Pow(1f - Mathf.Clamp01((age - Drawn) / (Lead - Drawn)), 2.5f);
            Vector3[] from = thrust ? thrustFrom : raiseFrom, to = thrust ? thrustTo : raiseTo;
            // The bones of the arm lie along their own up.
            Point(upper, upper.up, Vector3.Slerp(from[0].normalized, to[0].normalized, out0), weight);
            Point(fore, fore.up, Vector3.Slerp(from[1].normalized, to[1].normalized, out0), weight);
            Point(hand, player.m_visEquipment.m_leftHand.forward, Vector3.Slerp(from[2].normalized, to[2].normalized, out0), weight);
        }

        private void Point(Transform bone, Vector3 now, Vector3 goal, float weight) => bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, player.transform.TransformDirection(goal.normalized)), weight) * bone.rotation;

        private void Glow() {
            VisEquipment worn = player.m_visEquipment;
            GameObject off = worn.m_leftItemInstance;
            Element? element = off != null && off.TryGetComponent(out FocusAssembler focus) ? focus.Element : null;
            GameObject held = element == null ? null : worn.m_rightItemInstance;
            if (held == weapon && (glow == null || element == glowing)) { return; }
            weapon = held;
            if (glow != null) { Destroy(glow); }
            if (held == null) { return; }
            WeaponAssembler ours = held.GetComponentInChildren<WeaponAssembler>();
            if (ours != null && ours.Shown is Weapons.WeaponBuild build && GemAura.Has(build.Gem)) { return; }
            // Of a weapon in parts, the one that does the damage: the farthest from the hand.
            MeshRenderer lead = held.GetComponentsInChildren<MeshRenderer>().Where(one => one.enabled && one.GetComponent<MeshFilter>() is MeshFilter mesh && mesh != null && mesh.sharedMesh != null)
                .OrderByDescending(one => Vector3.Distance(one.bounds.center, worn.m_rightHand.position) + one.bounds.size.magnitude * 0.5f).FirstOrDefault();
            if (lead == null) {
                // A weapon in parts may not have them yet.
                if (ours != null) { weapon = null; }
                return;
            }
            glowing = element.Value;
            glow = Infusion(lead, glowing);
        }

        // Motes that rise off it, or drip or drift as their element does.
        private static GameObject Infusion(MeshRenderer on, Element element) {
            Color color = Spells.ColorOf(element);
            ParticleSystem motes = new GameObject("VAE_infusion").AddComponent<ParticleSystem>();
            motes.transform.SetParent(on.transform, false);
            motes.Stop();
            ParticleSystem.MainModule main = motes.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = 0.05f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.5f));
            main.gravityModifier = element switch { Element.Fire => -0.12f, Element.Spirit => -0.05f, Element.Poison => 0.18f, Element.Frost => 0.04f, _ => 0f };
            main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = motes.emission;
            emission.rateOverTime = 26f;
            ParticleSystem.ShapeModule shape = motes.shape;
            // Its bounds: the game can't read the shape itself of most weapons.
            Bounds bounds = on.GetComponent<MeshFilter>().sharedMesh.bounds;
            shape.shapeType = ParticleSystemShapeType.Box;
            (shape.position, shape.scale) = (bounds.center, bounds.size * 0.85f);
            ParticleSystem.SizeOverLifetimeModule shrink = motes.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
            if (element == Element.Lightning) {
                // It twitches about.
                ParticleSystem.NoiseModule noise = motes.noise;
                (noise.enabled, noise.strength, noise.frequency) = (true, 0.6f, 3f);
            }
            motes.GetComponent<ParticleSystemRenderer>().sharedMaterial = Blood.Sparks;
            motes.Play();
            Light light = new GameObject("light").AddComponent<Light>();
            light.transform.SetParent(motes.transform, false);
            light.transform.position = on.bounds.center;
            (light.color, light.range, light.intensity, light.shadows) = (color, 1.6f, 0.7f, LightShadows.None);
            return motes.gameObject;
        }

        [HarmonyPatch(typeof(Player), nameof(Player.Awake))]
        private static class Player_Awake {
            private static void Postfix(Player __instance) {
                if (__instance.m_nview == null || __instance.m_nview.GetZDO() == null) { return; }
                FocusHand hand = Of(__instance);
                __instance.m_nview.Register<bool>(Message, (_, outward) => hand.Move(outward));
            }
        }
    }
}
