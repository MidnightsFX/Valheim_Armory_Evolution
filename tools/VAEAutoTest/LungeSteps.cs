using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimAutoTest;

namespace VAEAutoTest {

    internal static class LungeSteps {
        private static Player Me => Player.m_localPlayer;

        internal static IEnumerator Probe() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter();
            Me.m_baseStamina = 5000f;
            Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
            Me.EquipItem(Arena.Give("spearhead5"));
            Me.EquipItem(Arena.Give("ShieldBanded"));
            yield return new WaitForSeconds(2f);
            Animator animator = Me.m_animator;
            VisEquipment equipment = Me.m_visEquipment;
            Transform root = Me.transform;
            Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);
            Transform shoulder = Bone(HumanBodyBones.LeftUpperArm), elbow = Bone(HumanBodyBones.LeftLowerArm), hand = Bone(HumanBodyBones.LeftHand), chest = Bone(HumanBodyBones.Chest);
            Transform shield = equipment.m_leftItemInstance != null ? equipment.m_leftItemInstance.transform : null;
            AutoTest.Log($"lunge human {animator.isHuman} layers {animator.layerCount} bones {shoulder?.name} {elbow?.name} {hand?.name} {chest?.name} attach {equipment.m_leftHand.name} under {equipment.m_leftHand.parent.name} shield {shield?.name}");
            string V(Vector3 v) => $"({v.x:0.00} {v.y:0.00} {v.z:0.00})";
            string In(Transform t, Vector3 world) => V(t.InverseTransformDirection(world));
            List<AnimatorClipInfo> clips = new List<AnimatorClipInfo>();
            string Line(string what) {
                string playing = "";
                for (int layer = 0; layer < animator.layerCount; layer++) {
                    animator.GetCurrentAnimatorClipInfo(layer, clips);
                    AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(layer);
                    playing += $" L{layer}[{string.Join(",", clips.Select(c => $"{c.clip.name}:{c.weight:0.0}"))} t{state.normalizedTime:0.00} len{state.length:0.00} tag{state.tagHash}]";
                }
                return $"lunge {what}{playing} shoulder {V(root.InverseTransformPoint(shoulder.position))} elbow {V(root.InverseTransformPoint(elbow.position))} hand {V(root.InverseTransformPoint(hand.position))}"
                    + $" chestUp {V(root.InverseTransformDirection(chest.up))} handFwd {In(equipment.m_leftHand, root.forward)} handUp {In(equipment.m_leftHand, root.up)} handLeft {In(equipment.m_leftHand, -root.right)}"
                    + $" boneFwd {In(hand, root.forward)} boneUp {In(hand, root.up)} foreAxis {In(elbow, (hand.position - elbow.position).normalized)} upperAxis {In(shoulder, (elbow.position - shoulder.position).normalized)}";
            }
            AutoTest.Log(Line("idle"));
            for (float until = Time.time + 1.5f; Time.time < until;) {
                Me.m_blocking = true;
                Me.SetControls(Vector3.zero, false, false, false, false, true, true, false, false, false, false);
                yield return new WaitForEndOfFrame();
            }
            AutoTest.Log(Line("block"));
            AutoTest.Shot("lunge_block");
            yield return new WaitForSeconds(1.5f);

            GameCamera.instance.enabled = false;
            Hud.instance.m_rootObject.SetActive(false);
            Transform camera = GameCamera.instance.transform;
            void Follow() {
                camera.position = Me.transform.position + Vector3.up * 1.4f - Me.transform.right * 3.4f + Me.transform.forward * 2.6f;
                camera.rotation = Quaternion.LookRotation(Me.transform.position + Vector3.up - camera.position);
            }
            Follow();
            Attack playing = Me.m_currentAttack;
            int begun = 0;
            float next = 0f, began = 0f;
            int shot = 0;
            for (float until = Time.time + 12f; Time.time < until && (begun < 3 || Me.InAttack());) {
                Me.m_queuedAttackTimer = begun < 3 ? 0.5f : 0f;
                Me.m_stamina = Me.GetMaxStamina();
                Me.m_lookYaw = Quaternion.identity;
                Me.m_lookDir = Vector3.forward;
                yield return new WaitForEndOfFrame();
                if (Me.m_currentAttack != playing && Me.m_currentAttack != null) {
                    playing = Me.m_currentAttack;
                    begun++;
                    began = Time.time;
                    AutoTest.Log($"lunge swing {begun} {playing.m_attackAnimation}");
                }
                Follow();
                if (begun == 3 && Time.time >= next) {
                    next = Time.time + 0.12f;
                    AutoTest.Log(Line($"{Time.time - began:0.00}"));
                    AutoTest.Shot($"lunge_{shot++:00}");
                }
            }
            Me.m_queuedAttackTimer = 0f;
            yield return new WaitForSeconds(1f);
            GameCamera.instance.enabled = true;
            Hud.instance.m_rootObject.SetActive(true);
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Me.m_baseStamina = 75f;
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }
    }
}
