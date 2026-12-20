using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Holds the attack button down with each blade, each head and each kind of pair, and writes down what every swing did and when.
    internal static class MoveSteps {
        private static Player Me => Player.m_localPlayer;

        private sealed class Record {
            internal string Animation;
            internal float Start, Hit = -1f, Chain = -1f, Stamina, Damage, Multiplier;
            internal readonly List<string> Landed = new List<string>();
        }

        private static readonly List<Record> records = new List<Record>();
        private static Record now;
        private static string shots;

        // Each against the first, which is the game's own.
        internal static IEnumerator Swords() => Run(
            ("vanilla", "SwordIron", null), ("short", "blade0", null), ("arming", "blade1", null), ("broad", "blade2", null), ("long", "blade3", null),
            ("dualLight", "blade0", "blade0"), ("dualBalanced", "blade1", "SwordIron"), ("dualHeavy", "blade3", "AxeIron"));

        internal static IEnumerator Axes() => Run(
            ("vanillaAxe", "AxeIron", null), ("hand", "head0", null), ("bearded", "head1", null), ("broadAxe", "head2", null), ("double", "head3", null),
            ("dualHands", "head0", "head0"), ("dualAxes", "head1", "head3"), ("dualAxeSword", "head2", "blade1"));

        internal static IEnumerator Maces() => Run(
            ("vanillaMace", "MaceIron", null), ("knobbed", "macehead0", null), ("flanged", "macehead1", null), ("spiked", "macehead2", null), ("warHammer", "macehead3", null),
            ("dualKnobbed", "macehead0", "macehead0"), ("dualMaces", "macehead1", "macehead3"), ("dualMaceSword", "macehead2", "blade1"), ("dualMaceAxe", "macehead3", "AxeIron"));

        internal static IEnumerator Knives() => Run(
            ("vanillaKnife", "VAdagger_iron", null), ("hooked", "knifeblade0", null), ("dagger", "knifeblade1", null), ("seax", "knifeblade2", null), ("kris", "knifeblade3", null),
            ("dualKnives", "knifeblade1", "knifeblade0"), ("dualKnifeSeax", "knifeblade3", "knifeblade2"), ("dualSwordKnife", "blade1", "knifeblade1"), ("dualKnifeVanilla", "knifeblade1", "KnifeSilver"));

        internal static IEnumerator Fists() => Run(
            ("vanillaFist", "VAFist_Iron", null), ("twoClaws", "fisthead1", "fisthead1"), ("twoKnuckles", "fisthead0", "fisthead1"), ("twoPunchBlades", "fisthead2", "fisthead3"), ("twoGauntlets", "fisthead3", "fisthead2"),
            ("knuckles", "fisthead0", null), ("claws", "fisthead1", null), ("punchBlade", "fisthead2", null), ("gauntlet", "fisthead3", null),
            ("dualFistKnife", "fisthead1", "knifeblade1"), ("dualSwordFist", "blade1", "fisthead3"));

        internal static IEnumerator Spears() => Run(
            ("vanillaSpear", "SpearElderbark", "ShieldBanded"), ("leaf", "spearhead1", "ShieldBanded"), ("javelin", "spearhead0", "ShieldBanded"), ("winged", "spearhead2", "ShieldBanded"), ("hewing", "spearhead3", "ShieldBanded"),
            ("ranseur", "spearhead4", "ShieldBanded"), ("dragon", "spearhead5", "ShieldBanded"),
            ("leafFree", "spearhead1", null), ("wingedTorch", "spearhead2", "Torch"));

        internal static IEnumerator Atgeirs() => Run(
            ("vanillaAtgeir", "AtgeirIron", null), ("atgeir", "atgeirhead1", null), ("trident", "atgeirhead0", null), ("glaive", "atgeirhead2", null), ("abyssal", "atgeirhead3", null),
            ("bardiche", "atgeirhead4", null), ("curled", "atgeirhead5", null));

        // Black metal, the first a plain one matches the game's own in.
        internal static IEnumerator Greatswords() => Run(
            ("vanillaGreatsword", "THSwordKrom", null), ("greatsword", "greatsword1@BlackMetal", null), ("zweihander", "greatsword0@BlackMetal", null),
            ("messer", "greatsword2@BlackMetal", null), ("flamberge", "greatsword3@BlackMetal", null));

        internal static IEnumerator Battleaxes() => Run(
            ("vanillaBattleaxe", "Battleaxe", null), ("dane", "battleaxe1", null), ("bearded", "battleaxe0", null), ("double", "battleaxe2", null), ("moon", "battleaxe3", null));

        // Against the game's iron sledge as Valheim Armory makes it fight.
        internal static IEnumerator Sledges() => Run(
            ("vanillaSledge", "SledgeIron", null), ("maul", "sledge1", null), ("rune", "sledge0", null), ("beaked", "sledge2", null), ("spiked", "sledge3", null));

        // Pierce is worth more against trolls, and less against skeletons.
        internal static IEnumerator Pierce() {
            yield return Arena.Enter();
            foreach (string prefab in new[] { "Troll", "Skeleton" }) {
                float[] dealt = new float[2];
                for (int i = 0; i < 2; i++) {
                    Character target = Arena.Spawn(prefab, new Vector3(0f, 0f, 6f));
                    yield return new WaitForSeconds(1f);
                    HitData.DamageTypes damage = Arena.Give("macehead" + (i + 1)).GetDamage();
                    float before = target.GetHealth();
                    target.Damage(new HitData { m_damage = damage, m_point = target.GetCenterPoint(), m_dir = Vector3.forward });
                    yield return new WaitForSeconds(0.5f);
                    dealt[i] = before - target.GetHealth();
                    Arena.Clear();
                }
                AutoTest.Log($"pierce {prefab}: flanged {dealt[0]:0.0}, spiked {dealt[1]:0.0}");
                if (dealt[1] > dealt[0] != (prefab == "Troll") || dealt[1] == dealt[0]) { AutoTest.Fail($"pierce: the spiked head has the wrong effect on a {prefab}"); }
            }
            Arena.Leave();
        }

        private static IEnumerator Run(params (string name, string main, string off)[] weapons) {
            Harmony harmony = new Harmony("vae.autotest.moves");
            void Patch(System.Type type, string method, string prefix = null, string postfix = null) => harmony.Patch(AccessTools.Method(type, method),
                prefix == null ? null : new HarmonyMethod(typeof(MoveSteps), prefix), postfix == null ? null : new HarmonyMethod(typeof(MoveSteps), postfix));
            Patch(typeof(Attack), nameof(Attack.Start), postfix: nameof(Started));
            Patch(typeof(Attack), nameof(Attack.DoMeleeAttack), prefix: nameof(Landed));
            Patch(typeof(Attack), nameof(Attack.DoAreaAttack), prefix: nameof(Landed));
            Patch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Chain), prefix: nameof(Chained));
            Arena.PinDamage(harmony);

            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter();
            Me.m_baseStamina = 5000f;
            Me.m_staminaRegen = 0f;
            yield return new WaitForSeconds(1.5f);

            Dictionary<string, float> pace = new Dictionary<string, float>();
            foreach ((string name, string main, string off) in weapons) {
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                Character troll = Arena.Spawn("Troll", new Vector3(0f, 0f, -5.6f));
                troll.m_body.isKinematic = true;
                troll.m_staggerDamageFactor = 0f;
                troll.m_onDamaged += (damage, _) => { if (now != null) { now.Damage += damage; } };
                Me.EquipItem(Arena.Give(main));
                bool pair = off != null && off != "ShieldBanded" && off != "Torch";
                if (pair) { DualSteps.ToOffHand(Arena.Give(off)); } else if (off != null) { Me.EquipItem(Arena.Give(off)); }
                yield return new WaitForSeconds(1.5f);
                Moveset moveset = MovesetSettings.Of(Me);
                int swings = moveset?.Combo.Count ?? Mathf.Max(1, Me.m_rightItem.m_shared.m_attack.m_attackChainLevels);

                yield return Fight(name, swings * 3, secondary: false, troll, pictures: false);
                if (records.Count > swings * 2) {
                    List<Record> full = records.Skip(swings).Take(swings).ToList();
                    float seconds = records[swings * 2].Start - records[swings].Start, damage = full.Sum(r => r.Damage), stamina = full.Sum(r => r.Stamina);
                    pace[name] = damage / seconds;
                    AutoTest.Log($"moves {name}: combo takes {seconds:0.00} s, {damage:0} damage ({damage / seconds:0.0}/s), {stamina:0.0} stamina ({damage / stamina:0.00} damage per point)");
                }
                string[] want = moveset?.Combo.Select(s => s.Animation).ToArray() ?? Enumerable.Range(0, swings).Select(i => Me.m_rightItem.m_shared.m_attack.m_attackAnimation + (swings > 1 ? i.ToString() : "")).ToArray();
                string got = string.Join(" ", records.Take(swings * 2).Select(r => r.Animation)), expected = string.Join(" ", want.Concat(want));
                AutoTest.Log($"moves {name} order: {(got == expected ? "ok" : "FAILED, " + got)}");
                if (got != expected) { AutoTest.Fail($"moves {name}: {got}, want {expected}"); }
                if (records.Take(swings * 2).Any(r => r.Damage <= 0f)) { AutoTest.Fail($"moves {name}: a swing missed"); }
                if (pair) {
                    string right = Me.m_rightItem.m_shared.m_name, left = Me.m_leftItem.m_shared.m_name;
                    string Wanted(Swing swing) => swing.Hands switch {
                        Hands.Main => right, Hands.Off => left, Hands.MainThenOff => right + " " + left, Hands.OffThenMain => left + " " + right, _ => left + " " + right,
                    };
                    for (int i = 0; i < swings; i++) {
                        if (string.Join(" ", records[i].Landed) != Wanted(moveset.Combo[i])) { AutoTest.Fail($"moves {name}: swing {i} landed with {string.Join(" ", records[i].Landed)}, want {Wanted(moveset.Combo[i])}"); }
                    }
                }

                // SpearSteps looks at throws.
                bool throws = Me.m_rightItem.m_shared.m_secondaryAttack.m_attackType == Attack.AttackType.Projectile;
                yield return new WaitForSeconds(1.5f);
                if (throws == false) { yield return Fight(name + "_secondary", 1, secondary: true, troll, pictures: false); }
                yield return new WaitForSeconds(2.5f);
                yield return Fight(name, swings, secondary: false, troll, pictures: true);
                yield return new WaitForSeconds(1.5f);
                if (throws == false) { yield return Fight(name + "_secondary", 1, secondary: true, troll, pictures: true); }
                yield return new WaitForSeconds(2.5f);
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Arena.Clear();
            }
            AutoTest.Log("moves damage per second against the game's own: " + string.Join(", ", pace.Select(p => $"{p.Key} {p.Value / pace[weapons[0].name]:0.00}")));
            harmony.UnpatchSelf();
            Me.m_baseStamina = 75f;
            Me.m_staminaRegen = 5f;
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        private static IEnumerator Fight(string name, int swings, bool secondary, Character target, bool pictures) {
            Me.m_stamina = Me.GetMaxStamina();
            records.Clear();
            now = null;
            shots = pictures ? "move_" + name : null;
            if (pictures) {
                foreach (Renderer part in target.GetComponentsInChildren<Renderer>()) { part.enabled = false; }
                GameCamera.instance.enabled = false;
                Hud.instance.m_rootObject.SetActive(false);
                Vector3 middle = Me.transform.position + Vector3.up;
                Vector3 from = middle + Me.transform.right * 2.3f + Me.transform.forward * 1.6f + Vector3.up * 0.3f;
                GameCamera.instance.transform.SetPositionAndRotation(from, Quaternion.LookRotation(middle + Me.transform.forward * 0.4f - from));
            }
            Vector3 at = Me.transform.position;
            for (float until = Time.time + 16f; Time.time < until && (records.Count < swings || now.Hit < 0f);) {
                if (records.Count < swings) {
                    if (secondary) { Me.m_queuedSecondAttackTimer = 0.5f; } else { Me.m_queuedAttackTimer = 0.5f; }
                } else { Me.m_queuedAttackTimer = Me.m_queuedSecondAttackTimer = 0f; }
                Me.m_lookYaw = Quaternion.identity;
                Me.m_lookDir = Vector3.forward;
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);
            if (pictures == false) {
                foreach (Record r in secondary ? records.Take(1) : records.Skip(swings / 3).Take(swings / 3)) {
                    AutoTest.Log($"moves {name} {r.Animation}: hit {r.Hit - r.Start:0.00} s{(r.Landed.Count > 1 ? $" ({r.Landed.Count} hits)" : "")}, next from {(r.Chain < 0f ? "its end" : $"{r.Chain - r.Start:0.00} s")}, {r.Damage:0} damage (x{r.Multiplier:0.00}), {r.Stamina:0.0} stamina");
                }
                AutoTest.Log($"moves {name}: moved {Vector3.Distance(at, Me.transform.position):0.0} m");
            } else {
                GameCamera.instance.enabled = true;
                Hud.instance.m_rootObject.SetActive(true);
            }
            Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
            shots = null;
        }

        private static void Started(Attack __instance, Humanoid character, bool __result) {
            if (__result == false || character != Me) { return; }
            bool vanilla = MovesetSettings.Of(Me) == null && __instance.m_attackChainLevels > 1;
            now = new Record {
                Animation = __instance.m_attackAnimation + (vanilla ? __instance.m_currentAttackCainLevel.ToString() : ""), Start = Time.time, Stamina = __instance.GetAttackStamina(),
                Multiplier = __instance.m_damageMultiplier,
            };
            records.Add(now);
        }

        private static void Landed(Attack __instance) {
            if (__instance.m_character != Me || now == null) { return; }
            if (now.Landed.Count == 0) { now.Hit = Time.time; }
            now.Landed.Add(__instance.m_weapon.m_shared.m_name);
            if (shots != null) { AutoTest.Shot($"{shots}_{records.Count}{(now.Landed.Count > 1 ? "b" : "")}"); }
        }


        private static void Chained(CharacterAnimEvent __instance) {
            if (__instance.m_character == Me && now != null && now.Chain < 0f) { now.Chain = Time.time; }
        }
    }
}
