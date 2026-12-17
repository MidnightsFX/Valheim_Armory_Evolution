using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Plays the game's two-weapon swings and writes down which hand is moving when each one hits.
    internal static class HandSteps {
        private static readonly string[] triggers = {
            "dual_knives0", "dual_knives1", "dual_knives2", "dual_knives_secondary",
            "dualaxes0", "dualaxes1", "dualaxes2", "dualaxes3", "dualaxes_secondary",
        };

        private static readonly List<float> hits = new List<float>();

        internal static IEnumerator Run() {
            Player me = Player.m_localPlayer;
            Harmony harmony = new Harmony("vae.autotest.hands");
            HarmonyMethod note = new HarmonyMethod(typeof(HandSteps), nameof(Hit));
            harmony.Patch(AccessTools.Method(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Hit)), note);
            harmony.Patch(AccessTools.Method(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.OnAttackTrigger)), note);
            me.SetGodMode(true);
            yield return Arena.Enter();
            Animator animator = me.m_animator;
            Transform right = animator.GetBoneTransform(HumanBodyBones.RightHand), left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            foreach (string trigger in triggers) {
                hits.Clear();
                List<(float At, Vector3 Right, Vector3 Left)> path = new List<(float, Vector3, Vector3)>();
                float start = Time.time;
                me.m_zanim.SetTrigger(trigger);
                while (Time.time - start < 2.5f) {
                    yield return new WaitForEndOfFrame();
                    path.Add((Time.time, me.transform.InverseTransformPoint(right.position), me.transform.InverseTransformPoint(left.position)));
                }
                foreach (float hit in hits) {
                    var window = path.Where(p => p.At > hit - 0.12f && p.At < hit + 0.05f).ToList();
                    float Travel(System.Func<(float At, Vector3 Right, Vector3 Left), Vector3> of) => window.Zip(window.Skip(1), (a, b) => Vector3.Distance(of(a), of(b))).Sum();
                    AutoTest.Log($"hands {trigger}: hit at {hit - start:0.00} s, right hand moved {Travel(p => p.Right):0.00} m, left hand {Travel(p => p.Left):0.00} m");
                }
            }
            harmony.UnpatchSelf();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        private static void Hit(CharacterAnimEvent __instance) {
            if (__instance.m_character == Player.m_localPlayer) { hits.Add(Time.time); }
        }
    }
}
