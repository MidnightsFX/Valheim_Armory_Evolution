using HarmonyLib;
using System.Collections;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Throws spears: what they do, how they fly, what is left where they land, and how the hold on them changes.
    internal static class SpearSteps {
        private static Player Me => Player.m_localPlayer;
        private static Projectile flying;
        private static float launched, speed;

        private static WeaponBuild Iron(int head, int collar = 0, int shaft = 0, int butt = 0, Gem gem = Gem.None) =>
            new WeaponBuild(WeaponType.Spear, new PartChoice(head, PartMaterial.Iron), new PartChoice(collar, PartMaterial.Iron), WeaponCatalog.Of(WeaponType.Spear).Components[2].Beside(shaft, PartMaterial.Iron), new PartChoice(butt, PartMaterial.Iron), gem);

        internal static IEnumerator Throws() {
            Harmony harmony = Begin();
            yield return Arena.Enter();
            float game = 0f;
            foreach ((string name, WeaponBuild? build) in new (string, WeaponBuild?)[] {
                ("the game's", null), ("leaf", Iron(1)), ("javelin", Iron(0)), ("winged", Iron(2)), ("hewing", Iron(3)), ("ranseur", Iron(4)), ("dragon", Iron(5)), ("leaf with feathers", Iron(1, collar: 3)), ("long leaf", Iron(1, shaft: 3)),
            }) {
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                Character troll = Arena.Spawn("Troll", new Vector3(0f, 0f, 2f));
                troll.m_body.isKinematic = true;
                troll.m_staggerDamageFactor = 0f;
                float dealt = 0f;
                troll.m_onDamaged += (damage, _) => dealt += damage;
                ItemDrop.ItemData spear = build == null ? Arena.Give("SpearElderbark") : CoreSteps.Give(build.Value, 1);
                spear.m_durability = 60f;
                Me.EquipItem(spear);
                yield return new WaitForSeconds(1.5f);
                float stamina = spear.m_shared.m_secondaryAttack.m_attackStamina;
                yield return Throw();
                for (float until = Time.time + 3f; Time.time < until && flying != null;) { yield return null; }
                float flight = Time.time - launched;
                yield return new WaitForSeconds(1f);
                if (build == null) { game = dealt; }
                ItemDrop drop = Lying();
                AutoTest.Log($"throw {name}: {dealt:0.0} damage ({dealt / game:0.00} of the game's), {speed:0.0} m/s, {flight:0.00} s in the air, {stamina:0.0} stamina, lies {(drop == null ? "nowhere" : $"{Vector3.Distance(drop.transform.position, troll.transform.position):0.0} m from the troll, durability {drop.m_itemData.m_durability:0}")}");
                if (dealt <= 0f) { AutoTest.Fail($"throw {name}: missed"); }
                if (drop == null) { AutoTest.Fail($"throw {name}: the spear is gone"); }
                else if (build != null && (WeaponItems.TryGetBuild(drop.m_itemData, out WeaponBuild landed) == false || landed != build)) { AutoTest.Fail($"throw {name}: what lies there is another weapon"); }
                Tidy();
                yield return new WaitForSeconds(0.5f);
            }

            yield return Return();
            yield return Films();
            harmony.UnpatchSelf();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        private static Harmony Begin() {
            Harmony harmony = new Harmony("vae.autotest.spears");
            WatchThrows(harmony);
            Arena.PinDamage(harmony);
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            return harmony;
        }

        private static ItemDrop Lying() => ItemDrop.s_instances.FirstOrDefault(Spear);

        private static bool Spear(ItemDrop drop) => drop.m_itemData.m_shared.m_skillType == Skills.SkillType.Spears;

        private static void Tidy() {
            foreach (ItemDrop drop in ItemDrop.s_instances.Where(Spear).ToList()) { drop.m_nview.Destroy(); }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Clear();
        }

        internal static void WatchThrows(Harmony harmony) {
            harmony.Patch(AccessTools.Method(typeof(Projectile), nameof(Projectile.Setup)), postfix: new HarmonyMethod(typeof(SpearSteps), nameof(Launched)));
        }

        internal static IEnumerator Throw(float up = 0f) {
            flying = null;
            Me.m_stamina = Me.GetMaxStamina();
            for (float until = Time.time + 4f; Time.time < until && flying == null;) {
                if (Me.InAttack() == false) { Me.m_queuedSecondAttackTimer = 0.5f; } else { Me.m_queuedSecondAttackTimer = 0f; }
                Me.m_lookYaw = Quaternion.identity;
                Me.m_lookDir = new Vector3(0f, up, 1f).normalized;
                yield return null;
            }
            Me.m_queuedSecondAttackTimer = 0f;
            if (flying == null) { AutoTest.Fail("throw: nothing left the hand"); }
        }

        private static void Launched(Projectile __instance, Character owner, Vector3 velocity) {
            if (owner != Me) { return; }
            flying = __instance;
            launched = Time.time;
            speed = velocity.magnitude;
        }

        // Thrown at the ground and walked over, it is back in the hand as it was.
        private static IEnumerator Return() {
            WeaponBuild build = CoreSteps.MixedSpear;
            Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
            ItemDrop.ItemData spear = CoreSteps.Give(build);
            ItemDrop.ItemData shield = Arena.Give("ShieldBanded");
            spear.m_durability = 77f;
            Me.EquipItem(spear);
            Me.EquipItem(shield);
            yield return new WaitForSeconds(1.5f);
            yield return Throw(-0.25f);
            yield return new WaitForSeconds(2f);
            ItemDrop drop = Lying();
            if (drop == null) { AutoTest.Fail("return: the spear is gone"); yield break; }
            Vector3 at = drop.transform.position;
            yield return LookSteps.Photo("throw_landed", at + new Vector3(2.2f, 1.1f, 0f), at, 2f);
            Player.m_enableAutoPickup = true;
            Arena.Place(Me, at - Arena.Floor, Vector3.forward);
            yield return new WaitForSeconds(2.5f);
            Player.m_enableAutoPickup = false;
            ItemDrop.ItemData held = Me.m_rightItem;
            bool same = held != null && WeaponItems.TryGetBuild(held, out WeaponBuild got) && got == build && held.m_quality == 3 && held.m_crafterName == "Smith" && Mathf.Abs(held.m_durability - 76f) < 1.1f && Me.m_leftItem == shield;
            AutoTest.Log($"return: {(same ? "ok" : "FAILED")}, in hand {held?.m_dropPrefab?.name ?? "nothing"}, durability {held?.m_durability:0.0}, quality {held?.m_quality}, beside {Me.m_leftItem?.m_dropPrefab?.name ?? "nothing"}");
            if (same == false) { AutoTest.Fail("return: the spear did not come back to the hand as it was"); }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
        }

        // Each gem works on what a thrown spear hits as it does on a stab, and is seen on the spear in the air.
        internal static IEnumerator Gems() {
            Harmony harmony = Begin();
            yield return Arena.Enter();
            foreach (Gem gem in System.Enum.GetValues(typeof(Gem))) {
                AutoTest.RunCommand("tod " + (gem < Gem.Bloodstone ? "0.4" : "0.76"));
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                PartMaterial material = Families.Metals.ElementAt((int)gem % Families.Metals.Count());
                WeaponBuild build = WeaponBuild.Default(WeaponType.Spear, material).With(0, new PartChoice((int)gem % 4, material)).With(gem);
                ItemDrop.ItemData spear = CoreSteps.Give(build, 1);
                Me.EquipItem(spear);
                Character target = Arena.Spawn("Troll", new Vector3(0f, 0f, 4f));
                target.m_body.isKinematic = true;
                yield return new WaitForSeconds(3f);
                // Nature marks one hit in five, as the game's own do.
                StatusEffect mark = spear.m_shared.m_attackStatusEffect;
                spear.m_shared.m_attackStatusEffectChance = 1f;
                yield return Throw(0.06f);
                if (flying == null) { continue; }
                WeaponAssembler shown = flying.GetComponentInChildren<WeaponAssembler>();
                bool same = shown != null && shown.Shown == build;
                // Held still in the air for its picture.
                yield return new WaitForSeconds(0.12f);
                flying.enabled = false;
                HitData.DamageTypes taken = flying.m_damage;
                yield return new WaitForSeconds(0.6f);
                Vector3 middle = flying.transform.position - flying.transform.forward * 0.45f;
                string effects = string.Join(" ", flying.m_hitEffects.m_effectPrefabs.Select(effect => effect.m_prefab.name));
                yield return LookSteps.Photo($"flight_{gem}", middle + new Vector3(1.5f, 0.15f, 0.5f), middle);
                flying.enabled = true;
                for (float until = Time.time + 3f; Time.time < until && flying != null;) { yield return null; }
                yield return new WaitForSeconds(0.3f);
                bool marked = mark == null || target.GetSEMan().HaveStatusEffect(mark.NameHash());
                AutoTest.Log($"throw gem {gem}: {(same ? "shown" : "NOT SHOWN")}, mark {(mark == null ? "none" : marked ? "ok" : "FAILED")}, {taken.GetTotalDamage():0.0} of {spear.GetDamage().GetTotalDamage():0.0} damage (fire {taken.m_fire:0.#} frost {taken.m_frost:0.#} lightning {taken.m_lightning:0.#} poison {taken.m_poison:0.#} spirit {taken.m_spirit:0.#}), lands with {effects}");
                if (same == false) { AutoTest.Fail($"throw with {gem}: the spear in the air shows other parts"); }
                if (marked == false) { AutoTest.Fail($"throw with {gem} left no mark"); }
                Tidy();
                yield return new WaitForSeconds(0.5f);
            }
            harmony.UnpatchSelf();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // What becomes of a spear that hits a wall or the sea, beside the game's own.
        internal static IEnumerator Ends() {
            foreach (PartMaterial material in Families.Metals) {
                Projectile ours = ThrownSpear.Prefab(material).GetComponent<Projectile>(), game = WeaponItems.SharedOf(WeaponCatalog.Of(WeaponType.Spear).Game.Tiers[material]).m_secondaryAttack.m_attackProjectile.GetComponent<Projectile>();
                string different = string.Join(", ", typeof(Projectile).GetFields().Where(field => field.IsStatic == false && Equals(field.GetValue(ours), field.GetValue(game)) == false).Select(field => field.Name));
                AutoTest.Log($"throw ends: {material} flies as the game's but for: {different}");
            }
            Harmony harmony = Begin();
            WeaponBuild build = CoreSteps.MixedSpear;
            bool Same(ItemDrop drop) => drop != null && WeaponItems.TryGetBuild(drop.m_itemData, out WeaponBuild landed) && landed == build && drop.m_itemData.m_quality == 3;

            yield return Arena.Enter();
            GameObject wall = Object.Instantiate(ZNetScene.instance.GetPrefab("stone_wall_4x2"), Arena.Floor + new Vector3(0f, 1.5f, 0f), Quaternion.identity);
            wall.GetComponent<WearNTear>().m_noSupportWear = false;
            foreach (bool game in new[] { true, false }) {
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                Me.EquipItem(game ? Arena.Give("SpearElderbark") : CoreSteps.Give(build));
                yield return new WaitForSeconds(1.5f);
                yield return Throw();
                yield return new WaitForSeconds(2f);
                ItemDrop drop = Lying();
                AutoTest.Log($"throw ends: {(game ? "the game's" : "ours")} at a wall lies {(drop == null ? "nowhere" : $"{Vector3.Distance(drop.transform.position, wall.transform.position):0.0} m from it")}");
                if (drop != null) { yield return LookSteps.Photo("throw_wall_" + (game ? "game" : "ours"), wall.transform.position + new Vector3(3f, 0.6f, -3f), wall.transform.position); }
                if (game == false && Same(drop) == false) { AutoTest.Fail("throw ends: the spear that hit a wall is not what lies there"); }
                Tidy();
                yield return new WaitForSeconds(0.5f);
            }
            ZNetScene.instance.Destroy(wall);
            Arena.Leave();
            yield return new WaitForSeconds(1f);

            // The nearest place with deep water for 50 m to the north.
            Vector3 home = Me.transform.position, sea = Vector3.zero;
            bool Deep(Vector3 at) => Enumerable.Range(2, 5).All(i => WorldGenerator.instance.GetHeight(at.x, at.z + i * 10f) < 22f);
            for (float far = 60f; far < 2500f && sea == Vector3.zero; far += 20f) {
                for (int i = 0; i < 24 && sea == Vector3.zero; i++) {
                    Vector3 at = home + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * far;
                    if (Deep(at)) { sea = at; }
                }
            }
            if (sea == Vector3.zero) { AutoTest.Fail("throw ends: no sea near"); yield break; }
            sea.y = 36f;
            AutoTest.Log($"throw ends: the sea is {Vector3.Distance(home, sea):0} m away");
            Me.TeleportTo(sea + Vector3.up * 2f, Quaternion.identity, distantTeleport: true);
            yield return Arena.Enter(sea);
            while (Me.IsTeleporting()) { yield return null; }
            yield return new WaitForSeconds(4f);
            foreach (bool game in new[] { true, false }) {
                Arena.Place(Me, new Vector3(0f, 0f, 29f), Vector3.forward);
                Me.EquipItem(game ? Arena.Give("SpearElderbark") : CoreSteps.Give(build));
                yield return new WaitForSeconds(1.5f);
                yield return Throw(-0.3f);
                yield return new WaitForSeconds(6f);
                ItemDrop drop = Lying();
                AutoTest.Log($"throw ends: {(game ? "the game's" : "ours")} into the sea lies {(drop == null ? "nowhere" : $"{30f - drop.transform.position.y:0.0} m below the surface, {drop.transform.position.z - Me.transform.position.z:0} m off")}");
                if (game == false && Same(drop) == false) { AutoTest.Fail("throw ends: the spear thrown into the sea is not what lies there"); }
                Tidy();
                yield return new WaitForSeconds(0.5f);
            }
            harmony.UnpatchSelf();
            Arena.Leave();
            Me.TeleportTo(home + Vector3.up, Me.transform.rotation, distantTeleport: true);
            yield return new WaitForSeconds(1f);
            while (Me.IsTeleporting()) { yield return null; }
            yield return new WaitForSeconds(1f);
        }

        private static IEnumerator Films() {
            string[] names = { "javelin", "leaf", "winged", "hewing" };
            for (int head = 0; head < names.Length; head++) {
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                Me.EquipItem(CoreSteps.Give(Iron(head, gem: head == 1 ? Gem.Iolite : Gem.None), 1));
                Me.EquipItem(Arena.Give("ShieldBanded"));
                yield return new WaitForSeconds(1.5f);
                Vector3 middle = Me.transform.position + Vector3.up;
                yield return Film.Record("film_" + names[head], middle + new Vector3(4.2f, 0.4f, 0.9f), middle + Vector3.forward * 0.9f, 5.2f, Show());
                Tidy();
            }
        }

        private static IEnumerator Show() {
            int swings = MovesetSettings.Of(Me).Combo.Count, started = 0;
            yield return new WaitForSeconds(0.3f);
            for (float until = Time.time + 3.4f; Time.time < until && started < swings;) {
                Attack before = Me.m_currentAttack;
                Me.m_queuedAttackTimer = 0.5f;
                Me.m_stamina = Me.GetMaxStamina();
                yield return null;
                if (Me.m_currentAttack != before && Me.m_currentAttack != null) { started++; }
            }
            Me.m_queuedAttackTimer = 0f;
            while (Me.InAttack()) { yield return null; }
            yield return new WaitForSeconds(0.2f);
            yield return Throw();
        }
    }
}
