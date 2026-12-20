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
        private static readonly (WeaponType Shape, PartMaterial Material, float Block, float Force, float ForcePerLevel, float Parry, float Weight, float Durability, string Game, bool SameRecipe)[] plain = {
            (WeaponType.Buckler, PartMaterial.Bronze, 16, 30, 0, 2.5f, 3, 200, "ShieldBronzeBuckler", true),
            (WeaponType.Buckler, PartMaterial.Iron, 28, 30, 0, 2.5f, 4, 200, "ShieldIronBuckler", true),
            (WeaponType.Buckler, PartMaterial.Silver, 45, 30, 0, 2.5f, 4, 200, null, false),
            (WeaponType.Buckler, PartMaterial.BlackMetal, 61, 30, 0, 2.5f, 4, 200, null, false),
            (WeaponType.Buckler, PartMaterial.Mistlands, 78, 30, 0, 2.5f, 5, 250, "ShieldCarapaceBuckler", true),
            (WeaponType.Buckler, PartMaterial.Flametal, 83, 30, 0, 2.5f, 4, 300, null, false),
            (WeaponType.Buckler, PartMaterial.Embersteel, 83, 30, 0, 2.5f, 4, 300, null, false),
            (WeaponType.Buckler, PartMaterial.Gold, 88, 30, 0, 2.5f, 4, 400, "ShieldGoldBuckler", false),
            // A wooden face with the boss, rim and emblem of the metal found beside it.
            (WeaponType.Buckler, PartMaterial.Wood, 8, 30, 0, 2.5f, 2, 200, null, false),
            (WeaponType.Buckler, PartMaterial.Corewood, 12, 30, 0, 2.5f, 2, 200, null, false),
            (WeaponType.Buckler, PartMaterial.Finewood, 14, 30, 0, 2.5f, 2, 200, null, false),
            (WeaponType.Buckler, PartMaterial.AncientBark, 22, 30, 0, 2.5f, 2, 200, null, false),
            (WeaponType.Buckler, PartMaterial.TarredWood, 50, 30, 0, 2.5f, 2, 200, null, false),
            (WeaponType.Buckler, PartMaterial.YggdrasilWood, 66, 30, 0, 2.5f, 2, 250, null, false),
            (WeaponType.Buckler, PartMaterial.Ashwood, 72, 30, 0, 2.5f, 2, 300, null, false),
            (WeaponType.Buckler, PartMaterial.Timberwood, 78, 30, 0, 2.5f, 2, 400, null, false),
            (WeaponType.RoundShield, PartMaterial.Bronze, 24, 30, 5, 1.5f, 4, 200, null, false),
            (WeaponType.RoundShield, PartMaterial.Iron, 42, 40, 5, 1.5f, 5, 200, "ShieldBanded", true),
            (WeaponType.RoundShield, PartMaterial.Silver, 60, 40, 5, 1.5f, 5, 200, "ShieldSilver", true),
            (WeaponType.RoundShield, PartMaterial.BlackMetal, 78, 50, 5, 1.5f, 5, 200, "ShieldBlackmetal", true),
            (WeaponType.RoundShield, PartMaterial.Mistlands, 96, 50, 5, 1.5f, 5, 250, "ShieldCarapace", true),
            (WeaponType.RoundShield, PartMaterial.Flametal, 114, 50, 5, 1.5f, 5, 300, "ShieldFlametal", true),
            (WeaponType.RoundShield, PartMaterial.Embersteel, 114, 50, 5, 1.5f, 5, 300, null, false),
            (WeaponType.RoundShield, PartMaterial.Gold, 132, 50, 5, 1.5f, 5, 400, "ShieldGold", false),
            (WeaponType.KiteShield, PartMaterial.Bronze, 28, 100, 5, 0, 4, 200, null, false),
            (WeaponType.KiteShield, PartMaterial.Iron, 47, 100, 5, 0, 4, 200, null, false),
            (WeaponType.KiteShield, PartMaterial.Silver, 69, 100, 5, 0, 5, 250, null, false),
            (WeaponType.KiteShield, PartMaterial.BlackMetal, 91, 150, 5, 0, 5, 200, null, false),
            (WeaponType.KiteShield, PartMaterial.Mistlands, 109, 150, 5, 0, 5, 250, null, false),
            (WeaponType.KiteShield, PartMaterial.Flametal, 127, 150, 5, 0, 5, 300, null, false),
            (WeaponType.KiteShield, PartMaterial.Embersteel, 127, 150, 5, 0, 5, 300, null, false),
            (WeaponType.KiteShield, PartMaterial.Gold, 145, 150, 5, 0, 5, 400, null, false),
            (WeaponType.TowerShield, PartMaterial.Bronze, 32, 100, 5, 0, 4, 200, "ShieldBoneTower", false),
            (WeaponType.TowerShield, PartMaterial.Iron, 52, 100, 5, 0, 4, 200, "ShieldIronTower", true),
            (WeaponType.TowerShield, PartMaterial.Silver, 78, 100, 5, 0, 5, 250, null, false),
            (WeaponType.TowerShield, PartMaterial.BlackMetal, 104, 150, 5, 0, 5, 200, "ShieldBlackmetalTower", true),
            (WeaponType.TowerShield, PartMaterial.Mistlands, 122, 150, 5, 0, 5, 250, null, false),
            (WeaponType.TowerShield, PartMaterial.Flametal, 140, 150, 5, 0, 5, 300, "ShieldFlametalTower", true),
            (WeaponType.TowerShield, PartMaterial.Embersteel, 140, 150, 5, 0, 5, 300, null, false),
            (WeaponType.TowerShield, PartMaterial.Gold, 158, 150, 5, 0, 5, 400, "ShieldGoldTower", false),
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
                (WeaponType.KiteShield, "Spined", "Shield block 72+6 force 110+5 parry 0 weight 5.75 speed -0.085 durability 275+50"),
                (WeaponType.TowerShield, "Studded", "Shield block 90+6 force 115+5 parry 0 weight 7.5 speed -0.1 durability 200+50") }) {
                WeaponBuild build = WeaponBuild.Default(shape, PartMaterial.Silver).With(0, new PartChoice(WeaponCatalog.Of(shape).Components[0].Shapes.ToList().IndexOf(face), PartMaterial.Silver));
                Expect($"silver {face} {shape}", Stats(WeaponCompiler.Get(build).Shared), want);
            }
            foreach (var row in plain) {
                WeaponBuild build = WeaponBuild.Default(row.Shape, row.Material);
                CompiledWeapon ours = WeaponCompiler.Get(build);
                string what = $"{row.Material} {row.Shape}";
                Expect(what, Stats(ours.Shared), $"Shield block {F(row.Block)}+6 force {F(row.Force)}+{F(row.ForcePerLevel)} parry {F(row.Parry)} weight {F(row.Weight)} speed {F(speed[row.Shape])} durability {F(row.Durability)}+50");
                ItemDrop.ItemData.SharedData source = WeaponItems.SharedOf(WeaponCatalog.Of(row.Shape).Game.Tiers[row.Material]);
                Expect(what + " effects", Effects(ours.Shared), Effects(source));
                AutoTest.Log($"shield {what} costs {Costs(ours.Recipe)} at {Station(ours.Recipe)}");
                if (row.Game == null) { continue; }
                ItemDrop.ItemData.SharedData game = WeaponItems.SharedOf(row.Game);
                // Mistforged block force is set apart from the game's Carapace shields.
                if (row.Material != PartMaterial.Mistlands) { Expect(what + " is the game's", Stats(ours.Shared), Stats(game)); }
                Recipe gameRecipe = ObjectDB.instance.m_recipes.FirstOrDefault(r => r.m_item != null && r.m_item.name == row.Game);
                if (row.SameRecipe) { Expect(what + " costs the game's", Costs(ours.Recipe), Costs(gameRecipe)); }
                AutoTest.Log($"shield {what}: the game's costs {Costs(gameRecipe)} at {Station(gameRecipe)}");
            }
            WeaponBuild whorled = WeaponBuild.Default(WeaponType.RoundShield, PartMaterial.Iron).With(0, new PartChoice(2, PartMaterial.Iron));
            Expect("whorled iron round shield", Stats(WeaponCompiler.Get(whorled).Shared), "Shield block 48+6 force 46+5 parry 1.5 weight 6.25 speed -0.07 durability 200+50");
            WeaponBuild spined = Families.Mixed(WeaponType.KiteShield, PartMaterial.Iron, "Spined", "Dome", "Cornered", "Rivets");
            Expect("spined iron kite with a cornered rim", Stats(WeaponCompiler.Get(spined).Shared), "Shield block 49+6 force 113+5 parry 0 weight 4.95 speed -0.09 durability 253+50");
            WeaponBuild scaled = Families.Mixed(WeaponType.KiteShield, PartMaterial.Iron, "Plain:SerpentScale", "Dome", "Bones:Bone", "Rivets");
            Expect("serpent scale kite with a rim of bones", Stats(WeaponCompiler.Get(scaled).Shared), "Shield block 54+6 force 100+5 parry 0 weight 2.9 speed -0.05 durability 135+50");
            Expect("its costs", $"{Costs(WeaponCompiler.Get(scaled).Recipe)} at {Station(WeaponCompiler.Get(scaled).Recipe)}", "BoneFragments:8/4 FineWood:15/8 Iron:4/2 SerpentScale:8/4 at VAE_WeaponForge 1");
            WeaponBuild waisted = Families.Mixed(WeaponType.TowerShield, PartMaterial.Iron, "Waisted", "Dome", "Framed", "Rivets");
            Expect("waisted iron tower with a framed rim", Stats(WeaponCompiler.Get(waisted).Shared), "Shield block 51+6 force 100+5 parry 0 weight 4 speed -0.095 durability 250+50");
            WeaponBuild scaledTower = Families.Mixed(WeaponType.TowerShield, PartMaterial.Iron, "Plain:SerpentScale", "Dome", "Bones:Bone", "Rivets");
            Expect("serpent scale tower with a rim of bones", Stats(WeaponCompiler.Get(scaledTower).Shared), "Shield block 61+6 force 100+5 parry 0 weight 2.9 speed -0.075 durability 135+50");
            WeaponBuild crowned = Families.Mixed(WeaponType.TowerShield, PartMaterial.Bronze, "Crowned:Timberwood", "Dome", "Capped", "Rivets");
            Expect("crowned timberwood tower", Stats(WeaponCompiler.Get(crowned).Shared), "Shield block 141+6 force 165+5 parry 0 weight 3 speed -0.095 durability 190+50");
            WeaponBuild boards = Families.Mixed(WeaponType.RoundShield, PartMaterial.Bronze, "Whorled:Timberwood", "Dome", "Band", "Rivets");
            Expect("whorled timberwood round shield", Stats(WeaponCompiler.Get(boards).Shared), "Shield block 135+6 force 58+5 parry 1.5 weight 4.25 speed -0.07 durability 200+50");
            WeaponBuild mixed = WeaponBuild.Default(WeaponType.Buckler, PartMaterial.Gold).With(2, new PartChoice(0, PartMaterial.Bronze));
            Expect("gold buckler with a bronze rim", Stats(WeaponCompiler.Get(mixed).Shared), "Shield block 88+6 force 30+0 parry 2.5 weight 4 speed -0.05 durability 200+50");
            WeaponBuild scaly = Families.Mixed(WeaponType.Buckler, PartMaterial.Iron, "Plain:SerpentScale", "Flat", "Rolled", "Rivets");
            Expect("serpent scale buckler", Stats(WeaponCompiler.Get(scaly).Shared), "Shield block 38+6 force 30+0 parry 2.5 weight 3 speed -0.05 durability 200+50");
            Expect("its costs", $"{Costs(WeaponCompiler.Get(scaly).Recipe)} at {Station(WeaponCompiler.Get(scaly).Recipe)}", "FineWood:7/4 Iron:5/3 SerpentScale:4/2 at VAE_WeaponForge 1");
            WeaponBuild lashed = Families.Mixed(WeaponType.Buckler, PartMaterial.Bronze, "Plain:Wood", "Flat", "Bones:Bone", "Rivets");
            Expect("wooden buckler with a rim of bones", Stats(WeaponCompiler.Get(lashed).Shared), "Shield block 8+6 force 30+0 parry 2.6 weight 1.9 speed -0.05 durability 135+50");
            Expect("its costs", $"{Costs(WeaponCompiler.Get(lashed).Recipe)} at {Station(WeaponCompiler.Get(lashed).Recipe)}", "BoneFragments:6/3 Bronze:3/2 Wood:8/3 at VAE_WeaponForge 1");
            Expect("read back", WeaponBuild.TryParse(lashed.ToText(), out WeaponBuild back) ? back.ToString() : "unreadable", "Plain:Wood Flat:Bronze Bones:Bone Rivets:Bronze None");

            // A part only comes in the materials of its component, and a shape may come in fewer.
            WeaponBuild iron = WeaponBuild.Default(WeaponType.Buckler, PartMaterial.Iron);
            int chained = Buckler.Definition.Rim.Find("Chained"), bones = Buckler.Definition.Rim.Find("Bones"), vined = Buckler.Definition.Rim.Find("Vined");
            foreach ((string what, WeaponBuild build, bool good) in new[] {
                ("a wooden face", iron.With(0, new PartChoice(0, PartMaterial.Ashwood)), true), ("a face of bone", iron.With(0, new PartChoice(0, PartMaterial.Bone)), false),
                ("a wooden boss", iron.With(1, new PartChoice(0, PartMaterial.Wood)), false), ("a rolled rim of bone", iron.With(2, new PartChoice(0, PartMaterial.Bone)), true),
                ("a wooden rim", iron.With(2, new PartChoice(0, PartMaterial.Wood)), false), ("a chained rim of bone", iron.With(2, new PartChoice(chained, PartMaterial.Bone)), false),
                ("a chained rim of iron", iron.With(2, new PartChoice(chained, PartMaterial.Iron)), true), ("a rim of bones in iron", iron.With(2, new PartChoice(bones, PartMaterial.Iron)), false),
                ("a vined rim of gold", iron.With(2, new PartChoice(vined, PartMaterial.Gold)), true), ("a vined rim of bone", iron.With(2, new PartChoice(vined, PartMaterial.Bone)), false),
                ("a wooden emblem", iron.With(3, new PartChoice(0, PartMaterial.Wood)), false),
                ("a wooden sword blade", WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron).With(0, new PartChoice(0, PartMaterial.Wood)), false),
                ("a buckler's face of scale", iron.With(0, new PartChoice(0, PartMaterial.SerpentScale)), true),
                ("a round shield's face of wood", WeaponBuild.Default(WeaponType.RoundShield, PartMaterial.Iron).With(0, new PartChoice(0, PartMaterial.Wood)), true),
                ("a round shield's face of scale", WeaponBuild.Default(WeaponType.RoundShield, PartMaterial.Iron).With(0, new PartChoice(0, PartMaterial.SerpentScale)), true),
                ("a round shield's rim of scale", WeaponBuild.Default(WeaponType.RoundShield, PartMaterial.Iron).With(2, new PartChoice(0, PartMaterial.SerpentScale)), false),
                ("a kite's rim of bones", WeaponBuild.Default(WeaponType.KiteShield, PartMaterial.Iron).With(2, new PartChoice(KiteShield.Definition.Rim.Find("Bones"), PartMaterial.Bone)), true),
                ("a kite's rim of bones in iron", WeaponBuild.Default(WeaponType.KiteShield, PartMaterial.Iron).With(2, new PartChoice(KiteShield.Definition.Rim.Find("Bones"), PartMaterial.Iron)), false),
                ("a kite's band of bone", WeaponBuild.Default(WeaponType.KiteShield, PartMaterial.Iron).With(2, new PartChoice(0, PartMaterial.Bone)), false),
                ("a tower's face of scale", WeaponBuild.Default(WeaponType.TowerShield, PartMaterial.Iron).With(0, new PartChoice(0, PartMaterial.SerpentScale)), true),
                ("a tower's rim of bones", WeaponBuild.Default(WeaponType.TowerShield, PartMaterial.Iron).With(2, new PartChoice(TowerShield.Definition.Rim.Find("Bones"), PartMaterial.Bone)), true),
                ("a tower's cap of bone", WeaponBuild.Default(WeaponType.TowerShield, PartMaterial.Iron).With(2, new PartChoice(0, PartMaterial.Bone)), false) }) {
                Expect(what, build.IsSound.ToString(), good.ToString());
            }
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

        private static ItemDrop.ItemData Ours(WeaponType shape, PartMaterial material, int? style = null) {
            WeaponBuild build = WeaponBuild.Default(shape, material);
            ItemDrop.ItemData item = WeaponItems.Make(build.With(0, new PartChoice(style ?? build.Lead.Style, material)), 1, 42L, "Smith");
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
                    string what = $"{row.Material} {row.Shape} {(parry ? "parried" : "blocked")}";
                    string game = Blocked(Game(row.Game), parry);
                    Expect(what, Blocked(Ours(row.Shape, row.Material), parry), game);
                }
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
            }
            foreach (PartMaterial material in Families.Metals) {
                float Through(WeaponType shape) {
                    string text = Blocked(Ours(shape, material), false);
                    return float.Parse(text.Split(',')[1].Trim().Split(' ')[0], CultureInfo.InvariantCulture);
                }
                float round = Through(WeaponType.RoundShield), kite = Through(WeaponType.KiteShield), tower = Through(WeaponType.TowerShield);
                Expect($"{material} kite between round and tower", (round > kite && kite > tower).ToString(), "True");
                AutoTest.Log($"shield {material}: through round {F(round)}, kite {F(kite)}, tower {F(tower)}");
                Expect($"{material} kite cannot parry", Blocked(Ours(WeaponType.KiteShield, material), true), Blocked(Ours(WeaponType.KiteShield, material), false));
                Me.UnequipAllItems();
                Me.GetInventory().RemoveAll();
            }
            foreach (WeaponType shape in Families.Shields) {
                Me.UnequipAllItems();
                Me.EquipItem(Ours(shape, PartMaterial.Iron));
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
                foreach ((string name, System.Func<ItemDrop.ItemData> make) in new (string, System.Func<ItemDrop.ItemData>)[] { (game, () => Game(game)), ($"vae_{shape}", () => Ours(shape, PartMaterial.Iron)) }) {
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
            (WeaponType.Buckler, new[] { "Plain", "Flat", "Rolled", "Rivets" }), (WeaponType.Buckler, new[] { "Ribbed", "Dome", "Spiked", "Ring" }),
            (WeaponType.Buckler, new[] { "Stepped", "Raised", "Notched", "Rivets" }), (WeaponType.Buckler, new[] { "Fluted", "Flanged", "Chained", "Knot" }),
            (WeaponType.Buckler, new[] { "Waisted", "Raised", "Rolled", "Ring" }), (WeaponType.Buckler, new[] { "Waisted", "Wolf", "Chained", "Raven" }),
            (WeaponType.Buckler, new[] { "Plain:Wood", "Flat", "Bones:Bone", "Rivets" }), (WeaponType.Buckler, new[] { "Ribbed:Corewood", "Dome", "Rolled", "Ring" }),
            (WeaponType.Buckler, new[] { "Stepped:Finewood", "Raised", "Spiked", "Rivets" }), (WeaponType.Buckler, new[] { "Fluted:AncientBark", "Flanged", "Bones:Bone", "Raven" }),
            (WeaponType.Buckler, new[] { "Ribbed:TarredWood", "Cone", "Notched:Bone", "Knot" }), (WeaponType.Buckler, new[] { "Waisted:YggdrasilWood", "Wolf", "Bones:Bone", "Rivets" }),
            (WeaponType.Buckler, new[] { "Plain:Ashwood", "Dragon", "Chained", "Ring" }), (WeaponType.Buckler, new[] { "Waisted:Timberwood", "Raised", "Spiked:Bone", "Raven" }),
            (WeaponType.Buckler, new[] { "Plain:SerpentScale", "Flat", "Rolled", "Rivets" }), (WeaponType.Buckler, new[] { "Ribbed:SerpentScale", "Dome", "Bones:Bone", "Ring" }),
            (WeaponType.Buckler, new[] { "Stepped:SerpentScale", "Raised", "Spiked", "Knot" }), (WeaponType.Buckler, new[] { "Fluted:SerpentScale", "Flanged", "Chained", "Raven" }),
            (WeaponType.Buckler, new[] { "Waisted:SerpentScale", "Wolf", "Vined", "Rivets" }),
            (WeaponType.Buckler, new[] { "Plain", "Flat", "Vined", "Rivets" }), (WeaponType.Buckler, new[] { "Waisted", "Raised", "Vined", "Ring" }),
            (WeaponType.Buckler, new[] { "Ribbed:Finewood", "Dome", "Vined", "Raven" }), (WeaponType.Buckler, new[] { "Fluted", "Wolf", "Vined", "Knot" }),
            (WeaponType.RoundShield, new[] { "Banded", "Dome", "Band", "Rivets" }), (WeaponType.RoundShield, new[] { "Plain", "Spiked", "Rawhide", "Ring" }),
            (WeaponType.RoundShield, new[] { "Whorled", "Cone", "Studded", "Ring" }), (WeaponType.RoundShield, new[] { "Spoked", "Flanged", "Double", "Knot" }),
            (WeaponType.RoundShield, new[] { "Banded", "Wolf", "Rawhide", "Knot" }), (WeaponType.RoundShield, new[] { "Plain", "Dragon", "Studded", "Raven" }),
            (WeaponType.RoundShield, new[] { "Spoked", "Dome", "Band", "Raven" }), (WeaponType.RoundShield, new[] { "Whorled", "Wolf", "Double", "Ring" }),
            (WeaponType.RoundShield, new[] { "Banded", "Dome", "Chained", "Rivets" }), (WeaponType.RoundShield, new[] { "Whorled", "Flanged", "Chained", "Raven" }),
            (WeaponType.RoundShield, new[] { "Plain", "Cone", "Vined", "Ring" }), (WeaponType.RoundShield, new[] { "Spoked", "Dome", "Chained", "Knot" }),
            (WeaponType.RoundShield, new[] { "Banded", "Spiked", "Winged", "Rivets" }), (WeaponType.RoundShield, new[] { "Whorled", "Dragon", "Bolted", "Knot" }),
            (WeaponType.RoundShield, new[] { "Spoked", "Wolf", "Clamped", "Raven" }), (WeaponType.RoundShield, new[] { "Whorled", "Dome", "Vined", "Ring" }),
            (WeaponType.RoundShield, new[] { "Plain:Wood", "Dome", "Band", "Rivets" }), (WeaponType.RoundShield, new[] { "Banded:Corewood", "Spiked", "Bolted", "Ring" }),
            (WeaponType.RoundShield, new[] { "Whorled:TarredWood", "Cone", "Clamped", "Knot" }), (WeaponType.RoundShield, new[] { "Spoked:Ashwood", "Flanged", "Winged", "Raven" }),
            (WeaponType.RoundShield, new[] { "Plain:SerpentScale", "Dome", "Vined", "Rivets" }), (WeaponType.RoundShield, new[] { "Banded:SerpentScale", "Wolf", "Chained", "Ring" }),
            (WeaponType.RoundShield, new[] { "Whorled:YggdrasilWood", "Dragon", "Band", "Knot" }), (WeaponType.RoundShield, new[] { "Spoked:Timberwood", "Dome", "Double", "Raven" }),
            (WeaponType.KiteShield, new[] { "Banded", "Dome", "Band", "Rivets" }), (WeaponType.KiteShield, new[] { "Plain", "Spiked", "Notched", "Ring" }),
            (WeaponType.KiteShield, new[] { "Plated", "Cone", "Cornered", "Ring" }), (WeaponType.KiteShield, new[] { "Spined", "Flanged", "Spiked", "Knot" }),
            (WeaponType.KiteShield, new[] { "Banded", "Wolf", "Segmented", "Raven" }), (WeaponType.KiteShield, new[] { "Plain", "Dragon", "Chained", "Raven" }),
            (WeaponType.KiteShield, new[] { "Spined", "Dome", "Vined", "Raven" }), (WeaponType.KiteShield, new[] { "Plated", "Wolf", "Winged", "Knot" }),
            (WeaponType.KiteShield, new[] { "Plain:Wood", "Dome", "Bones:Bone", "Rivets" }), (WeaponType.KiteShield, new[] { "Banded:Corewood", "Spiked", "Notched", "Ring" }),
            (WeaponType.KiteShield, new[] { "Plated:Finewood", "Cone", "Cornered", "Knot" }), (WeaponType.KiteShield, new[] { "Spined:AncientBark", "Flanged", "Bones:Bone", "Raven" }),
            (WeaponType.KiteShield, new[] { "Plain:SerpentScale", "Dome", "Bones:Bone", "Rivets" }), (WeaponType.KiteShield, new[] { "Spined:SerpentScale", "Wolf", "Segmented", "Ring" }),
            (WeaponType.KiteShield, new[] { "Banded:YggdrasilWood", "Dragon", "Vined", "Knot" }), (WeaponType.KiteShield, new[] { "Plated:Timberwood", "Dome", "Winged", "Raven" }),
            (WeaponType.TowerShield, new[] { "Bound", "Dome", "Capped", "Rivets" }), (WeaponType.TowerShield, new[] { "Plain", "Spiked", "Framed", "Ring" }),
            (WeaponType.TowerShield, new[] { "Plated", "Cone", "Chained", "Ring" }), (WeaponType.TowerShield, new[] { "Studded", "Flanged", "Vined", "Knot" }),
            (WeaponType.TowerShield, new[] { "Waisted", "Wolf", "Winged", "Raven" }), (WeaponType.TowerShield, new[] { "Crowned", "Dragon", "Capped", "Raven" }),
            (WeaponType.TowerShield, new[] { "Crowned", "Dome", "Chained", "Knot" }), (WeaponType.TowerShield, new[] { "Waisted", "Wolf", "Framed", "Rivets" }),
            (WeaponType.TowerShield, new[] { "Plain:Wood", "Dome", "Bones:Bone", "Rivets" }), (WeaponType.TowerShield, new[] { "Bound:Corewood", "Spiked", "Capped", "Ring" }),
            (WeaponType.TowerShield, new[] { "Plated:Finewood", "Cone", "Framed", "Knot" }), (WeaponType.TowerShield, new[] { "Studded:AncientBark", "Flanged", "Bones:Bone", "Raven" }),
            (WeaponType.TowerShield, new[] { "Waisted:TarredWood", "Dome", "Bones:Bone", "Raven" }), (WeaponType.TowerShield, new[] { "Crowned:SerpentScale", "Wolf", "Bones:Bone", "Ring" }),
            (WeaponType.TowerShield, new[] { "Crowned:YggdrasilWood", "Dragon", "Vined", "Knot" }), (WeaponType.TowerShield, new[] { "Waisted:SerpentScale", "Dome", "Winged", "Raven" }),
        };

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
                Me.EquipItem(CoreSteps.Give(Families.Mixed(shape, Families.Metals[n % 8], styles).Painted(n % 2 == 0 ? 0 : 1 + n / 2 % 15), 1));
                yield return new WaitForSeconds(2f);
                string name = $"held_{n++}_{shape}_{string.Join("_", styles).Replace(':', '-')}";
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
            WeaponBuild painted = WeaponBuild.Default(WeaponType.RoundShield, PartMaterial.Iron).Painted(7);
            Expect("paint read back", WeaponBuild.TryParse(painted.ToText(), out WeaponBuild back) ? back.Paint.ToString() : "unreadable", "7");
            Expect("painted sword", WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron).Painted(3).IsSound.ToString(), "False");
            foreach (WeaponType shape in Families.Shields) {
                foreach (int paint in new[] { 0, 1, 15 }) {
                    WeaponBuild build = WeaponBuild.Default(shape, PartMaterial.Iron).Painted(paint);
                    string got = string.Join(", ", PartModels.Materials(build, 0).Select(m => $"{m.name} style {m.GetFloat("_Style")} on {(m.GetTexture("_StyleTex") is Texture t && t != null ? t.name : "none")}"));
                    AutoTest.Log($"paint {shape} {paint}: {got}");
                    if (paint > 0 && PartModels.Materials(build, 0).Any(m => m.GetFloat("_Style") == paint) == false) { AutoTest.Fail($"{shape} paint {paint}: no material carries it ({got})"); }
                }
            }

            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            foreach (WeaponType shape in Families.Shields) {
                for (int paint = 0; paint <= ShieldPaints.Count; paint++) {
                    yield return Hold(WeaponBuild.Default(shape, PartMaterial.Iron).Painted(paint));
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
            yield return Hold(Families.Mixed(WeaponType.RoundShield, PartMaterial.Iron, "Whorled", "Dome", "Band", "Rivets").Painted(3));
            Vector3 at = Me.transform.position + Vector3.up * 1.15f;
            yield return LookSteps.Photo("paint_plated", at - Me.transform.right * 1.6f + Me.transform.forward * 1.2f + Vector3.up * 0.1f, at);
            Me.UnequipAllItems();
            ItemDrop.ItemData lying = CoreSteps.Give(WeaponBuild.Default(WeaponType.KiteShield, PartMaterial.Iron).Painted(9), 1);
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
            foreach (WeaponType shape in Families.Shields) {
                yield return Hold(WeaponBuild.Default(shape, PartMaterial.Iron));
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
