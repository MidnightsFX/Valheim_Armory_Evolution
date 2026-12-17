using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ValheimArmoryEvolution.modules.Parts;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Shields beside the game's own.
    internal static class ShieldSteps {
        private static Player Me => Player.m_localPlayer;

        private static void Expect(string what, string got, string want) {
            AutoTest.Log($"shield {what}: {(got == want ? "ok" : $"FAILED, got '{got}', want '{want}'")}");
            if (got != want) { AutoTest.Fail($"shield {what}: got '{got}', want '{want}'"); }
        }

        private static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        // The plain shield of each shape and metal as planned, and the game's shield of that shape and tier where it has one
        // that blocks the same and is made of the same.
        private static readonly (WeaponType Shape, Metal Metal, float Block, float Force, float ForcePerLevel, float Parry, float Weight, float Durability, string Game, bool SameRecipe)[] plain = {
            (WeaponType.Buckler, Metal.Bronze, 16, 30, 0, 2.5f, 3, 200, "ShieldBronzeBuckler", true),
            (WeaponType.Buckler, Metal.Iron, 28, 30, 0, 2.5f, 4, 200, "ShieldIronBuckler", true),
            (WeaponType.Buckler, Metal.Silver, 45, 30, 0, 2.5f, 4, 200, null, false),
            (WeaponType.Buckler, Metal.BlackMetal, 61, 30, 0, 2.5f, 4, 200, null, false),
            (WeaponType.Buckler, Metal.Mistlands, 78, 30, 0, 2.5f, 5, 250, "ShieldCarapaceBuckler", true),
            (WeaponType.Buckler, Metal.Flametal, 83, 30, 0, 2.5f, 4, 300, null, false),
            (WeaponType.Buckler, Metal.Embersteel, 83, 30, 0, 2.5f, 4, 300, null, false),
            (WeaponType.Buckler, Metal.Gold, 88, 30, 0, 2.5f, 4, 400, "ShieldGoldBuckler", false),
            (WeaponType.RoundShield, Metal.Bronze, 24, 30, 5, 1.5f, 4, 200, null, false),
            (WeaponType.RoundShield, Metal.Iron, 42, 40, 5, 1.5f, 5, 200, "ShieldBanded", true),
            (WeaponType.RoundShield, Metal.Silver, 60, 40, 5, 1.5f, 5, 200, "ShieldSilver", true),
            (WeaponType.RoundShield, Metal.BlackMetal, 78, 50, 5, 1.5f, 5, 200, "ShieldBlackmetal", true),
            (WeaponType.RoundShield, Metal.Mistlands, 96, 50, 5, 1.5f, 5, 250, "ShieldCarapace", true),
            (WeaponType.RoundShield, Metal.Flametal, 114, 50, 5, 1.5f, 5, 300, "ShieldFlametal", true),
            (WeaponType.RoundShield, Metal.Embersteel, 114, 50, 5, 1.5f, 5, 300, null, false),
            (WeaponType.RoundShield, Metal.Gold, 132, 50, 5, 1.5f, 5, 400, "ShieldGold", false),
            (WeaponType.KiteShield, Metal.Bronze, 28, 100, 5, 0, 4, 200, null, false),
            (WeaponType.KiteShield, Metal.Iron, 47, 100, 5, 0, 4, 200, null, false),
            (WeaponType.KiteShield, Metal.Silver, 69, 100, 5, 0, 5, 250, null, false),
            (WeaponType.KiteShield, Metal.BlackMetal, 91, 150, 5, 0, 5, 200, null, false),
            (WeaponType.KiteShield, Metal.Mistlands, 109, 150, 5, 0, 5, 250, null, false),
            (WeaponType.KiteShield, Metal.Flametal, 127, 150, 5, 0, 5, 300, null, false),
            (WeaponType.KiteShield, Metal.Embersteel, 127, 150, 5, 0, 5, 300, null, false),
            (WeaponType.KiteShield, Metal.Gold, 145, 150, 5, 0, 5, 400, null, false),
            (WeaponType.TowerShield, Metal.Bronze, 32, 100, 5, 0, 4, 200, "ShieldBoneTower", false),
            (WeaponType.TowerShield, Metal.Iron, 52, 100, 5, 0, 4, 200, "ShieldIronTower", true),
            (WeaponType.TowerShield, Metal.Silver, 78, 100, 5, 0, 5, 250, null, false),
            (WeaponType.TowerShield, Metal.BlackMetal, 104, 150, 5, 0, 5, 200, "ShieldBlackmetalTower", true),
            (WeaponType.TowerShield, Metal.Mistlands, 122, 150, 5, 0, 5, 250, null, false),
            (WeaponType.TowerShield, Metal.Flametal, 140, 150, 5, 0, 5, 300, "ShieldFlametalTower", true),
            (WeaponType.TowerShield, Metal.Embersteel, 140, 150, 5, 0, 5, 300, null, false),
            (WeaponType.TowerShield, Metal.Gold, 158, 150, 5, 0, 5, 400, "ShieldGoldTower", false),
        };

        private static readonly Dictionary<WeaponType, float> speed = new Dictionary<WeaponType, float> {
            { WeaponType.Buckler, -0.05f }, { WeaponType.RoundShield, -0.05f }, { WeaponType.KiteShield, -0.075f }, { WeaponType.TowerShield, -0.1f },
        };

        private static string Stats(ItemDrop.ItemData.SharedData s) =>
            $"{s.m_itemType} block {F(s.m_blockPower)}+{F(s.m_blockPowerPerLevel)} force {F(s.m_deflectionForce)}+{F(s.m_deflectionForcePerLevel)} parry {F(s.m_timedBlockBonus)} " +
            $"weight {F(s.m_weight)} speed {F(s.m_movementModifier)} durability {F(s.m_maxDurability)}+{F(s.m_durabilityPerLevel)}";

        private static string Effects(ItemDrop.ItemData.SharedData s) =>
            $"adrenaline {F(s.m_blockAdrenaline)}/{F(s.m_perfectBlockAdrenaline)} block effect {s.m_blockEffect.m_effectPrefabs.Length} max quality {s.m_maxQuality} skill {s.m_skillType} anim {s.m_animationState}";

        private static string Station(Recipe recipe) => recipe == null ? "none" : $"{recipe.m_craftingStation?.name} {recipe.m_minStationLevel}";

        private static string Costs(Recipe recipe) => recipe == null ? "none" : string.Join(" ",
            recipe.m_resources.Where(r => r.m_resItem.name.StartsWith("Upgrader") == false).Select(r => $"{r.m_resItem.name}:{r.m_amount}/{r.m_amountPerLevel}").OrderBy(t => t, System.StringComparer.Ordinal));

        // Each plain shield blocks, weighs and lasts as planned, as the game's own of its shape and tier does where there is
        // one, and costs what that one costs.
        internal static IEnumerator Numbers() {
            foreach ((WeaponType shape, string face, string want) in new[] {
                (WeaponType.KiteShield, "Scaled", "Shield block 79+6 force 115+5 parry 0 weight 7.5 speed -0.075 durability 200+50"),
                (WeaponType.TowerShield, "Studded", "Shield block 90+6 force 115+5 parry 0 weight 7.5 speed -0.1 durability 200+50") }) {
                WeaponBuild build = WeaponBuild.Default(shape, Metal.Silver).With(0, new PartChoice(PartCatalog.Styles(WeaponBuild.Kind(shape, 0)).ToList().IndexOf(face), Metal.Silver));
                Expect($"silver {face} {shape}", Stats(WeaponCompiler.Get(build).Shared), want);
            }
            foreach (var row in plain) {
                WeaponBuild build = WeaponBuild.Default(row.Shape, row.Metal);
                CompiledWeapon ours = WeaponCompiler.Get(build);
                string what = $"{row.Metal} {row.Shape}";
                Expect(what, Stats(ours.Shared), $"Shield block {F(row.Block)}+6 force {F(row.Force)}+{F(row.ForcePerLevel)} parry {F(row.Parry)} weight {F(row.Weight)} speed {F(speed[row.Shape])} durability {F(row.Durability)}+50");
                ItemDrop.ItemData.SharedData source = WeaponItems.SharedOf(WeaponItems.Vanilla(row.Shape).Tiers[row.Metal]);
                Expect(what + " effects", Effects(ours.Shared), Effects(source));
                AutoTest.Log($"shield {what} costs {Costs(ours.Recipe)} at {Station(ours.Recipe)}");
                if (row.Game == null) { continue; }
                ItemDrop.ItemData.SharedData game = WeaponItems.SharedOf(row.Game);
                // Mistforged block force is set apart from the game's Carapace shields.
                if (row.Metal != Metal.Mistlands) { Expect(what + " is the game's", Stats(ours.Shared), Stats(game)); }
                Recipe gameRecipe = ObjectDB.instance.m_recipes.FirstOrDefault(r => r.m_item != null && r.m_item.name == row.Game);
                if (row.SameRecipe) { Expect(what + " costs the game's", Costs(ours.Recipe), Costs(gameRecipe)); }
                AutoTest.Log($"shield {what}: the game's costs {Costs(gameRecipe)} at {Station(gameRecipe)}");
            }
            WeaponBuild plated = WeaponBuild.Default(WeaponType.RoundShield, Metal.Iron).With(0, new PartChoice(2, Metal.Iron));
            Expect("plated iron round shield", Stats(WeaponCompiler.Get(plated).Shared), "Shield block 48+6 force 46+5 parry 1.5 weight 6.25 speed -0.07 durability 200+50");
            WeaponBuild ridged = WeaponBuild.Default(WeaponType.KiteShield, Metal.Iron).With(0, new PartChoice(3, Metal.Iron)).With(2, new PartChoice(3, Metal.Iron));
            Expect("ridged iron kite with a double rim", Stats(WeaponCompiler.Get(ridged).Shared), "Shield block 54+6 force 118+5 parry 0 weight 6.7 speed -0.08 durability 184+50");
            WeaponBuild mixed = WeaponBuild.Default(WeaponType.Buckler, Metal.Gold).With(2, new PartChoice(0, Metal.Bronze));
            Expect("gold buckler with a bronze rim", Stats(WeaponCompiler.Get(mixed).Shared), "Shield block 88+6 force 30+0 parry 2.5 weight 4 speed -0.05 durability 200+50");
            yield break;
        }

        private static readonly FieldInfo blockTimer = AccessTools.Field(typeof(Humanoid), "m_blockTimer"), stamina = AccessTools.Field(typeof(Player), "m_stamina");
        private static readonly MethodInfo blockAttack = AccessTools.Method(typeof(Humanoid), "BlockAttack");

        // One blow of 100 slash from straight ahead, blocked plainly or parried: how much gets through and the stamina it takes.
        // Each block raises the blocking skill, and what gets past a block would stagger the player before it is taken off,
        // so both are held still.
        private static string Blocked(ItemDrop.ItemData shield, bool parry) {
            Me.UnequipAllItems();
            Me.EquipItem(shield);
            Me.GetSkills().ResetSkill(Skills.SkillType.Blocking);
            Me.m_staggerDamageFactor = 0f;
            blockTimer.SetValue(Me, parry ? 0.1f : 9999f);
            stamina.SetValue(Me, Me.GetMaxStamina());
            HitData hit = new HitData { m_dir = -Me.transform.forward, m_point = Me.transform.position + Vector3.up };
            hit.m_damage.m_slash = 100f;
            bool held = (bool)blockAttack.Invoke(Me, new object[] { hit, null });
            float used = Me.GetMaxStamina() - Me.GetStamina();
            return $"held {held}, {F(Mathf.Round(hit.GetTotalDamage() * 100f) / 100f)} through, {F(Mathf.Round(used * 100f) / 100f)} stamina";
        }

        private static ItemDrop.ItemData Game(string prefab) => Arena.Give(prefab);

        private static ItemDrop.ItemData Ours(WeaponType shape, Metal metal, int style = PartCatalog.PlainLead) {
            ItemDrop.ItemData item = WeaponItems.Make(WeaponBuild.Default(shape, metal).With(0, new PartChoice(style, metal)), 1, 42L, "Smith");
            Me.GetInventory().AddItem(item);
            return item;
        }

        // Blocking and parrying with each shape as with the game's own of its tier, and a kite between a round and a tower
        // shield, walking at the speed between theirs.
        internal static IEnumerator Blocking() {
            float stagger = Me.m_staggerDamageFactor;
            Me.SetGodMode(false);
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            foreach (var row in plain.Where(row => row.Game != null)) {
                foreach (bool parry in new[] { false, true }) {
                    string what = $"{row.Metal} {row.Shape} {(parry ? "parried" : "blocked")}";
                    string game = Blocked(Game(row.Game), parry);
                    Expect(what, Blocked(Ours(row.Shape, row.Metal), parry), game);
                }
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
            }
            foreach (Metal metal in PartCatalog.Metals) {
                float Through(WeaponType shape) {
                    string text = Blocked(Ours(shape, metal), false);
                    return float.Parse(text.Split(',')[1].Trim().Split(' ')[0], CultureInfo.InvariantCulture);
                }
                float round = Through(WeaponType.RoundShield), kite = Through(WeaponType.KiteShield), tower = Through(WeaponType.TowerShield);
                Expect($"{metal} kite between round and tower", (round > kite && kite > tower).ToString(), "True");
                AutoTest.Log($"shield {metal}: through round {F(round)}, kite {F(kite)}, tower {F(tower)}");
                Expect($"{metal} kite cannot parry", Blocked(Ours(WeaponType.KiteShield, metal), true), Blocked(Ours(WeaponType.KiteShield, metal), false));
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
            }
            foreach (WeaponType shape in PartCatalog.Shields) {
                Me.UnequipAllItems();
                Me.EquipItem(Ours(shape, Metal.Iron));
                yield return new WaitForSeconds(0.2f);
                Expect($"walking with an iron {shape}", F(Mathf.Round(Me.GetEquipmentMovementModifier() * 1000f) / 1000f), F(speed[shape]));
            }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Me.m_staggerDamageFactor = stagger;
            Me.SetGodMode(true);
        }

        private static readonly (WeaponType Shape, string Game)[] beside = {
            (WeaponType.Buckler, "ShieldIronBuckler"), (WeaponType.RoundShield, "ShieldBanded"), (WeaponType.KiteShield, "ShieldSerpentscale"), (WeaponType.TowerShield, "ShieldIronTower"),
        };

        private static string Box(Transform attach) {
            Bounds bounds = default;
            foreach (MeshRenderer mesh in attach.GetComponentsInChildren<MeshRenderer>()) {
                Bounds local = new Bounds(attach.InverseTransformPoint(mesh.bounds.center), Vector3.zero);
                foreach (Vector3 corner in new[] { -1f, 1f }.SelectMany(x => new[] { -1f, 1f }.SelectMany(y => new[] { -1f, 1f }.Select(z => Vector3.Scale(mesh.bounds.extents, new Vector3(x, y, z)))))) {
                    local.Encapsulate(attach.InverseTransformPoint(mesh.bounds.center + corner));
                }
                if (bounds.size == Vector3.zero) { bounds = local; } else { bounds.Encapsulate(local); }
            }
            return $"middle ({F(bounds.center.x)}, {F(bounds.center.y)}, {F(bounds.center.z)}) size ({F(bounds.size.x)}, {F(bounds.size.y)}, {F(bounds.size.z)})";
        }

        // Each shape on the arm, standing and blocking, and on the back, beside the game's of that shape.
        internal static IEnumerator Looks() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            PlayerController controller = Me.GetComponent<PlayerController>();
            foreach ((WeaponType shape, string game) in beside) {
                foreach ((string name, System.Func<ItemDrop.ItemData> make) in new (string, System.Func<ItemDrop.ItemData>)[] { (game, () => Game(game)), ($"vae_{shape}", () => Ours(shape, Metal.Iron)) }) {
                    Me.UnequipAllItems();
                    Me.GetInventory().RemoveAll();
                    Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                    Me.EquipItem(Arena.Give("SwordIron"));
                    Me.EquipItem(make());
                    yield return new WaitForSeconds(2f);
                    AutoTest.Log($"shield on the arm, {name}: {Box(Me.m_visEquipment.m_leftItemInstance.transform)}");
                    yield return Picture($"shield_{name}_rest");
                    controller.enabled = false;
                    Me.SetControls(Vector3.zero, false, false, false, false, true, true, false, false, false, false);
                    yield return new WaitForSeconds(1.2f);
                    yield return Picture($"shield_{name}_block");
                    Vector3 middle = Me.transform.position + Vector3.up * 1.3f;
                    yield return LookSteps.Photo($"shield_{name}_behind", middle - Me.transform.forward * 2.6f + Me.transform.right * 0.6f + Vector3.up * 0.5f, middle);
                    Me.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false);
                    controller.enabled = true;
                    Me.HideHandItems();
                    yield return new WaitForSeconds(2f);
                    middle = Me.transform.position + Vector3.up * 1.2f;
                    yield return LookSteps.Photo($"shield_{name}_back", middle - Me.transform.forward * 2.4f + Me.transform.right * 1.2f + Vector3.up * 0.3f, middle);
                }
            }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // The shapes as the clay sheets show them: face, boss, rim and emblem.
        private static readonly (WeaponType Shape, string[] Styles)[] mixes = {
            (WeaponType.Buckler, new[] { "Plate", "Dome", "Band", "Rivets" }), (WeaponType.Buckler, new[] { "Ribbed", "Spiked", "Rolled", "Cross" }),
            (WeaponType.Buckler, new[] { "Ringed", "Cone", "Studded", "Ring" }), (WeaponType.Buckler, new[] { "Fluted", "Flanged", "Notched", "Knot" }),
            (WeaponType.Buckler, new[] { "Plate", "Wolf", "Band", "Wolf" }), (WeaponType.Buckler, new[] { "Ribbed", "Dragon", "Studded", "Raven" }),
            (WeaponType.Buckler, new[] { "Fluted", "Dome", "Rolled", "Raven" }), (WeaponType.Buckler, new[] { "Ringed", "Wolf", "Notched", "Cross" }),
            (WeaponType.RoundShield, new[] { "Banded", "Dome", "Band", "Rivets" }), (WeaponType.RoundShield, new[] { "Planked", "Spiked", "Rawhide", "Cross" }),
            (WeaponType.RoundShield, new[] { "Plated", "Cone", "Studded", "Ring" }), (WeaponType.RoundShield, new[] { "Spoked", "Flanged", "Double", "Knot" }),
            (WeaponType.RoundShield, new[] { "Banded", "Wolf", "Rawhide", "Wolf" }), (WeaponType.RoundShield, new[] { "Planked", "Dragon", "Studded", "Raven" }),
            (WeaponType.RoundShield, new[] { "Spoked", "Dome", "Band", "Raven" }), (WeaponType.RoundShield, new[] { "Plated", "Wolf", "Double", "Cross" }),
            (WeaponType.KiteShield, new[] { "Banded", "Dome", "Band", "Rivets" }), (WeaponType.KiteShield, new[] { "Leather", "Spiked", "Rawhide", "Cross" }),
            (WeaponType.KiteShield, new[] { "Plated", "Cone", "Studded", "Ring" }), (WeaponType.KiteShield, new[] { "Scaled", "Flanged", "Double", "Knot" }),
            (WeaponType.KiteShield, new[] { "Banded", "Wolf", "Rawhide", "Wolf" }), (WeaponType.KiteShield, new[] { "Leather", "Dragon", "Studded", "Raven" }),
            (WeaponType.KiteShield, new[] { "Scaled", "Dome", "Band", "Raven" }), (WeaponType.KiteShield, new[] { "Plated", "Wolf", "Double", "Cross" }),
            (WeaponType.TowerShield, new[] { "Bound", "Dome", "Band", "Rivets" }), (WeaponType.TowerShield, new[] { "Planked", "Spiked", "Rawhide", "Cross" }),
            (WeaponType.TowerShield, new[] { "Plated", "Cone", "Studded", "Ring" }), (WeaponType.TowerShield, new[] { "Studded", "Flanged", "Double", "Knot" }),
            (WeaponType.TowerShield, new[] { "Bound", "Wolf", "Rawhide", "Wolf" }), (WeaponType.TowerShield, new[] { "Planked", "Dragon", "Studded", "Raven" }),
            (WeaponType.TowerShield, new[] { "Studded", "Dome", "Band", "Raven" }), (WeaponType.TowerShield, new[] { "Plated", "Wolf", "Double", "Cross" }),
        };

        private static WeaponBuild Mixed(WeaponType shape, Metal metal, string[] names) {
            WeaponBuild build = WeaponBuild.Default(shape, metal);
            string[] parts = { "Face", "Boss", "Rim", "Emblem" };
            for (int i = 0; i < 4; i++) {
                PartKind kind = (PartKind)System.Enum.Parse(typeof(PartKind), shape + parts[i]);
                build = build.With(i, new PartChoice(PartCatalog.Styles(kind).ToList().FindIndex(s => s.Equals(names[i], System.StringComparison.OrdinalIgnoreCase)), metal));
            }
            return build;
        }

        // Each mixed shield on the arm and on the back.
        internal static IEnumerator Held() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            int n = 0;
            foreach ((WeaponType shape, string[] styles) in mixes) {
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                Me.EquipItem(Arena.Give("SwordIron"));
                // Each shape's eight in the eight metals, as on the painted sheets, every other one painted.
                Me.EquipItem(CoreSteps.Give(Mixed(shape, PartCatalog.Metals[n % 8], styles).Painted(n % 2 == 0 ? 0 : 1 + n / 2 % 15), 1));
                yield return new WaitForSeconds(2f);
                string name = $"held_{n++}_{shape}_{string.Join("_", styles)}";
                Vector3 middle = Me.transform.position + Vector3.up * 1.15f;
                yield return LookSteps.Photo(name + "_arm", middle - Me.transform.right * 1.6f + Me.transform.forward * 1.2f + Vector3.up * 0.1f, middle);
                Me.HideHandItems();
                yield return new WaitForSeconds(2f);
                middle = Me.transform.position + Vector3.up * 1.2f;
                yield return LookSteps.Photo(name + "_back", middle - Me.transform.forward * 1.9f + Me.transform.right * 0.9f + Vector3.up * 0.2f, middle);
            }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // Every paint on every shape: the list and its names, the build code, the materials, then pictures from the front, of
        // the inside of the board, on a plated face and lying on the ground.
        internal static IEnumerator Painted() {
            Expect("paints", ShieldPaints.Count.ToString(), "15");
            for (int paint = 0; paint <= ShieldPaints.Count; paint++) {
                if (paint > 0 && ShieldPaints.Swatch(paint) == null) { AutoTest.Fail($"paint {paint} has no swatch"); }
                AutoTest.Log($"paint {paint}: {ShieldPaints.Name(paint)}");
            }
            WeaponBuild painted = WeaponBuild.Default(WeaponType.RoundShield, Metal.Iron).Painted(7);
            Expect("paint read back", WeaponBuild.TryParse(painted.ToText(), out WeaponBuild back) ? back.Paint.ToString() : "unreadable", "7");
            Expect("painted sword", WeaponBuild.TryFromCode(WeaponBuild.Default(WeaponType.Sword, Metal.Iron).Painted(3).Code, out _).ToString(), "False");
            foreach (WeaponType shape in PartCatalog.Shields) {
                foreach (int paint in new[] { 0, 1, 15 }) {
                    WeaponBuild build = WeaponBuild.Default(shape, Metal.Iron).Painted(paint);
                    string got = string.Join(", ", PartModels.Materials(build, 0).Select(m => $"{m.name} style {m.GetFloat("_Style")} on {(m.GetTexture("_StyleTex") is Texture t && t != null ? t.name : "none")}"));
                    AutoTest.Log($"paint {shape} {paint}: {got}");
                    if (paint > 0 && PartModels.Materials(build, 0).Any(m => m.GetFloat("_Style") == paint) == false) { AutoTest.Fail($"{shape} paint {paint}: no material carries it ({got})"); }
                }
            }

            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            foreach (WeaponType shape in PartCatalog.Shields) {
                for (int paint = 0; paint <= ShieldPaints.Count; paint++) {
                    yield return Hold(WeaponBuild.Default(shape, Metal.Iron).Painted(paint));
                    Vector3 middle = Me.transform.position + Vector3.up * 1.15f;
                    yield return LookSteps.Photo($"paint_{shape}_{paint:00}", middle - Me.transform.right * 1.6f + Me.transform.forward * 1.2f + Vector3.up * 0.1f, middle);
                    if (paint == 5) {
                        PlayerController controller = Me.GetComponent<PlayerController>();
                        controller.enabled = false;
                        Me.SetControls(Vector3.zero, false, false, false, false, true, true, false, false, false, false);
                        yield return new WaitForSeconds(1.2f);
                        Vector3 board = Me.m_visEquipment.m_leftItemInstance.transform.position;
                        yield return LookSteps.Photo($"paint_{shape}_{paint:00}_inside", board - Me.transform.forward * 1.4f + Me.transform.right * 0.5f + Vector3.up * 0.6f, board);
                        Me.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false);
                        controller.enabled = true;
                    }
                }
            }
            yield return Hold(Mixed(WeaponType.RoundShield, Metal.Iron, new[] { "Plated", "Dome", "Band", "Rivets" }).Painted(3));
            Vector3 at = Me.transform.position + Vector3.up * 1.15f;
            yield return LookSteps.Photo("paint_plated", at - Me.transform.right * 1.6f + Me.transform.forward * 1.2f + Vector3.up * 0.1f, at);
            Me.UnequipAllItems();
            ItemDrop.ItemData lying = CoreSteps.Give(WeaponBuild.Default(WeaponType.KiteShield, Metal.Iron).Painted(9), 1);
            Me.GetInventory().RemoveItem(lying);
            // The test platform does not hold up dropped items, so this one is pinned just above it.
            ItemDrop dropped = ItemDrop.DropItem(lying, 1, Me.transform.position + Me.transform.forward * 1.5f + Vector3.up * 0.15f, Quaternion.identity);
            dropped.GetComponent<Rigidbody>().isKinematic = true;
            yield return new WaitForSeconds(2f);
            at = dropped.transform.position;
            yield return LookSteps.Photo("paint_ground", at + Vector3.up * 1.5f - Me.transform.forward * 0.6f, at);
            ZNetScene.instance.Destroy(dropped.gameObject);
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        // Each shape's face as the art draws it: half its width and height, and how far its back falls behind Y = 0 at x.
        private static readonly Dictionary<WeaponType, (float HalfWide, float HalfHigh, System.Func<float, float, float> Back)> faces = new Dictionary<WeaponType, (float, float, System.Func<float, float, float>)> {
            { WeaponType.Buckler, (0.29f, 0.29f, (x, z) => 0.035f * (1f - (x * x + z * z) / (0.29f * 0.29f))) },
            { WeaponType.RoundShield, (0.475f, 0.475f, (x, z) => 0f) },
            { WeaponType.KiteShield, (0.31f, 0.625f, (x, z) => -(0.75f - Mathf.Sqrt(0.75f * 0.75f - x * x))) },
            { WeaponType.TowerShield, (0.39f, 0.725f, (x, z) => -(1.1f - Mathf.Sqrt(1.21f - x * x))) },
        };

        // How far the body reaches through the back of each shape's board, standing and blocking. Arm, chest, hips and left
        // leg are taken as rods round their bones.
        internal static IEnumerator Clearance() {
            Me.SetGodMode(true);
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            (string From, string To, float Radius)[] limbs = {
                ("LeftArm", "LeftForeArm", 0.06f), ("LeftForeArm", "LeftHand", 0.045f), ("LeftShoulder", "LeftArm", 0.06f),
                ("Spine1", "Spine2", 0.14f), ("Spine2", "Neck", 0.13f), ("Hips", "Spine1", 0.14f), ("LeftUpLeg", "LeftLeg", 0.08f), ("LeftLeg", "LeftFoot", 0.06f),
            };
            PlayerController controller = Me.GetComponent<PlayerController>();
            foreach (WeaponType shape in PartCatalog.Shields) {
                yield return Hold(WeaponBuild.Default(shape, Metal.Iron));
                yield return new WaitForSeconds(1.5f);
                Transform[] bones = Me.GetComponentsInChildren<Transform>();
                Transform board = Me.m_visEquipment.m_leftItemInstance.GetComponentInChildren<WeaponAssembler>().Part(0).transform;
                (float wide, float high, System.Func<float, float, float> back) = faces[shape];
                foreach (string pose in new[] { "rest", "block" }) {
                    if (pose == "block") {
                        controller.enabled = false;
                        Me.SetControls(Vector3.zero, false, false, false, false, true, true, false, false, false, false);
                        yield return new WaitForSeconds(1.2f);
                    }
                    float worst = -1f;
                    string where = "";
                    foreach ((string from, string to, float radius) in limbs) {
                        Vector3 a = bones.First(t => t.name == from).position, b = bones.First(t => t.name == to).position;
                        for (int i = 0; i <= 8; i++) {
                            Vector3 p = board.InverseTransformPoint(Vector3.Lerp(a, b, i / 8f));
                            if (Mathf.Abs(p.x) > wide || Mathf.Abs(p.z) > high) { continue; }
                            float through = p.y + radius - back(p.x, p.z);
                            if (through > worst) { worst = through; where = $"{from} {i}"; }
                        }
                    }
                    AutoTest.Log($"shield clearance {shape} {pose}: {worst:F3} ({where})");
                    if (worst > 0f) { AutoTest.Fail($"{shape} {pose}: the body reaches {worst:F3} m through the board at {where}"); }
                }
                Me.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false);
                controller.enabled = true;
            }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Leave();
            yield return new WaitForSeconds(1f);
        }

        private static IEnumerator Hold(WeaponBuild build) {
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
            Me.EquipItem(Arena.Give("SwordIron"));
            Me.EquipItem(CoreSteps.Give(build, 1));
            yield return new WaitForSeconds(1f);
        }

        private static IEnumerator Picture(string name) {
            Vector3 middle = Me.transform.position + Vector3.up * 1.2f;
            yield return LookSteps.Photo(name, middle - Me.transform.right * 2.4f + Me.transform.forward * 1.6f + Vector3.up * 0.2f, middle);
        }
    }
}
