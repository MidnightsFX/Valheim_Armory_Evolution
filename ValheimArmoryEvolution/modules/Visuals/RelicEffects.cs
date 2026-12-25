using HarmonyLib;
using Jotunn.Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using ValheimArmoryEvolution.modules.Combat;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace ValheimArmoryEvolution.modules.Visuals {

    internal enum RelicShow { Pay, Fill, Sip, Push, Pull, Water, Step, Strike, Drink, Struck, Parried, Shared }

    // How the relics' powers look and sound. The one who uses a relic tells every game near, and each draws it for itself.
    internal static class RelicEffects {
        private const string Message = "VAE_RelicShow";
        // How long blood takes from the bowl to the plant, which grows once it is there, and into the chalice.
        internal const float Watering = 0.55f;
        private static readonly KeyValuePair<int, int> boundKey = ZDO.GetHashZDOID("VAE_bond");
        private static readonly int friendKey = "VAE_bond_friend".GetStableHashCode();
        private static readonly Color growth = new Color(0.55f, 1f, 0.3f), withered = new Color(0.8f, 0.45f, 0.12f);

        internal static void Listen(Player player) => player.m_nview.Register<ZPackage>(Message, (_, package) => Hear(player, package));

        // one: a creature the show is about. flags: one for each of the points.
        internal static void Tell(Player player, RelicShow show, Character one = null, IReadOnlyList<Vector3> points = null, IReadOnlyList<bool> flags = null) {
            ZPackage package = new ZPackage();
            package.Write((byte)show);
            package.Write(one == null ? ZDOID.None : one.GetZDOID());
            package.Write(points?.Count ?? 0);
            for (int i = 0; i < (points?.Count ?? 0); i++) {
                package.Write(points[i]);
                package.Write(flags != null && flags[i]);
            }
            player.m_nview.InvokeRPC(ZNetView.Everybody, Message, package);
        }

        internal static void Bind(Player player, Character to, bool friend) {
            player.m_nview.GetZDO().Set(boundKey, to == null ? ZDOID.None : to.GetZDOID());
            player.m_nview.GetZDO().Set(friendKey, to == null ? 0 : friend ? 2 : 1);
        }

        private static void Hear(Player player, ZPackage package) {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { return; }
            RelicShow show = (RelicShow)package.ReadByte();
            GameObject found = ZNetScene.instance.FindInstance(package.ReadZDOID());
            Character one = found == null ? null : found.GetComponent<Character>();
            int count = package.ReadInt();
            (Vector3 At, bool Good)[] points = Enumerable.Range(0, count).Select(_ => (package.ReadVector3(), package.ReadBool())).ToArray();
            switch (show) {
                case RelicShow.Pay: Pay(player); break;
                case RelicShow.Fill: Fill(player, points[0].Good); break;
                case RelicShow.Sip: Sip(player); break;
                case RelicShow.Push: Pulse(player, points[0].At.x, outward: true); break;
                case RelicShow.Pull: Pulse(player, points[0].At.x, outward: false); break;
                case RelicShow.Water: Water(player, points); break;
                case RelicShow.Step: Step(points[0].At, points[1].At); break;
                case RelicShow.Strike: Step(points[0].At, points[1].At); if (one != null) { Strike(points[1].At, one); } break;
                case RelicShow.Drink: if (one != null) { Drink(player, one, points[0].Good); } break;
                case RelicShow.Struck: case RelicShow.Parried: Struck(player, points[0].At, show == RelicShow.Parried); break;
                case RelicShow.Shared: if (one != null) { Shared(player, one); } break;
            }
        }

        private static Vector3 Heart(Player player) => player == null ? Vector3.zero : RelicAssembler.HeartOf(player);

        private static Vector3 Chest(Character one) => one == null ? Vector3.zero : one.IsPlayer() ? one.transform.position + Vector3.up * 1.3f * one.transform.localScale.y : one.GetCenterPoint();

        // From the arm that holds it, up into the relic.
        private static void Pay(Player player) {
            for (int i = 0; i < 2; i++) { BloodStream.Along(BloodStream.Bow(() => Chest(player), () => Heart(player), 0.02f, 0.08f), Flow.Blood, 0.028f, 0.3f, i * 0.07f); }
            Flash(() => Heart(player), Blood.Bright(Flow.Blood), 2f, 3f, 0.5f);
            Sound("sfx_tick_attack_drain", Chest(player));
        }

        // stronger: whether it makes the player stronger, and is not kept to be drunk.
        private static void Fill(Player player, bool stronger) {
            for (int i = 0; i < 5; i++) {
                BloodStream.Along(BloodStream.Bow(() => Chest(player), () => Heart(player), (i - 3) * 0.05f, 0.07f), Flow.Blood, 0.042f, 0.42f, i * 0.12f, 0.8f, () => Blood.Splash(Heart(player), 4, 1.2f, 0.03f));
            }
            if (stronger) { Coil(player); }
            Flash(() => Heart(player), Blood.Bright(Flow.Blood), 2.5f, 3f, 1f);
            Sound("sfx_tick_attack_drain", Chest(player));
            Sound("sfx_leech_attack_hit", Heart(player));
        }

        private static void Sip(Player player) {
            for (int i = 0; i < 4; i++) { BloodStream.Along(BloodStream.Bow(() => Heart(player), () => player == null ? Vector3.zero : player.GetHeadPoint(), 0.08f, 0.05f), Flow.Blood, 0.038f, 0.38f, i * 0.1f, 0.8f); }
            Heal(player, 0.35f);
            Sound("sfx_Potion_health_Start", Chest(player));
        }

        // Two bands of blood that wind up about the body and sink into it.
        private static void Coil(Player player) {
            for (int i = 0; i < 2; i++) {
                float half = i * Mathf.PI;
                BloodStream.Along(s => {
                    float turn = s * 11f + half, wide = 0.52f * Mathf.Sqrt(Mathf.Clamp01(1.05f - s));
                    return (player == null ? Vector3.zero : player.transform.position) + new Vector3(Mathf.Cos(turn) * wide, 0.1f + s * 1.6f, Mathf.Sin(turn) * wide);
                }, Flow.Blood, 0.05f, 0.75f, 0.55f, 0.6f);
            }
            Later(1.3f, () => Flash(() => Chest(player), Blood.Bright(Flow.Eye), 3f, 3f, 0.8f));
        }

        // Rings of light that climb the body.
        private static void Heal(Player player, float delay) => Later(delay, () => {
            if (player == null) { return; }
            Flash(() => Chest(player), new Color(1f, 0.3f, 0.25f), 2.5f, 4f, 0.9f);
            for (int i = 0; i < 90; i++) {
                float turn = i * 0.7f;
                Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                Blood.Mote(player.transform.position + way * 0.5f + Vector3.up * i * 0.013f, Vector3.up * Random.Range(0.8f, 1.8f) - way * 0.25f, Random.Range(0.012f, 0.03f), Random.Range(0.7f, 1.3f), new Color(1f, 0.16f, 0.12f));
            }
        });

        private static void Pulse(Player player, float range, bool outward) {
            Vector3 middle = player.transform.position;
            Pay(player);
            if (outward) {
                BloodWave.Run(middle, 0.4f, range, 0.55f, 0.85f);
                Later(0.12f, () => BloodWave.Run(middle, 0.3f, range * 0.7f, 0.5f, 0.45f));
                Blood.Splash(middle + Vector3.up * 0.4f, 40, 7f, 0.09f);
            } else {
                BloodWave.Run(middle, range, 0.9f, 0.6f, 0.75f);
                Later(0.10f, () => BloodWave.Run(middle, range * 0.75f, 0.7f, 0.5f, 0.5f));
                Later(0.55f, () => Blood.Splash(middle + Vector3.up * 0.5f, 30, 4f, 0.08f));
            }
            Flash(() => middle + Vector3.up, Blood.Bright(Flow.Blood), 4f, range, 0.7f);
            Sound("sfx_staffthunderblood_cast", middle);
            Sound("sfx_weapons_blood_impact", middle);
        }

        private static void Water(Player player, (Vector3 At, bool Good)[] plants) {
            foreach ((Vector3 at, bool good) in plants) {
                Vector3 from = Heart(player), root = at + Vector3.up * 0.1f;
                float far = Vector3.Distance(from, root);
                for (int i = 0; i < (plants.Length > 4 ? 0 : 2); i++) { BloodStream.Along(BloodStream.Bow(() => from, () => root, 0.5f + far * 0.12f, 0.3f), Flow.Blood, 0.045f, Watering, 0f, 0.8f); }
                BloodStream.Along(BloodStream.Bow(() => from, () => root, 0.6f + far * 0.12f, 0.12f), Flow.Blood, 0.08f, Watering, 0f, 0.8f, () => {
                    Blood.Splash(root, 9, 2f, 0.05f);
                    if (good) {
                        // Growth climbs out of the ground in a coil.
                        for (int i = 0; i < 26; i++) {
                            float turn = i * 0.8f;
                            Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                            Blood.Mote(root + way * 0.45f + Vector3.up * i * 0.03f, Vector3.up * Random.Range(0.5f, 1.3f) + Vector3.Cross(way, Vector3.up) * 0.9f, Random.Range(0.02f, 0.05f), Random.Range(0.7f, 1.4f), Color.Lerp(growth, Blood.Bright(Flow.Blood), Random.value * 0.45f));
                        }
                        Flash(() => root + Vector3.up * 0.4f, growth, 1.6f, 2.5f, 0.8f);
                        Borrow("vfx_turnip_grow", root, 1.5f);
                    } else {
                        // It sinks into the ground, and a last spark goes out.
                        Blood.Splash(root, 14, 1.4f, 0.07f);
                        Blood.Glitter(root, 9, 0.35f, withered, 0.25f, 0.035f);
                    }
                });
            }
            Flash(() => Heart(player), Blood.Bright(Flow.Blood), 2.5f, 3.5f, 0.6f);
            Sound("sfx_tick_attack_drain", Chest(player));
            Later(Watering, () => Sound("sfx_pickable_pick", plants[0].At));
        }

        // The body bursts into blood that rushes on and closes up again at the other end.
        private static void Step(Vector3 from, Vector3 to) {
            Vector3 way = (to - from).normalized, side = Vector3.Cross(way, Vector3.up).normalized;
            for (int i = 0; i < 9; i++) {
                float turn = i * 0.698f, high = 0.25f + i % 3 * 0.6f;
                Vector3 off = side * Mathf.Cos(turn) * 0.35f + Vector3.up * high;
                BloodStream.Along(BloodStream.Bow(() => from + off, () => to + off, 0.1f, 0.35f), i % 3 == 0 ? Flow.Eye : Flow.Blood, 0.13f, 0.3f, i * 0.015f, 0.9f);
            }
            for (int i = 0; i < 80; i++) {
                Vector3 off = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.1f, 1.8f), Random.Range(-0.3f, 0.3f));
                Blood.Drop(from + off, way * Random.Range(1f, 6f) + Random.insideUnitSphere, Random.Range(0.06f, 0.16f), 0.8f);
                Blood.Mote(to + off * 1.6f, -off * Random.Range(0.5f, 1.4f) + Vector3.up, 0.025f, 0.6f, Blood.Bright(Flow.Eye));
            }
            Flash(() => from + Vector3.up, Blood.Bright(Flow.Eye), 3f, 4f, 0.4f);
            Flash(() => to + Vector3.up, Blood.Bright(Flow.Eye), 4f, 5f, 0.6f);
            Sound("sfx_wraith_attack", to);
        }

        // Three claws across the one it lands on.
        private static void Strike(Vector3 from, Character one) {
            Vector3 middle = one.GetCenterPoint(), way = middle - from;
            way.y = 0f;
            way.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, way);
            float wide = one.GetRadius() + 0.7f;
            // On the near side of its body.
            middle -= way * one.GetRadius();
            for (int i = 0; i < 3; i++) {
                float off = (i - 1) * 0.32f;
                Func<float, Vector3> claw = s => {
                    float turn = Mathf.Lerp(-1.25f, 1.25f, s);
                    return middle + side * (Mathf.Sin(turn) * wide + off * 0.4f) + Vector3.up * (off - Mathf.Sin(turn) * wide * 0.75f) - way * (Mathf.Cos(turn) * 0.45f);
                };
                BloodStream.Along(claw, Flow.Eye, 0.11f, 0.24f, 0.12f + i * 0.05f, 0.9f);
            }
            Later(0.2f, () => {
                Blood.Splash(middle, 26, 5f, 0.09f);
                Sound("sfx_weapons_blood_impact", middle);
            });
        }

        private static void Drink(Player player, Character one, bool fire) {
            Flow flow = fire ? Flow.Fire : Flow.Poison;
            Vector3 last = Chest(one);
            Func<Vector3> body = () => one == null ? last : last = Chest(one);
            for (int i = 0; i < 5; i++) {
                BloodStream.Along(BloodStream.Bow(body, () => Heart(player), 0.5f, 0.35f), flow, 0.08f, 0.55f, i * 0.09f, 0.7f, () => Blood.Glitter(Heart(player), 3, 1.2f, Blood.Bright(flow), 0.08f));
            }
            Blood.Glitter(last, 22, 1.5f, Blood.Bright(flow), one.GetRadius());
            Flash(() => Heart(player), Blood.Bright(flow), 1.8f, 4f, 1.1f);
            Heal(player, 0.55f);
            Sound(fire ? "sfx_FireAddFuel" : "sfx_Poison_Start", last);
        }

        private static void Struck(Player player, Vector3 at, bool parried) {
            BloodShield shield = player.m_visEquipment.m_leftItemInstance == null ? null : player.m_visEquipment.m_leftItemInstance.GetComponentInChildren<BloodShield>();
            if (shield != null) { shield.Struck(at, parried); }
            Blood.Splash(at, parried ? 34 : 14, parried ? 6f : 3.5f, 0.06f);
            if (parried) {
                // Thorns of blood shoot out all round.
                Vector3 middle = player.transform.position + Vector3.up * 1.15f + player.transform.forward * 0.75f;
                Quaternion turned = player.transform.rotation;
                for (int i = 0; i < 12; i++) {
                    Vector3 way = turned * Quaternion.Euler(0f, 0f, i * 30f) * Vector3.right;
                    BloodStream.Along(s => middle + way * Mathf.Lerp(0.4f, 1.25f, s) + turned * Vector3.forward * 0.3f * s * s, Flow.Blood, 0.04f, 0.2f, 0f, 0.8f);
                }
                Flash(() => middle, new Color(1f, 0.35f, 0.25f), 5f, 6f, 0.45f);
            }
            Sound(parried ? "sfx_weapons_blood_impact" : "sfx_leech_attack_hit", at);
        }

        private static void Shared(Player player, Character one) {
            if (threads.TryGetValue(player, out Thread thread) && thread.Stream != null) { thread.Stream.Beat(); }
            Later(0.35f, () => { if (one != null) { Blood.Splash(one.GetCenterPoint(), 16, 3f, 0.06f); } });
            Sound("sfx_tick_attack_drain", Chest(player));
        }

        private static void Torn(Vector3 from, Vector3 to) {
            for (int i = 0; i < 40; i++) {
                float s = i / 39f;
                Blood.Drop(Vector3.Lerp(from, to, s) - Vector3.up * Sag * 4f * s * (1f - s), Random.insideUnitSphere * 0.8f, Random.Range(0.03f, 0.06f), 0.9f);
            }
            Sound("sfx_leech_attack_hit", from);
        }

        private const float Sag = 0.45f;
        private sealed class Thread {
            internal Character To;
            internal BloodStream Stream;
            internal BloodBond Ring;
            internal Vector3 From, End;
        }
        private static readonly Dictionary<Player, Thread> threads = new Dictionary<Player, Thread>();

        // Bonds are kept on the player for those who come later.
        private static void Watch(Player player) {
            if (player.m_nview == null || player.m_nview.IsValid() == false) { return; }
            ZDO zdo = player.m_nview.GetZDO();
            int kind = zdo.GetInt(friendKey);
            GameObject found = kind == 0 ? null : ZNetScene.instance.FindInstance(zdo.GetZDOID(boundKey));
            Character to = found == null ? null : found.GetComponent<Character>();
            threads.TryGetValue(player, out Thread thread);
            // A creature that is gone equals none.
            if (thread != null && (to == null || thread.To != to || thread.Stream == null)) {
                if (thread.Stream != null) { Object.Destroy(thread.Stream.gameObject); }
                if (thread.Ring != null) { Object.Destroy(thread.Ring.gameObject); }
                Torn(thread.From, thread.End);
                threads.Remove(player);
                thread = null;
            }
            if (to == null) { return; }
            if (thread == null) {
                foreach (Player gone in threads.Keys.Where(one => one == null).ToList()) { threads.Remove(gone); }
                threads[player] = thread = new Thread { To = to };
                Thread made = thread;
                float wide = to.GetRadius() * 1.25f + 0.15f;
                // It ends at the band, not inside the body.
                Func<Vector3> end = () => to == null ? made.End : to.GetCenterPoint() + (Heart(player) - to.GetCenterPoint()).normalized * wide;
                thread.Stream = BloodStream.Lasting(player, BloodStream.Bow(() => Heart(player), end, -Sag, 0.10f), Flow.Blood, 0.022f);
                thread.Ring = BloodBond.Around(player, to, kind == 2);
                Blood.Splash(to.GetCenterPoint(), 18, 3f);
                Sound("sfx_weapons_blood_enable", to.GetCenterPoint());
            }
            (thread.From, thread.End) = (Heart(player), to.GetCenterPoint());
        }

        [HarmonyPatch(typeof(Player), nameof(Player.LateUpdate))]
        private static class Player_LateUpdate {
            private static void Postfix(Player __instance) {
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && ZNetScene.instance != null) { Watch(__instance); }
            }
        }

        internal static void Later(float seconds, Action then) {
            ZNetScene.instance.StartCoroutine(Wait());
            IEnumerator Wait() {
                yield return new WaitForSeconds(seconds);
                then();
            }
        }

        private static void Flash(Func<Vector3> at, Color color, float power, float range, float seconds) {
            Light light = new GameObject("VAE_flash").AddComponent<Light>();
            (light.color, light.range, light.shadows) = (color, range, LightShadows.None);
            ZNetScene.instance.StartCoroutine(Fade());
            IEnumerator Fade() {
                for (float age = 0f; age < 1f && light != null; age += Time.deltaTime / seconds) {
                    light.transform.position = at();
                    light.intensity = power * Mathf.Sin(Mathf.PI * Mathf.Pow(age, 0.45f));
                    yield return null;
                }
                if (light != null) { Object.Destroy(light.gameObject); }
            }
        }

        internal static void Sound(string prefab, Vector3 at) => Borrow(prefab, at, 6f);

        // One of the game's own, in this game alone: every other one near draws its own.
        internal static GameObject Borrow(string prefab, Vector3 at, float seconds) {
            // Not all of them are known to the scene.
            GameObject from = PrefabManager.Instance.GetPrefab(prefab);
            if (from == null) { Logger.LogWarning($"No effect {prefab}"); return null; }
            bool was = ZNetView.m_forceDisableInit;
            ZNetView.m_forceDisableInit = true;
            GameObject made;
            try { made = Object.Instantiate(from, at, Quaternion.identity); } finally { ZNetView.m_forceDisableInit = was; }
            Object.Destroy(made, seconds);
            return made;
        }
    }
}
