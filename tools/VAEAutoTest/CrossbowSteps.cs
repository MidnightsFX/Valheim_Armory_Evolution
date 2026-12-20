using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Crossbows beside the game's Arbalest: their numbers, reloading, shooting and moving while reloading, and how the string,
    // prod and bolt look through a reload.
    internal static class CrossbowSteps {
        private static Player Me => Player.m_localPlayer;

        private static void Expect(string what, string got, string want) {
            AutoTest.Log($"crossbow {what}: {(got == want ? "ok" : $"FAILED, got '{got}', want '{want}'")}");
            if (got != want) { AutoTest.Fail($"crossbow {what}: got '{got}', want '{want}'"); }
        }

        private static void Near(string what, float got, float want, float within) {
            bool ok = Mathf.Abs(got - want) <= within;
            AutoTest.Log($"crossbow {what}: {F(got)}, want {F(want)} ± {F(within)}: {(ok ? "ok" : "FAILED")}");
            if (ok == false) { AutoTest.Fail($"crossbow {what}: {F(got)}, want {F(want)} ± {F(within)}"); }
        }

        private static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static readonly WeaponType[] kinds = { WeaponType.LightCrossbow, WeaponType.Crossbow, WeaponType.HeavyCrossbow };

        // The crossbow each plain standard crossbow is.
        private static readonly Dictionary<PartMaterial, string> sources = new Dictionary<PartMaterial, string> {
            { PartMaterial.Bronze, "VACrossbowBronze" }, { PartMaterial.Iron, "VACrossbowIron" }, { PartMaterial.Silver, "VACrossbowSilver" }, { PartMaterial.BlackMetal, "VACrossbowBlackmetal" },
            { PartMaterial.Mistlands, "CrossbowArbalest" }, { PartMaterial.Flametal, "CrossbowRipper" }, { PartMaterial.Embersteel, "CrossbowRipper" }, { PartMaterial.Gold, "CrossbowGold" },
        };

        private static string Damage(HitData.DamageTypes d) => string.Join(" ", new[] {
            ("blunt", d.m_blunt), ("slash", d.m_slash), ("pierce", d.m_pierce), ("chop", d.m_chop), ("fire", d.m_fire), ("frost", d.m_frost), ("lightning", d.m_lightning), ("poison", d.m_poison), ("spirit", d.m_spirit),
        }.Where(t => t.Item2 != 0f).Select(t => $"{t.Item1} {F(t.Item2)}"));

        // Valheim Armory's black metal crossbow wears out faster than its iron one, so ours lasts longer than it.
        private static string Stats(ItemDrop.ItemData.SharedData s, bool durability = true) =>
            $"{s.m_itemType} {s.m_skillType} {s.m_animationState} damage [{Damage(s.m_damages)}] +[{Damage(s.m_damagesPerLevel)}] reload {F(s.m_attack.m_reloadTime)} " +
            $"stamina {F(s.m_attack.m_reloadStaminaDrain)} speed {F(s.m_attack.m_projectileVel)} spread {F(s.m_attack.m_projectileAccuracy)}/{F(s.m_attack.m_projectileAccuracyMin)} " +
            $"knockback {F(s.m_attackForce)}{(durability ? $" durability {F(s.m_maxDurability)}+{F(s.m_durabilityPerLevel)}" : "")} ammo {s.m_ammoType}";

        private static string Carried(ItemDrop.ItemData.SharedData s) => $"weight {F(s.m_weight)} move {F(s.m_movementModifier)}";

        private static string Costs(Recipe recipe) => recipe == null ? "none" : string.Join(" ",
            recipe.m_resources.Select(r => $"{r.m_resItem.name}:{r.m_amount}/{r.m_amountPerLevel}").OrderBy(t => t, System.StringComparer.Ordinal)) + $" at {recipe.m_craftingStation?.name} {recipe.m_minStationLevel}";

        // A plain standard crossbow is its tier's source, and the other kinds are scaled from it.
        internal static IEnumerator Numbers() {
            foreach (PartMaterial material in Families.Metals) {
                CompiledWeapon[] made = kinds.Select(kind => WeaponCompiler.Get(WeaponBuild.Default(kind, material))).ToArray();
                for (int i = 0; i < kinds.Length; i++) {
                    AutoTest.Log($"crossbow {material} {kinds[i]}: {Stats(made[i].Shared)} {Carried(made[i].Shared)} reloading walk {F(made[i].ReloadWalk)} run {F(made[i].ReloadRun)} skilled {F(made[i].SkilledReload)}");
                    AutoTest.Log($"crossbow {material} {kinds[i]} costs {Costs(made[i].Recipe)}");
                    Expect($"{material} {kinds[i]} reloads", $"{made[i].Shared.m_itemType} {made[i].Shared.m_attack.m_requiresReload} {made[i].Shared.m_attack.m_bowDraw}", "Bow True False");
                }
                ItemDrop.ItemData.SharedData source = WeaponItems.SharedOf(sources[material]);
                Expect($"{material} crossbow is {sources[material]}", Stats(made[1].Shared, material != PartMaterial.BlackMetal), Stats(source, material != PartMaterial.BlackMetal));
                Recipe recipe = ObjectDB.instance.m_recipes.FirstOrDefault(r => r.m_item != null && r.m_item.name == sources[material]);
                AutoTest.Log($"crossbow {material}: {sources[material]} costs {Costs(recipe)}");
                float pierce = made[1].Shared.m_damages.m_pierce;
                Near($"{material} light damage", made[0].Shared.m_damages.m_pierce / pierce, 0.65f, 0.02f);
                Near($"{material} heavy damage", made[2].Shared.m_damages.m_pierce / pierce, 1.5f, 0.02f);
                Expect($"{material} reload times", string.Join(" ", made.Select(m => F(m.Shared.m_attack.m_reloadTime))), "2 3.5 6");
                Expect($"{material} bolt speeds", string.Join(" ", made.Select(m => F(m.Shared.m_attack.m_projectileVel))), "170 200 220");
                Expect($"{material} carried", string.Join(", ", made.Select(m => Carried(m.Shared))), "weight 1 move -0.025, weight 1.5 move -0.05, weight 3 move -0.1");
                Expect($"{material} reloading", string.Join(", ", made.Select(m => $"{F(m.ReloadWalk)}/{F(m.ReloadRun)}/{F(m.SkilledReload)}")), "1/0.75/0.5, 1/0/0.5, 0.17/0/0.6");
            }
            yield break;
        }

        private static ItemDrop.ItemData Give(string name, PartMaterial material) =>
            System.Enum.IsDefined(typeof(WeaponType), name) ? CoreSteps.Give(WeaponBuild.Default((WeaponType)System.Enum.Parse(typeof(WeaponType), name), material), 1) : Arena.Give(name);

        private static IEnumerator Holding(ItemDrop.ItemData crossbow) {
            Me.UnequipAllItems();
            Me.EquipItem(crossbow);
            yield return new WaitForSeconds(1.2f);
        }

        private static void Controls(bool attack, Vector3 move = default, bool run = false) =>
            Me.SetControls(move, attack, false, false, false, false, false, false, false, run, false);

        private static readonly FieldInfo alerted = AccessTools.Field(typeof(BaseAI), "m_alerted");

        private static Player.MinorActionData Reload() =>
            Me.m_actionQueue.Count > 0 && Me.m_actionQueue[0].m_type == Player.MinorActionData.ActionType.Reload ? Me.m_actionQueue[0] : null;

        // The game reads the trigger on its physics step, so it is held until the bolt is gone.
        internal static IEnumerator Fire() {
            for (float until = Time.time + 1.5f; Time.time < until && Me.IsWeaponLoaded();) {
                Controls(true);
                yield return null;
            }
            Controls(false);
        }

        private static IEnumerator Loaded(float seconds = 9f) {
            for (float until = Time.time + seconds; Time.time < until && Me.IsWeaponLoaded() == false;) {
                Controls(false);
                Me.m_stamina = Me.GetMaxStamina();
                yield return null;
            }
        }

        // Shoots a still troll eight meters off whenever loaded, for this long: how long each reload takes, and the damage a shot
        // and a second. Every hit is pinned to the middle of the game's spread. A second's damage is a shot's over the time from
        // one shot to the next, as a fixed span would count a whole shot for a slow crossbow that fires just inside it.
        private static IEnumerator Shoot(string name, ItemDrop.ItemData crossbow, float skill, float seconds, Dictionary<string, (float hit, float second, float reload)> dealt) {
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = skill;
            yield return Holding(crossbow);
            Character troll = Arena.Spawn("Troll", Vector3.zero);
            // An unaware target takes the first hit as a sneak attack, which would count for more over fewer shots.
            alerted.SetValue(troll.GetBaseAI(), true);
            yield return Loaded();
            float before = troll.GetHealth(), last = before, start = Time.time, began = -1f;
            int shots = 0, hits = 0;
            List<float> reloads = new List<float>(), fired = new List<float>();
            bool was = Me.IsWeaponLoaded();
            while (Time.time - start < seconds) {
                Me.m_stamina = Me.GetMaxStamina();
                bool loaded = Me.IsWeaponLoaded();
                if (was && loaded == false) {
                    shots++;
                    fired.Add(Time.time);
                    Arena.Place(troll, Vector3.zero, Vector3.back);
                }
                Player.MinorActionData reload = Reload();
                if (began < 0f && reload != null && reload.m_time > 0f) { began = Time.time - reload.m_time; }
                if (loaded && was == false && began >= 0f) {
                    reloads.Add(Time.time - began);
                    began = -1f;
                }
                was = loaded;
                // Every shot kicks its shooter back a little, and enough of them walk off the floor.
                if (loaded && Me.InAttack() == false) { Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward); }
                Controls(loaded && Me.InAttack() == false);
                if (troll.GetHealth() < last - 0.01f) { hits++; }
                last = troll.GetHealth();
                yield return null;
            }
            Controls(false);
            yield return new WaitForSeconds(1.5f);
            float total = before - troll.GetHealth(), reloadTime = reloads.Count == 0 ? 0f : reloads.Average();
            float hit = shots == 0 ? 0f : total / shots, cycle = fired.Count < 2 ? 0f : (fired.Last() - fired.First()) / (fired.Count - 1);
            dealt[$"{name} {F(skill)}"] = (hit, cycle == 0f ? 0f : hit / cycle, reloadTime);
            int spent = 100 - Me.GetInventory().CountItems("$item_bolt_iron");
            AutoTest.Log($"crossbow shoot {name} skill {F(skill)}: reload {F(reloadTime)} s (game says {F(crossbow.GetWeaponLoadingTime())}), {shots} shots, {spent} bolts, {hits} hits, " +
                $"{F(hit)} a shot, a shot each {F(cycle)} s, {F(cycle == 0f ? 0f : hit / cycle)} a second");
            Arena.Clear();
        }

        internal static IEnumerator Shooting() {
            Harmony harmony = new Harmony("vae.autotest.crossbows");
            Arena.PinDamage(harmony);
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Dictionary<string, (float hit, float second, float reload)> dealt = new Dictionary<string, (float hit, float second, float reload)>();
            foreach (float skill in new[] { 0f, 100f }) {
                foreach (string name in new[] { "CrossbowArbalest", "LightCrossbow", "Crossbow", "HeavyCrossbow" }) {
                    Me.GetInventory().RemoveAll();
                    Me.GetInventory().AddItem("BoltIron", 100, 1, 0, 0L, "", false);
                    yield return Shoot(name, Give(name, PartMaterial.Mistlands), skill, 30f, dealt);
                }
            }
            controller.enabled = true;
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = 0f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            harmony.UnpatchSelf();
            foreach ((string skill, float[] reloads) in new[] { ("0", new[] { 3.5f, 2f, 3.5f, 6f }), ("100", new[] { 1.75f, 1f, 1.75f, 3.6f }) }) {
                string[] names = { "CrossbowArbalest", "LightCrossbow", "Crossbow", "HeavyCrossbow" };
                for (int i = 0; i < names.Length; i++) { Near($"{names[i]} reload at skill {skill}", dealt[$"{names[i]} {skill}"].reload, reloads[i], 0.15f); }
                (float hit, float second, float reload) arbalest = dealt[$"CrossbowArbalest {skill}"], standard = dealt[$"Crossbow {skill}"];
                Near($"standard hits as the Arbalest at skill {skill}", standard.hit / arbalest.hit, 1f, 0.03f);
                Near($"standard keeps the Arbalest's pace at skill {skill}", standard.second / arbalest.second, 1f, 0.08f);
                Expect($"heavy hits hardest at skill {skill}", dealt[$"HeavyCrossbow {skill}"].hit / standard.hit > 1.3f ? "yes" : "no", "yes");
                float heavy = dealt[$"HeavyCrossbow {skill}"].second / standard.second;
                Expect($"heavy does a little less a second than the standard at skill {skill}", heavy > 0.8f && heavy < 1f ? "yes" : $"no, {F(heavy)}", "yes");
                AutoTest.Log($"crossbow each second at skill {skill}: light {F(dealt[$"LightCrossbow {skill}"].second / standard.second)}, heavy {F(dealt[$"HeavyCrossbow {skill}"].second / standard.second)} of the standard");
            }
        }

        // A gem's element and an ancient gem's mark go with every bolt, as with an arrow. Bone bolts carry no element of their
        // own, and a plain iron crossbow none either.
        internal static IEnumerator Gems() {
            Harmony harmony = new Harmony("vae.autotest.crossbowgems");
            harmony.Patch(AccessTools.Method(typeof(Character), nameof(Character.Damage)), prefix: new HarmonyMethod(typeof(BowSteps), nameof(BowSteps.Struck)));
            Arena.PinDamage(harmony);
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = 100f;
            int shot = 0;
            foreach (Gem gem in new[] { Gem.None, Gem.Ruby, Gem.Amber, Gem.Silver, Gem.Bloodstone, Gem.Iolite, Gem.AncientBlack, Gem.AncientGreen, Gem.AncientOrange, Gem.AncientPurple }) {
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("BoltBone", 20, 1, 0, 0L, "", false);
                WeaponBuild build = WeaponBuild.Default(kinds[shot++ % kinds.Length], PartMaterial.Iron).With(gem);
                yield return Holding(CoreSteps.Give(build, 1));
                Character troll = Arena.Spawn("Troll", Vector3.zero);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return Loaded();
                BowSteps.hits.Clear();
                yield return Fire();
                for (float until = Time.time + 3f; Time.time < until && BowSteps.hits.Count == 0;) {
                    Controls(false);
                    yield return null;
                }
                yield return new WaitForSeconds(0.5f);
                StatusEffect mark = WeaponCompiler.Get(build).Shared.m_attackStatusEffect;
                int want = mark == null ? 0 : mark.NameHash();
                HitData hit = BowSteps.hits.FirstOrDefault();
                AutoTest.Log($"crossbow gem {gem} {build.Type}: {(hit == null ? "no hit" : $"[{BowSteps.Damage(hit.m_damage)}] mark {hit.m_statusEffectHash}")}, crossbow [{BowSteps.Damage(WeaponCompiler.Get(build).Shared.m_damages)}], mark {mark?.name ?? "none"}");
                Expect($"{gem} bolt hits", hit == null ? "no" : "yes", "yes");
                if (hit != null) {
                    Expect($"{gem} bolt's elements", BowSteps.Elements(hit.m_damage), BowSteps.Elements(WeaponCompiler.Get(build).Shared.m_damages));
                    Expect($"{gem} bolt's mark", hit.m_statusEffectHash.ToString(), want.ToString());
                    if (mark != null) { Expect($"{gem} bolt marks the troll", troll.GetSEMan().HaveStatusEffect(want) ? "yes" : "no", "yes"); }
                }
                Arena.Clear();
            }
            controller.enabled = true;
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = 0f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            harmony.UnpatchSelf();
        }

        // Walking or running, loaded or reloading the whole way. A reload that finishes is started again at once.
        private static IEnumerator Pace(string what, bool reload, bool run, Dictionary<string, float> speeds, Dictionary<string, int> loads) {
            Arena.Place(Me, new Vector3(0f, 0f, -20f), Vector3.forward);
            if (reload == false) { yield return Loaded(); }
            yield return new WaitForSeconds(0.6f);
            if (reload && Me.IsWeaponLoaded()) { Me.ResetLoadedWeapon(); }
            float start = Time.time;
            Vector3 from = Vector3.zero;
            int done = 0;
            while (Time.time - start < 3.5f) {
                Controls(false, Vector3.forward, run);
                Me.m_stamina = Me.GetMaxStamina();
                if (reload && Me.IsWeaponLoaded()) {
                    done++;
                    Me.ResetLoadedWeapon();
                }
                if (from == Vector3.zero && Time.time - start > 1.5f) { from = Me.transform.position; }
                yield return null;
            }
            Vector3 moved = Me.transform.position - from;
            moved.y = 0f;
            speeds[what] = moved.magnitude / (Time.time - start - 1.5f);
            loads[what] = done;
            AutoTest.Log($"crossbow move {what}: {F(speeds[what])} m/s, running {Me.IsRunning()}, {done} reloads finished");
            Controls(false);
            yield return new WaitForSeconds(1.2f);
        }

        // The game's crossbow slows its holder to a walk while reloading, and running stops the reload. A light crossbow reloads
        // at a run, a little slower than a plain run, and a heavy one crawls.
        internal static IEnumerator Moving() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Run).m_level = 0f;
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = 0f;
            Dictionary<string, float> speeds = new Dictionary<string, float>();
            Dictionary<string, int> loads = new Dictionary<string, int>();
            foreach (string name in new[] { "CrossbowArbalest", "LightCrossbow", "Crossbow", "HeavyCrossbow" }) {
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("BoltIron", 100, 1, 0, 0L, "", false);
                yield return Holding(Give(name, PartMaterial.Mistlands));
                foreach ((string how, bool reload, bool run) in new[] { ("jog", false, false), ("jog reloading", true, false), ("run", false, true), ("run reloading", true, true) }) {
                    yield return Pace($"{name} {how}", reload, run, speeds, loads);
                }
            }
            controller.enabled = true;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            float Ratio(string a, string b) => speeds[a] / speeds[b];
            AutoTest.Log($"crossbow move: the game's crossbow reloads at {F(Ratio("CrossbowArbalest jog reloading", "CrossbowArbalest jog"))} of a jog");
            Expect("running stops the game's reload", loads["CrossbowArbalest run reloading"].ToString(), "0");
            Near("standard reloads at the game's pace", Ratio("Crossbow jog reloading", "CrossbowArbalest jog reloading"), 1f, 0.05f);
            Expect("running stops the standard's reload", loads["Crossbow run reloading"].ToString(), "0");
            Near("light reloads at a jog", Ratio("LightCrossbow jog reloading", "LightCrossbow jog"), 1f, 0.05f);
            Near("light reloads at three quarters of a run", Ratio("LightCrossbow run reloading", "LightCrossbow run"), 0.75f, 0.05f);
            Expect("light finishes reloads at a run", loads["LightCrossbow run reloading"] > 0 ? "yes" : "no", "yes");
            Near("heavy crawls while reloading", Ratio("HeavyCrossbow jog reloading", "CrossbowArbalest jog reloading"), 0.17f, 0.04f);
        }

        private static readonly FieldInfo loadField = AccessTools.Field(typeof(CrossbowLoad), "load"), nutField = AccessTools.Field(typeof(CrossbowLoad), "nut"),
            frameField = AccessTools.Field(typeof(CrossbowLoad), "frame"), boltField = AccessTools.Field(typeof(CrossbowLoad), "bolt");

        internal static float Load(GameObject held) => held.GetComponentInChildren<CrossbowLoad>() is CrossbowLoad load ? (float)loadField.GetValue(load) : -1f;

        internal static bool Bolt(GameObject held) =>
            held.GetComponentInChildren<CrossbowLoad>() is CrossbowLoad load && boltField.GetValue(load) is Transform bolt && bolt.gameObject.activeSelf;

        // How far the string's middle is from the nut: the end or middle of a piece of string that comes nearest it.
        internal static float FromNut(GameObject held) {
            CrossbowLoad load = held.GetComponentInChildren<CrossbowLoad>();
            Transform frame = (Transform)frameField.GetValue(load);
            Vector3 nut = frame.TransformPoint((Vector3)nutField.GetValue(load));
            return held.GetComponentsInChildren<Transform>().Where(t => t.name == "string")
                .SelectMany(t => new[] { t.TransformPoint(Vector3.zero), t.TransformPoint(Vector3.forward * 0.5f), t.TransformPoint(Vector3.forward) })
                .Min(point => (point - nut).magnitude);
        }

        private static Bounds Whole(GameObject held) {
            Renderer[] renderers = held.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r is not ParticleSystemRenderer).ToArray();
            Bounds all = renderers[0].bounds;
            foreach (Renderer renderer in renderers) { all.Encapsulate(renderer.bounds); }
            return all;
        }

        // Where a crossbow reaches, ahead of, beside and above its holder's feet.
        private static string Reach(GameObject held) {
            Bounds all = Whole(held);
            Vector3 low = Me.transform.InverseTransformPoint(all.min), high = Me.transform.InverseTransformPoint(all.max);
            Vector3 min = Vector3.Min(low, high), max = Vector3.Max(low, high);
            return $"ahead {F(min.z)} to {F(max.z)}, across {F(min.x)} to {F(max.x)}, up {F(min.y)} to {F(max.y)}";
        }

        private static IEnumerator Picture(string name, Vector3 side, Vector3 up) {
            Vector3 middle = Me.transform.position + Vector3.up * 1.3f;
            yield return LookSteps.Photo(name, middle + Me.transform.TransformDirection(side) + up, middle);
        }

        // Each kind beside the game's Arbalest: loaded from the side and from above, shot, halfway through a reload and on the
        // back. Loaded, the string must be on the nut with a bolt on it; halfway, the string halfway and no bolt.
        internal static IEnumerator Looks() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("tod 0.5");
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = 0f;
            foreach (string name in new[] { "CrossbowArbalest", "LightCrossbow", "Crossbow", "HeavyCrossbow" }) {
                bool ours = name != "CrossbowArbalest";
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("BoltIron", 100, 1, 0, 0L, "", false);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return Holding(Give(name, PartMaterial.Iron));
                yield return Loaded();
                yield return new WaitForSeconds(0.5f);
                GameObject held = Me.m_visEquipment.m_leftItemInstance;
                AutoTest.Log($"crossbow looks {name} loaded: {Reach(held)}");
                if (ours) {
                    Near($"{name} loaded string on the nut", FromNut(held), 0f, 0.02f);
                    Expect($"{name} loaded", $"load {F(Load(held))} bolt {Bolt(held)}", "load 1 bolt True");
                }
                yield return Picture($"xbow_{name}_loaded", new Vector3(-2.6f, 0.2f, 1.2f), Vector3.zero);
                yield return Picture($"xbow_{name}_above", new Vector3(-0.6f, 0f, 1.0f), Vector3.up * 1.6f);

                yield return Fire();
                yield return new WaitForSeconds(0.1f);
                if (ours) { AutoTest.Log($"crossbow looks {name} just shot: load {F(Load(held))}, bolt {Bolt(held)}"); }
                for (float until = Time.time + 8f; Time.time < until && (Reload() == null || Reload().m_time < Reload().m_duration * 0.5f);) { yield return null; }
                if (ours) {
                    Player.MinorActionData reload = Reload();
                    float halfway = reload == null ? -1f : reload.m_time / reload.m_duration;
                    Near($"{name} halfway string", Load(held), halfway, 0.08f);
                    Expect($"{name} halfway bolt", Bolt(held).ToString(), "False");
                }
                yield return Picture($"xbow_{name}_reloading", new Vector3(-2.6f, 0.2f, 1.2f), Vector3.zero);
                yield return Loaded();
                Me.HideHandItems();
                yield return new WaitForSeconds(1.5f);
                GameObject back = Me.m_visEquipment.m_leftBackItemInstance;
                if (back != null) { AutoTest.Log($"crossbow looks {name} back: {Reach(back)}"); }
                Vector3 behind = Me.transform.position + Vector3.up * 1.1f;
                yield return LookSteps.Photo($"xbow_{name}_back", behind - Me.transform.forward * 3.2f + Me.transform.right * 1.4f + Vector3.up * 0.3f, behind);
            }
            controller.enabled = true;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
        }

        // Every part of a kind at least once, the plain one first.
        private static readonly Dictionary<WeaponType, string[][]> mixes = new Dictionary<WeaponType, string[][]> {
            [WeaponType.LightCrossbow] = new[] {
                new[] { "Wooden", "Straight", "Loop", "ThumbLever" }, new[] { "Horn", "Carved", "Broad", "GoatsFoot" },
                new[] { "Recurve", "Thick", "Hooked", "BeltHook" }, new[] { "Steel", "Forged", "Spurred", "SlidingRack" },
                new[] { "Horn", "Straight", "Ringed", "CordPulley" }, new[] { "Recurve", "Forged", "Capped", "PushLever" },
                new[] { "Steel", "Carved", "Broad", "ThumbLever" }, new[] { "Wooden", "Thick", "Capped", "SlidingRack" },
                new[] { "Fanged", "Raven", "Clawed", "BeltHook" }, new[] { "Antler", "Bone", "Horned", "GoatsFoot" },
                new[] { "Forked", "Raven", "Anchor", "CordPulley" }, new[] { "Fanged", "Bone", "Jawed", "PushLever" },
            },
            [WeaponType.Crossbow] = new[] {
                new[] { "Wooden", "Straight", "Loop", "GoatsFoot" }, new[] { "Composite", "Tiller", "Broad", "BeltClaw" },
                new[] { "Recurved", "Carved", "Hooked", "Lever" }, new[] { "Steel", "Plated", "Spurred", "Cranequin" },
                new[] { "Composite", "Straight", "Ringed", "Pulley" }, new[] { "Recurved", "Plated", "Capped", "Windlass" },
                new[] { "Steel", "Tiller", "Broad", "Windlass" }, new[] { "Wooden", "Carved", "Capped", "BeltClaw" },
                new[] { "Rooted", "Wolf", "Clawed", "Lever" }, new[] { "Jagged", "Bone", "Horned", "Pulley" },
                new[] { "Bladed", "Wolf", "Anchor", "Cranequin" }, new[] { "Rooted", "Bone", "Jawed", "GoatsFoot" },
            },
            [WeaponType.HeavyCrossbow] = new[] {
                new[] { "Steel", "Tiller", "Loop", "Windlass" }, new[] { "Laminated", "Braced", "Broad", "DoubleWindlass" },
                new[] { "Wheeled", "Plated", "Hooked", "Cranequin" }, new[] { "Winged", "Bone", "Spurred", "Ratchet" },
                new[] { "Laminated", "Tiller", "Ringed", "Screw" }, new[] { "Wheeled", "Bone", "Capped", "GearedWinch" },
                new[] { "Winged", "Plated", "Broad", "Windlass" }, new[] { "Steel", "Braced", "Capped", "Screw" },
                new[] { "Skeletal", "Beast", "Clawed", "Ratchet" }, new[] { "Chained", "Boar", "Horned", "GearedWinch" },
                new[] { "Scythed", "Beast", "Anchor", "DoubleWindlass" }, new[] { "Wheeled", "Boar", "Jawed", "Cranequin" },
            },
        };

        private static WeaponBuild Mixed(WeaponType kind, PartMaterial material, string[] names, Gem gem) {
            WeaponBuild build = WeaponBuild.Default(kind, material).With(gem);
            for (int i = 0; i < 4; i++) {
                List<string> styles = WeaponCatalog.Of(kind).Components[i].Shapes.ToList();
                int style = styles.FindIndex(s => s.Equals(names[i], System.StringComparison.OrdinalIgnoreCase));
                if (style < 0) { AutoTest.Fail($"crossbow {kind} has no {names[i]}"); }
                build = build.With(i, new PartChoice(style, material));
            }
            return Families.Sound(build);
        }

        // A picture of the crossbow alone, from this far to the player's right and ahead of it, sized to the whole crossbow.
        private static IEnumerator Close(string name, GameObject held, float right, float ahead, float up = 0.08f) {
            Bounds at = Whole(held);
            Vector3 from = new Vector3(right, up, ahead).normalized * (0.55f + at.extents.magnitude * 1.25f);
            yield return LookSteps.Photo(name, at.center + Me.transform.TransformDirection(from), at.center);
        }

        // Where the player's head and chest are from the nearest point of the crossbow, so a part that reaches into the body
        // shows in the log as well as in the pictures.
        private static string Clearance(GameObject held) {
            Animator animator = Me.m_visEquipment.m_visual.GetComponentInChildren<Animator>();
            Renderer[] renderers = held.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r is not ParticleSystemRenderer).ToArray();
            return string.Join(", ", new[] { HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.RightLowerArm }.Select(b => animator.GetBoneTransform(b)).Where(t => t != null)
                .Select(t => $"{t.name} {F(renderers.Min(r => (r.bounds.ClosestPoint(t.position) - t.position).magnitude))}"));
        }

        private static IEnumerator Halfway(GameObject held) {
            yield return Fire();
            for (float until = Time.time + 8f; Time.time < until && (Reload() == null || Reload().m_time < Reload().m_duration * 0.5f);) {
                Controls(false);
                Me.m_stamina = Me.GetMaxStamina();
                yield return null;
            }
            Controls(false);
        }

        // Each mix of a kind in a metal of its own, every other with a gem: loaded from the side and from above, halfway through a
        // reload with its spanner at work, and on the back.
        internal static IEnumerator Held(WeaponType kind) {
            if (mixes.ContainsKey(kind) == false) { yield break; }
            Me.SetGodMode(true);
            AutoTest.RunCommand("tod 0.5");
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = 0f;
            int n = 0;
            foreach (string[] styles in mixes[kind]) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("BoltIron", 100, 1, 0, 0L, "", false);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return Holding(CoreSteps.Give(Mixed(kind, Families.Metals[n % 8], styles, n % 2 == 0 ? Gem.Ruby : Gem.None), 1));
                string name = $"held_{n++}_{kind}_{string.Join("_", styles)}";
                yield return Loaded();
                yield return new WaitForSeconds(0.5f);
                GameObject held = Me.m_visEquipment.m_leftItemInstance;
                Near($"{name} loaded string on the nut", FromNut(held), 0f, 0.02f);
                AutoTest.Log($"crossbow held {name} loaded: {Reach(held)}; from the body: {Clearance(held)}");
                yield return Close(name + "_loaded", held, -1.0f, 0.35f);
                yield return Close(name + "_above", held, -0.35f, 0.2f, 1.0f);
                yield return Halfway(held);
                AutoTest.Log($"crossbow held {name} halfway: load {F(Load(held))}; from the body: {Clearance(held)}");
                // Reloading, the stock's top, where the spanner works, faces ahead and to the right.
                yield return Close(name + "_reloading", held, 0.9f, 1.0f, 0.25f);
                yield return Loaded();
                Me.HideHandItems();
                yield return new WaitForSeconds(1.5f);
                yield return Close(name + "_back", Me.m_visEquipment.m_leftBackItemInstance, -0.7f, -1.25f);
            }
            controller.enabled = true;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
        }

        // Lays a crossbow in the air at this point, its nose to the right and leaning away, its gem's side to the camera Display
        // photographs it from.
        private static void Lay(GameObject crossbow, Vector3 at) {
            Transform frame = crossbow.GetComponentsInChildren<Transform>(true).First(t => t.name == "crossbow");
            Quaternion relative = Quaternion.Inverse(crossbow.transform.rotation) * frame.rotation;
            crossbow.transform.rotation = Quaternion.LookRotation(Quaternion.AngleAxis(-25f, Vector3.up) * Vector3.right, Vector3.up) * Quaternion.Inverse(relative);
            crossbow.transform.position += at - Whole(crossbow).center;
        }

        private static IEnumerator Display(string name, GameObject crossbow) {
            Bounds at = Whole(crossbow);
            Vector3 from = new Vector3(-0.15f, 0.75f, -0.65f).normalized * (0.6f + at.extents.magnitude * 1.5f);
            yield return LookSteps.Photo(name, at.center + from, at.center);
        }

        // Every mix of each kind, through the eight metals with a gem in every one, by day and at midnight, for the glow of the
        // Mistlands and Embersteel metals and of the gems; then at midnight through the seven gems that glow along the prod.
        internal static IEnumerator Glow() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            Gem[] gems = { Gem.Ruby, Gem.DragonTear, Gem.Iolite, Gem.Jade, Gem.Amber, Gem.Wisp, Gem.AncientGreen, Gem.Bloodstone };
            Gem[] auras = { Gem.Bloodstone, Gem.Iolite, Gem.Jade, Gem.AncientBlack, Gem.AncientGreen, Gem.AncientOrange, Gem.AncientPurple };
            Vector3 at = Me.transform.position + Vector3.up * 30f;
            foreach ((string when, string tod) in new[] { ("day", "0.5"), ("night", "0") }) {
                AutoTest.RunCommand("tod " + tod);
                yield return new WaitForSeconds(3f);
                foreach (WeaponType kind in kinds) {
                    for (int i = 0; i < mixes[kind].Length; i++) {
                        PartMaterial metal = Families.Metals[i % 8];
                        GameObject crossbow = LookSteps.Ours(Mixed(kind, metal, mixes[kind][i], gems[i % 8]), 1);
                        Lay(crossbow, at);
                        yield return new WaitForSeconds(0.3f);
                        yield return Display($"glow_{kind}_{when}_{i}_{metal}", crossbow);
                        Object.Destroy(crossbow);
                    }
                    if (when == "day") { continue; }
                    for (int i = 0; i < mixes[kind].Length; i++) {
                        Gem aura = auras[i % auras.Length];
                        GameObject crossbow = LookSteps.Ours(Mixed(kind, PartMaterial.Iron, mixes[kind][i], aura), 1);
                        Lay(crossbow, at);
                        yield return new WaitForSeconds(1.5f);
                        yield return Display($"aura_{kind}_{i}_{aura}", crossbow);
                        Object.Destroy(crossbow);
                    }
                }
            }
            AutoTest.RunCommand("tod 0.5");
        }

        // At midnight, a crossbow of each kind in hand with a Jade, loaded and halfway through a reload, to see the glow bend
        // with the prod.
        internal static IEnumerator Auras() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = 0f;
            foreach (WeaponType kind in kinds) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("BoltIron", 100, 1, 0, 0L, "", false);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return Holding(CoreSteps.Give(Mixed(kind, PartMaterial.Iron, mixes[kind][2], Gem.Jade), 1));
                yield return Loaded();
                yield return new WaitForSeconds(1.5f);
                GameObject held = Me.m_visEquipment.m_leftItemInstance;
                MeshFilter shell = held.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name == "aura");
                if (shell == null) { AutoTest.Fail($"crossbow {kind} with a Jade has no glow shell"); yield break; }
                AutoTest.Log($"crossbow aura {kind} loaded: shell {shell.sharedMesh.name} size {shell.sharedMesh.bounds.size}");
                yield return Close($"aura_held_{kind}_loaded", held, -0.35f, 0.2f, 1.0f);
                yield return Halfway(held);
                AutoTest.Log($"crossbow aura {kind} halfway: load {F(Load(held))} shell {shell.sharedMesh.name} size {shell.sharedMesh.bounds.size}");
                yield return Close($"aura_held_{kind}_reloading", held, 0.9f, 1.0f, 0.25f);
                yield return Loaded();
            }
            controller.enabled = true;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            AutoTest.RunCommand("tod 0.5");
        }

        // A shot and a whole reload of each mix with a spanner of its own, at low skill, from ahead and to the right, where
        // the stock's top faces while reloading.
        internal static IEnumerator Films(WeaponType kind) {
            if (mixes.ContainsKey(kind) == false) { yield break; }
            Me.SetGodMode(true);
            AutoTest.RunCommand("tod 0.5");
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = 0f;
            HashSet<string> spanners = new HashSet<string>();
            int n = -1;
            foreach (string[] styles in mixes[kind]) {
                n++;
                if (spanners.Add(styles[3]) == false) { continue; }
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("BoltIron", 100, 1, 0, 0L, "", false);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return Holding(CoreSteps.Give(Mixed(kind, PartMaterial.Iron, styles, Gem.Ruby), 1));
                yield return Loaded();
                yield return new WaitForSeconds(0.5f);
                Vector3 middle = Me.transform.position + Vector3.up * 1.3f + Me.transform.forward * 0.2f;
                float reload = Me.GetCurrentWeapon().GetWeaponLoadingTime();
                yield return Film.Record($"film_{kind}_{n}_{styles[3]}", middle + Me.transform.right * 1.2f + Me.transform.forward * 1.3f + Vector3.up * 0.25f, middle,
                    reload + 2.5f, ShotAndReload());
                Controls(false);
                yield return new WaitForSeconds(1f);
            }
            controller.enabled = true;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
        }

        // A shot kicks its shooter back out of the picture, so the player is held where it stood.
        private static IEnumerator ShotAndReload() {
            yield return new WaitForSeconds(0.6f);
            Player.m_localPlayer.StartCoroutine(Fire());
            for (float until = Time.time + 12f; Time.time < until;) {
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                Me.m_stamina = Me.GetMaxStamina();
                if (Time.time > until - 11.2f && Me.IsWeaponLoaded() && Reload() == null) { yield break; }
                yield return null;
            }
        }
    }
}
