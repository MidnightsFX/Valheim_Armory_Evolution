using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // How far the left hand is from the shaft of what the right hand holds, standing, running, blocking, crouching and
    // through every swing, beside the game's own two-handed weapons whose swings ours borrow.
    internal static class TwoHandSteps {
        private static Player Me => Player.m_localPlayer;

        // Where the shaft runs in the hand of the game's own, measured from their meshes.
        internal static readonly Vector3 Slant = new Vector3(0.35f, -0.14f, 0.926f).normalized;
        private static readonly (string Name, string Item, Vector3? Shaft) atgeir = ("vanillaAtgeir", "AtgeirIron", Slant), battleaxe = ("vanillaBattleaxe", "Battleaxe", Vector3.forward),
            greatsword = ("vanillaGreatsword", "THSwordKrom", Vector3.forward), sledge = ("vanillaSledge", "SledgeIron", Vector3.forward);
        private static readonly Dictionary<WeaponType, (string Name, string Item, Vector3? Shaft)[]> weapons = new Dictionary<WeaponType, (string, string, Vector3?)[]> {
            { WeaponType.Atgeir, new[] { atgeir, battleaxe, greatsword } },
            { WeaponType.Greatsword, new[] { greatsword, atgeir, battleaxe } },
            { WeaponType.Battleaxe, new[] { battleaxe, greatsword, atgeir, sledge } },
            { WeaponType.Sledge, new[] { sledge, battleaxe } },
        };

        // The game's own whose swings a type borrows, then ours, a head each.
        private static IEnumerable<(string Name, string Item, Vector3? Shaft)> Of(WeaponType type) {
            IReadOnlyList<string> heads = WeaponCatalog.Of(type).Components[0].Shapes;
            return weapons[type].Concat(heads.Select((head, i) => (head.ToLowerInvariant(), $"{type.ToString().ToLowerInvariant()}{i}", (Vector3?)null)));
        }

        private sealed class Measure {
            internal readonly List<float> Off = new List<float>(), Along = new List<float>(), Lean = new List<float>();

            internal string Line() => Off.Count == 0 ? "nothing measured"
                : $"left hand {Off.Average():0.00} m from the shaft (most {Off.Max():0.00}), {Along.Min():0.00} to {Along.Max():0.00} m along it, leaning {Lean.Average():0} degrees from the atgeir's slant";
        }

        private static string shots;
        private static int shot;

        internal static IEnumerator Hold(WeaponType type) {
            Harmony harmony = new Harmony("vae.autotest.twohanded");
            harmony.Patch(AccessTools.Method(typeof(Attack), nameof(Attack.DoMeleeAttack)), new HarmonyMethod(typeof(TwoHandSteps), nameof(Landed)));
            harmony.Patch(AccessTools.Method(typeof(Attack), nameof(Attack.DoAreaAttack)), new HarmonyMethod(typeof(TwoHandSteps), nameof(Landed)));
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter();
            Me.m_baseStamina = 5000f;
            Me.m_staminaRegen = 0f;
            PlayerController controller = Me.GetComponent<PlayerController>();

            foreach ((string name, string item, Vector3? shaft) in Of(type)) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Arena.Place(Me, new Vector3(0f, 0f, -20f), Vector3.forward);
                Me.EquipItem(Arena.Give(item));
                yield return new WaitForSeconds(1.5f);

                controller.enabled = false;
                foreach ((string pose, Vector3 move, bool block, bool crouch) in new[] { ("rest", Vector3.zero, false, false), ("run", Vector3.forward, false, false), ("block", Vector3.zero, true, false), ("crouch", Vector3.zero, false, true) }) {
                    Arena.Place(Me, new Vector3(0f, 0f, -20f), Vector3.forward);
                    Me.SetCrouch(crouch);
                    Measure measure = new Measure();
                    for (float start = Time.time; Time.time - start < 2f;) {
                        Me.SetControls(move, false, false, false, false, block, block, false, false, move != Vector3.zero, false);
                        yield return new WaitForEndOfFrame();
                        if (Time.time - start > 0.8f) { Note(measure, shaft); }
                    }
                    Me.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false);
                    Me.SetCrouch(false);
                    AutoTest.Log($"hold {name} {pose}: {measure.Line()}");
                    if (pose != "run") { yield return Picture($"hold_{name}_{pose}"); }
                }
                controller.enabled = true;
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return new WaitForSeconds(0.5f);

                Moveset moveset = MovesetSettings.Of(Me);
                int swings = moveset?.Combo.Count ?? Mathf.Max(1, Me.m_rightItem.m_shared.m_attack.m_attackChainLevels);
                yield return Swing(name, shaft, swings, secondary: false);
                yield return new WaitForSeconds(1f);
                yield return Swing(name, shaft, 1, secondary: true);
                yield return new WaitForSeconds(1f);
            }
            harmony.UnpatchSelf();
            Me.m_baseStamina = 75f;
            Me.m_staminaRegen = 5f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // One smash of the Abyssal blades hits all that stand round where they come down, and nothing behind the one who swings them.
        internal static IEnumerator Smash() => Crash("smash", "atgeir3", secondary: true, new[] {
            ("ahead", new Vector3(0f, 0f, -5.5f), true), ("left", new Vector3(-1.8f, 0f, -5.5f), true), ("right", new Vector3(1.8f, 0f, -5.5f), true),
            ("beyond", new Vector3(0f, 0f, -4.0f), true), ("behind", new Vector3(0f, 0f, -9.8f), false),
        });

        // A sledge's slam reaches all round, as Valheim Armory's does, close behind too, but no further than that.
        internal static IEnumerator Slam() => Crash("slam", "sledge1", secondary: true, new[] {
            ("ahead", new Vector3(0f, 0f, -5.5f), true), ("left", new Vector3(-3.5f, 0f, -6.5f), true), ("right", new Vector3(3.5f, 0f, -6.5f), true),
            ("beyond", new Vector3(0f, 0f, -2.2f), true), ("behind", new Vector3(0f, 0f, -9.5f), true), ("far", new Vector3(0f, 0f, -13.5f), false),
        });

        private static IEnumerator Crash(string what, string item, bool secondary, (string where, Vector3 at, bool hit)[] places) {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter();
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
            Me.EquipItem(Arena.Give(item));
            Character[] targets = places.Select(p => Arena.Spawn("Greydwarf", p.at)).ToArray();
            foreach (Character target in targets) { target.m_body.isKinematic = true; }
            yield return new WaitForSeconds(1.5f);
            float[] before = targets.Select(t => t.GetHealth()).ToArray();
            Attack playing = Me.m_currentAttack;
            for (float until = Time.time + 3f; Time.time < until && (Me.m_currentAttack == playing || Me.m_currentAttack == null);) {
                if (secondary) { Me.m_queuedSecondAttackTimer = 0.5f; } else { Me.m_queuedAttackTimer = 0.5f; }
                Me.m_lookYaw = Quaternion.identity;
                Me.m_lookDir = Vector3.forward;
                yield return null;
            }
            Me.m_queuedAttackTimer = Me.m_queuedSecondAttackTimer = 0f;
            yield return new WaitForSeconds(2.5f);
            for (int i = 0; i < places.Length; i++) {
                float dealt = before[i] - targets[i].GetHealth();
                AutoTest.Log($"{what} {places[i].where}: {(dealt > 0f ? $"hit, {dealt:0}" : "not hit")}");
                if (dealt > 0f != places[i].hit) { AutoTest.Fail($"{what}: the one {places[i].where} was {(dealt > 0f ? "" : "not ")}hit"); }
            }
            Arena.Clear();
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // The bearded battleaxe's secondary pulls in whom it hits, where the Dane axe's pushes away.
        internal static IEnumerator Hook() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter();
            foreach ((string name, string item, bool pulls) in new[] { ("bearded", "battleaxe0", true), ("dane", "battleaxe1", false) }) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                Me.EquipItem(Arena.Give(item));
                Character target = Arena.Spawn("Greydwarf", new Vector3(0f, 0f, -5.8f));
                yield return new WaitForSeconds(1.5f);
                float before = Vector3.Distance(Me.transform.position, target.transform.position);
                yield return Attacks(1, secondary: true, _ => { });
                yield return new WaitForSeconds(1f);
                float after = Vector3.Distance(Me.transform.position, target.transform.position);
                AutoTest.Log($"hook {name}: {before:0.00} m before, {after:0.00} m after");
                if (after < before - 0.2f != pulls) { AutoTest.Fail($"hook {name}: it {(pulls ? "did not pull the target in" : "pulled the target in")}"); }
                Arena.Clear();
            }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // The game's own and each of our heads in hand, standing and blocking, against the open sky.
        internal static IEnumerator Hands(WeaponType type) {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            string kind = type.ToString().ToLowerInvariant();
            for (int head = -1; head < 4; head++) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                PartMaterial iron = PartMaterial.Iron;
                Me.EquipItem(head < 0 ? Arena.Give(weapons[type][0].Item)
                    : CoreSteps.Give(Families.Sound(new WeaponBuild(type, new PartChoice(head, iron), new PartChoice(head, iron), new PartChoice(head, iron), new PartChoice(head + 1, iron), Gem.None))));
                yield return new WaitForSeconds(2f);
                string name = head < 0 ? "vanilla" : WeaponCatalog.Of(type).Components[0].Shapes[head];
                Vector3 middle = Me.transform.position + Vector3.up * 1.0f + Me.transform.forward * 0.7f;
                yield return LookSteps.Photo($"{kind}_stand_{name}", middle + Me.transform.right * 1.55f + Me.transform.forward * 1.0f + Vector3.up * 0.15f, middle);
                controller.enabled = false;
                Me.SetControls(Vector3.zero, false, false, false, false, true, true, false, false, false, false);
                yield return new WaitForSeconds(1.2f);
                Vector3 upright = Me.transform.position + Vector3.up * 1.55f;
                yield return LookSteps.Photo($"{kind}_block_{name}", upright + Me.transform.right * 2.6f + Me.transform.forward * 0.4f + Vector3.up * 0.1f, upright);
                Me.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false);
                controller.enabled = true;
            }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // Each head's swings and secondary attack, filmed from the side, with the time each starts written down.
        internal static IEnumerator Films(WeaponType type) {
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            Me.m_baseStamina = 5000f;
            Me.m_staminaRegen = 0f;
            foreach ((string name, string item, Vector3? _) in Of(type).Where(w => w.Shaft == null)) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                Me.EquipItem(Arena.Give(item));
                yield return new WaitForSeconds(1.5f);
                Vector3 middle = Me.transform.position + Vector3.up * 1.1f;
                yield return Film.Record("film_" + name, middle + Me.transform.right * 3.6f + Me.transform.forward * 1.4f + Vector3.up * 0.4f, middle + Me.transform.forward * 0.8f, 8f, Moves(name));
                yield return new WaitForSeconds(1f);
            }
            Me.m_baseStamina = 75f;
            Me.m_staminaRegen = 5f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        private static IEnumerator Moves(string name) {
            float start = Time.time;
            int swings = MovesetSettings.Of(Me).Combo.Count;
            foreach (bool secondary in new[] { false, true }) {
                yield return Attacks(secondary ? 1 : swings, secondary, playing => AutoTest.Log($"film {name}: {playing.m_attackAnimation} starts at {Time.time - start:0.000} s"));
                AutoTest.Log($"film {name}: {(secondary ? "secondary" : "combo")} ends at {Time.time - start:0.000} s");
                yield return new WaitForSeconds(0.3f);
            }
        }

        // Starts this many attacks one after another, facing ahead and never short of stamina, and calls back as each starts and
        // every frame until the last has ended. The animator takes a moment to show an attack that has started.
        private static IEnumerator Attacks(int count, bool secondary, System.Action<Attack> started, System.Action frame = null) {
            Attack playing = Me.m_currentAttack;
            int begun = 0;
            float begunAt = 0f;
            for (float until = Time.time + 12f; Time.time < until && (begun < count || Me.InAttack() || Time.time - begunAt < 0.3f);) {
                float queued = begun < count ? 0.5f : 0f;
                if (secondary) { Me.m_queuedSecondAttackTimer = queued; } else { Me.m_queuedAttackTimer = queued; }
                Me.m_stamina = Me.GetMaxStamina();
                Me.m_lookYaw = Quaternion.identity;
                Me.m_lookDir = Vector3.forward;
                yield return new WaitForEndOfFrame();
                if (Me.m_currentAttack != playing && Me.m_currentAttack != null) {
                    playing = Me.m_currentAttack;
                    begun++;
                    begunAt = Time.time;
                    started(playing);
                }
                frame?.Invoke();
            }
            Me.m_queuedAttackTimer = Me.m_queuedSecondAttackTimer = 0f;
        }

        private static IEnumerator Swing(string name, Vector3? shaft, int swings, bool secondary) {
            Camera(true);
            Dictionary<string, Measure> measures = new Dictionary<string, Measure>();
            List<string> order = new List<string>();
            string swing = null;
            yield return Attacks(swings, secondary, playing => {
                bool vanilla = MovesetSettings.Of(Me) == null && playing.m_attackChainLevels > 1 && secondary == false;
                swing = $"{order.Count + 1} {playing.m_attackAnimation}{(vanilla ? playing.m_currentAttackCainLevel.ToString() : "")}";
                order.Add(swing);
                measures[swing] = new Measure();
                shots = $"hold_{name}_{(secondary ? "secondary" : "swing" + order.Count)}";
                shot = 0;
            }, () => { if (swing != null && Me.InAttack()) { Note(measures[swing], shaft); } });
            shots = null;
            foreach (string each in order) { AutoTest.Log($"hold {name} {each}: {measures[each].Line()}"); }
            if (order.Count < swings) { AutoTest.Fail($"hold {name}: {order.Count} of {swings} {(secondary ? "secondary attacks" : "swings")} started"); }
            Camera(false);
            Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
        }

        private static void Note(Measure measure, Vector3? shaft) {
            Transform hand = Me.m_visEquipment.m_rightHand, held = Me.m_visEquipment.m_rightItemInstance?.transform;
            if (held == null) { return; }
            Vector3 from = shaft == null ? held.position : hand.position;
            Vector3 along = shaft == null ? held.forward : hand.TransformDirection(shaft.Value).normalized;
            Vector3 left = Me.m_animator.GetBoneTransform(HumanBodyBones.LeftHand).position;
            float at = Vector3.Dot(left - from, along);
            measure.Off.Add(Vector3.Distance(left, from + along * at));
            measure.Along.Add(at);
            measure.Lean.Add(Vector3.Angle(along, hand.TransformDirection(Slant)));
        }

        private static IEnumerator Picture(string name) {
            Camera(true);
            yield return new WaitForEndOfFrame();
            AutoTest.Shot(name);
            yield return null;
            Camera(false);
        }

        private static void Camera(bool fixedBeside) {
            GameCamera.instance.enabled = fixedBeside == false;
            Hud.instance.m_rootObject.SetActive(fixedBeside == false);
            if (fixedBeside == false) { return; }
            Vector3 middle = Me.transform.position + Vector3.up * 1.1f;
            Vector3 from = middle + Me.transform.right * 3.6f + Me.transform.forward * 1.4f + Vector3.up * 0.4f;
            GameCamera.instance.transform.SetPositionAndRotation(from, Quaternion.LookRotation(middle + Me.transform.forward * 0.8f - from));
        }

        // Two pictures a swing: as it strikes, and a moment after.
        private static void Landed(Attack __instance) {
            if (__instance.m_character != Me || shots == null || shot > 0) { return; }
            shot++;
            AutoTest.Shot(shots);
            Me.StartCoroutine(After(shots + "b"));
        }

        private static IEnumerator After(string name) {
            yield return new WaitForSeconds(0.15f);
            AutoTest.Shot(name);
        }
    }
}
