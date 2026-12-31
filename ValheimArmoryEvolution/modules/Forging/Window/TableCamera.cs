using HarmonyLib;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Forging {

    // Takes the game's camera over the table while the window is open, and back when it closes, so that what is behind the
    // table is what is really around it.
    internal static class TableCamera {
        private const float GlideTime = 0.55f;
        private static Transform station;
        private static float share;
        private static (Vector3 At, Quaternion Look, float Field) seen;

        // Set by the window: where the camera is to be, as the stage has it.
        internal static (Vector3 At, Quaternion Look, float Field) Goal;
        internal static bool On;
        internal static float Share => Mathf.SmoothStep(0f, 1f, share);
        // Where the camera is now, as the stage has it.
        internal static (Vector3 At, Quaternion Look, float Field) Seen => On && share >= 1f ? Goal : seen;

        private static readonly Quaternion about = Quaternion.Euler(0f, 180f, 0f);

        internal static void Over(CraftingStation at) => (station, On) = (at.transform, true);

        private static (Vector3 At, Quaternion Look, float Field) Blend(Vector3 at, Quaternion look, float field, float passed) {
            share = station == null ? 0f : Mathf.MoveTowards(share, On ? 1f : 0f, passed / GlideTime);
            if (share <= 0f) { return (at, look, field); }
            float eased = Share;
            Vector3 there = station.TransformPoint(about * Goal.At);
            Quaternion turned = station.rotation * about * Goal.Look;
            // From behind the station it goes over what stands at its back, not through it.
            Vector3 front = station.forward, from = Vector3.ProjectOnPlane(at - station.position, Vector3.up).normalized;
            Vector3 over = Vector3.up * (Mathf.Sin(eased * Mathf.PI) * 0.7f * (1f - Vector3.Dot(front, from)));
            (Vector3 At, Quaternion Look, float Field) now = (Vector3.Lerp(at, there, eased) + over, Quaternion.Slerp(look, turned, eased), Mathf.Lerp(field, Goal.Field, eased));
            seen = (about * station.InverseTransformPoint(now.At), about * Quaternion.Inverse(station.rotation) * now.Look, now.Field);
            return now;
        }

        [HarmonyPatch(typeof(GameCamera), nameof(GameCamera.UpdateCamera))]
        private static class GameCamera_UpdateCamera {
            private static void Postfix(GameCamera __instance, float dt) {
                if (On == false && share <= 0f) { return; }
                (Vector3 at, Quaternion look, float field) = Blend(__instance.transform.position, __instance.transform.rotation, __instance.m_camera.fieldOfView, dt);
                __instance.transform.SetPositionAndRotation(at, look);
                __instance.m_camera.fieldOfView = __instance.m_skyCamera.fieldOfView = field;
            }
        }
    }
}
