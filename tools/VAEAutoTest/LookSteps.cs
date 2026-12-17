using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;
using Object = UnityEngine.Object;

namespace VAEAutoTest {

    // Pictures of every part and metal, and of weapons in hand and on the back.
    internal static class LookSteps {
        private static readonly string[] VanillaSwords = { "SwordBronze", "SwordIron", "SwordSilver", "SwordBlackmetal", "SwordMistwalker", "SwordNiedhogg", "SwordNiedhogg", "SwordGold" };

        private static Player Me => Player.m_localPlayer;

        internal static IEnumerator Run() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            yield return new WaitForSeconds(3f);

            PartChoice Pick(int part, int i, Metal metal) => new PartChoice(i % Sword.Definition.Components[part].Shapes.Count, metal);
            yield return Sheet("sheet_parts", Enumerable.Range(0, 10).Select(i => new WeaponBuild(WeaponType.Sword,
                Pick(0, i, Metal.Iron), Pick(1, i, Metal.Iron), Pick(2, i, Metal.Iron), Pick(3, i, Metal.Iron), i % 2 == 0 ? Gem.None : (Gem)(1 + i))));
            yield return Sheet("sheet_metals", WeaponCatalog.Metals.Select(metal => WeaponBuild.Default(WeaponType.Sword, metal).With(Gem.Ruby))
                .Concat(new[] { WeaponBuild.Default(WeaponType.Sword, Metal.Iron), CoreSteps.Mixed }));
            // The game's own sword of each tier, with ours on its right.
            yield return Sheet("sheet_tiers", WeaponCatalog.Metals.SelectMany((metal, i) => new[] {
                Vanilla(VanillaSwords[i]), Ours(WeaponBuild.Default(WeaponType.Sword, metal).With(1, new PartChoice(i, metal)).With((Gem)(1 + i))) }), 0.21f);
            yield return Sheet("sheet_grips", Enumerable.Range(0, 8).Select(i => Ours(new WeaponBuild(WeaponType.Sword,
                Pick(0, i, Metal.Silver), Pick(1, i + 4, Metal.Bronze), Pick(2, i, Metal.Iron), Pick(3, i + 2, Metal.Bronze), (Gem)(5 + i)))));
            AutoTest.RunCommand("tod 0");
            yield return new WaitForSeconds(2f);
            yield return Sheet("sheet_night", WeaponCatalog.Metals.Select((metal, i) => Ours(WeaponBuild.Default(WeaponType.Sword, metal).With((Gem)(5 + i)))));

            AutoTest.RunCommand("tod 0.4");
            foreach ((string name, int blade) in new[] { ("vanilla", -1), ("short", 0), ("arming", 1), ("broad", 2), ("long", 3) }) {
                yield return Carried("", name, () => blade < 0 ? Arena.Give("SwordIron")
                    : CoreSteps.Give(WeaponBuild.Default(WeaponType.Sword, Metal.Iron).With(0, new PartChoice(blade, Metal.Iron)).With(1, new PartChoice(blade * 2, Metal.Iron))));
            }
            yield return Bag("icons", i => new WeaponBuild(WeaponType.Sword, Pick(0, i, WeaponCatalog.Metals[i % 8]), Pick(1, i, WeaponCatalog.Metals[(i + 2) % 8]),
                Pick(2, i, Metal.Iron), Pick(3, i, WeaponCatalog.Metals[(i + 4) % 8]), i % 3 == 0 ? Gem.None : (Gem)(i % 13)));
        }

        // Shapes with a model of their own for a metal: that each shows it with its own texture, and joins as the shared one does.
        internal static IEnumerator OwnMetals() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.4");
            yield return new WaitForSeconds(3f);
            WeaponBuild Long(Metal metal) => WeaponBuild.Default(WeaponType.Sword, metal).With(0, new PartChoice((int)SwordBlade.Long, metal));
            PartModel shared = PartModels.Get(Long(Metal.Iron), 0);
            foreach (Metal metal in WeaponCatalog.Metals) {
                bool own = metal is Metal.BlackMetal or Metal.Gold;
                PartModel model = PartModels.Get(Long(metal), 0);
                string material = PartModels.Materials(Long(metal), 0)[0].name;
                bool good = (own ? model.Mesh.name == $"SwordBlade_Long__{metal}" : model == shared) && material == (own ? $"SwordBlade_Long__{metal}" : $"SwordMetal_{metal}")
                    && Vector3.Distance(model.Mark("tip"), shared.Mark("tip")) < 0.001f;
                AutoTest.Log($"own metals {metal}: {model.Mesh.name} in {material}: {(good ? "ok" : "FAILED")}");
                if (good == false) { AutoTest.Fail($"own metals {metal}: {model.Mesh.name} in {material}"); }
            }
            yield return Arena.Enter();
            yield return new WaitForSeconds(2f);
            yield return Sheet("own_metals", WeaponCatalog.Metals.Select(metal => Long(metal).With(Gem.Ruby)), high: 0.6f, far: 2.2f);
            foreach (Metal metal in new[] { Metal.BlackMetal, Metal.Gold }) {
                yield return Carried("own_", metal.ToString(), () => CoreSteps.Give(Long(metal).With(Gem.Ruby)));
            }
            Arena.Leave();
        }

        internal static IEnumerator Axes() => Headed(WeaponType.Axe, "axe", new[] { ("AxeBronze", Metal.Bronze), ("AxeIron", Metal.Iron), ("AxeBlackMetal", Metal.BlackMetal), ("AxeJotunBane", Metal.Mistlands), ("AxeGold", Metal.Gold) });

        internal static IEnumerator Maces() => Headed(WeaponType.Mace, "mace", new[] { ("MaceBronze", Metal.Bronze), ("MaceIron", Metal.Iron), ("MaceSilver", Metal.Silver), ("MaceNeedle", Metal.BlackMetal), ("MaceEldner", Metal.Flametal), ("MaceGold", Metal.Gold) });

        internal static IEnumerator Knives() => Headed(WeaponType.Knife, "knife", new[] { ("KnifeCopper", Metal.Bronze), ("KnifeChitin", Metal.Iron), ("KnifeSilver", Metal.Silver), ("KnifeBlackMetal", Metal.BlackMetal), ("KnifeGold", Metal.Gold) }, 0.45f);

        internal static IEnumerator Spears() {
            const WeaponType type = WeaponType.Spear;
            (string Prefab, Metal Metal)[] tiers = { ("SpearBronze", Metal.Bronze), ("SpearElderbark", Metal.Iron), ("SpearWolfFang", Metal.Silver), ("VASpearBlackmetal", Metal.BlackMetal), ("SpearCarapace", Metal.Mistlands), ("SpearSplitner", Metal.Flametal), ("SpearGold", Metal.Gold) };
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter();
            yield return new WaitForSeconds(2f);
            WeaponBuild Build(int i, Metal metal) => new WeaponBuild(type, new PartChoice(i % 4, metal), new PartChoice(i % 6, metal), new PartChoice(i % 4 ^ i / 4, metal), new PartChoice((i + 1) % 6, metal), i % 2 == 0 ? Gem.None : (Gem)(1 + i % 12));
            yield return Sheet("spears_parts", Enumerable.Range(0, 8).Select(i => Ours(Build(i, Metal.Iron))), 0.50f, high: 0f, far: 3.4f);
            yield return Sheet("spears_metals", WeaponCatalog.Metals.Select((metal, i) => Ours(WeaponBuild.Default(type, metal).With((Gem)(1 + i)))), 0.42f, high: 0f, far: 3.4f);
            yield return Sheet("spears_tiers", tiers.SelectMany(pair => new[] { Turned(pair.Prefab), Ours(WeaponBuild.Default(type, pair.Metal)) }), 0.34f, high: 0f, far: 3.4f);
            for (int i = 0; i < 8; i++) {
                yield return Sheet($"spear_heads{i}", WeaponCatalog.Metals.Skip(i % 2 * 4).Take(4).Select(metal => Ours(WeaponBuild.Default(type, metal).With(0, new PartChoice(i / 2, metal)).With(1, new PartChoice(i / 2 * 5 % 6, metal)))), 0.40f, high: 0.92f, far: 1.1f);
            }
            Arena.Leave();
            AutoTest.RunCommand("tod 0.4");
            yield return Carried("spear_", "vanilla", () => Arena.Give("SpearElderbark"), 0.8f, 1.1f);
            for (int head = 0; head < 4; head++) {
                WeaponBuild build = Build(head, Metal.Iron).With(Gem.Ruby);
                yield return Carried("spear_", build.Component(0).Shapes[head], () => CoreSteps.Give(build), 0.8f, 1.1f);
            }
            yield return Bag("spears_icons", i => Build(i, WeaponCatalog.Metals[i % 8]));
        }

        internal static IEnumerator Greatswords() => Long(WeaponType.Greatsword, "greatsword", new[] {
            ("VAbronze_greatsword", Metal.Bronze), ("VAiron_greatsword", Metal.Iron), ("VAsilver_greatsword", Metal.Silver), ("THSwordKrom", Metal.BlackMetal),
            ("VAQueen_greatsword", Metal.Mistlands), ("THSwordSlayer", Metal.Flametal), ("THSwordGold", Metal.Gold) });

        internal static IEnumerator Battleaxes() => Long(WeaponType.Battleaxe, "battleaxe", new[] {
            ("VAbronze_battleaxe", Metal.Bronze), ("Battleaxe", Metal.Iron), ("BattleaxeCrystal", Metal.Silver), ("BattleaxeBlackmetal", Metal.BlackMetal),
            ("BattleaxeSkullSplittur", Metal.Mistlands), ("VAFlametalAxe_2h", Metal.Flametal), ("BattleaxeGold", Metal.Gold) });

        internal static IEnumerator Sledges() => Long(WeaponType.Sledge, "sledge", new[] {
            ("VABronzeSledge", Metal.Bronze), ("SledgeIron", Metal.Iron), ("VASilverSledge", Metal.Silver), ("VAblackmetal_sledge", Metal.BlackMetal),
            ("SledgeDemolisher", Metal.Mistlands), ("VAflametal_sledge", Metal.Flametal), ("SledgeGold", Metal.Gold) });

        // How far a weapon reaches below and above the hand along its length, and how wide it is.
        internal static (float Low, float High, float Wide) Reach(WeaponBuild build) {
            GameObject made = Ours(build, 1);
            float low = float.MaxValue, high = float.MinValue, wide = 0f;
            foreach (MeshFilter part in made.GetComponentsInChildren<MeshFilter>()) {
                if (part.sharedMesh == null) { continue; }
                Bounds bounds = part.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++) {
                    Vector3 at = made.transform.InverseTransformPoint(part.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3(corner & 1, corner >> 1 & 1, corner >> 2 & 1) * 2f - Vector3.one)));
                    low = Mathf.Min(low, at.z);
                    high = Mathf.Max(high, at.z);
                    wide = Mathf.Max(wide, Mathf.Abs(at.x) * 2f);
                }
            }
            Object.Destroy(made);
            return (low, high, wide);
        }

        // The two-handed weapons held straight, each sheet framed by how far a plain one reaches.
        private static IEnumerator Long(WeaponType type, string name, (string Prefab, Metal Metal)[] tiers) {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter();
            yield return new WaitForSeconds(2f);
            WeaponBuild Build(int i, Metal metal) => new WeaponBuild(type, new PartChoice(i % 4, metal), new PartChoice(i % 6, metal), new PartChoice(i % 4 ^ i / 4, metal), new PartChoice((i + 1) % 6, metal), i % 2 == 0 ? Gem.None : (Gem)(1 + i % 12));
            (float low, float high, float wide) = Reach(WeaponBuild.Default(type, Metal.Iron));
            float length = high - low, middle = (low + high) / 2f, apart = Mathf.Max(0.42f, wide * 1.15f);
            AutoTest.Log($"looks {name}: from {low:0.00} to {high:0.00} m, {wide:0.00} m wide");
            yield return Sheet($"{name}s_parts", Enumerable.Range(0, 8).Select(i => Ours(Build(i, Metal.Iron))), apart, high: middle, far: 1.6f * length);
            yield return Sheet($"{name}s_metals", WeaponCatalog.Metals.Select((metal, i) => Ours(WeaponBuild.Default(type, metal).With((Gem)(1 + i)))), apart, high: middle, far: 1.6f * length);
            yield return Sheet($"{name}s_tiers", tiers.SelectMany(pair => new[] { Vanilla(pair.Prefab), Ours(WeaponBuild.Default(type, pair.Metal)) }), 0.42f, high: middle, far: 1.75f * length);
            for (int i = 0; i < 8; i++) {
                yield return Sheet($"{name}_heads{i}", WeaponCatalog.Metals.Skip(i % 2 * 4).Take(4).Select(metal => Ours(WeaponBuild.Default(type, metal).With(0, new PartChoice(i / 2, metal)).With(1, new PartChoice(i / 2 * 5 % 6, metal)))),
                    apart, high: high - 0.35f, far: 1.3f);
            }
            Arena.Leave();
            AutoTest.RunCommand("tod 0.4");
            yield return Carried(name + "_", "vanilla", () => Arena.Give(tiers[1].Prefab), 1f, 1.2f);
            for (int head = 0; head < 4; head++) {
                WeaponBuild build = Build(head, Metal.Iron).With(Gem.Ruby);
                yield return Carried(name + "_", build.Component(0).Shapes[head], () => CoreSteps.Give(build), 1f, 1.2f);
            }
            yield return Bag($"{name}s_icons", i => Build(i, WeaponCatalog.Metals[i % 8]));
        }

        internal static IEnumerator Atgeirs() {
            const WeaponType type = WeaponType.Atgeir;
            (string Prefab, Metal Metal)[] tiers = { ("AtgeirBronze", Metal.Bronze), ("AtgeirIron", Metal.Iron), ("VASilverAtgeir", Metal.Silver), ("AtgeirBlackmetal", Metal.BlackMetal), ("AtgeirHimminAfl", Metal.Mistlands), ("VAMeteorAtgeir", Metal.Flametal), ("AtgeirGold", Metal.Gold) };
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter();
            yield return new WaitForSeconds(2f);
            WeaponBuild Build(int i, Metal metal) => new WeaponBuild(type, new PartChoice(i % 4, metal), new PartChoice(i % 6, metal), new PartChoice(i % 4 ^ i / 4, metal), new PartChoice((i + 1) % 6, metal), i % 2 == 0 ? Gem.None : (Gem)(1 + i % 12));
            yield return Sheet("atgeirs_parts", Enumerable.Range(0, 8).Select(i => Ours(Build(i, Metal.Iron))), 0.62f, high: 0.75f, far: 4.6f);
            yield return Sheet("atgeirs_metals", WeaponCatalog.Metals.Select((metal, i) => Ours(WeaponBuild.Default(type, metal).With((Gem)(1 + i)))), 0.55f, high: 0.75f, far: 4.6f);
            yield return Sheet("atgeirs_tiers", tiers.SelectMany(pair => new[] { Upright(pair.Prefab), Ours(WeaponBuild.Default(type, pair.Metal)) }), 0.40f, high: 0.75f, far: 4.6f);
            for (int i = 0; i < 8; i++) {
                yield return Sheet($"atgeir_heads{i}", WeaponCatalog.Metals.Skip(i % 2 * 4).Take(4).Select(metal => Ours(WeaponBuild.Default(type, metal).With(0, new PartChoice(i / 2, metal)).With(1, new PartChoice(i / 2 * 5 % 6, metal)))), 0.55f, high: 1.85f, far: 1.6f);
            }
            Arena.Leave();
            AutoTest.RunCommand("tod 0.4");
            yield return Carried("atgeir_", "vanilla", () => Arena.Give("AtgeirIron"), 1.1f, 1.4f);
            for (int head = 0; head < 4; head++) {
                WeaponBuild build = Build(head, Metal.Iron).With(Gem.Ruby);
                yield return Carried("atgeir_", build.Component(0).Shapes[head], () => CoreSteps.Give(build), 1.1f, 1.4f);
            }
            yield return Bag("atgeirs_icons", i => Build(i, WeaponCatalog.Metals[i % 8]));
        }

        // The game's atgeirs lean in the hand that holds them.
        internal static GameObject Upright(string prefab, int quality = 1) {
            GameObject holder = new GameObject(prefab), held = Vanilla(prefab, quality);
            held.transform.SetParent(holder.transform, false);
            held.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.FromToRotation(TwoHandSteps.Slant, Vector3.forward));
            return holder;
        }

        // tiers: the game's own of a metal, which stands beside ours. size: how long the weapons are, next to an axe.
        private static IEnumerator Headed(WeaponType type, string name, (string Prefab, Metal Metal)[] tiers, float size = 1f) {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            yield return Arena.Enter();
            yield return new WaitForSeconds(2f);
            WeaponBuild Build(int i, Metal metal) => new WeaponBuild(type, new PartChoice(i % 4, metal), new PartChoice(i % 6, metal), new PartChoice(i / 2 % 4, metal), new PartChoice((i + 1) % 6, metal), i % 2 == 0 ? Gem.None : (Gem)(1 + i % 12));
            yield return Sheet($"{name}s_parts", Enumerable.Range(0, 8).Select(i => Ours(Build(i, Metal.Iron))), 0.42f * size, high: 0.48f * size, far: 1.9f * size);
            yield return Sheet($"{name}s_metals", WeaponCatalog.Metals.Select((metal, i) => Ours(WeaponBuild.Default(type, metal).With((Gem)(1 + i)))), 0.36f * size, high: 0.48f * size, far: 1.9f * size);
            yield return Sheet($"{name}s_tiers", tiers.SelectMany(pair => new[] { Vanilla(pair.Prefab), Ours(WeaponBuild.Default(type, pair.Metal)) }), 0.34f * size, high: 0.48f * size, far: 1.9f * size);

            for (int i = 0; i < 8; i++) {
                yield return Sheet($"{name}_heads{i}", WeaponCatalog.Metals.Skip(i % 2 * 4).Take(4).Select(metal => Ours(WeaponBuild.Default(type, metal).With(0, new PartChoice(i / 2, metal)))), 0.40f * size, back: 1f / size, high: 0.53f * size, far: 0.72f * size);
            }

            Arena.Leave();
            AutoTest.RunCommand("tod 0.4");
            yield return Carried(name + "_", "vanilla", () => Arena.Give(tiers[1].Prefab), size);
            for (int head = 0; head < 4; head++) {
                WeaponBuild build = Build(head, Metal.Iron).With(Gem.Ruby);
                yield return Carried(name + "_", build.Component(0).Shapes[head], () => CoreSteps.Give(build), size);
            }
            yield return Bag($"{name}s_icons", i => Build(i, WeaponCatalog.Metals[i % 8]));
        }

        private static IEnumerator Carried(string weapon, string name, Func<ItemDrop.ItemData> give, float size = 1f, float? worn = null) {
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Me.EquipItem(give());
            yield return new WaitForSeconds(2f);
            yield return Portrait($"{weapon}hand_{name}", Me.transform.right * 2.5f - Me.transform.forward * 0.4f, 1f, size);
            Me.HideHandItems();
            yield return new WaitForSeconds(2f);
            yield return Portrait($"{weapon}back_{name}", Me.transform.forward * -2.6f, 1f, worn ?? size);
        }

        private static IEnumerator Bag(string name, Func<int, WeaponBuild> build) {
            Me.GetInventory().RemoveAll();
            for (int i = 0; i < 16; i++) { CoreSteps.Give(build(i)); }
            yield return new WaitForSeconds(1f);
            InventoryGui.instance.Show(null);
            yield return new WaitForSeconds(1.5f);
            AutoTest.Shot(name);
            yield return new WaitForSeconds(0.5f);
            InventoryGui.instance.Hide();
            Me.GetInventory().RemoveAll();
        }

        // The game's spears point down in the hand that holds them.
        internal static GameObject Turned(string prefab, int quality = 1) {
            GameObject holder = new GameObject(prefab), held = Vanilla(prefab, quality);
            held.transform.SetParent(holder.transform, false);
            held.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            return holder;
        }

        internal static GameObject Vanilla(string prefab, int quality = 1) {
            GameObject made = Object.Instantiate(ObjectDB.instance.GetItemPrefab(prefab).transform.Find("attach").gameObject);
            // Armory's weapons have none.
            ParticleIntensityScaler glow = made.GetComponentInChildren<ParticleIntensityScaler>();
            if (glow != null) { glow.SetQuality(quality); }
            return made;
        }

        internal static GameObject Ours(WeaponBuild build, int quality) {
            GameObject made = Vanilla(WeaponItems.Prefab(build).name, quality);
            made.GetComponent<WeaponAssembler>().Show(build);
            return made;
        }

        private static GameObject Ours(WeaponBuild build) => Ours(build, 1);

        private static IEnumerator Sheet(string name, IEnumerable<WeaponBuild> builds, float apart = 0.27f, float high = 0.48f, float far = 1.9f) => Sheet(name, builds.Select(build => Ours(build)), apart, 0f, 1f, high, far);

        // Weapons side by side, points up, in the air in front of the camera. worn: made to point along the hand, with its back
        // to the camera.
        internal static IEnumerator Sheet(string name, IEnumerable<GameObject> made, float apart = 0.27f, float settle = 0f, float back = 1f, float high = 0.48f, float far = 1.9f, bool worn = false) {
            Vector3 origin = Me.transform.position + Vector3.up * 30f;
            List<GameObject> weapons = made.ToList();
            for (int i = 0; i < weapons.Count; i++) {
                weapons[i].transform.SetPositionAndRotation(origin + Vector3.right * (i * apart), Quaternion.LookRotation(worn ? Vector3.left : Vector3.up, Vector3.back));
            }
            yield return new WaitForSeconds(settle);
            Vector3 middle = origin + new Vector3((weapons.Count - 1) * apart / 2f, high, 0f);
            yield return Photo(name, middle + Vector3.back * far, middle, back);
            if (worn) {
                weapons.ForEach(Object.Destroy);
                yield break;
            }
            Vector3 hilts = origin + new Vector3((weapons.Count - 1) * apart / 2f, 0.05f, 0f);
            yield return Photo(name + "_hilts", hilts + new Vector3(0f, 0.25f, -1.35f), hilts, back);
            weapons.ForEach(Object.Destroy);
        }

        // size: how long what is held is, next to an axe. The picture shows so much less round a small thing, from as far off.
        internal static IEnumerator Portrait(string name, Vector3 offset, float back = 1f, float size = 1f) {
            Vector3 middle = Me.transform.position + Vector3.up * (size < 1f ? 0.9f : 1.1f);
            yield return Photo(name, middle + (offset + Vector3.up * 0.2f) * size, middle, back / size);
        }

        // From this many times farther back, with the same things in the picture: smoke is not drawn close to the camera.
        internal static IEnumerator Photo(string name, Vector3 from, Vector3 at, float back = 1f) {
            GameCamera camera = GameCamera.instance;
            camera.enabled = false;
            Camera lens = camera.GetComponent<Camera>();
            float view = lens.fieldOfView;
            lens.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(view / 2f * Mathf.Deg2Rad) / back);
            from = at + (from - at) * back;
            Hud.instance.m_rootObject.SetActive(false);
            MessageHud.instance.gameObject.SetActive(false);
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return new WaitForSeconds(0.4f);
            AutoTest.Shot(name);
            yield return new WaitForSeconds(0.4f);
            Hud.instance.m_rootObject.SetActive(true);
            MessageHud.instance.gameObject.SetActive(true);
            lens.fieldOfView = view;
            camera.enabled = true;
        }
    }
}
