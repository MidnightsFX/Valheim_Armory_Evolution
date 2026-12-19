using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // What a creature that an ancient gem has marked looks and sounds like, on the ground and by day and night.
    internal static class MarkSteps {
        private static readonly Gem[] gems = { Gem.AncientBlack, Gem.AncientGreen, Gem.AncientOrange, Gem.AncientPurple };
        private static Vector3 ground;

        private static Player Me => Player.m_localPlayer;

        private static Vector3 OnGround(Vector3 offset) {
            Vector3 at = ground + offset;
            at.y = ZoneSystem.instance.GetSolidHeight(at);
            return at;
        }

        private static Character Stand(string prefab, Vector3 offset, Vector3 facing, bool still = true) {
            Character creature = Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), OnGround(offset) + Vector3.up * 0.05f, Quaternion.LookRotation(facing)).GetComponent<Character>();
            if (creature.GetBaseAI() is BaseAI ai && ai != null) { ai.enabled = false; }
            creature.SetMaxHealth(100000f);
            creature.SetHealth(100000f);
            creature.m_body.isKinematic = still;
            creature.SetLookDir(facing);
            return creature;
        }

        private static int Skins(Character creature, bool ours) => creature.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(mesh => mesh.name.StartsWith("VAE_") == ours);

        internal static IEnumerator Run() {
            Me.SetGodMode(true);
            Raven.m_tutorialsEnabled = false;
            Me.GetInventory().RemoveAll();
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            ZoneSystem.instance.GetLocationIcon("StartTemple", out ground);
            Me.TeleportTo(ground + Vector3.up * 2f, Quaternion.identity, distantTeleport: true);
            yield return new WaitForSeconds(1f);
            for (float until = Time.time + 40f; Me.IsTeleporting();) {
                yield return null;
                if (Time.time < until) { continue; }
                AutoTest.Fail("marks: the teleport is stuck, because the game lacks " + Missing(ground));
                yield break;
            }
            // The trees and stones have to stand before a place free of them can be told, and the weather has to turn.
            yield return new WaitForSeconds(12f);
            Arena.Clear();
            ground = Clearing(ground);
            AutoTest.Log($"marks: at {ground}");
            ClutterSystem.instance.enabled = false;
            ClutterSystem.instance.ClearAll();
            string wanted = AutoTest.Setting("VAE_MARKS");
            if (wanted == "" || wanted.Contains("pictures")) { yield return Pictures(); }
            if (wanted.Contains("gallery")) { yield return Gallery(); }
            if (wanted.Contains("strength")) { yield return Strength(); }
            if (wanted == "" || wanted.Contains("film")) {
                foreach ((string time, string hour) in new[] { ("day", "0.5"), ("night", "0") }) {
                    AutoTest.RunCommand("tod " + hour);
                    foreach (Gem gem in gems) { yield return Fight(gem, time); }
                }
            }
            Me.GetInventory().RemoveAll();
            Arena.Clear();
            AutoTest.RunCommand("tod 0.5");
            ClutterSystem.instance.enabled = true;
            yield return new WaitForSeconds(1f);
        }

        // What the game has on record round a place without an object to show for it, which keeps players from arriving there.
        private static string Missing(Vector3 at) {
            List<ZDO> near = new List<ZDO>();
            ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(at), new SimulationDistance(1, 0), near);
            return string.Join(", ", near.Where(zdo => ZNetScene.instance.IsPrefabZDOValid(zdo) && ZNetScene.instance.FindInstance(zdo) == null)
                .GroupBy(zdo => ZNetScene.instance.GetPrefab(zdo.GetPrefab()).name).Select(group => $"{group.Count()} {group.Key}"));
        }

        // How the glow sits on bodies of every size and make.
        private static IEnumerator Gallery() {
            yield return Arena.Enter();
            AutoTest.RunCommand("tod 0.5");
            int next = 0;
            foreach (string prefab in "Troll Troll Troll Troll Lox Boar Neck Skeleton Wolf Fenring Draugr_Elite Blob Goblin GoblinBrute Seeker SeekerBrute Charred_Melee Asksvin Morgen FallenValkyrie Volture Eikthyr gd_king Bonemass Dragon SeekerQueen Deer Serpent StoneGolem Abomination Gjall".Split(' ')) {
                Character creature = Arena.Spawn(prefab, new Vector3(0f, 0f, 6f));
                creature.m_body.isKinematic = true;
                creature.SetLookDir(Vector3.back);
                yield return new WaitForSeconds(1f);
                Gem gem = gems[next % gems.Length];
                Mark(creature, gem, 5);
                yield return new WaitForSeconds(2f);
                float size = Mathf.Max(creature.GetHeight() * creature.transform.localScale.y, creature.GetRadius() * 1.6f);
                Vector3 at = creature.GetCenterPoint();
                yield return LookSteps.Photo($"gallery_{next++:00}_{prefab}_{gem}", at + new Vector3(size * 0.5f, size * 0.25f, -size * 1.2f), at);
                Arena.Clear();
                yield return new WaitForSeconds(0.3f);
            }
            Arena.Leave();
        }

        // The same creature in the same pose before and after it is marked, to measure how much a mark changes the picture.
        private static IEnumerator Strength() {
            yield return Arena.Enter();
            foreach ((string time, string at) in new[] { ("day", "0.5"), ("night", "0") }) {
                AutoTest.RunCommand("tod " + at);
                yield return new WaitForSeconds(5f);
                foreach (Gem gem in gems) {
                    Character creature = Arena.Spawn("Greydwarf", new Vector3(0f, 0f, 6f));
                    creature.m_body.isKinematic = true;
                    creature.SetLookDir(Vector3.back);
                    yield return new WaitForSeconds(1f);
                    creature.m_animator.enabled = false;
                    Vector3 middle = creature.GetCenterPoint();
                    IEnumerator Take(string name) => LookSteps.Photo($"strength_{time}_{gem}_{name}", middle + new Vector3(0f, 0.3f, -3.4f), middle);
                    yield return Take("bare");
                    Mark(creature, gem, 5);
                    yield return new WaitForSeconds(2.5f);
                    for (int i = 0; i < 4; i++) {
                        yield return Take("marked" + i);
                        yield return new WaitForSeconds(0.4f);
                    }
                    Arena.Clear();
                    yield return new WaitForSeconds(0.3f);
                }
            }
            Arena.Leave();
        }

        // Level, dry and with nothing in the way.
        private static Vector3 Clearing(Vector3 near) {
            int things = LayerMask.GetMask("static_solid", "Default_small", "Default", "piece");
            float Trouble(Vector3 at) {
                float[] heights = Enumerable.Range(0, 12).Select(i => ZoneSystem.instance.GetGroundHeight(at + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * (i % 2 == 0 ? 9f : 4f))).ToArray();
                if (heights.Min() < ZoneSystem.instance.m_waterLevel + 0.5f) { return 1000f; }
                at.y = heights.Average() + 1.5f;
                return heights.Max() - heights.Min() + Physics.OverlapSphere(at, 11f, things).Length * 0.4f;
            }
            return Enumerable.Range(0, 180).Select(i => near + Quaternion.Euler(0f, i * 10f, 0f) * Vector3.forward * (22f + i / 36 * 8f)).OrderBy(Trouble).First();
        }

        private static void Mark(Character creature, Gem gem, int times = 1) {
            // Added as such, because a hit with the gravity mark would pull the others out of the picture.
            GemMark mark = GemMarks.Of(gem);
            for (int i = 0; i < times; i++) { creature.GetSEMan().AddStatusEffect(mark, resetTime: true); }
            creature.GetSEMan().GetStatusEffect(mark.NameHash()).SetAttacker(Me);
        }

        private static IEnumerator Pictures() {
            Vector3 camera = new Vector3(0f, 0f, -4.2f);
            Me.transform.position = OnGround(new Vector3(0f, 0f, -9f));
            foreach ((string time, string at) in new[] { ("day", "0.5"), ("night", "0") }) {
                AutoTest.RunCommand("tod " + at);
                yield return new WaitForSeconds(5f);
                yield return Row($"marks_{time}", camera, 1.1f, gems.Select((gem, i) => (gem, Stand("Greydwarf", new Vector3(i * 2.1f - 3.15f, 0f, 1f), Vector3.back), 5)).ToArray());
                yield return Row($"marks_{time}_stacks", camera, 1.1f, new[] { 1, 2, 3, 5 }.Select((hits, i) => (Gem.AncientOrange, Stand("Draugr", new Vector3(i * 2.1f - 3.15f, 0f, 1f), Vector3.back), hits)).ToArray());
            }
            AutoTest.RunCommand("tod 0.5");
            yield return new WaitForSeconds(4f);

            Character worn = Stand("Greydwarf", Vector3.forward, Vector3.back);
            yield return new WaitForSeconds(1f);
            foreach (Gem gem in gems) { Mark(worn, gem); }
            yield return new WaitForSeconds(0.5f);
            int skins = Skins(worn, ours: true), bodies = Skins(worn, ours: false);
            yield return new WaitForSeconds(11f);
            int looks = Object.FindObjectsByType<MarkLook>(FindObjectsSortMode.None).Length;
            AutoTest.Log($"marks: {skins} glows over {bodies} meshes with all four, {Skins(worn, ours: true)} after their time, {looks} effects left");
            if (skins != bodies * 4 || Skins(worn, ours: true) != 0 || looks != 0) { AutoTest.Fail("marks do not come and go with their effect"); }
            Arena.Clear();
        }

        private static IEnumerator Row(string name, Vector3 from, float middle, params (Gem Gem, Character Creature, int Hits)[] row) {
            yield return new WaitForSeconds(1.5f);
            foreach ((Gem gem, Character creature, int hits) in row) { Mark(creature, gem, hits); }
            yield return new WaitForSeconds(2.5f);
            Vector3 eye = OnGround(from) + Vector3.up * (middle * 1.35f);
            yield return LookSteps.Photo(name, eye, OnGround(Vector3.zero) + Vector3.up * middle);
            Arena.Clear();
            yield return new WaitForSeconds(1f);
        }

        // Draws a sword with the gem, marks a creature and, where its death does something, kills it.
        private static IEnumerator Fight(Gem gem, string time) {
            bool crowd = gem == Gem.AncientPurple;
            Me.GetInventory().RemoveAll();
            Me.m_baseStamina = 1000f;
            Me.m_stamina = 1000f;
            ItemDrop.ItemData sword = CoreSteps.Give(WeaponBuild.Default(WeaponType.Sword, PartMaterial.Gold).With(gem), 1);
            Me.transform.SetPositionAndRotation(OnGround(new Vector3(-1f, 0f, 1f)) + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.right));
            Me.m_body.position = Me.transform.position;
            Me.m_lookYaw = Me.transform.rotation;
            Me.m_lookDir = Vector3.right;
            Character target = Stand("Greydwarf", new Vector3(0.8f, 0f, 1f), Vector3.left);
            if (crowd) {
                Stand("Greyling", new Vector3(4.8f, 0f, 3f), Vector3.left, still: false);
                Stand("Greyling", new Vector3(1.5f, 0f, 5.5f), Vector3.back, still: false);
                Stand("Greyling", new Vector3(5.2f, 0f, 0f), Vector3.left, still: false);
                // Too heavy to come in one pull.
                foreach (Character other in Character.GetAllCharacters().Where(other => other.name.StartsWith("Greyling"))) { other.m_body.mass = 40f; }
            }
            yield return new WaitForSeconds(2f);

            IEnumerator Scene() {
                yield return new WaitForSeconds(0.5f);
                Me.EquipItem(sword);
                yield return new WaitForSeconds(1.4f);
                for (float until = Time.time + (gem == Gem.AncientOrange ? 4.5f : 2.6f); Time.time < until;) {
                    Me.StartAttack(null, false);
                    yield return null;
                }
                yield return new WaitForSeconds(4f);
                target.SetHealth(1f);
                Me.StartAttack(null, false);
            }
            float back = crowd ? 6.5f : 3.8f;
            Vector3 at = OnGround(new Vector3(crowd ? 1.2f : 0.1f, 0f, 1f)) + Vector3.up * 1.1f;
            yield return Film.Record($"film_{time}_{gem}", at + new Vector3(0f, crowd ? 2f : 0.7f, -back), at, gem == Gem.AncientOrange ? 13f : 11.5f, Scene());
            Me.UnequipAllItems();
            Arena.Clear();
            foreach (ItemDrop drop in ItemDrop.s_instances.ToList()) { ZNetScene.instance.Destroy(drop.gameObject); }
            foreach (Ragdoll body in Object.FindObjectsByType<Ragdoll>(FindObjectsSortMode.None)) { ZNetScene.instance.Destroy(body.gameObject); }
            yield return new WaitForSeconds(1f);
        }
    }
}
