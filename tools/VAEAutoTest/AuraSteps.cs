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

    // What gems and upgrades put round a weapon, next to the game's own.
    internal static class AuraSteps {
        private const int Arming = 1;
        // About as far off as the camera is in play.
        private const float Far = 2f;
        private static readonly Gem[] ancient = { Gem.AncientBlack, Gem.AncientGreen, Gem.AncientOrange, Gem.AncientPurple };
        private static readonly (Gem Gem, string Vanilla)[] ashlands = { (Gem.Bloodstone, "SwordNiedhoggBlood"), (Gem.Iolite, "SwordNiedhoggLightning"), (Gem.Jade, "SwordNiedhoggNature") };
        private static readonly Gem[] gems = ashlands.Select(a => a.Gem).Concat(ancient).ToArray();

        private static Player Me => Player.m_localPlayer;

        private static WeaponBuild Build(Gem gem, int blade, PartMaterial material) =>
            WeaponBuild.Default(WeaponType.Sword, material).With(0, new PartChoice(blade, material)).With(1, new PartChoice(blade * 2, material)).With(gem);

        private static string Names(EffectList effects) => string.Join(" ", effects.m_effectPrefabs.Select(effect => effect.m_prefab.name));

        internal static IEnumerator Run() {
            Me.SetGodMode(true);
            foreach (Gem gem in gems) {
                ItemDrop.ItemData.SharedData shared = WeaponCompiler.Get(Build(gem, Arming, PartMaterial.Silver)).Shared;
                AutoTest.Log($"aura {gem}: hit {Names(shared.m_hitEffect)} | attack {Names(shared.m_attack.m_hitEffect)} | draw {Names(shared.m_equipEffect)}");
            }

            GameObject sword = LookSteps.Ours(Build(Gem.Jade, Arming, PartMaterial.Iron), 1);
            int Auras() => sword.GetComponentsInChildren<Transform>().Count(part => part.name.StartsWith("aura"));
            yield return null;
            int with = Auras();
            sword.GetComponent<WeaponAssembler>().Show(Build(Gem.AncientBlack, Arming, PartMaterial.Iron));
            yield return null;
            int changed = Auras();
            sword.GetComponent<WeaponAssembler>().Show(Build(Gem.Ruby, Arming, PartMaterial.Iron));
            yield return null;
            AutoTest.Log($"aura count with jade {with}, after a change {changed}, with ruby {Auras()}");
            if (with != 1 || changed != 1 || Auras() != 0) { AutoTest.Fail("auras do not follow the gem"); }
            Object.Destroy(sword);

            AutoTest.RunCommand("env Clear");
            foreach ((string time, string at) in new[] { ("day", "0.5"), ("night", "0") }) {
                AutoTest.RunCommand("tod " + at);
                yield return new WaitForSeconds(3f);
                yield return LookSteps.Sheet($"auras_{time}_ashlands", ashlands.SelectMany(a => new[] { LookSteps.Vanilla(a.Vanilla), LookSteps.Ours(Build(a.Gem, Arming, PartMaterial.Flametal), 1) }), 0.42f, 5f, Far);
                yield return LookSteps.Sheet($"auras_{time}_ancient", ancient.Select(gem => LookSteps.Ours(Build(gem, Arming, PartMaterial.Gold), 1)), 0.55f, 5f, Far);
                yield return LookSteps.Sheet($"auras_{time}_upgraded", new[] {
                    LookSteps.Vanilla("SwordIron", 4), LookSteps.Ours(Build(Gem.None, Arming, PartMaterial.Iron), 4), LookSteps.Vanilla("SwordIron", 5), LookSteps.Ours(Build(Gem.None, Arming, PartMaterial.Iron), 5),
                    LookSteps.Ours(Build(Gem.None, 0, PartMaterial.Iron), 5), LookSteps.Ours(Build(Gem.None, 3, PartMaterial.Iron), 5), LookSteps.Vanilla("SwordIron", 12), LookSteps.Ours(Build(Gem.None, Arming, PartMaterial.Iron), 12),
                }, 0.4f, 5f, Far);
            }
            yield return LookSteps.Sheet("auras_blades", Enumerable.Range(0, 8).Select(i => LookSteps.Ours(Build(i < 4 ? Gem.Iolite : Gem.AncientPurple, i % 4, PartMaterial.Silver), 1)), 0.45f, 5f, Far);

            // The bursts where a hit lands, in the order of the sheets.
            Vector3 air = Me.transform.position + Vector3.up * 30f;
            foreach ((Gem gem, int i) in gems.Select((gem, i) => (gem, i))) {
                WeaponCompiler.Get(Build(gem, Arming, PartMaterial.Gold)).Shared.m_attack.m_hitEffect.Create(air + Vector3.right * i * 2f, Quaternion.identity);
            }
            yield return LookSteps.Photo("aura_bursts", air + new Vector3(6f, 0f, -11f), air + Vector3.right * 6f);

            yield return InHand("aura", (gem, _) => Build(gem, Arming, PartMaterial.Gold));
            yield return Swings("aura", gem => Build(gem, 2, PartMaterial.Gold));
            yield return Pair("aura", Build(Gem.AncientOrange, 2, PartMaterial.Gold), Build(Gem.Iolite, 0, PartMaterial.Flametal), 5);
        }

        // vanilla: the game's own of the weapon, one with an upgrade's glow and the three with the Ashlands' gems where it has them.
        // size: how long the weapons are, next to an axe.
        internal static IEnumerator Axes() => Headed(WeaponType.Axe, "axe", "AxeIron", 1f);

        internal static IEnumerator Maces() => Headed(WeaponType.Mace, "mace", "MaceIron", 1f, "MaceEldnerBlood", "MaceEldnerLightning", "MaceEldnerNature");

        internal static IEnumerator Knives() => Headed(WeaponType.Knife, "knife", "KnifeChitin", 0.45f);

        // The game's fist weapons are two hands wide, so ours stand alone.
        internal static IEnumerator Fists() => Headed(WeaponType.Fist, "fist", null, 0.45f);

        internal static IEnumerator Spears() => Headed(WeaponType.Spear, "spear", "SpearElderbark", 1.5f, "SpearSplitner_Blood", "SpearSplitner_Lightning", "SpearSplitner_Nature");

        // The game has no atgeir with an Ashlands gem, so ours take their effects from the spears that have them.
        internal static IEnumerator Atgeirs() => Headed(WeaponType.Atgeir, "atgeir", "AtgeirIron", 1.5f, "SpearSplitner_Blood", "SpearSplitner_Lightning", "SpearSplitner_Nature");

        internal static IEnumerator Greatswords() => Headed(WeaponType.Greatsword, "greatsword", "THSwordKrom", 1.3f, "THSwordSlayerBlood", "THSwordSlayerLightning", "THSwordSlayerNature");

        internal static IEnumerator Battleaxes() => Headed(WeaponType.Battleaxe, "battleaxe", "Battleaxe", 1.3f, "AxeBerzerkrBlood", "AxeBerzerkrLightning", "AxeBerzerkrNature");

        internal static IEnumerator Sledges() => Headed(WeaponType.Sledge, "sledge", "SledgeIron", 1.3f, "MaceEldnerBlood", "MaceEldnerLightning", "MaceEldnerNature");

        private static IEnumerator Headed(WeaponType type, string name, string vanilla, float size, params string[] gemmed) {
            WeaponBuild Build(Gem gem, int head, PartMaterial material) => WeaponBuild.Default(type, material).With(0, new PartChoice(head, material)).With(gem);
            bool worn = type == WeaponType.Fist, spear = type == WeaponType.Spear, atgeir = type == WeaponType.Atgeir;
            bool straight = type is WeaponType.Greatsword or WeaponType.Battleaxe or WeaponType.Sledge;
            (float low, float high, float wide) = straight ? LookSteps.Reach(WeaponBuild.Default(type, PartMaterial.Iron)) : (0f, 0f, 0f);
            float Apart(float usual) => straight ? Mathf.Max(0.42f, wide * 1.15f) : usual;
            GameObject Game(string prefab, int quality = 1) => spear ? LookSteps.Turned(prefab, quality) : atgeir && prefab.StartsWith("Spear") ? Raised(LookSteps.Turned(prefab, quality))
                : atgeir ? LookSteps.Upright(prefab, quality) : LookSteps.Vanilla(prefab, quality);
            // A spear's head is nearer the hand than an atgeir's, which a sheet stands at the same height.
            GameObject Raised(GameObject made) {
                made.transform.GetChild(0).localPosition += Vector3.forward * 0.9f;
                return made;
            }
            // An atgeir is too long to show whole and still see its glow, so only its head is in the picture.
            IEnumerator Sheet(string sheet, IEnumerable<GameObject> made, float apart) => spear
                ? LookSteps.Sheet($"{name}_auras_{sheet}", made, apart, 5f, Far, 0.75f)
                : atgeir ? LookSteps.Sheet($"{name}_auras_{sheet}", made, apart, 5f, Far, 1.85f, 1.6f)
                : straight ? LookSteps.Sheet($"{name}_auras_{sheet}", made, Apart(apart), 5f, Far, (low + high) / 2f, 1.6f * (high - low))
                : LookSteps.Sheet($"{name}_auras_{sheet}", made, apart * size, 5f, Far / size, worn ? 0.05f : 0.48f * size, 1.9f * size, worn);
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            yield return Arena.Enter();
            foreach ((string time, string at) in new[] { ("day", "0.5"), ("night", "0") }) {
                AutoTest.RunCommand("tod " + at);
                yield return new WaitForSeconds(3f);
                yield return Sheet($"{time}_ashlands", gemmed.Select(prefab => Game(prefab)).Concat(ashlands.Select((a, i) => LookSteps.Ours(Build(a.Gem, i, PartMaterial.Flametal), 1))), 0.6f);
                yield return Sheet($"{time}_ancient", ancient.Select((gem, i) => LookSteps.Ours(Build(gem, i, PartMaterial.Gold), 1)), 0.6f);
                yield return Sheet($"{time}_upgraded", new[] { 4, 5, 12 }.SelectMany(quality => new[] { worn ? LookSteps.Ours(Build(Gem.None, 3, PartMaterial.Iron), quality) : Game(vanilla, quality), LookSteps.Ours(Build(Gem.None, 1, PartMaterial.Iron), quality) }), 0.45f);
            }
            foreach (Gem gem in gems) {
                yield return Sheet(gem.ToString(), Enumerable.Range(0, spear || atgeir ? 6 : 4).Select(head => LookSteps.Ours(Build(gem, head, PartMaterial.Silver), 1)), 0.55f);
            }
            if (spear == false && atgeir == false && straight == false) { yield return Pair(name + "_aura", Build(Gem.AncientOrange, 2, PartMaterial.Gold), Build(Gem.Iolite, 0, PartMaterial.Flametal), 1, worn ? 0.8f : size); }
            // Down in the world, rocks and trees stand in front of a camera this far out.
            if (straight) {
                Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                yield return InHand(name + "_aura", (gem, i) => Build(gem, (i + 1) % 4, PartMaterial.Gold), size, front: true);
                yield return Swings(name + "_aura", gem => Build(gem, 1, PartMaterial.Gold));
                Arena.Leave();
                yield break;
            }
            Arena.Leave();
            if (atgeir) {
                yield return HeldOut(name + "_aura", (gem, i) => Build(gem, (i + 1) % 4, PartMaterial.Gold));
            } else {
                yield return InHand(name + "_aura", (gem, i) => Build(gem, (i + 1) % 4, PartMaterial.Gold), spear ? 0.9f : size);
            }
            yield return Swings(name + "_aura", gem => Build(gem, 1, PartMaterial.Gold));
        }

        private static IEnumerator Hold(WeaponBuild build, float seconds) {
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Me.EquipItem(CoreSteps.Give(build));
            yield return new WaitForSeconds(seconds);
        }

        // A two-handed weapon rests with its head in front of the chest, where the arm hides it from the side.
        private static IEnumerator InHand(string name, Func<Gem, int, WeaponBuild> build, float size = 1f, bool front = false) {
            foreach ((string time, string at) in new[] { ("day", "0.4"), ("dusk", "0.76") }) {
                AutoTest.RunCommand("tod " + at);
                yield return new WaitForSeconds(2f);
                for (int i = 0; i < gems.Length; i++) {
                    yield return Hold(build(gems[i], i), 4f);
                    string shot = $"{name}_hand_{time}_{gems[i]}";
                    if (WeaponItems.TryGetBuild(Me.GetCurrentWeapon(), out WeaponBuild held) && held.Type == WeaponType.Fist) {
                        yield return FistSteps.Hand(shot, Me.m_visEquipment.m_rightHand, 1f);
                        continue;
                    }
                    yield return LookSteps.Portrait(shot, front ? Me.transform.forward * 1.7f + Me.transform.right * 0.5f : Me.transform.right * 1.7f - Me.transform.forward * 0.3f, Far, size);
                }
            }
        }

        // An atgeir's head is held out two meters ahead, too far from the player to frame both, and grass would hide it.
        private static IEnumerator HeldOut(string name, Func<Gem, int, WeaponBuild> build) {
            foreach ((string time, string at) in new[] { ("day", "0.4"), ("dusk", "0.76") }) {
                AutoTest.RunCommand("tod " + at);
                yield return Arena.Enter(new Vector3(0f, 110f, 0f));
                for (int i = 0; i < gems.Length; i++) {
                    yield return Hold(build(gems[i], i), 0.1f);
                    Arena.Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
                    yield return new WaitForSeconds(4f);
                    Vector3 head = Utils.FindChild(Me.m_visEquipment.m_rightItemInstance.transform, "tip").position;
                    yield return LookSteps.Photo($"{name}_hand_{time}_{gems[i]}", head + Me.transform.right * 1.6f - Me.transform.forward * 0.9f + Vector3.up * 0.3f, head - Me.transform.forward * 0.9f, Far);
                }
                Arena.Leave();
            }
        }

        private static IEnumerator Swings(string name, Func<Gem, WeaponBuild> build) {
            AutoTest.RunCommand("tod 0.4");
            foreach (Gem gem in ancient) {
                yield return Hold(build(gem), 3f);
                Me.StartAttack(null, false);
                yield return new WaitForSeconds(0.15f);
                yield return LookSteps.Portrait($"{name}_swing_{gem}", Me.transform.forward * 2.6f + Me.transform.right * 0.8f, Far);
                yield return new WaitForSeconds(2f);
            }
            Me.GetInventory().RemoveAll();
        }

        private static IEnumerator Pair(string name, WeaponBuild right, WeaponBuild left, int quality, float size = 1f) {
            AutoTest.RunCommand("tod 0.76");
            Me.GetInventory().RemoveAll();
            ItemDrop.ItemData main = CoreSteps.Give(right, quality), off = CoreSteps.Give(left, quality);
            Me.EquipItem(main);
            yield return new WaitForSeconds(1f);
            DualSteps.ToOffHand(off);
            yield return new WaitForSeconds(4f);
            yield return LookSteps.Portrait(name + "_dual", Me.transform.forward * 2.4f, Far, size);
            Me.HideHandItems();
            yield return new WaitForSeconds(4f);
            yield return LookSteps.Portrait(name + "_back", Me.transform.forward * -2.4f, Far, size);
            Me.GetInventory().RemoveAll();
        }
    }
}
