using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Moves the left arm of one who holds the weapon, after the animator has. It is on the held weapon and reads only the
    // animator, which plays the same for everyone, so all players see it.
    internal abstract class LeftArm : MonoBehaviour {
        protected VisEquipment equipment;
        protected Animator animator;
        protected Transform upper, fore, hand;
        private bool looked;

        protected abstract void Pose();

        private void LateUpdate() {
            if (looked == false) {
                looked = true;
                equipment = GetComponentInParent<VisEquipment>();
                if (equipment == null || equipment.m_rightHand == null || transform.parent != equipment.m_rightHand) { enabled = false; return; }
                animator = equipment.m_visual.GetComponentInChildren<Animator>(includeInactive: true);
                if (animator == null || animator.isHuman == false) { enabled = false; return; }
                upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                fore = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            }
            if (hand != null) { Pose(); } else { enabled = false; }
        }
    }
}
