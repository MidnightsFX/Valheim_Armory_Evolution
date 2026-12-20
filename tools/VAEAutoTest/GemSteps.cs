using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // What the ancient gemstones and the wisp do, measured on creatures that stand still.
    internal static class GemSteps {
        private static Player Me => Player.m_localPlayer;
        private static readonly Gem[] ancient = { Gem.AncientBlack, Gem.AncientGreen, Gem.AncientOrange, Gem.AncientPurple };
        private static int siphonMessages;

        private static void Near(string what, float got, float want, float tolerance) {
            bool ok = Mathf.Abs(got - want) <= tolerance;
            AutoTest.Log($"gems {what}: {(ok ? "ok" : "FAILED")}, {got:0.##} (expected {want:0.##})");
            if (ok == false) { AutoTest.Fail($"gems {what}: got {got:0.##}, want {want:0.##}"); }
        }

        // A gem's setting shows on every type that takes one, whatever its gem-bearing part is made of.
        internal static IEnumerator Mounts() {
            foreach (WeaponDefinition weapon in WeaponCatalog.All.Where(weapon => weapon.TakesGem)) {
                GameObject made = LookSteps.Ours(WeaponBuild.Default(weapon.Type, PartMaterial.Iron).With(Gem.Ruby), 1);
                MeshRenderer mount = made.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(part => part.name == "mount");
                bool shown = mount != null && mount.enabled && mount.sharedMaterial != null;
                AutoTest.Log($"gems mount of {weapon.Type}: {(shown ? "ok, " + mount.sharedMaterial.name : "FAILED")}");
                if (shown == false) { AutoTest.Fail($"gems mount of {weapon.Type} is not shown"); }
                Object.Destroy(made);
            }
            yield break;
        }

        private static Character Spawn(string prefab, Vector3 offset, float health = 100000f, bool tame = false) {
            return Arena.Spawn(prefab, new Vector3(0f, 0f, -8f) + offset, health, tame);
        }

        // A hit as the game makes it for a swing with this gem in the weapon.
        internal static void Hit(Character target, Gem gem, float damage = 1f, int quality = 1) {
            StatusEffect mark = gem == Gem.None ? null : WeaponCompiler.Get(WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron).With(gem)).Shared.m_attackStatusEffect;
            HitData hit = new HitData { m_point = target.GetCenterPoint(), m_dir = Vector3.forward, m_staggerMultiplier = 0f, m_itemLevel = (short)quality, m_statusEffectHash = mark == null ? 0 : mark.NameHash() };
            hit.m_damage.m_slash = damage;
            hit.SetAttacker(Me);
            target.Damage(hit);
        }

        private static float Lost(Character target, System.Action hit) {
            float before = target.GetHealth();
            hit();
            return before - target.GetHealth();
        }

        private static void Clear() => Arena.Clear();

        internal static IEnumerator Run() {
            Harmony harmony = new Harmony("vae.autotest.gems");
            harmony.Patch(AccessTools.Method(typeof(ZNetView), nameof(ZNetView.InvokeRPC), new[] { typeof(string), typeof(object[]) }),
                prefix: new HarmonyMethod(typeof(GemSteps), nameof(CountMessage)));
            Arena.PinDamage(harmony);
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter();

            foreach (Gem gem in ancient) {
                AutoTest.Log("gems tooltip " + Localization.instance.Localize(WeaponItems.Make(WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron).With(gem), 2, 0L, "").GetTooltip()).Replace("\n", " | "));
            }
            yield return Swing();
            yield return DarkMist();
            yield return Sunder();
            yield return Siphon();
            yield return Gravity();
            yield return Looks();
            yield return Wisp();
            harmony.UnpatchSelf();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        private static void CountMessage(string method) {
            if (method == "VAE_Siphon") { siphonMessages++; }
        }

        private static IEnumerator Swing() {
            foreach (WeaponType type in Families.Melee) {
                foreach (Gem gem in ancient) { yield return Swing($"swing of a {type}", gem, WeaponBuild.Default(type, PartMaterial.Iron), false, 1.6f); }
            }
            foreach (Gem gem in ancient) {
                WeaponBuild atgeir = WeaponBuild.Default(WeaponType.Atgeir, PartMaterial.Iron);
                yield return Swing("spin of an Atgeir", gem, atgeir, true, 1.6f);
                yield return Swing("smash of the Abyssal blades", gem, atgeir.With(0, new PartChoice((int)AtgeirHead.Abyssal, PartMaterial.Iron)), true, 2.5f);
                yield return Swing("lunge of a Greatsword", gem, WeaponBuild.Default(WeaponType.Greatsword, PartMaterial.Iron), true, 2.2f);
                WeaponBuild battleaxe = WeaponBuild.Default(WeaponType.Battleaxe, PartMaterial.Iron);
                yield return Swing("shove of a Battleaxe", gem, battleaxe, true, 1.6f);
                yield return Swing("spin of a Double axe", gem, battleaxe.With(0, new PartChoice(2, PartMaterial.Iron)), true, 1.6f);
                yield return Swing("slam of a Moon axe", gem, battleaxe.With(0, new PartChoice(3, PartMaterial.Iron)), true, 2.5f);
                yield return Swing("slam of a Sledge", gem, WeaponBuild.Default(WeaponType.Sledge, PartMaterial.Iron), true, 2.5f);
            }
        }

        private static IEnumerator Swing(string what, Gem gem, WeaponBuild build, bool secondary, float ahead) {
            ItemDrop.ItemData weapon = CoreSteps.Give(build.With(gem), 1);
            Me.EquipItem(weapon);
            // Every swing is a step forward.
            Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
            Character target = Spawn("Greydwarf", Me.transform.forward * ahead);
            yield return new WaitForSeconds(1.5f);
            Me.m_lookDir = Me.transform.forward;
            // God mode does not stop stamina running out over many heavy swings in a row.
            Me.m_stamina = Me.GetMaxStamina();
            bool started = Me.StartAttack(null, secondary);
            yield return new WaitForSeconds(1.5f);
            StatusEffect mark = weapon.m_shared.m_attackStatusEffect;
            bool marked = mark != null && target.GetSEMan().HaveStatusEffect(mark.NameHash());
            AutoTest.Log($"gems {what} with {gem}: {(marked ? "ok" : "FAILED")}, {(started ? "" : "did not start, ")}took {target.GetMaxHealth() - target.GetHealth():0.#} damage, mark {(mark == null ? "none" : mark.name)}");
            if (marked == false) { AutoTest.Fail($"gems: the {what} with {gem} {(started ? "left no mark" : "did not start")}"); }
            // A lunge or slam still plays on, and the next weapon's swing would not start.
            for (float waited = 0f; Me.InAttack() && waited < 4f; waited += Time.deltaTime) { yield return null; }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Clear();
            yield return new WaitForSeconds(0.5f);
        }

        private static IEnumerator DarkMist() {
            Character greyling = Spawn("Greyling", Me.transform.forward * 1.7f), boss = Spawn("Eikthyr", Me.transform.forward * 14f);
            yield return new WaitForSeconds(1f);
            float Dealt(Character attacker) {
                HitData hit = new HitData();
                hit.m_damage.m_slash = 100f;
                attacker.GetSEMan().ModifyAttack(Skills.SkillType.Swords, ref hit);
                return hit.GetTotalDamage();
            }
            Hit(greyling, Gem.AncientBlack);
            Hit(boss, Gem.AncientBlack);
            Near("dark mist on a greyling", Dealt(greyling), 80f, 0.01f);
            Near("dark mist on a boss", Dealt(boss), 90f, 0.01f);
            ZNetScene.instance.Destroy(boss.gameObject);

            // The same attack of the same creature, with the mist and after it has gone.
            Me.SetGodMode(false);
            Me.m_baseHP = 1000f;
            yield return new WaitForSeconds(1.5f);
            float taken = 0f;
            System.Action<float, Character> count = (damage, attacker) => {
                taken = damage;
                AutoTest.Log($"gems blow of a {attacker?.m_name}: {damage:0.##}");
            };
            Me.m_onDamaged += count;
            List<float> hits = new List<float>();
            for (int i = 0; i < 2; i++) {
                for (int attempt = 0; attempt < 4 && taken == 0f; attempt++) {
                    Me.SetHealth(900f);
                    greyling.transform.SetPositionAndRotation(Me.transform.position + Me.transform.forward * 1.3f, Quaternion.LookRotation(-Me.transform.forward));
                    ((Humanoid)greyling).EquipBestWeapon(Me, null, null, null);
                    greyling.StartAttack(Me, false);
                    yield return new WaitForSeconds(2.2f);
                    if (i == 0) { Hit(greyling, Gem.AncientBlack); }
                }
                hits.Add(taken);
                taken = 0f;
                if (i == 0) { yield return new WaitForSeconds(8.5f); }
            }
            Me.m_onDamaged -= count;
            Me.SetGodMode(true);
            Near("mist gone after its time", Dealt(greyling), 100f, 0.01f);
            Near("damage taken in the mist, of normal", hits[0] / Mathf.Max(hits[1], 0.01f), 0.8f, 0.02f);
            Clear();
            yield return new WaitForSeconds(0.5f);
        }

        private static IEnumerator Sunder() {
            Character target = Spawn("Greydwarf", Me.transform.forward * 4f);
            yield return new WaitForSeconds(1f);
            float first = Lost(target, () => Hit(target, Gem.AncientOrange, 100f));
            for (int i = 1; i <= 7; i++) {
                yield return new WaitForSeconds(0.3f);
                Near($"sunder hit {i + 1}", Lost(target, () => Hit(target, Gem.AncientOrange, 100f)) / first, 1f + 0.06f * Mathf.Min(i, 5), 0.005f);
            }
            Near("sunder on another weapon's hit", Lost(target, () => Hit(target, Gem.None, 100f)) / first, 1.3f, 0.005f);
            yield return new WaitForSeconds(8.6f);
            Near("sunder after its time", Lost(target, () => Hit(target, Gem.AncientOrange, 100f)) / first, 1f, 0.005f);
            Clear();
            yield return new WaitForSeconds(0.5f);
        }

        private static IEnumerator Siphon() {
            float regen = Me.m_staminaRegen;
            // Food heals every ten seconds, which would be counted as the gem's.
            AutoTest.Log("gems siphon: food cleared, which healed " + string.Join(" + ", Me.m_foods.Select(food => $"{food.m_item.m_shared.m_foodRegen} ({food.m_name})")) + " every 10 s");
            Me.ClearFood();
            Me.m_baseHP = 1000f;
            Me.m_baseStamina = 1000f;
            Me.m_staminaRegen = 0f;
            yield return new WaitForSeconds(1.5f);
            foreach (int enemies in new[] { 1, 3, 8 }) {
                List<Character> targets = Enumerable.Range(0, enemies).Select(i => Spawn("Greyling", Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 6f)).ToList();
                yield return new WaitForSeconds(2.5f);
                Me.SetHealth(100f);
                Me.m_stamina = 100f;
                siphonMessages = 0;
                // Between two payouts, so that all marks are there for the first.
                foreach (Character target in targets) { Hit(target, Gem.AncientGreen); }
                yield return new WaitForSeconds(7f);
                int payouts = siphonMessages;
                float perPayout = 2f * Mathf.Min(enemies, 6);
                float health = Me.GetHealth() - 100f, stamina = Me.m_stamina - 100f;
                AutoTest.Log($"gems siphon from {enemies}: {payouts} messages in 7 s, {health:0.#} health, {stamina:0.#} stamina");
                Near($"siphon messages from {enemies}", payouts, 4f, 1f);
                Near($"siphon health from {enemies}", health, stamina, 0.1f);
                // The first payout may come after the first creature alone is marked.
                Near($"siphon stamina from {enemies}", stamina, payouts * perPayout, perPayout);
                float before = Me.m_stamina;
                targets[0].SetHealth(1f);
                Hit(targets[0], Gem.None, 50f);
                yield return new WaitForSeconds(0.1f);
                float gained = Me.m_stamina - before;
                Near($"siphon kill bonus with {enemies}", gained > 10.5f ? gained - perPayout : gained, 10f, 2.1f);
                Clear();
                yield return new WaitForSeconds(1f);
            }

            // Killed by poison: nobody is named, so the one who marked it gets the bonus.
            Character poisoned = Spawn("Greyling", Vector3.forward * 5f, health: 50f);
            yield return new WaitForSeconds(2.5f);
            Hit(poisoned, Gem.AncientGreen);
            yield return new WaitForSeconds(0.2f);
            Me.m_stamina = 100f;
            HitData tick = new HitData(1000f) { m_point = poisoned.GetCenterPoint() };
            poisoned.ApplyDamage(tick, showDamageText: true, triggerEffects: false);
            yield return new WaitForSeconds(0.5f);
            Near("siphon bonus for a death by poison", Me.m_stamina - 100f, 10f, 2.1f);
            Me.m_staminaRegen = regen;
            Me.m_baseStamina = 75f;
            Clear();
            yield return new WaitForSeconds(0.5f);
        }

        private static IEnumerator Gravity() {
            Vector3 centre = Me.transform.forward * 9f, right = Me.transform.right;
            Character target = Spawn("Greydwarf", centre, 100f);
            Character light = Spawn("Greyling", centre + right * 5f), heavy = Spawn("Troll", centre - right * 5.5f), far = Spawn("Greyling", centre + right * 8f);
            Character tame = Spawn("Boar", centre + Me.transform.forward * 5f, tame: true);
            yield return new WaitForSeconds(2f);
            float Gap(Character other) => Utils.DistanceXZ(target.transform.position, other.transform.position);
            Character[] all = { light, heavy, far, tame };
            float[] before = all.Select(Gap).ToArray();
            Vector3 mine = Me.transform.position;
            Hit(target, Gem.AncientPurple, 1f, quality: 3);
            yield return new WaitForSeconds(1.5f);
            float[] after = all.Select(Gap).ToArray();
            AutoTest.Log($"gems gravity, one pull: greyling {before[0]:0.0} to {after[0]:0.0} m, troll {before[1]:0.0} to {after[1]:0.0}, greyling out of range {before[2]:0.0} to {after[2]:0.0}, tame boar {before[3]:0.0} to {after[3]:0.0}");
            if (after[0] > 2.2f) { AutoTest.Fail("gravity barely moved the greyling"); }
            if (before[1] - after[1] < 0.3f || before[1] - after[1] > 2.5f) { AutoTest.Fail("gravity moved the troll too little or too far"); }
            Near("gravity out of range", after[2] - before[2], 0f, 0.3f);
            Near("gravity on a tame boar", after[3] - before[3], 0f, 0.3f);
            Near("gravity on the player", Vector3.Distance(Me.transform.position, mine), 0f, 0.1f);

            tame.transform.position = target.transform.position + Me.transform.forward * 1.5f;
            Me.SetGodMode(false);
            Arena.Place(Me, new Vector3(0f, 0f, -8f) + centre - Vector3.forward * 1.5f, Vector3.forward);
            yield return new WaitForSeconds(0.3f);
            Me.SetHealth(500f);
            float lightHealth = light.GetHealth(), tameHealth = tame.GetHealth(), myHealth = Me.GetHealth();
            yield return LookSteps.Photo("gem_gravity", target.transform.position + right * 5f + Vector3.up * 2.5f, target.transform.position + Vector3.up * 0.5f);
            target.SetHealth(1f);
            Hit(target, Gem.None, 50f);
            yield return new WaitForSeconds(0.15f);
            yield return LookSteps.Photo("gem_gravity_burst", mine + centre + right * 5f + Vector3.up * 3f, mine + centre + Vector3.up * 0.5f);
            Near("burst on the greyling", lightHealth - light.GetHealth(), 40f, 0.5f);
            Near("burst on a tame boar", tameHealth - tame.GetHealth(), 0f, 0.5f);
            Near("burst on the player", myHealth - Me.GetHealth(), 0f, 1f);
            Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
            Me.SetGodMode(true);
            Clear();
            yield return new WaitForSeconds(0.5f);
        }

        private static IEnumerator Looks() {
            Gem[] gems = { Gem.AncientBlack, Gem.AncientGreen, Gem.AncientOrange, Gem.AncientPurple };
            Vector3 right = Me.transform.right, ahead = Me.transform.forward;
            List<Character> row = gems.Select((_, i) => Spawn("Greydwarf", ahead * 6f + right * (i * 2.6f - 3.9f))).ToList();
            Character troll = Spawn("Troll", ahead * 16f);
            yield return new WaitForSeconds(1.5f);
            for (int i = 0; i < gems.Length; i++) { if (gems[i] != Gem.AncientPurple) { Hit(row[i], gems[i]); } }
            // Gravity would pull the others out of the picture.
            row[3].GetSEMan().AddStatusEffect(GemMarks.Of(Gem.AncientPurple));
            foreach (Character c in row) { c.m_body.isKinematic = true; }
            Hit(troll, Gem.AncientBlack);
            yield return new WaitForSeconds(2.5f);
            Vector3 middle = Me.transform.position + ahead * 6f + Vector3.up;
            yield return LookSteps.Photo("gem_marks", middle - ahead * 6.5f + Vector3.up * 1.2f, middle);
            yield return LookSteps.Photo("gem_mist_troll", troll.transform.position - ahead * 9f + Vector3.up * 4f, troll.transform.position + Vector3.up * 2.5f);
            Clear();
            yield return new WaitForSeconds(0.5f);
        }

        private static IEnumerator Wisp() {
            AutoTest.RunCommand("tod 0.5");
            GameObject mist = Object.Instantiate(ZNetScene.instance.GetPrefab("MistArea") ?? PrefabManagerGet("MistArea"), Me.transform.position, Quaternion.identity);
            mist.GetComponentInChildren<Mister>().m_height = 100f;
            ItemDrop.ItemData plain = CoreSteps.Give(WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron).With(Gem.Ruby), 1), wisp = CoreSteps.Give(WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron).With(Gem.Wisp), 2);
            foreach ((string name, ItemDrop.ItemData sword) in new[] { ("plain", plain), ("wisp", wisp) }) {
                Me.EquipItem(sword);
                yield return new WaitForSeconds(8f);
                bool cleared = Demister.GetDemisters().Any(d => Vector3.Distance(d.transform.position, Me.transform.position) < 2f);
                AutoTest.Log($"gems wisp, {name} sword in hand: clears mist {cleared}, mist at the player {ParticleMist.IsInMist(Me.GetCenterPoint())}");
                if (cleared != (name == "wisp")) { AutoTest.Fail($"{name} sword clears mist: {cleared}"); }
                yield return LookSteps.Photo("wisp_mist_" + name, Me.transform.position - Me.transform.forward * 7f + Vector3.up * 3f, Me.transform.position + Vector3.up);
            }
            ZNetScene.instance.Destroy(mist);
            AutoTest.RunCommand("tod 0");
            yield return new WaitForSeconds(6f);
            yield return LookSteps.Photo("wisp_night_hand", Me.transform.position + Me.transform.right * 2.6f + Me.transform.forward * 1.2f + Vector3.up * 1.3f, Me.transform.position + Vector3.up);
            Me.DropItem(Me.GetInventory(), wisp, 1);
            yield return new WaitForSeconds(2f);
            ItemDrop dropped = ItemDrop.s_instances.First(drop => WeaponItems.TryGetBuild(drop.m_itemData, out _));
            bool onGround = dropped.GetComponentInChildren<Demister>() != null, glows = dropped.GetComponentInChildren<Light>() != null;
            AutoTest.Log($"gems wisp on the ground: glows {glows}, clears mist {onGround}");
            if (onGround || glows == false) { AutoTest.Fail("a wisp sword on the ground should glow and not clear mist"); }
            ZNetScene.instance.Destroy(dropped.gameObject);
            AutoTest.RunCommand("tod 0.5");
        }

        private static GameObject PrefabManagerGet(string name) => Resources.FindObjectsOfTypeAll<GameObject>().First(g => g.name == name && g.GetComponentInChildren<Mister>(true) != null);
    }
}
