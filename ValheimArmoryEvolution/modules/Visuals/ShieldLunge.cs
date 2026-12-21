using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // The lunge: the game's leap with a knife, made by one who also carries a shield. The game's leap brings both hands to the
    // knife, which swings a shield up flat over the head and through the weapon. Here the shield arm stays at the side with
    // the shield upright, as it is carried, and the weapon hand makes the leap alone. It is on the held weapon and reads only
    // the animator, which plays the same for everyone, so all players see it.
    internal class ShieldLunge : MonoBehaviour {
        private const string Leap = "Knife JumpAttack";
        // Which way the upper arm and the forearm point, by the player's right, up and forward.
        private static readonly Vector3 upperArm = new Vector3(-0.45f, -0.85f, -0.15f).normalized, foreArm = new Vector3(-0.10f, 0.15f, 1f).normalized;
        // How the shield hand is turned when standing with a shield, measured in game: the player's forward and up as its attach point sees them.
        private static readonly Quaternion carried = Quaternion.Inverse(Quaternion.LookRotation(new Vector3(0.73f, -0.39f, 0.56f), new Vector3(-0.64f, -0.66f, 0.38f)));
        private static readonly List<AnimatorClipInfo> clips = new List<AnimatorClipInfo>();
        private static readonly Dictionary<int, bool> shields = new Dictionary<int, bool>();
        // Reading a clip's name copies it, and this is asked every frame.
        private static readonly Dictionary<AnimationClip, bool> leaps = new Dictionary<AnimationClip, bool>();

        private VisEquipment equipment;
        private Animator animator;
        private Transform upper, fore, hand;
        private bool looked;

        private void LateUpdate() {
            if (looked == false) {
                looked = true;
                equipment = GetComponentInParent<VisEquipment>();
                if (equipment == null || equipment.m_rightHand == null || transform.parent != equipment.m_rightHand) { return; }
                animator = equipment.m_visual.GetComponentInChildren<Animator>(includeInactive: true);
                if (animator == null || animator.isHuman == false) { return; }
                upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                fore = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            }
            if (hand == null || equipment.m_leftItemInstance == null || IsShield(equipment.m_currentLeftItemHash) == false) { return; }
            animator.GetCurrentAnimatorClipInfo(0, clips);
            float weight = Leaping();
            animator.GetNextAnimatorClipInfo(0, clips);
            weight = Mathf.Clamp01(weight + Leaping());
            if (weight <= 0f) { return; }
            weight = Mathf.SmoothStep(0f, 1f, weight);

            Transform root = equipment.transform;
            // The bones of the arm lie along their own up.
            upper.rotation = Quaternion.Slerp(upper.rotation, Quaternion.FromToRotation(upper.up, root.TransformDirection(upperArm)) * upper.rotation, weight);
            fore.rotation = Quaternion.Slerp(fore.rotation, Quaternion.FromToRotation(fore.up, root.TransformDirection(foreArm)) * fore.rotation, weight);
            hand.rotation = Quaternion.Slerp(hand.rotation, root.rotation * carried * Quaternion.Inverse(equipment.m_leftHand.localRotation), weight);
        }

        private static float Leaping() {
            float weight = 0f;
            foreach (AnimatorClipInfo clip in clips) {
                if (leaps.TryGetValue(clip.clip, out bool leap) == false) { leaps[clip.clip] = leap = clip.clip.name == Leap; }
                if (leap) { weight += clip.weight; }
            }
            return weight;
        }

        private static bool IsShield(int hash) {
            if (shields.TryGetValue(hash, out bool shield) == false) {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(hash);
                shields[hash] = shield = prefab != null && prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield;
            }
            return shield;
        }
    }
}
