using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Keeps the left hand on the shaft of a two-handed weapon while one swing blends into the next, or back to standing:
    // halfway between two poses that both hold it, the hand is beside it.
    internal class ShaftGrip : LeftArm {
        // The swings that have both hands on the shaft from beginning to end. The others let go of it on purpose.
        private static readonly HashSet<int> held = new HashSet<int>(new[] {
            "atgeir_attack 0", "atgeir_attack 1", "atgeir_attack 2", "swing_greatsword 0", "swing_greatsword 1", "swing_greatsword 2",
            "atgeir_catch", "atgeir_reap", "atgeir_pull", "greatsword_hook", "greatsword_half", "greatsword_turn",
            "battleaxe_eight0", "battleaxe_eight1", "battleaxe_turnabout", "pickaxe_peck", "pickaxe_heave", "pickaxe_rake",
        }.Select(Animator.StringToHash));
        // What may follow a swing with both hands still on the shaft: standing, walking and running are all "Movement".
        private static readonly int movement = Animator.StringToHash("Movement"), jump = Animator.StringToHash("Jump");
        private static readonly int atgeirBlock = Animator.StringToHash("Atgeir Blocking"), block = Animator.StringToHash("Two handed blocking");
        // From the palm to the middle of the shaft, in metres: the most in the middle of a blend, the most in a swing, some of
        // which open the hand, and the most in a block.
        private const float Closed = 0.03f, Loose = 0.08f, Open = 0.15f;
        // In degrees, between the shaft and how the hand would hold a weapon of its own.
        private const float Slant = 10f;
        // An elbow about to be straight turns far for a small move of the hand.
        private const float Stretch = 0.97f;

        private Transform rightUpper, rightFore, rightHand;
        private float last, lastTurn;

        protected override void Pose() {
            bool blending = animator.IsInTransition(0), from = Held(animator.GetCurrentAnimatorStateInfo(0));
            bool into = blending && Held(animator.GetNextAnimatorStateInfo(0));
            Transform palm = equipment.m_leftHand;
            Vector3 along = transform.forward;
            float Turn() => Vector3.Angle(palm.forward, along);
            Vector3 Beside() => Vector3.ProjectOnPlane(palm.position - transform.position, along);
            if (from || into) {
                float done = blending ? animator.GetAnimatorTransitionInfo(0).normalizedTime : 1f, turn = Turn(), beside = Beside().magnitude;
                float most = Loose, mostTurn = Slant;
                if (into) {
                    most = Mathf.Lerp(Mathf.Max(last, Closed), Closed, done) + (Loose - Closed) * Mathf.InverseLerp(0.7f, 1f, done);
                    mostTurn = Mathf.Lerp(Mathf.Max(lastTurn, Slant), Slant, done);
                } else if (blending) {
                    int next = animator.GetNextAnimatorStateInfo(0).shortNameHash;
                    most = Mathf.Lerp(Loose, next == movement || next == jump ? Loose : next == atgeirBlock || next == block ? Open : Mathf.Max(beside, Loose), done);
                    mostTurn = Mathf.Lerp(Slant, Mathf.Max(turn, Slant), done * done);
                }
                if (turn > mostTurn) { hand.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(palm.forward, along), 1f - mostTurn / turn) * hand.rotation; }
                Vector3 off = Beside();
                if (off.magnitude > most) { Reach(hand.position - off + Vector3.ClampMagnitude(off, most)); }
            }
            if (into == false) { (last, lastTurn) = (Beside().magnitude, Turn()); }
        }

        private bool Held(AnimatorStateInfo state) => held.Contains(OwnMoves.Playing(animator, state.shortNameHash));

        // Where the shaft is out of the arm's reach, the right hand brings it closer.
        private void Reach(Vector3 goal) {
            float arm = (Vector3.Distance(upper.position, fore.position) + Vector3.Distance(fore.position, hand.position)) * Stretch;
            Vector3 missing = goal - upper.position - Vector3.ClampMagnitude(goal - upper.position, arm);
            if (missing != Vector3.zero) {
                if (rightHand == null) {
                    rightUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    rightFore = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                    rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                }
                Bend(rightUpper, rightFore, rightHand, rightHand.position - missing, equipment.transform.right - equipment.transform.up);
            }
            Bend(upper, fore, hand, goal - missing, -equipment.transform.right - equipment.transform.up);
        }

        // Leaves the elbow on the side it is on and the hand turned as it was. The elbow of an arm that was almost straight is on
        // no side to speak of, and goes out and down.
        private static void Bend(Transform upper, Transform fore, Transform hand, Vector3 goal, Vector3 outAndDown) {
            Quaternion turned = hand.rotation;
            Vector3 shoulder = upper.position, to = goal - shoulder;
            float a = Vector3.Distance(shoulder, fore.position), b = Vector3.Distance(fore.position, hand.position);
            float c = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.999f);
            Vector3 way = to.normalized, bent = Quaternion.FromToRotation(hand.position - shoulder, way) * (fore.position - shoulder);
            Vector3 side = Vector3.ProjectOnPlane(bent + outAndDown * 0.05f, way).normalized;
            float near = (a * a + c * c - b * b) / (2f * c);
            Vector3 elbow = shoulder + way * near + side * Mathf.Sqrt(Mathf.Max(0f, a * a - near * near));
            upper.rotation = Quaternion.FromToRotation(fore.position - shoulder, elbow - shoulder) * upper.rotation;
            fore.rotation = Quaternion.FromToRotation(hand.position - fore.position, shoulder + way * c - fore.position) * fore.rotation;
            hand.rotation = turned;
        }
    }
}
