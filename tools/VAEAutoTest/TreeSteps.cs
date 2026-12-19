using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;
using Object = UnityEngine.Object;

namespace VAEAutoTest {

    // What each axe does to trees next to the game's own, which trees refuse it, and how a combo goes on wood.
    internal static class TreeSteps {
        private static Player Me => Player.m_localPlayer;
        private static readonly string[] trees = { "Beech1", "Birch1", "Oak1", "YggaShoot1" };
        private const float Endless = 100000f;

        internal static IEnumerator Run() {
            Harmony harmony = new Harmony("vae.autotest.trees");
            Arena.PinDamage(harmony);
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter();
            Me.m_baseStamina = 5000f;
            yield return new WaitForSeconds(1.5f);

            List<string>[] hits = { new List<string>(), new List<string>() };
            // Battleaxes fell what the game's of their tier fell; greatswords and sledges, like the game's, fell nothing.
            IEnumerable<(WeaponType, PartMaterial, string)> plains = Families.Metals.Select(material => (WeaponType.Axe, material,
                material switch { PartMaterial.Bronze => "AxeBronze", PartMaterial.Iron => "AxeIron", PartMaterial.BlackMetal => "AxeBlackMetal", PartMaterial.Mistlands => "AxeJotunBane", PartMaterial.Gold => "AxeGold", _ => null }))
                .Concat(new[] {
                    (WeaponType.Battleaxe, PartMaterial.Iron, "Battleaxe"), (WeaponType.Battleaxe, PartMaterial.Silver, "BattleaxeCrystal"), (WeaponType.Battleaxe, PartMaterial.BlackMetal, "BattleaxeBlackmetal"),
                    (WeaponType.Battleaxe, PartMaterial.Mistlands, "BattleaxeSkullSplittur"), (WeaponType.Battleaxe, PartMaterial.Gold, "BattleaxeGold"),
                    (WeaponType.Greatsword, PartMaterial.BlackMetal, "THSwordKrom"), (WeaponType.Sledge, PartMaterial.Iron, "SledgeIron"),
                });
            foreach ((WeaponType type, PartMaterial material, string game) in plains) {
                WeaponBuild plain = WeaponBuild.Default(type, material);
                string name = type == WeaponType.Axe ? material.ToString() : $"{material} {type}";
                yield return Fell(hits[0], () => CoreSteps.Give(plain, 1));
                if (game != null) {
                    yield return Fell(hits[1], () => Arena.Give(game));
                    bool same = hits[0].SequenceEqual(hits[1]);
                    if (same == false) { AutoTest.Fail($"trees {name}: {string.Join(" ", hits[0])}, the game's {string.Join(" ", hits[1])}"); }
                }
                AutoTest.Log($"trees {name}: {Row(hits[0])}{(game == null ? "" : $"; {game}: {Row(hits[1])}")}");
            }
            for (int head = 0; head < 4; head++) {
                WeaponBuild build = WeaponBuild.Default(WeaponType.Axe, PartMaterial.Iron).With(0, new PartChoice(head, PartMaterial.Iron));
                yield return Fell(hits[0], () => CoreSteps.Give(build, 1));
                AutoTest.Log($"trees iron {Axe.Definition.Components[0].Shapes[head]}: {Row(hits[0])}");
            }

            Type armory = AccessTools.TypeByName("ValheimArmory.patches.AxeTreeCombo");
            ConfigEntry<bool> keeps = (ConfigEntry<bool>)AccessTools.Field(armory, "AxesKeepCombo").GetValue(null);
            bool before = keeps.Value;
            foreach (bool keep in new[] { false, true }) {
                keeps.Value = keep;
                yield return Combo(keep);
            }
            keeps.Value = before;

            harmony.UnpatchSelf();
            Me.m_baseStamina = 75f;
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        private static string Row(List<string> hits) => string.Join(", ", trees.Zip(hits, (tree, count) => $"{tree} {count}"));

        private static TreeBase Plant(string prefab) {
            TreeBase tree = Object.Instantiate(ZNetScene.instance.GetPrefab(prefab)).GetComponent<TreeBase>();
            // Would drop it to the ground far below the platform.
            if (tree.TryGetComponent(out StaticPhysics physics)) { physics.enabled = false; }
            Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
            // An oak's trunk is wide, and a battleaxe swing that starts inside it goes out on the other side.
            tree.transform.position = Me.transform.position + Vector3.forward * (prefab == "Oak1" ? 2.6f : 1.8f);
            tree.m_nview.GetZDO().Set(ZDOVars.s_health, Endless);
            return tree;
        }

        private static float Taken(TreeBase tree) => Endless - tree.m_nview.GetZDO().GetFloat(ZDOVars.s_health, Endless);

        // One swing at each tree, and how many like it would fell it.
        private static IEnumerator Fell(List<string> hits, Func<ItemDrop.ItemData> give) {
            hits.Clear();
            Me.EquipItem(give());
            yield return new WaitForSeconds(1f);
            foreach (string name in trees) {
                TreeBase tree = Plant(name);
                yield return new WaitForSeconds(0.3f);
                Me.m_stamina = Me.GetMaxStamina();
                Attack last = Me.m_currentAttack;
                for (float until = Time.time + 3f; Time.time < until && (Me.m_currentAttack == last || Me.m_currentAttack == null);) {
                    Me.m_queuedAttackTimer = 0.5f;
                    yield return null;
                }
                Me.m_queuedAttackTimer = 0f;
                yield return new WaitForSeconds(0.5f);
                while (Me.InAttack()) { yield return null; }
                yield return new WaitForSeconds(0.3f);
                float taken = Taken(tree);
                hits.Add(taken <= 0f ? "never" : Mathf.CeilToInt(tree.m_health / taken).ToString());
                ZNetScene.instance.Destroy(tree.gameObject);
            }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
        }

        // The game starts an axe's combo over on wood, unless Armory is told to let it go on.
        private static IEnumerator Combo(bool keep) {
            Me.EquipItem(CoreSteps.Give(WeaponBuild.Default(WeaponType.Axe, PartMaterial.Iron), 1));
            yield return new WaitForSeconds(1f);
            TreeBase oak = Plant("Oak1");
            Me.m_stamina = Me.GetMaxStamina();
            List<string> combo = MovesetSettings.Of(Me).Combo.Select(swing => swing.Animation).ToList(), swung = new List<string>();
            Attack last = Me.m_currentAttack;
            for (float until = Time.time + 12f; Time.time < until && swung.Count < combo.Count * 2;) {
                Me.m_queuedAttackTimer = 0.5f;
                Me.m_lookYaw = Quaternion.identity;
                Me.m_lookDir = Vector3.forward;
                if (Me.m_currentAttack != null && Me.m_currentAttack != last) {
                    last = Me.m_currentAttack;
                    swung.Add(last.m_attackAnimation);
                }
                yield return null;
            }
            Me.m_queuedAttackTimer = 0f;
            yield return new WaitForSeconds(1.5f);
            List<string> want = keep ? combo.Concat(combo).ToList() : Enumerable.Repeat(combo[0], combo.Count * 2).ToList();
            bool same = swung.SequenceEqual(want) && Taken(oak) > 0f;
            AutoTest.Log($"trees combo with Armory's setting {(keep ? "on" : "off")}: {(same ? "ok" : $"FAILED, {string.Join(" ", swung)}, {Taken(oak)} taken")}");
            if (same == false) { AutoTest.Fail($"trees: combo on wood with Armory's setting {keep}: {string.Join(" ", swung)}"); }
            ZNetScene.instance.Destroy(oak.gameObject);
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
        }
    }
}
