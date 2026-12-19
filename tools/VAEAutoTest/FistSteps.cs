using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Fist weapons on both hands of both bodies, in armour and out of it, and in every pose that moves the hands.
    internal static class FistSteps {
        private static readonly string[] Armors = { "", "ArmorBronzeChest", "ArmorIronChest", "ArmorWolfChest", "ArmorPaddedCuirass", "ArmorCarapaceChest", "ArmorFlametalChest", "ArmorFenringChest" };
        private static Player Me => Player.m_localPlayer;

        private static WeaponBuild Build(int i, PartMaterial material) => Families.Sound(new WeaponBuild(WeaponType.Fist, new PartChoice(i % 4, material), new PartChoice(i % 6, material),
            new PartChoice(i / 2 % 4, material), new PartChoice((i + 1) % 6, material), i % 2 == 0 ? Gem.Ruby : Gem.None));

        private static void Wear(ItemDrop.ItemData main, ItemDrop.ItemData off, string armor) {
            Me.UnequipAllItems();
            if (armor != "") { Me.EquipItem(Arena.Give(armor)); }
            Me.EquipItem(main);
            if (off != null) { DualSteps.ToOffHand(off); }
        }

        // Every metal and head by themselves, and on the hand beside the game's own.
        internal static IEnumerator Looks() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter();
            yield return new WaitForSeconds(12f);
            IEnumerator Sheet(string name, Func<int, WeaponBuild> build) => LookSteps.Sheet(name, Enumerable.Range(0, 8).Select(i => LookSteps.Ours(build(i), 1)), 0.2f, 0f, 1f, 0.05f, 0.9f, worn: true);
            yield return Sheet("fists_parts", i => Build(i, PartMaterial.Iron));
            yield return Sheet("fists_metals", i => Build(i, Families.Metals[i]));
            for (int head = 0; head < 4; head++) {
                yield return Sheet($"fist_heads{head}", i => WeaponBuild.Default(WeaponType.Fist, Families.Metals[i]).With(0, new PartChoice(head, Families.Metals[i])));
            }

            AutoTest.RunCommand("tod 0.4");
            IEnumerator Shown(string name, ItemDrop.ItemData fist) {
                Wear(fist, null, "");
                yield return new WaitForSeconds(2f);
                yield return Hand("fist_hand_" + name, Me.m_visEquipment.m_rightHand, 1f);
                Me.GetInventory().RemoveAll();
            }
            foreach (string prefab in new[] { "FistBjornClaw", "FistFenrirClaw", "FistBjornUndeadClaw", "FistGold" }) { yield return Shown("game_" + prefab, Arena.Give(prefab)); }
            for (int i = 0; i < 8; i++) { yield return Shown(Families.Metals[i].ToString(), CoreSteps.Give(Build(i, Families.Metals[i]))); }
            Arena.Leave();
        }

        internal static IEnumerator Worn() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.4");
            yield return Arena.Enter();
            // Until the last weather is gone.
            yield return new WaitForSeconds(12f);
            int body = Me.GetPlayerModel();
            foreach (int model in new[] { 0, 1 }) {
                Me.SetPlayerModel(model);
                for (int i = 0; i < Armors.Length; i++) {
                    Me.GetInventory().RemoveAll();
                    Wear(CoreSteps.Give(Build(i, Families.Metals[i % 8])), CoreSteps.Give(Build(i + 1, Families.Metals[(i + 3) % 8])), Armors[i]);
                    yield return new WaitForSeconds(2f);
                    string name = $"worn{model}_{(Armors[i] == "" ? "bare" : Armors[i])}";
                    yield return Hand(name + "_right", Me.m_visEquipment.m_rightHand, 1f);
                    // With the sun on the other side.
                    AutoTest.RunCommand("tod 0.6");
                    yield return Hand(name + "_left", Me.m_visEquipment.m_leftHand, -1f);
                    AutoTest.RunCommand("tod 0.4");
                    if (i == 0) { yield return Poses($"pose{model}_"); }
                }
            }
            Me.SetPlayerModel(0);
            Me.GetInventory().RemoveAll();
            Wear(Arena.Give("FistFenrirClaw"), null, "");
            yield return new WaitForSeconds(2f);
            yield return Hand("worn0_game_right", Me.m_visEquipment.m_rightHand, 1f);
            yield return Poses("pose0_game_");
            Me.SetPlayerModel(body);
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // From the outside of the hand and a little ahead of it. side: 1 for the right one, -1 for the left. The game fades out
        // the player close to the camera.
        internal static IEnumerator Hand(string name, Transform hand, float side) {
            Vector3 at = hand.position + hand.right * 0.02f;
            yield return LookSteps.Photo(name, at + Me.transform.right * (side * 0.5f) + Me.transform.forward * 0.32f + Vector3.up * 0.1f, at, 6f);
        }

        private static IEnumerator Poses(string name) {
            Vector3 front = Me.transform.forward * 1.9f + Me.transform.right * 1.3f;
            yield return LookSteps.Portrait(name + "idle", front, 1.6f, 0.8f);
            yield return Held(name + "block", front, animator => animator.SetBool("blocking", true));
            yield return Held(name + "run", front, animator => animator.SetFloat("forward_speed", 7f));
            foreach (string punch in new[] { "unarmed_attack0", "unarmed_attack1", "unarmed_kick", "dual_knives0", "dualaxes0" }) {
                Me.m_zanim.SetTrigger(punch);
                yield return new WaitForSeconds(0.12f);
                yield return LookSteps.Portrait(name + punch, front, 1.6f, 0.8f);
                yield return new WaitForSeconds(2f);
            }
        }

        private static IEnumerator Held(string name, Vector3 from, Action<Animator> pose) {
            bool held = true;
            IEnumerator Hold() { while (held) { pose(Me.m_animator); yield return null; } }
            Me.StartCoroutine(Hold());
            yield return new WaitForSeconds(0.8f);
            yield return LookSteps.Portrait(name, from, 1.6f, 0.8f);
            held = false;
            yield return new WaitForSeconds(0.5f);
        }
    }
}
