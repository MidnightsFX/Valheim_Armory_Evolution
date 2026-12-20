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

    // Bows beside the game's own: their numbers, drawing, shooting and moving while drawing, and how they look doing it.
    internal static class BowSteps {
        private static Player Me => Player.m_localPlayer;

        private static void Expect(string what, string got, string want) {
            AutoTest.Log($"bow {what}: {(got == want ? "ok" : $"FAILED, got '{got}', want '{want}'")}");
            if (got != want) { AutoTest.Fail($"bow {what}: got '{got}', want '{want}'"); }
        }

        private static void Near(string what, float got, float want, float within) {
            bool ok = Mathf.Abs(got - want) <= within;
            AutoTest.Log($"bow {what}: {F(got)}, want {F(want)} ± {F(within)}: {(ok ? "ok" : "FAILED")}");
            if (ok == false) { AutoTest.Fail($"bow {what}: {F(got)}, want {F(want)} ± {F(within)}"); }
        }

        private static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static readonly WeaponType[] sizes = { WeaponType.Shortbow, WeaponType.Longbow, WeaponType.Greatbow };

        // The game's bow each plain longbow is, where there is one.
        private static readonly Dictionary<PartMaterial, string> game = new Dictionary<PartMaterial, string> {
            { PartMaterial.Bronze, "BowFineWood" }, { PartMaterial.Iron, "BowHuntsman" }, { PartMaterial.Silver, "BowDraugrFang" }, { PartMaterial.Mistlands, "BowSpineSnap" },
            { PartMaterial.Flametal, "BowAshlands" }, { PartMaterial.Embersteel, "BowAshlands" }, { PartMaterial.Gold, "BowGold" },
        };

        internal static string Damage(HitData.DamageTypes d) => string.Join(" ", new[] {
            ("blunt", d.m_blunt), ("slash", d.m_slash), ("pierce", d.m_pierce), ("fire", d.m_fire), ("frost", d.m_frost), ("lightning", d.m_lightning), ("poison", d.m_poison), ("spirit", d.m_spirit),
        }.Where(t => t.Item2 != 0f).Select(t => $"{t.Item1} {F(t.Item2)}"));

        private static string Stats(ItemDrop.ItemData.SharedData s) =>
            $"{s.m_itemType} {s.m_skillType} {s.m_animationState} damage [{Damage(s.m_damages)}] +[{Damage(s.m_damagesPerLevel)}] draw {F(s.m_attack.m_drawDurationMin)} " +
            $"stamina {F(s.m_attack.m_drawStaminaDrain)} speed {F(s.m_attack.m_projectileVel)} spread {F(s.m_attack.m_projectileAccuracy)}/{F(s.m_attack.m_projectileAccuracyMin)} " +
            $"knockback {F(s.m_attackForce)} durability {F(s.m_maxDurability)}+{F(s.m_durabilityPerLevel)} ammo {s.m_ammoType}";

        private static string Carried(ItemDrop.ItemData.SharedData s) => $"weight {F(s.m_weight)} move {F(s.m_movementModifier)}";

        private static string Costs(Recipe recipe) => recipe == null ? "none" : string.Join(" ",
            recipe.m_resources.Select(r => $"{r.m_resItem.name}:{r.m_amount}/{r.m_amountPerLevel}").OrderBy(t => t, System.StringComparer.Ordinal)) + $" at {recipe.m_craftingStation?.name} {recipe.m_minStationLevel}";

        // A plain longbow is the game's bow of its tier, and the other sizes are scaled from it.
        internal static IEnumerator Numbers() {
            foreach (PartMaterial material in Families.Metals) {
                CompiledWeapon[] made = sizes.Select(size => WeaponCompiler.Get(WeaponBuild.Default(size, material))).ToArray();
                for (int i = 0; i < sizes.Length; i++) {
                    AutoTest.Log($"bow {material} {sizes[i]}: {Stats(made[i].Shared)} {Carried(made[i].Shared)} drawn walk {F(made[i].DrawnWalk)} run {F(made[i].DrawnRun)}");
                    AutoTest.Log($"bow {material} {sizes[i]} costs {Costs(made[i].Recipe)}");
                    Expect($"{material} {sizes[i]} is a bow", $"{made[i].Shared.m_itemType} {made[i].Shared.m_attack.m_bowDraw}", "Bow True");
                }
                ItemDrop.ItemData.SharedData longbow = made[1].Shared;
                if (game.TryGetValue(material, out string bow)) {
                    ItemDrop.ItemData.SharedData source = WeaponItems.SharedOf(bow);
                    Expect($"{material} longbow is the game's {bow}", Stats(longbow), Stats(source));
                    Recipe recipe = ObjectDB.instance.m_recipes.FirstOrDefault(r => r.m_item != null && r.m_item.name == bow);
                    AutoTest.Log($"bow {material}: the game's {bow} costs {Costs(recipe)}");
                }
                float pierce = longbow.m_damages.m_pierce;
                Near($"{material} shortbow damage", made[0].Shared.m_damages.m_pierce / pierce, 0.7f, 0.03f);
                Near($"{material} greatbow damage", made[2].Shared.m_damages.m_pierce / pierce, 1.35f, 0.03f);
                Expect($"{material} draw times", string.Join(" ", made.Select(m => F(m.Shared.m_attack.m_drawDurationMin))), "1.9 2.5 3.75");
                Expect($"{material} carried", string.Join(", ", made.Select(m => Carried(m.Shared))), "weight 1 move -0.025, weight 1.5 move -0.05, weight 3 move -0.1");
                Expect($"{material} drawn", string.Join(", ", made.Select(m => $"{F(m.DrawnWalk)}/{F(m.DrawnRun)}")), "1/0.75, 1/0, 0.17/0");
            }
            yield break;
        }

        private static ItemDrop.ItemData Plain(WeaponType size, PartMaterial material = PartMaterial.Iron) => CoreSteps.Give(WeaponBuild.Default(size, material), 1);

        private static IEnumerator Holding(ItemDrop.ItemData bow) {
            Me.UnequipAllItems();
            Me.EquipItem(bow);
            yield return new WaitForSeconds(1.2f);
        }

        private static void Controls(bool hold, Vector3 move = default, bool run = false) =>
            Me.SetControls(move, false, hold, false, false, false, false, false, false, run, false);

        // Draws, shoots at a still troll eight meters off and draws again, for this long: the time a full draw takes, and the
        // damage a shot and a second. Every hit is pinned to the middle of the game's spread. The game lets a draw begin while
        // the last shot is still being loosed, but loses the shot if it is let go before that ends, so a player waits for it.
        private static IEnumerator Shoot(string name, ItemDrop.ItemData bow, float skill, float seconds, Dictionary<string, (float hit, float second)> dealt) {
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = skill;
            yield return Holding(bow);
            Character troll = Arena.Spawn("Troll", Vector3.zero);
            yield return new WaitForSeconds(1f);
            float before = troll.GetHealth(), last = before, start = Time.time, drawing = -1f, drawn = -1f;
            int shots = 0, hits = 0;
            bool hold = true;
            while (Time.time - start < seconds) {
                Me.m_stamina = Me.GetMaxStamina();
                float draw = Me.GetAttackDrawPercentage();
                if (drawing < 0f && draw > 0f) { drawing = Time.time; }
                if (hold && draw >= 1f && Me.InAttack() == false) {
                    if (drawn < 0f) { drawn = Time.time - drawing; }
                    hold = false;
                    shots++;
                    Arena.Place(troll, Vector3.zero, Vector3.back);
                } else if (hold == false && draw <= 0f) {
                    hold = true;
                }
                Controls(hold);
                if (troll.GetHealth() < last - 0.01f) { hits++; }
                last = troll.GetHealth();
                yield return null;
            }
            Controls(false);
            yield return new WaitForSeconds(1.5f);
            float total = before - troll.GetHealth();
            dealt[$"{name} {F(skill)}"] = (hits == 0 ? 0f : total / hits, total / seconds);
            int spent = 100 - Me.GetInventory().CountItems("$item_arrow_iron");
            AutoTest.Log($"bow shoot {name} skill {F(skill)}: full draw in {F(drawn)} s, {shots} shots, {spent} arrows, {hits} hits, {F(hits == 0 ? 0f : total / hits)} a hit, {F(total / seconds)} a second");
            Arena.Clear();
        }

        internal static IEnumerator Shooting() {
            Harmony harmony = new Harmony("vae.autotest.bows");
            Arena.PinDamage(harmony);
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Dictionary<string, (float hit, float second)> dealt = new Dictionary<string, (float hit, float second)>();
            foreach (float skill in new[] { 0f, 100f }) {
                foreach (string name in new[] { "BowHuntsman", "Shortbow", "Longbow", "Greatbow" }) {
                    Me.GetInventory().RemoveAll();
                    Me.GetInventory().AddItem("ArrowIron", 100, 1, 0, 0L, "", false);
                    ItemDrop.ItemData bow = name.StartsWith("Bow") ? Arena.Give(name) : Plain((WeaponType)System.Enum.Parse(typeof(WeaponType), name));
                    yield return Shoot(name, bow, skill, 24f, dealt);
                }
            }
            controller.enabled = true;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 0f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            harmony.UnpatchSelf();
            float Ratio(string name, string skill, bool second) => second ? dealt[$"{name} {skill}"].second / dealt[$"Longbow {skill}"].second : dealt[$"{name} {skill}"].hit / dealt[$"Longbow {skill}"].hit;
            Near("unskilled shortbow keeps up with the longbow", Ratio("Shortbow", "0", true), 1.03f, 0.08f);
            Near("skilled shortbow falls a little behind", Ratio("Shortbow", "100", true), 0.88f, 0.06f);
            foreach (string skill in new[] { "0", "100" }) {
                Expect($"greatbow hits hardest at skill {skill}", Ratio("Greatbow", skill, false) > 1.15f ? "yes" : "no", "yes");
                Near($"greatbow a little behind each second at skill {skill}", Ratio("Greatbow", skill, true), 0.89f, 0.06f);
            }
        }

        internal static readonly List<HitData> hits = new List<HitData>();

        internal static void Struck(HitData hit) {
            if (hit.GetAttacker() == Me) { hits.Add(hit.Clone()); }
        }

        internal static string Elements(HitData.DamageTypes d) => string.Join(" ", new[] { ("fire", d.m_fire), ("frost", d.m_frost), ("lightning", d.m_lightning), ("poison", d.m_poison), ("spirit", d.m_spirit) }
            .Where(t => t.Item2 > 0f).Select(t => t.Item1));

        // A gem's element and an ancient gem's mark go with every arrow, as with a swing. Wooden arrows carry no element of
        // their own, and a plain iron longbow none either.
        internal static IEnumerator Gems() {
            Harmony harmony = new Harmony("vae.autotest.bowgems");
            harmony.Patch(AccessTools.Method(typeof(Character), nameof(Character.Damage)), prefix: new HarmonyMethod(typeof(BowSteps), nameof(Struck)));
            Arena.PinDamage(harmony);
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 100f;
            foreach (Gem gem in new[] { Gem.None, Gem.Ruby, Gem.Amber, Gem.Silver, Gem.Bloodstone, Gem.Iolite, Gem.AncientBlack, Gem.AncientGreen, Gem.AncientOrange, Gem.AncientPurple }) {
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("ArrowWood", 20, 1, 0, 0L, "", false);
                WeaponBuild build = WeaponBuild.Default(WeaponType.Longbow, PartMaterial.Iron).With(gem);
                yield return Holding(CoreSteps.Give(build, 1));
                Character troll = Arena.Spawn("Troll", Vector3.zero);
                yield return new WaitForSeconds(1f);
                hits.Clear();
                yield return Drawing(1.5f);
                for (float until = Time.time + 3f; Time.time < until && hits.Count == 0;) {
                    Controls(false);
                    yield return null;
                }
                yield return new WaitForSeconds(0.5f);
                StatusEffect mark = WeaponCompiler.Get(build).Shared.m_attackStatusEffect;
                int want = mark == null ? 0 : mark.NameHash();
                HitData hit = hits.FirstOrDefault();
                AutoTest.Log($"bow gem {gem}: {(hit == null ? "no hit" : $"[{Damage(hit.m_damage)}] mark {hit.m_statusEffectHash}")}, bow [{Damage(WeaponCompiler.Get(build).Shared.m_damages)}], mark {mark?.name ?? "none"}");
                Expect($"{gem} arrow hits", hit == null ? "no" : "yes", "yes");
                if (hit != null) {
                    Expect($"{gem} arrow's elements", Elements(hit.m_damage), Elements(WeaponCompiler.Get(build).Shared.m_damages));
                    Expect($"{gem} arrow's mark", hit.m_statusEffectHash.ToString(), want.ToString());
                    if (mark != null) { Expect($"{gem} arrow marks the troll", troll.GetSEMan().HaveStatusEffect(want) ? "yes" : "no", "yes"); }
                }
                Arena.Clear();
            }
            controller.enabled = true;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 0f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            harmony.UnpatchSelf();
        }

        private static IEnumerator Pace(string what, bool hold, bool run, Dictionary<string, float> speeds) {
            Arena.Place(Me, new Vector3(0f, 0f, -20f), Vector3.forward);
            yield return new WaitForSeconds(0.6f);
            float start = Time.time;
            Vector3 from = Vector3.zero;
            while (Time.time - start < 3.5f) {
                Controls(hold, Vector3.forward, run);
                Me.m_stamina = Me.GetMaxStamina();
                if (from == Vector3.zero && Time.time - start > 1.5f) { from = Me.transform.position; }
                yield return null;
            }
            Vector3 moved = Me.transform.position - from;
            moved.y = 0f;
            speeds[what] = moved.magnitude / (Time.time - start - 1.5f);
            AutoTest.Log($"bow move {what}: {F(speeds[what])} m/s, drawing {Me.IsDrawingBow()}, running {Me.IsRunning()}");
            Controls(false);
            yield return new WaitForSeconds(1.2f);
        }

        // Walking and running with each bow drawn and not.
        internal static IEnumerator Moving() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Run).m_level = 0f;
            Dictionary<string, float> speeds = new Dictionary<string, float>();
            foreach (string name in new[] { "BowHuntsman", "Shortbow", "Longbow", "Greatbow" }) {
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("ArrowIron", 100, 1, 0, 0L, "", false);
                yield return Holding(name.StartsWith("Bow") ? Arena.Give(name) : Plain((WeaponType)System.Enum.Parse(typeof(WeaponType), name)));
                foreach ((string how, bool hold, bool run) in new[] { ("walk", false, false), ("walk drawn", true, false), ("run", false, true), ("run drawn", true, true) }) {
                    yield return Pace($"{name} {how}", hold, run, speeds);
                }
            }
            controller.enabled = true;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            float Ratio(string name, string a, string b) => speeds[$"{name} {a}"] / speeds[$"{name} {b}"];
            Near("game's bow drawn walks as it walks", Ratio("BowHuntsman", "walk drawn", "walk"), 1f, 0.05f);
            Near("game's bow drawn cannot run", Ratio("BowHuntsman", "run drawn", "walk"), 1f, 0.05f);
            Near("longbow is the game's drawn", Ratio("Longbow", "run drawn", "walk"), 1f, 0.05f);
            Near("shortbow runs drawn a little slower", Ratio("Shortbow", "run drawn", "run"), 0.75f, 0.05f);
            Near("greatbow crawls drawn", Ratio("Greatbow", "walk drawn", "walk"), 0.17f, 0.04f);
        }

        private static readonly FieldInfo bending = AccessTools.Field(typeof(BowDraw), "bend");

        // The string's first piece starts at its middle, which must be in the drawing hand, with the limbs bent all the way.
        internal static void AtHand(string what, GameObject held, VisEquipment holder = null) {
            BowDraw draw = held.GetComponentInChildren<BowDraw>();
            Transform[] strands = held.GetComponentsInChildren<Transform>().Where(t => t.name == "string").ToArray();
            float reach = (strands[0].position - (holder ?? Me.m_visEquipment).m_rightHand.position).magnitude, bend = (float)bending.GetValue(draw);
            AutoTest.Log($"{what} drawn: bend {F(bend)}, {strands.Length} pieces of string, its middle {F(reach)} m from the drawing hand");
            Near($"{what} string at the hand", reach, 0.06f, 0.05f);
            Near($"{what} bent", bend, 1f, 0.1f);
        }

        private static IEnumerator Picture(string name, float side = 1f) {
            Vector3 middle = Me.transform.position + Vector3.up * 1.1f;
            yield return LookSteps.Photo(name, middle - Me.transform.right * 3.0f * side + Me.transform.forward * 1.8f + Vector3.up * 0.2f, middle);
        }

        // Each size at rest, at full draw seen from the side and from the front, and on the back, with the game's Huntsman bow
        // for its size. The string must reach the drawing hand.
        internal static IEnumerator Looks() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("tod 0.5");
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 100f;
            foreach (string name in new[] { "BowHuntsman", "Shortbow", "Longbow", "Greatbow" }) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("ArrowWood", 100, 1, 0, 0L, "", false);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return Holding(name.StartsWith("Bow") ? Arena.Give(name) : Plain((WeaponType)System.Enum.Parse(typeof(WeaponType), name)));
                GameObject held = Me.m_visEquipment.m_leftItemInstance;
                Bounds at = Whole(held);
                AutoTest.Log($"bow looks {name} rest: {F(at.size.magnitude)} m across, lowest {F(at.min.y - Me.transform.position.y)} m above the feet");
                yield return Picture($"bow_{name}_rest");
                float start = Time.time;
                while (Time.time - start < 2.5f) {
                    Controls(true);
                    Me.m_stamina = Me.GetMaxStamina();
                    yield return null;
                }
                if (held.GetComponentInChildren<BowDraw>() != null) { AtHand($"bow looks {name}", held); }
                Controls(true);
                yield return Picture($"bow_{name}_drawn");
                Controls(true);
                Vector3 middleOf = Me.transform.position + Vector3.up * 1.3f;
                yield return LookSteps.Photo($"bow_{name}_drawn_front", middleOf + Me.transform.forward * 3.2f + Me.transform.right * 0.8f + Vector3.up * 0.3f, middleOf);
                Controls(false);
                yield return new WaitForSeconds(1.5f);
                Me.HideHandItems();
                yield return new WaitForSeconds(1.5f);
                GameObject back = Me.m_visEquipment.m_leftBackItemInstance;
                if (back != null) {
                    Bounds onBack = Whole(back);
                    AutoTest.Log($"bow looks {name} back: lowest {F(onBack.min.y - Me.transform.position.y)} m above the feet");
                }
                Vector3 behind = Me.transform.position + Vector3.up * 1.1f;
                yield return LookSteps.Photo($"bow_{name}_back", behind - Me.transform.forward * 3.2f + Me.transform.right * 1.4f + Vector3.up * 0.3f, behind);
            }
            controller.enabled = true;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 0f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
        }

        // Every shape of every part, with a wrap that hangs in the second, fourth and fifth.
        private static readonly Dictionary<WeaponType, string[][]> mixes = new Dictionary<WeaponType, string[][]> {
            [WeaponType.Shortbow] = new[] {
                new[] { "Recurve", "Wrapped", "Pinecone", "Sinew" }, new[] { "Horn", "Roped", "Lyre", "Charms" }, new[] { "Reflex", "Coiled", "Wing", "Coil" },
                new[] { "Hunter", "Scaled", "Maul", "Ribbons" }, new[] { "Winged", "Furred", "Crescent", "Chains" }, new[] { "Ram", "Guarded", "Curl", "Scroll" },
                new[] { "Shard", "Laced", "Spur", "Knobbed" }, new[] { "Recurve", "Scaled", "Wolf", "Feathers" }, new[] { "Horn", "Laced", "Dragon", "Fur" },
                new[] { "Reflex", "Wrapped", "Raven", "Charms" },
            },
            [WeaponType.Longbow] = new[] {
                new[] { "Selfbow", "Wrapped", "Pinecone", "Sinew" }, new[] { "Knotwork", "Roped", "Lyre", "Charms" }, new[] { "Twisted", "Coiled", "Wing", "Coil" },
                new[] { "Carapace", "Scaled", "Maul", "Ribbons" }, new[] { "Braided", "Furred", "Crescent", "Chains" }, new[] { "Tendril", "Guarded", "Curl", "Scroll" },
                new[] { "Spine", "Laced", "Spur", "Knobbed" }, new[] { "Selfbow", "Scaled", "Wolf", "Feathers" }, new[] { "Knotwork", "Laced", "Dragon", "Fur" },
                new[] { "Twisted", "Wrapped", "Raven", "Charms" },
            },
            [WeaponType.Greatbow] = new[] {
                new[] { "Heavy", "Wrapped", "Pinecone", "Sinew" }, new[] { "Twin", "Roped", "Lyre", "Charms" }, new[] { "Boned", "Coiled", "Wing", "Coil" },
                new[] { "Clubbed", "Scaled", "Maul", "Ribbons" }, new[] { "Rooted", "Furred", "Crescent", "Chains" }, new[] { "Scrolled", "Guarded", "Curl", "Scroll" },
                new[] { "Ribbed", "Laced", "Spur", "Knobbed" }, new[] { "Heavy", "Scaled", "Wolf", "Feathers" }, new[] { "Twin", "Laced", "Dragon", "Fur" },
                new[] { "Boned", "Wrapped", "Raven", "Charms" },
            },
        };

        // The mixes each size films: the ones with a wrap that hangs.
        private static readonly Dictionary<WeaponType, int[]> filmed = new Dictionary<WeaponType, int[]> {
            [WeaponType.Shortbow] = new[] { 1, 3, 4 },
            [WeaponType.Longbow] = new[] { 1, 3, 4 },
            [WeaponType.Greatbow] = new[] { 1, 3, 4 },
        };

        private static WeaponBuild Mixed(WeaponType size, PartMaterial material, string[] names, Gem gem) {
            WeaponBuild build = WeaponBuild.Default(size, material).With(gem);
            for (int i = 0; i < 4; i++) {
                IReadOnlyList<string> styles = WeaponCatalog.Of(size).Components[i].Shapes;
                build = build.With(i, new PartChoice(styles.ToList().FindIndex(s => s.Equals(names[i], System.StringComparison.OrdinalIgnoreCase)), material));
            }
            return Families.Sound(build);
        }

        private static IEnumerator Drawing(float seconds) {
            float start = Time.time;
            while (Time.time - start < seconds) {
                Controls(true);
                Me.m_stamina = Me.GetMaxStamina();
                yield return null;
            }
        }

        // Each mix of a size in hand at rest and at full draw, and on the back, every other one with a gem.
        internal static IEnumerator Held(WeaponType size) {
            Me.SetGodMode(true);
            AutoTest.RunCommand("tod 0.5");
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 100f;
            int n = 0;
            foreach (string[] styles in mixes[size]) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("ArrowWood", 100, 1, 0, 0L, "", false);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return Holding(CoreSteps.Give(Mixed(size, Families.Metals[n % 8], styles, n % 2 == 0 ? Gem.Ruby : Gem.None), 1));
                string name = $"held_{n++}_{size}_{string.Join("_", styles)}";
                yield return Close(name + "_rest", Me.m_visEquipment.m_leftItemInstance, -1.25f, 0.5f);
                yield return Drawing(2.5f);
                Controls(true);
                AtHand(name, Me.m_visEquipment.m_leftItemInstance);
                yield return Close(name + "_drawn", Me.m_visEquipment.m_leftItemInstance, -1.25f, 0.1f);
                Controls(true);
                yield return Close(name + "_drawn_front", Me.m_visEquipment.m_leftItemInstance, -0.55f, 1.1f);
                Controls(false);
                yield return new WaitForSeconds(1.5f);
                Me.HideHandItems();
                yield return new WaitForSeconds(1.5f);
                yield return Close(name + "_back", Me.m_visEquipment.m_leftBackItemInstance, -0.7f, -1.25f);
            }
            controller.enabled = true;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 0f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
        }

        // Each size in the eight metals side by side, seen from the side, a gem in every one: by day, and at midnight for the glow
        // of the Mistlands and Embersteel metals and of the gems.
        internal static IEnumerator Glow() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            Gem[] gems = { Gem.Ruby, Gem.DragonTear, Gem.Iolite, Gem.Jade, Gem.Amber, Gem.Wisp, Gem.AncientGreen, Gem.Bloodstone };
            Quaternion upright = Quaternion.LookRotation(Vector3.up, Vector3.right) * Quaternion.Inverse(BowWeapon.Frame);
            foreach ((string when, string tod) in new[] { ("day", "0.5"), ("night", "0") }) {
                AutoTest.RunCommand("tod " + tod);
                yield return new WaitForSeconds(3f);
                foreach (WeaponType size in Families.Bows) {
                    List<GameObject> bows = Families.Metals.Select((material, i) => LookSteps.Ours(Mixed(size, material, mixes[size][i], gems[i]), 1)).ToList();
                    Vector3 origin = Me.transform.position + Vector3.up * 30f;
                    bows[0].transform.SetPositionAndRotation(origin, upright);
                    float length = Whole(bows[0]).size.y, apart = length * 0.36f;
                    for (int i = 0; i < bows.Count; i++) { bows[i].transform.SetPositionAndRotation(origin + Vector3.right * (i * apart), upright); }
                    for (int half = 0; half < 2; half++) {
                        Vector3 middle = origin + Vector3.right * (half * 4 + 1.5f) * apart + Vector3.up * (Whole(bows[0]).center.y - origin.y);
                        yield return LookSteps.Photo($"glow_{size}_{when}_{half}", middle + Vector3.back * length * 1.05f, middle);
                    }
                    if (when == "night") {
                        // One at a time: the game's camera clips what is nearer than about half a metre, so these are taken from farther.
                        for (int i = 0; i < bows.Count; i++) {
                            for (int j = 0; j < bows.Count; j++) { bows[j].SetActive(j == i); }
                            Vector3 grip = bows[i].transform.Find("bow").position;
                            yield return LookSteps.Photo($"glow_{size}_grip_{i}", grip + Vector3.back * 0.75f + Vector3.left * 0.15f, grip, 2.5f);
                        }
                    }
                    bows.ForEach(Object.Destroy);
                }
            }
            AutoTest.RunCommand("tod 0.5");
        }

        // At midnight, each size with the seven gems that glow along its limbs, side by side, then one in hand at rest and
        // drawn, to see the glow bend with the limbs.
        internal static IEnumerator Auras() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0");
            yield return new WaitForSeconds(3f);
            Gem[] gems = { Gem.Bloodstone, Gem.Iolite, Gem.Jade, Gem.AncientBlack, Gem.AncientGreen, Gem.AncientOrange, Gem.AncientPurple };
            Quaternion upright = Quaternion.LookRotation(Vector3.up, Vector3.right) * Quaternion.Inverse(BowWeapon.Frame);
            foreach (WeaponType size in Families.Bows) {
                List<GameObject> bows = gems.Select((gem, i) => LookSteps.Ours(Mixed(size, PartMaterial.Iron, mixes[size][i], gem), 1)).ToList();
                Vector3 origin = Me.transform.position + Vector3.up * 30f;
                bows[0].transform.SetPositionAndRotation(origin, upright);
                float length = Whole(bows[0]).size.y, apart = length * 0.36f;
                for (int i = 0; i < bows.Count; i++) { bows[i].transform.SetPositionAndRotation(origin + Vector3.right * (i * apart), upright); }
                yield return new WaitForSeconds(2f);
                for (int half = 0; half < 2; half++) {
                    Vector3 middle = origin + Vector3.right * (half * 3.5f + 1.5f) * apart + Vector3.up * (Whole(bows[0]).center.y - origin.y);
                    yield return LookSteps.Photo($"aura_{size}_{half}", middle + Vector3.back * length * 1.05f, middle);
                }
                bows.ForEach(Object.Destroy);
            }
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 100f;
            foreach (WeaponType size in Families.Bows) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("ArrowWood", 100, 1, 0, 0L, "", false);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return Holding(CoreSteps.Give(Mixed(size, PartMaterial.Iron, mixes[size][2], Gem.Jade), 1));
                yield return new WaitForSeconds(1.5f);
                yield return Close($"aura_held_{size}_rest", Me.m_visEquipment.m_leftItemInstance, -1.25f, 0.5f);
                yield return Drawing(2.5f);
                Controls(true);
                yield return Close($"aura_held_{size}_drawn", Me.m_visEquipment.m_leftItemInstance, -1.25f, 0.1f);
                Controls(false);
                yield return new WaitForSeconds(1.5f);
            }
            controller.enabled = true;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 0f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            AutoTest.RunCommand("tod 0.5");
        }

        // What hangs from a wrap hangs down, in the hand, at full draw, where it goes with the limb, and on the back.
        internal static IEnumerator Hanging() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("tod 0.5");
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 100f;
            foreach ((WeaponType size, int mix, int count) in new[] { (WeaponType.Shortbow, 1, 6), (WeaponType.Longbow, 3, 4), (WeaponType.Greatbow, 4, 4) }) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("ArrowWood", 100, 1, 0, 0L, "", false);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                ItemDrop.ItemData bow = CoreSteps.Give(Mixed(size, PartMaterial.Iron, mixes[size][mix], Gem.None), 1);
                string wrap = mixes[size][mix][3];
                yield return Holding(bow);
                yield return new WaitForSeconds(2f);
                GameObject held = Me.m_visEquipment.m_leftItemInstance;
                Vector3[] braced = Hung(held).Select(piece => piece.localPosition).ToArray();
                Expect($"{size} {wrap} in the hand", Hangs(held), $"{count} hang down");
                yield return Close($"hang_{size}_{wrap}_rest", held, -1.25f, 0.5f);
                yield return Drawing(2.5f);
                Controls(true);
                float moved = Hung(held).Select((piece, i) => (piece.localPosition - braced[i]).magnitude).DefaultIfEmpty(0f).Min();
                Expect($"{size} {wrap} goes with the limb at full draw", $"{moved > 0.02f} {Hangs(held)}", $"True {count} hang down");
                yield return Close($"hang_{size}_{wrap}_drawn", held, -1.25f, 0.1f);
                Controls(false);
                yield return new WaitForSeconds(1f);
                Me.HideHandItems();
                yield return new WaitForSeconds(3f);
                GameObject carried = Me.m_visEquipment.m_leftBackItemInstance;
                Expect($"{size} {wrap} on the back", carried == null ? "no bow" : Hangs(carried), $"{count} hang down");
                if (carried != null) { yield return LookSteps.Photo($"hang_{size}_{wrap}_back", Me.transform.position + Vector3.up * 1.3f - Me.transform.forward * 1.6f, Me.transform.position + Vector3.up * 1.2f); }
            }
            controller.enabled = true;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 0f;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
        }

        private static Transform[] Hung(GameObject bow) => bow.GetComponentsInChildren<Transform>().Where(piece => piece.name == "hanging").ToArray();

        // How many things hang from the bow, and whether each lies within a few degrees of straight down from where it hangs.
        internal static string Hangs(GameObject bow) {
            Transform[] pieces = Hung(bow);
            int down = pieces.Count(piece => {
                Bounds box = piece.GetComponent<MeshRenderer>().bounds;
                Vector3 off = box.center - piece.position;
                return off.y < -0.01f && Vector3.Angle(off, Vector3.down) < 20f;
            });
            if (down == pieces.Length) { return $"{pieces.Length} hang down"; }
            string where = string.Join(" ", pieces.Select(piece => (piece.GetComponent<MeshRenderer>().bounds.center - piece.position).ToString("F3")));
            return $"{down} of {pieces.Length} hang down, each's middle from its tie at {where}";
        }

        // A picture of the bow alone, from this far to the player's right and ahead of it, sized to the whole bow.
        private static IEnumerator Close(string name, GameObject bow, float right, float ahead) {
            Bounds at = Whole(bow);
            Vector3 from = new Vector3(right, 0.08f, ahead).normalized * (0.55f + at.extents.magnitude * 1.25f);
            yield return LookSteps.Photo(name, at.center + Me.transform.TransformDirection(from), at.center);
        }

        // Two draws and shots of each filmed mix, seen from the side at low skill, so the draw is slow enough to follow.
        internal static IEnumerator Films(WeaponType size) {
            Me.SetGodMode(true);
            AutoTest.RunCommand("tod 0.5");
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 0f;
            foreach (int n in filmed[size]) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Me.GetInventory().AddItem("ArrowWood", 100, 1, 0, 0L, "", false);
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return Holding(CoreSteps.Give(Mixed(size, PartMaterial.Iron, mixes[size][n], Gem.Ruby), 1));
                Vector3 middle = Me.transform.position + Vector3.up * 1.25f + Me.transform.forward * 0.35f;
                yield return Film.Record($"film_{size}_{n}", middle - Me.transform.right * 1.9f + Me.transform.forward * 0.2f + Vector3.up * 0.05f, middle, 7f, Shots());
                Controls(false);
                yield return new WaitForSeconds(1f);
            }
            controller.enabled = true;
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
        }

        private static IEnumerator Shots() {
            yield return new WaitForSeconds(0.5f);
            for (int shot = 0; shot < 2; shot++) {
                yield return Drawing(2.2f);
                float start = Time.time;
                while (Time.time - start < 1.0f) {
                    Controls(false);
                    yield return null;
                }
            }
        }

        private static Bounds Whole(GameObject held) {
            Renderer[] renderers = held.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r is not ParticleSystemRenderer).ToArray();
            Bounds all = renderers[0].bounds;
            foreach (Renderer renderer in renderers) { all.Encapsulate(renderer.bounds); }
            return all;
        }
    }
}
