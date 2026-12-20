using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;
using ValConfig = ValheimArmoryEvolution.ValConfig;

namespace VAEAutoTest {

    // Puts weapons in both hands in every way a player can, and checks what ends up where.
    internal static class DualSteps {
        private static Player Me => Player.m_localPlayer;
        private static bool keyHeld;

        // Uses an item as from the inventory, with the off hand key held or not.
        private static IEnumerator UseAndWait(ItemDrop.ItemData item, bool key = false) {
            keyHeld = key;
            Me.ToggleEquipped(item);
            keyHeld = false;
            yield return new WaitForSeconds(item.m_shared.m_equipDuration + 0.8f);
        }

        internal static void ToOffHand(ItemDrop.ItemData item) {
            AccessTools.Method(typeof(DualWield), "Mark").Invoke(null, new object[] { item, true });
            Me.EquipItem(item);
        }

        private static void Holds(string what, ItemDrop.ItemData right, ItemDrop.ItemData left) {
            string Name(ItemDrop.ItemData item) => item == null ? "nothing" : item.m_dropPrefab.name;
            bool good = Me.m_rightItem == right && Me.m_leftItem == left && (right == null || right.m_equipped) && (left == null || left.m_equipped)
                && Me.GetInventory().GetAllItems().All(item => item.m_equipped == (item == right || item == left));
            AutoTest.Log($"dual {what}: {(good ? "ok" : "FAILED")}, right {Name(Me.m_rightItem)}, left {Name(Me.m_leftItem)}");
            if (good == false) { AutoTest.Fail($"dual {what}: right {Name(Me.m_rightItem)}, left {Name(Me.m_leftItem)}, want {Name(right)} and {Name(left)}"); }
        }

        private static void KeyHeld(ref bool __result) => __result = keyHeld;

        private static string Hint(GameObject hints) {
            Transform row = hints.transform.Find("Keyboard/" + OffHandHint.RowName);
            if (row == null || row.gameObject.activeInHierarchy == false) { return "none"; }
            return string.Join(" ", row.GetComponentsInChildren<TMPro.TMP_Text>().Select(text => text.text));
        }

        private static void Hinted(string what, GameObject hints, string want) {
            string got = Hint(hints);
            AutoTest.Log($"hint {what}: {(got == want ? "ok" : "FAILED")}, {got}");
            if (got != want) { AutoTest.Fail($"hint {what}: got '{got}', want '{want}'"); }
        }

        // The row of the off hand key in the game's key hints, in the hand and in the inventory.
        internal static IEnumerator Hints() {
            KeyHints hints = KeyHints.instance;
            Harmony harmony = HoldKey();
            Me.SetGodMode(true);
            yield return Arena.Enter();
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            string key = ZInput.KeyCodeToDisplayName(ValConfig.OffHandKey.Value);
            ItemDrop.ItemData sword = Arena.Give("blade1");
            yield return UseAndWait(sword);
            Hinted("one weapon and no other", hints.m_combatHints, "none");
            ItemDrop.ItemData axe = Arena.Give("AxeIron");
            yield return null;
            Hinted("a second on the bar", hints.m_combatHints, $"Off hand {key} + 2");
            AutoTest.Shot("hint_offhand");
            ValConfig.FillOffHand.Value = true;
            yield return null;
            Hinted("off hand filled first", hints.m_combatHints, $"Main hand {key} + 2");
            ValConfig.FillOffHand.Value = false;
            ValConfig.DualWielding.Value = false;
            yield return null;
            Hinted("dual wielding off", hints.m_combatHints, "none");
            ValConfig.DualWielding.Value = true;
            Me.GetInventory().MoveItemToThis(Me.GetInventory(), axe, 1, 3, 2);
            yield return null;
            Hinted("second not on the bar", hints.m_combatHints, "none");
            InventoryGui.instance.Show(null);
            yield return new WaitForSeconds(0.5f);
            Hinted("in the inventory", hints.m_inventoryHints, $"Off hand {key} + Mouse-2");
            AutoTest.Shot("hint_inventory");
            InventoryGui.instance.Hide();
            yield return UseAndWait(axe, key: true);
            yield return null;
            Hinted("two held", hints.m_combatHints, $"Swap hands {key} + 1");
            AutoTest.Shot("hint_swap");
            harmony.UnpatchSelf();
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
        }

        private static Harmony HoldKey() {
            Harmony harmony = new Harmony("vae.autotest.dual");
            harmony.Patch(AccessTools.PropertyGetter(typeof(DualWield), "KeyHeld"), postfix: new HarmonyMethod(typeof(DualSteps), nameof(KeyHeld)));
            return harmony;
        }

        internal static IEnumerator Run() {
            Harmony harmony = HoldKey();
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter();

            // Armory's crafted pairs give way to this mod.
            List<Recipe> pairs = ObjectDB.instance.m_recipes.Where(recipe => recipe != null && recipe.m_item != null && recipe.m_item.name.StartsWith("VADual_")).ToList();
            AutoTest.Log($"dual: {pairs.Count} crafted pairs in Armory, {pairs.Count(recipe => recipe.m_enabled)} can be crafted");
            if (pairs.Any(recipe => recipe.m_enabled)) { AutoTest.Fail("dual: Armory's pairs can still be crafted"); }

            ItemDrop.ItemData sword = Arena.Give("blade1"), axe = Arena.Give("AxeIron"), armory = Arena.Give("VABonemassSword");
            ItemDrop.ItemData shield = Arena.Give("ShieldBanded"), torch = Arena.Give("Torch"), great = Arena.Give("THSwordKrom"), spear = Arena.Give("SpearBronze"), food = Arena.Give("CookedMeat");
            yield return UseAndWait(sword);
            Holds("one weapon", sword, null);
            yield return UseAndWait(axe);
            Holds("second without the key", axe, null);
            yield return UseAndWait(sword, key: true);
            Holds("second with the key", axe, sword);
            yield return UseAndWait(axe, key: true);
            Holds("key on the main weapon swaps", sword, axe);
            yield return UseAndWait(armory);
            Holds("another main weapon keeps the off hand", armory, axe);
            yield return UseAndWait(sword, key: true);
            Holds("another off hand weapon", armory, sword);
            AutoTest.Log($"dual state: {Me.m_animator.GetInteger("statei")}, want {(int)ItemDrop.ItemData.AnimationState.DualAxes}");
            if (Me.m_animator.GetInteger("statei") != (int)ItemDrop.ItemData.AnimationState.DualAxes) { AutoTest.Fail("dual: not standing as with dual axes"); }

            float skill = Me.GetSkillFactor(Skills.SkillType.Blocking);
            ItemDrop.ItemData best = sword.GetBlockPower(skill) >= armory.GetBlockPower(skill) ? sword : armory;
            AutoTest.Log($"dual blocks with {Me.GetCurrentBlocker().m_dropPrefab.name}: {sword.GetBlockPower(skill):0.0} and {armory.GetBlockPower(skill):0.0}");
            if (Me.GetCurrentBlocker() != best) { AutoTest.Fail("dual: blocks with the weaker weapon"); }

            Me.HideHandItems();
            yield return new WaitForSeconds(1.5f);
            Holds("sheathed", null, null);
            yield return Portrait("dual_back", behind: true);
            Me.ShowHandItems();
            yield return new WaitForSeconds(1.5f);
            Holds("drawn", armory, sword);

            Me.GetFoods().Clear();
            Me.ConsumeItem(Me.GetInventory(), food);
            yield return new WaitForSeconds(0.2f);
            AutoTest.Log($"dual while eating: right {Me.m_rightItem?.m_dropPrefab.name ?? "nothing"}, left {Me.m_leftItem?.m_dropPrefab.name ?? "nothing"}");
            yield return new WaitForSeconds(5f);
            if (Me.GetInventory().ContainsItem(food)) { Me.GetInventory().RemoveItem(food); }
            Holds("after eating", armory, sword);

            yield return UseAndWait(shield);
            Holds("shield takes the off hand", armory, shield);
            yield return UseAndWait(sword, key: true);
            Holds("weapon takes the shield's place", armory, sword);
            yield return UseAndWait(torch);
            Holds("torch takes the off hand", armory, torch);
            yield return UseAndWait(sword, key: true);
            Holds("weapon takes the torch's place", armory, sword);
            yield return UseAndWait(great);
            Holds("two-handed weapon takes both", great, null);
            yield return UseAndWait(sword, key: true);
            Holds("key with a two-handed weapon", sword, null);
            yield return UseAndWait(armory, key: true);
            yield return UseAndWait(spear);
            Holds("spear takes both", spear, null);
            yield return UseAndWait(sword, key: true);
            Holds("key with a spear", sword, null);
            ItemDrop.ItemData bow = CoreSteps.Give(WeaponBuild.Default(WeaponType.Longbow, PartMaterial.Iron));
            yield return UseAndWait(bow, key: true);
            Holds("a bow takes both, with the key too", null, bow);
            yield return UseAndWait(sword, key: true);
            Holds("key with a bow", sword, null);
            yield return UseAndWait(armory, key: true);
            yield return UseAndWait(bow);
            Holds("a bow after two weapons", null, bow);
            ItemDrop.ItemData crossbow = CoreSteps.Give(WeaponBuild.Default(WeaponType.LightCrossbow, PartMaterial.Iron));
            yield return UseAndWait(crossbow, key: true);
            Holds("a crossbow takes both, with the key too", null, crossbow);
            yield return UseAndWait(sword, key: true);
            Holds("key with a crossbow", sword, null);
            yield return UseAndWait(armory, key: true);
            yield return UseAndWait(crossbow);
            Holds("a crossbow after two weapons", null, crossbow);
            yield return UseAndWait(sword);
            yield return UseAndWait(armory, key: true);
            yield return UseAndWait(sword);
            Holds("main weapon put away", armory, null);
            yield return UseAndWait(sword, key: true);
            yield return UseAndWait(sword);
            Holds("off hand weapon put away", armory, null);
            yield return UseAndWait(sword, key: true);

            Me.UnequipAllItems();
            ValConfig.FillOffHand.Value = true;
            yield return UseAndWait(sword);
            yield return UseAndWait(armory);
            Holds("a free off hand fills by itself", sword, armory);
            yield return UseAndWait(axe);
            Holds("a full one does not", axe, armory);
            yield return UseAndWait(armory);
            yield return UseAndWait(sword, key: true);
            Holds("the key then picks the main hand", sword, null);
            yield return UseAndWait(bow);
            Holds("with Fill Off Hand a bow still takes both", null, bow);
            yield return UseAndWait(sword);
            Holds("a weapon after a bow fills no off hand", sword, null);
            yield return UseAndWait(crossbow);
            Holds("with Fill Off Hand a crossbow still takes both", null, crossbow);
            yield return UseAndWait(sword);
            Holds("a weapon after a crossbow fills no off hand", sword, null);
            ValConfig.FillOffHand.Value = false;
            Me.UnequipAllItems();
            yield return UseAndWait(armory);
            yield return UseAndWait(sword, key: true);

            // What saving and loading a character does to its inventory.
            ZPackage saved = new ZPackage();
            Me.GetInventory().Save(saved);
            Me.UnequipAllItems();
            Holds("everything put away", null, null);
            saved.SetPos(0);
            Me.GetInventory().Load(saved);
            Me.EquipInventoryItems();
            yield return new WaitForSeconds(1f);
            ItemDrop.ItemData Find(string prefab) => Me.GetInventory().GetAllItems().First(item => item.m_dropPrefab.name == prefab);
            (sword, armory) = (Find(sword.m_dropPrefab.name), Find(armory.m_dropPrefab.name));
            Holds("after a reload", armory, sword);

            yield return UseAndWait(Find("AxeIron"));
            yield return Portrait("dual_hand", behind: false);
            yield return Wear();

            Me.UnequipAllItems();
            ItemDrop.ItemData knife = Arena.Give("KnifeSilver"), second = Arena.Give("KnifeBlackMetal"), butcher = Arena.Give("KnifeButcher");
            yield return UseAndWait(knife);
            yield return UseAndWait(butcher, key: true);
            Holds("a butcher knife pairs with nothing", butcher, null);
            yield return UseAndWait(knife);
            yield return UseAndWait(second, key: true);
            Holds("two knives", knife, second);
            Me.HideHandItems();
            yield return new WaitForSeconds(1.5f);
            yield return Portrait("dual_hips", behind: true);
            yield return Portrait("dual_hips_front", behind: false);
            Me.ShowHandItems();
            yield return new WaitForSeconds(1.5f);
            yield return Portrait("dual_knives", behind: false);
            yield return Wear();

            ItemDrop.ItemData forged = CoreSteps.Give(CoreSteps.MixedKnife);
            yield return UseAndWait(forged, key: true);
            Holds("a forged knife beside the game's", knife, forged);
            yield return Portrait("dual_forged_knife", behind: false);
            Me.HideHandItems();
            yield return new WaitForSeconds(1.5f);
            yield return Portrait("dual_forged_hips", behind: true);
            Me.ShowHandItems();
            yield return new WaitForSeconds(1.5f);

            Me.UnequipAllItems();
            ItemDrop.ItemData claws = CoreSteps.Give(CoreSteps.MixedFist), knuckles = Arena.Give("fisthead0"), game = Arena.Give("FistFenrirClaw");
            shield = Arena.Give("ShieldBanded");
            yield return UseAndWait(claws);
            yield return UseAndWait(knuckles);
            Holds("a second fist fills the free hand by itself", claws, knuckles);
            int stance = Me.m_animator.GetInteger("statei");
            AutoTest.Log($"dual stance of two fists: {stance}, want {(int)ItemDrop.ItemData.AnimationState.Unarmed}");
            if (stance != (int)ItemDrop.ItemData.AnimationState.Unarmed) { AutoTest.Fail("dual: two fists do not stand like a fist fighter"); }
            yield return Wear();
            yield return UseAndWait(claws, key: true);
            Holds("the key swaps two fists", knuckles, claws);
            yield return UseAndWait(shield);
            Holds("a shield takes the off hand's fist's place", knuckles, shield);
            yield return UseAndWait(claws);
            Holds("another fist beside a shield changes the main one", claws, shield);
            yield return UseAndWait(knife, key: true);
            Holds("a knife beside a fist", claws, knife);
            yield return Portrait("dual_fist_knife", behind: false);
            yield return UseAndWait(sword);
            yield return UseAndWait(claws, key: true);
            Holds("a fist beside a sword", sword, claws);
            yield return Wear();
            yield return UseAndWait(game, key: true);
            Holds("the game's fists take both hands", game, null);
            Me.UnequipAllItems();
            ValConfig.DualWielding.Value = false;
            yield return UseAndWait(claws);
            yield return UseAndWait(knuckles);
            Holds("with dual wielding off, one fist", knuckles, null);
            ValConfig.DualWielding.Value = true;

            yield return Spears(sword, knife, claws);
            yield return TwoHanded(sword, knife, claws, CoreSteps.MixedAtgeir, "AtgeirIron", "atgeir");
            yield return TwoHanded(sword, knife, claws, CoreSteps.MixedGreatsword, "THSwordKrom", "greatsword");
            yield return TwoHanded(sword, knife, claws, CoreSteps.MixedBattleaxe, "Battleaxe", "battleaxe");
            yield return TwoHanded(sword, knife, claws, CoreSteps.MixedSledge, "SledgeIron", "sledge");

            Me.GetInventory().RemoveAll();
            Me.UnequipAllItems();
            harmony.UnpatchSelf();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // A spear pairs with no weapon, in either hand, by the key or by itself.
        private static IEnumerator Spears(ItemDrop.ItemData sword, ItemDrop.ItemData knife, ItemDrop.ItemData claws) {
            Me.UnequipAllItems();
            ItemDrop.ItemData spear = CoreSteps.Give(CoreSteps.MixedSpear), second = Arena.Give("spearhead0"), shield = Arena.Give("ShieldWood"), torch = Arena.Give("Torch");
            yield return UseAndWait(sword);
            yield return UseAndWait(knife, key: true);
            yield return UseAndWait(spear);
            Holds("a forged spear puts a pair away", spear, null);
            foreach ((string name, ItemDrop.ItemData other) in new[] { ("sword", sword), ("knife", knife), ("fist", claws), ("second spear", second) }) {
                yield return UseAndWait(other, key: true);
                Holds($"key on a {name} beside a spear", other, null);
                yield return UseAndWait(spear, key: true);
                Holds($"key on a spear beside a {name}", spear, null);
            }
            ValConfig.FillOffHand.Value = true;
            foreach ((string name, ItemDrop.ItemData other) in new[] { ("sword", sword), ("fist", claws), ("second spear", second) }) {
                yield return UseAndWait(other);
                Holds($"filling by itself, a {name} after a spear", other, null);
                yield return UseAndWait(spear);
                Holds($"filling by itself, a spear after a {name}", spear, null);
            }
            ValConfig.FillOffHand.Value = false;
            yield return UseAndWait(shield);
            Holds("a spear and a shield", spear, shield);
            yield return UseAndWait(shield);
            yield return UseAndWait(torch);
            Holds("a spear and a torch", spear, torch);
            yield return UseAndWait(second);
            Holds("another spear keeps the torch", second, torch);
            Me.UnequipAllItems();
        }

        // A two-handed weapon takes both hands and pairs with nothing, by the key or by itself. With a shield or a torch it
        // leaves in the hands what the game's own of its type leaves.
        private static IEnumerator TwoHanded(ItemDrop.ItemData sword, ItemDrop.ItemData knife, ItemDrop.ItemData claws, WeaponBuild build, string gamePrefab, string what) {
            Me.UnequipAllItems();
            ItemDrop.ItemData forged = CoreSteps.Give(build), game = Arena.Give(gamePrefab), shield = Arena.Give("ShieldWood"), torch = Arena.Give("Torch");
            yield return UseAndWait(sword);
            yield return UseAndWait(knife, key: true);
            yield return UseAndWait(forged);
            Holds($"a forged {what} puts a pair away", forged, null);
            foreach ((string name, ItemDrop.ItemData other) in new[] { ("sword", sword), ("knife", knife), ("fist", claws) }) {
                yield return UseAndWait(other, key: true);
                Holds($"key on a {name} beside a {what}", other, null);
                yield return UseAndWait(forged, key: true);
                Holds($"key on a {what} beside a {name}", forged, null);
            }
            ValConfig.FillOffHand.Value = true;
            foreach ((string name, ItemDrop.ItemData other) in new[] { ("sword", sword), ("fist", claws) }) {
                yield return UseAndWait(other);
                Holds($"filling by itself, a {name} after a {what}", other, null);
                yield return UseAndWait(forged);
                Holds($"filling by itself, a {what} after a {name}", forged, null);
            }
            ValConfig.FillOffHand.Value = false;
            string[] seen = new string[2];
            ItemDrop.ItemData[] both = { game, forged };
            for (int i = 0; i < 2; i++) {
                string Role(ItemDrop.ItemData item) => item == null ? "nothing" : item == both[i] ? what : item.m_dropPrefab.name;
                foreach (ItemDrop.ItemData first in new[] { shield, torch }) {
                    Me.UnequipAllItems();
                    yield return UseAndWait(first);
                    yield return UseAndWait(both[i]);
                    seen[i] += $"{first.m_dropPrefab.name} then {what}: {Role(Me.m_rightItem)} and {Role(Me.m_leftItem)}; ";
                    yield return UseAndWait(first);
                    seen[i] += $"then {first.m_dropPrefab.name}: {Role(Me.m_rightItem)} and {Role(Me.m_leftItem)}; ";
                }
            }
            AutoTest.Log($"dual a forged {what} with a shield or a torch: {(seen[1] == seen[0] ? "ok" : "FAILED")}, {seen[1]}the game's: {seen[0]}");
            if (seen[1] != seen[0]) { AutoTest.Fail($"dual a forged {what} with a shield or a torch: {seen[1]}the game's {gamePrefab}: {seen[0]}"); }
            Me.UnequipAllItems();
            foreach (ItemDrop.ItemData item in new[] { forged, game, shield, torch }) { Me.GetInventory().RemoveItem(item); }
        }

        // Dies with a weapon in each hand and a spear in the bag, and fetches all of them from the grave.
        internal static IEnumerator Death() {
            Me.SetGodMode(false);
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            ItemDrop.ItemData main = CoreSteps.Give(CoreSteps.MixedMace), off = CoreSteps.Give(CoreSteps.Mixed);
            CoreSteps.Give(CoreSteps.MixedSpear);
            Me.EquipItem(main);
            ToOffHand(off);
            yield return new WaitForSeconds(1.5f);
            Holds("before dying", main, off);
            Player dead = Me;
            Vector3 where = Me.transform.position;
            AutoTest.RunCommand("die");
            for (float until = Time.time + 60f; Time.time < until && (Me == null || Me == dead || Me.IsDead());) { yield return null; }
            if (Me == null || Me == dead) { AutoTest.Fail("death: the player did not come back"); yield break; }
            yield return new WaitForSeconds(3f);
            AutoTest.Log($"death: came back {Vector3.Distance(where, Me.transform.position):0} m away with {Me.GetInventory().GetAllItems().Count(item => WeaponItems.TryGetBuild(item, out _))} of our weapons");
            Holds("after dying", null, null);
            Me.TeleportTo(where, Me.transform.rotation, distantTeleport: true);
            yield return new WaitForSeconds(1f);
            while (Me.IsTeleporting()) { yield return null; }
            yield return new WaitForSeconds(2f);

            TombStone grave = Object.FindObjectsByType<TombStone>(FindObjectsSortMode.None).OrderBy(stone => Vector3.Distance(stone.transform.position, where)).FirstOrDefault();
            if (grave == null) { AutoTest.Fail("death: no grave"); yield break; }
            grave.Interact(Me, false, false);
            yield return new WaitForSeconds(2f);
            ItemDrop.ItemData Back(WeaponBuild build) => Me.GetInventory().GetAllItems().FirstOrDefault(item => WeaponItems.TryGetBuild(item, out WeaponBuild has) && has == build && item.m_quality == 3);
            (main, off) = (Back(CoreSteps.MixedMace), Back(CoreSteps.Mixed));
            if (main == null || off == null) { AutoTest.Fail($"death: back from the grave are {main} and {off}"); yield break; }
            if (Back(CoreSteps.MixedSpear) is not ItemDrop.ItemData spear) { AutoTest.Fail("death: the spear is not in the grave"); yield break; }
            yield return UseAndWait(spear);
            Holds("the spear, from the grave", spear, null);
            yield return UseAndWait(off);
            Holds("what was in the off hand, from the grave", off, null);
            yield return UseAndWait(main);
            Holds("the main weapon, from the grave", main, null);
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Me.SetGodMode(true);
        }

        // Each weapon wears and trains its own skill.
        private static IEnumerator Wear() {
            Character target = Arena.Spawn("Troll", new Vector3(0f, 0f, -5.6f));
            target.m_body.isKinematic = true;
            ItemDrop.ItemData right = Me.m_rightItem, left = Me.m_leftItem;
            right.m_durability = left.m_durability = 100f;
            float Skill(ItemDrop.ItemData weapon) { Skills.Skill s = Me.GetSkills().GetSkill(weapon.m_shared.m_skillType); return s.m_level * 1000f + s.m_accumulator; }
            float rightSkill = Skill(right), leftSkill = Skill(left);
            for (float until = Time.time + 4f; Time.time < until;) {
                Me.m_queuedAttackTimer = 0.5f;
                Me.m_stamina = Me.GetMaxStamina();
                Me.m_lookYaw = Quaternion.identity;
                Me.m_lookDir = Vector3.forward;
                yield return null;
            }
            Me.m_queuedAttackTimer = 0f;
            yield return new WaitForSeconds(2f);
            AutoTest.Log($"dual wear: {right.m_dropPrefab.name} {100f - right.m_durability:0.0}, {left.m_dropPrefab.name} {100f - left.m_durability:0.0}; skill {Skill(right) - rightSkill:0.0} {right.m_shared.m_skillType}, {Skill(left) - leftSkill:0.0} {left.m_shared.m_skillType}");
            if (right.m_durability >= 100f || left.m_durability >= 100f) { AutoTest.Fail("dual: a weapon did not wear"); }
            if (Skill(right) <= rightSkill || Skill(left) <= leftSkill) { AutoTest.Fail("dual: a weapon trained nothing"); }
        }

        private static IEnumerator Portrait(string name, bool behind) {
            Vector3 middle = Me.transform.position + Vector3.up;
            Vector3 from = middle + Me.transform.forward * (behind ? -2.1f : 2.3f) + Me.transform.right * 0.5f + Vector3.up * 0.3f;
            yield return LookSteps.Photo(name, from, middle);
        }
    }
}
