using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Two players watch each other's weapons and swings, and mark creatures that the first player's game runs.
    internal static class MultiSteps {
        private static Player Me => Player.m_localPlayer;
        private static Player Other => Player.GetAllPlayers().FirstOrDefault(player => player != Me);
        private static bool First => AutoTest.Role == firstRole;
        private static string firstRole, secondRole;
        private static int messages;

        private static PartChoice Part(int style, PartMaterial material) => new PartChoice(style, material);

        private static readonly Gem[] gems = { Gem.AncientOrange, Gem.Iolite, Gem.AncientGreen, Gem.AncientBlack, Gem.AncientPurple, Gem.Bloodstone, Gem.Ruby };

        // A sword for the main hand, and a fist weapon or an axe for the other.
        private static WeaponBuild Build(int seed) {
            WeaponBuild build = WeaponBuild.Default(seed < 10 ? WeaponType.Sword : WeaponType.Axe + seed % 4, PartMaterial.Iron).With(gems[seed % gems.Length]);
            PartMaterial[] materials = { PartMaterial.Iron, Families.Metals[(seed * 5 + 1) % Families.Metals.Length], PartMaterial.Bronze, PartMaterial.Silver };
            foreach (int part in WeaponBuild.Parts) { build = build.With(part, Part(seed % build.Component(part).Shapes.Count, materials[part])); }
            return Families.Sound(build);
        }

        private static IEnumerator Meet(string point) {
            AutoTest.Signal((First ? firstRole : secondRole) + "." + point);
            bool came = false;
            yield return AutoTest.WaitSignal((First ? secondRole : firstRole) + "." + point, 90f, done => came = done);
            if (came == false) { AutoTest.Fail($"multi: the other player never reached '{point}'"); }
        }

        private static void Shows(string what, GameObject instance, WeaponBuild want) {
            WeaponBuild? shown = instance != null && instance.TryGetComponent(out WeaponAssembler weapon) ? weapon.Shown : null;
            int auras = instance == null ? 0 : instance.GetComponentsInChildren<Transform>().Count(part => part.name.StartsWith("aura"));
            bool good = shown == want && auras == (want.Gem >= Gem.Bloodstone ? 1 : 0);
            AutoTest.Log($"multi {what}: {(good ? "ok" : $"FAILED, shows {shown?.ToText()} with {auras} auras, not {want.ToText()} with {want.Gem}")}");
            if (good == false) { AutoTest.Fail($"multi {what}: the other player's weapon is wrong here"); }
        }

        private static void Near(string what, float got, float want, float tolerance) {
            bool good = Mathf.Abs(got - want) <= tolerance;
            AutoTest.Log($"multi {what}: {(good ? "ok" : "FAILED")}, {got:0.##} (expected {want:0.##})");
            if (good == false) { AutoTest.Fail($"multi {what}: got {got:0.##}, want {want:0.##}"); }
        }

        private static void Count(string method) {
            if (method == "VAE_Siphon") { messages++; }
        }

        internal static IEnumerator Run() => Together(Everything);

        internal static IEnumerator Crossbows() => Together(Reloads);

        internal static IEnumerator BowsOnly() => Together(BothBows);

        private static IEnumerator BothBows(Vector3 mine) {
            yield return Bows(mine, 0);
            yield return Bows(mine, 2);
        }

        internal static IEnumerator Lunges() => Together(Lunge);

        // The second player leaps with a spear and a shield; the first one sees whether the shield arm stays down at the side.
        private static IEnumerator Lunge(Vector3 mine) {
            if (First == false) {
                Me.EquipItem(Arena.Give("spearhead5"));
                Me.EquipItem(Arena.Give("ShieldBanded"));
                yield return new WaitForSeconds(1.5f);
                yield return Meet("lunge");
                for (float until = Time.time + 8f; Time.time < until;) {
                    Me.m_queuedAttackTimer = 0.5f;
                    Me.m_stamina = Me.GetMaxStamina();
                    Me.m_lookYaw = Quaternion.identity;
                    Me.m_lookDir = Vector3.forward;
                    yield return null;
                }
                Me.m_queuedAttackTimer = 0f;
                yield return new WaitForSeconds(2f);
                yield return Meet("lunged");
                yield break;
            }
            yield return Meet("lunge");
            Animator animator = Other.m_animator;
            Transform shoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            int frames = 0;
            float highest = float.MinValue;
            bool shot = false;
            for (float until = Time.time + 9f; Time.time < until;) {
                yield return new WaitForEndOfFrame();
                if (animator.GetCurrentAnimatorClipInfo(0).Any(clip => clip.clip.name == "Knife JumpAttack" && clip.weight > 0.95f) == false) { continue; }
                frames++;
                highest = Mathf.Max(highest, hand.position.y - shoulder.position.y);
                if (shot == false && frames == 20) { shot = true; AutoTest.Shot("multi_lunge"); }
            }
            AutoTest.Log($"multi lunge: {frames} frames of the leap seen, the shield hand at most {highest:0.00} m above its shoulder");
            if (frames < 10) { AutoTest.Fail("multi: the other player's leap does not show"); }
            if (highest > -0.1f) { AutoTest.Fail("multi: the other player's shield arm leaves their side in the leap"); }
            yield return Meet("lunged");
        }

        internal static IEnumerator Stations() => Together(Forges);

        private static IEnumerator Together(System.Func<Vector3, IEnumerator> watch) {
            (firstRole, secondRole) = AutoTest.Signalled("host.ready") ? ("host", "client1") : ("client1", "client2");
            Harmony harmony = new Harmony("vae.autotest.multi");
            harmony.Patch(AccessTools.Method(typeof(ZNetView), nameof(ZNetView.InvokeRPC), new[] { typeof(string), typeof(object[]) }), prefix: new HarmonyMethod(typeof(MultiSteps), nameof(Count)));
            SpearSteps.WatchThrows(harmony);
            Arena.PinDamage(harmony);
            AutoTest.Log($"multi: this is {AutoTest.Role}, {(First ? "first" : "second")} of {firstRole} and {secondRole}");
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            yield return Arena.Enter(new Vector3(0f, 110f, 0f));
            Vector3 mine = new Vector3(First ? -1.2f : 1.2f, 0f, -8f);
            Arena.Place(Me, mine, Vector3.forward);
            yield return Meet("arrived");
            for (float until = Time.time + 30f; Time.time < until && Other == null;) { yield return null; }
            if (Other == null) { AutoTest.Fail("multi: the other player is not in sight"); yield break; }
            yield return watch(mine);
            Me.GetInventory().RemoveAll();
            Me.UnequipAllItems();
            yield return Meet("finished");
            harmony.UnpatchSelf();
            Arena.Leave();
        }

        private static IEnumerator Everything(Vector3 mine) {
            yield return Weapons(mine);
            yield return Shields(mine, 0);
            yield return Shields(mine, 2);
            yield return BothBows(mine);
            yield return Swing();
            yield return Spear();
            float slant = Vector3.Angle(Vector3.forward, TwoHandSteps.Slant);
            WeaponBuild Mixed(WeaponType type, int lead) =>
                WeaponBuild.Default(type, PartMaterial.Iron).With(Gem.Ruby).With(0, Part(lead, PartMaterial.Iron)).With(1, Part(5, PartMaterial.Gold)).With(3, Part(5, PartMaterial.Bronze));
            yield return TwoHanded("halberd", Mixed(WeaponType.Atgeir, 3), slant, 0f);
            yield return TwoHanded("zweihander", Mixed(WeaponType.Greatsword, 0), 0f, slant);
            yield return TwoHanded("moon axe", Mixed(WeaponType.Battleaxe, 3), 0f, slant);
            yield return TwoHanded("sledge", Mixed(WeaponType.Sledge, 2), 0f, 0f);
            yield return Marks();
        }

        // One player builds a forge with add-ons and the other works at it. As with the game's forge, only the one who works at
        // it sees it lit, and both see its level.
        private static IEnumerator Forges(Vector3 mine) {
            string[] first = { WeaponForge.PrefabName, "VAE_ForgeTrough", "VAE_ForgeBellows", "VAE_ForgeEtcher", "VAE_ForgeCrucible" };
            if (First) { for (int i = 0; i < first.Length; i++) { StationSteps.Put(first[i], i == 0 ? new Vector3(0f, 0f, -5f) : new Vector3((i - 2.5f) * 2.2f, 0f, -2f)); } }
            yield return Meet("built");
            yield return new WaitForSeconds(3f);
            CraftingStation forge = CraftingStation.m_allStations.FirstOrDefault(station => station.name.StartsWith(WeaponForge.PrefabName));
            if (forge == null) { AutoTest.Fail("multi: the first player's forge is not here"); yield break; }
            forge.m_craftRequireRoof = forge.m_craftRequireFire = false;
            Near("level of the first player's forge", ForgeAddon.LevelOf(forge), 5f, 0f);
            string problem = ForgeWork.New(WeaponBuild.Default(WeaponType.Sword, PartMaterial.Mistlands)).Problem(Me, forge);
            if (problem != "$msg_missingrequirement") { AutoTest.Fail($"multi: a level 5 forge says '{problem}'"); }

            yield return Meet("counted");
            if (First == false) { StationSteps.Put("VAE_ForgeMouldTable", new Vector3(-4.2f, 0f, -5f)); }
            yield return Meet("added");
            yield return new WaitForSeconds(3f);
            Near("level with the second player's add-on", ForgeAddon.LevelOf(forge), 6f, 0f);

            for (float until = Time.time + 4f; Time.time < until;) {
                if (First == false) { forge.PokeInUse(); }
                yield return null;
            }
            int lit = Object.FindObjectsByType<AddonAtWork>(FindObjectsSortMode.None).Count(addon => addon.Effects != null && addon.Effects.activeSelf);
            Near("add-ons at work", lit, First ? 0f : 5f, 0f);
            AutoTest.Shot("multi_forge");
            yield return new WaitForSeconds(0.5f);
            yield return Meet("worked");

            if (First) { foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None).Where(piece => piece.name.StartsWith("VAE_"))) { piece.GetComponent<WearNTear>().Remove(); } }
            yield return Meet("removed");
            yield return new WaitForSeconds(3f);
            Near("pieces left", Object.FindObjectsByType<Piece>(FindObjectsSortMode.None).Count(piece => piece.name.StartsWith("VAE_")), 0f, 0f);
        }

        // The first player holds a heavy crossbow and the second a light one. Each in turn shoots and reloads while the other
        // watches its string come back at the pace of the reload, then rest on the nut with a bolt on it.
        private static IEnumerator Reloads(Vector3 mine) {
            WeaponBuild heavy = WeaponBuild.Default(WeaponType.HeavyCrossbow, PartMaterial.Iron).With(Gem.Ruby).With(0, Part(3, PartMaterial.Silver)).With(3, Part(4, PartMaterial.Gold));
            WeaponBuild light = WeaponBuild.Default(WeaponType.LightCrossbow, PartMaterial.Iron).With(Gem.Iolite).With(1, Part(0, PartMaterial.Corewood)).With(2, Part(5, PartMaterial.Iron));
            Me.GetInventory().AddItem("BoltIron", 100, 1, 0, 0L, "", false);
            Me.GetSkills().GetSkill(Skills.SkillType.Crossbows).m_level = 0f;
            Me.EquipItem(CoreSteps.Give(First ? heavy : light));
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            for (int turn = 0; turn < 2; turn++) {
                bool shooting = (turn == 0) == First;
                WeaponBuild want = First == shooting ? heavy : light;
                for (float until = Time.time + 12f; Time.time < until && Me.IsWeaponLoaded() == false;) { yield return null; }
                yield return Meet("loaded " + turn);
                yield return new WaitForSeconds(1.5f);
                VisEquipment seen = Other.GetComponent<VisEquipment>();
                if (shooting == false) {
                    GameObject held = seen.m_leftItemInstance;
                    Shows($"{want.Type} in hand", held, want);
                    Near($"other's {want.Type} loaded string on the nut", CrossbowSteps.FromNut(held), 0f, 0.02f);
                    Near($"other's {want.Type} loaded", CrossbowSteps.Load(held), 1f, 0.01f);
                    Near($"other's {want.Type} bolt", CrossbowSteps.Bolt(held) ? 1f : 0f, 1f, 0f);
                }
                yield return Meet("shoot " + turn);
                if (shooting) {
                    yield return CrossbowSteps.Fire();
                    for (float until = Time.time + 12f; Time.time < until && Me.IsWeaponLoaded() == false;) { yield return null; }
                } else {
                    GameObject held = seen.m_leftItemInstance;
                    List<string> loads = new List<string>();
                    bool low = false, between = false, photo = false;
                    float start = Time.time, next = 0f;
                    while (Time.time - start < 12f && (low == false || Other.IsWeaponLoaded() == false)) {
                        float load = CrossbowSteps.Load(held);
                        low |= load < 0.1f;
                        between |= low && load > 0.25f && load < 0.75f && CrossbowSteps.Bolt(held) == false;
                        if (Time.time >= next) {
                            loads.Add(load.ToString("0.##"));
                            next = Time.time + 0.5f;
                        }
                        if (photo == false && low && load >= 0.5f) {
                            photo = true;
                            Vector3 middle = Other.transform.position + Vector3.up * 1.3f;
                            yield return LookSteps.Photo($"multi_other_reload_{want.Type}", middle + Vector3.forward * 2f + Vector3.right * (First ? 0.8f : -0.8f), middle, 2f);
                        }
                        yield return null;
                    }
                    yield return new WaitForSeconds(0.5f);
                    AutoTest.Log($"multi other's {want.Type} reload seen as {string.Join(" ", loads)}, then {CrossbowSteps.Load(held):0.##}");
                    Near($"other's {want.Type} string let go and pulled back halfway", (low ? 1f : 0f) + (between ? 1f : 0f), 2f, 0f);
                    Near($"other's {want.Type} reloaded", CrossbowSteps.Load(held), 1f, 0.01f);
                    Near($"other's {want.Type} bolt again", CrossbowSteps.Bolt(held) ? 1f : 0f, 1f, 0f);
                }
                yield return Meet("reloaded " + turn);
            }
            controller.enabled = true;
            Arena.Place(Me, mine, Vector3.forward);
        }

        private static IEnumerator Weapons(Vector3 mine) {
            int me = First ? 1 : 2, other = First ? 2 : 1;
            ItemDrop.ItemData right = CoreSteps.Give(Build(me)), left = CoreSteps.Give(Build(me + 10));
            Me.EquipItem(right);
            DualSteps.ToOffHand(left);
            yield return Meet("armed");
            yield return new WaitForSeconds(2f);
            VisEquipment seen = Other.GetComponent<VisEquipment>();
            Shows("main hand", seen.m_rightItemInstance, Build(other));
            Shows("off hand", seen.m_leftItemInstance, Build(other + 10));
            Vector3 middle = Other.transform.position + Vector3.up;
            yield return LookSteps.Photo("multi_other", middle + Vector3.forward * 2.4f + Vector3.right * 0.4f, middle, 2f);

            // The same items, so the game itself syncs nothing new.
            WeaponItems.SetBuild(right, Build(me + 4));
            WeaponItems.SetBuild(left, Build(me + 14));
            Me.SetupEquipment();
            yield return Meet("changed");
            yield return new WaitForSeconds(2f);
            Shows("main hand after a change", seen.m_rightItemInstance, Build(other + 4));
            Shows("off hand after a change", seen.m_leftItemInstance, Build(other + 14));
            yield return Meet("compared");

            Me.HideHandItems();
            yield return Meet("sheathed");
            yield return new WaitForSeconds(2f);
            Shows("main weapon on the back", seen.m_rightBackItemInstance, Build(other + 4));
            if (Build(other + 14).Type != WeaponType.Fist) { Shows("off hand weapon on the back", seen.m_leftBackItemInstance, Build(other + 14)); }
            else if (seen.m_leftBackItemInstance != null) { AutoTest.Fail("multi: the other player's fist weapon still shows when put away"); }
            middle = Other.transform.position + Vector3.up;
            yield return LookSteps.Photo("multi_other_back", middle - Vector3.forward * 2.2f + Vector3.right * 0.4f, middle, 2f);
            yield return Meet("watched");
            Me.GetInventory().RemoveAll();
            Me.UnequipAllItems();
            Arena.Place(Me, mine, Vector3.forward);
        }

        // Each player carries a painted shield of mixed metals, one of the two shapes from first, changes its parts and paint,
        // then puts it away; the other one watches.
        private static IEnumerator Shields(Vector3 mine, int first) {
            int me = first + (First ? 0 : 1), other = first + (First ? 1 : 0);
            WeaponBuild Changed(int shape) => CoreSteps.MixedShields[shape].With(1, Part(5, PartMaterial.Embersteel)).Painted(9 + shape);
            ItemDrop.ItemData shield = CoreSteps.Give(CoreSteps.MixedShields[me]);
            Me.EquipItem(Arena.Give("SwordIron"));
            Me.EquipItem(shield);
            yield return Meet("shielded " + first);
            yield return new WaitForSeconds(2f);
            VisEquipment seen = Other.GetComponent<VisEquipment>();
            Shows("shield on the arm", seen.m_leftItemInstance, CoreSteps.MixedShields[other]);
            Vector3 middle = Other.transform.position + Vector3.up;
            yield return LookSteps.Photo($"multi_other_shield_{first}", middle + Vector3.forward * 1.6f - Vector3.right * 2.4f, middle, 2f);

            WeaponItems.SetBuild(shield, Changed(me));
            Me.SetupEquipment();
            yield return Meet("reshaped " + first);
            yield return new WaitForSeconds(2f);
            Shows("shield after a change", seen.m_leftItemInstance, Changed(other));
            yield return Meet("compared shields " + first);

            Me.HideHandItems();
            yield return Meet("shields away " + first);
            yield return new WaitForSeconds(2f);
            Shows("shield on the back", seen.m_leftBackItemInstance, Changed(other));
            middle = Other.transform.position + Vector3.up;
            yield return LookSteps.Photo($"multi_other_shield_back_{first}", middle - Vector3.forward * 2.2f + Vector3.right * 0.4f, middle, 2f);
            yield return Meet("watched shields " + first);
            Me.GetInventory().RemoveAll();
            Me.UnequipAllItems();
            Arena.Place(Me, mine, Vector3.forward);
        }

        // Each player draws a bow of mixed parts, of the two sizes from first, and puts it away; the other one watches its parts,
        // its bend and its string.
        // The mixed bow of a size with a wrap that hangs: charms, ribbons or chains.
        private static WeaponBuild HungBow(int size) {
            WeaponBuild bow = CoreSteps.MixedBows[size];
            return bow.With(3, bow.Component(3).Beside((int)BowWrap.Charms + size, PartMaterial.Flametal));
        }

        // They may still swing from the bow's last move, and must come to rest hanging down.
        private static IEnumerator Hangs(string what, GameObject instance) {
            string hangs = "no bow";
            float began = Time.time;
            while (instance != null) {
                hangs = BowSteps.Hangs(instance);
                if (hangs.EndsWith("hang down") || Time.time > began + 3f) { break; }
                yield return null;
            }
            if (Time.time - began > 0.5f) { AutoTest.Log($"multi {what}: swung for {Time.time - began:0.0} s"); }
            bool good = hangs.EndsWith("hang down") && hangs.StartsWith("0 ") == false;
            AutoTest.Log($"multi {what}: {(good ? "ok" : "FAILED")}, {hangs}");
            if (good == false) { AutoTest.Fail($"multi {what}: {hangs}"); }
        }

        private static IEnumerator Bows(Vector3 mine, int first) {
            int me = (first + (First ? 0 : 1)) % 3, other = (first + (First ? 1 : 0)) % 3;
            WeaponBuild want = HungBow(other);
            Me.GetInventory().AddItem("ArrowWood", 100, 1, 0, 0L, "", false);
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 100f;
            Me.EquipItem(CoreSteps.Give(HungBow(me)));
            yield return Meet("bows " + first);
            yield return new WaitForSeconds(4f);
            VisEquipment seen = Other.GetComponent<VisEquipment>();
            Shows($"{want.Type} in hand", seen.m_leftItemInstance, want);
            Vector3 chest = Other.transform.position + Vector3.up * 1.4f;
            yield return LookSteps.Photo($"multi_other_bow_rest_{first}", chest + Vector3.forward * 1.6f + Vector3.right * (First ? 0.6f : -0.6f), chest, 2f);
            yield return Hangs($"{want.Type}'s wrap in the other's hand", seen.m_leftItemInstance);

            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            for (float until = Time.time + 4f; Time.time < until;) {
                Me.m_stamina = Me.GetMaxStamina();
                Me.SetControls(Vector3.zero, false, true, false, false, false, false, false, false, false, false);
                yield return null;
            }
            yield return Meet("drawn " + first);
            yield return new WaitForSeconds(1f);
            BowSteps.AtHand($"multi other's {want.Type}", seen.m_leftItemInstance, seen);
            yield return Hangs($"{want.Type}'s wrap at the other's full draw", seen.m_leftItemInstance);
            Vector3 middle = Other.transform.position + Vector3.up * 1.4f;
            yield return LookSteps.Photo($"multi_other_bow_{first}", middle + Vector3.forward * 2f + Vector3.right * (First ? 0.6f : -0.6f), middle, 2f);
            yield return Meet("watched draw " + first);
            Me.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false);
            controller.enabled = true;
            yield return new WaitForSeconds(1.5f);

            Me.HideHandItems();
            yield return Meet("bows away " + first);
            yield return new WaitForSeconds(4f);
            Shows($"{want.Type} on the back", seen.m_leftBackItemInstance, want);
            yield return Hangs($"{want.Type}'s wrap on the other's back", seen.m_leftBackItemInstance);
            yield return Meet("watched bows " + first);
            Me.GetSkills().GetSkill(Skills.SkillType.Bows).m_level = 0f;
            Me.GetInventory().RemoveAll();
            Me.UnequipAllItems();
            Arena.Place(Me, mine, Vector3.forward);
        }

        // The second player swings a longsword; the first one watches.
        private static IEnumerator Swing() {
            if (First == false) {
                Me.EquipItem(Arena.Give("blade3"));
                yield return new WaitForSeconds(1.5f);
                yield return Meet("swing");
                for (float until = Time.time + 4f; Time.time < until;) {
                    Me.m_queuedAttackTimer = 0.5f;
                    Me.m_stamina = Me.GetMaxStamina();
                    yield return null;
                }
                Me.m_queuedAttackTimer = 0f;
                yield return new WaitForSeconds(2f);
                yield return Meet("swung");
                Me.GetInventory().RemoveAll();
                Me.UnequipAllItems();
                yield break;
            }
            yield return Meet("swing");
            HashSet<string> clips = new HashSet<string>();
            HashSet<float> speeds = new HashSet<float>();
            Animator animator = Other.m_animator;
            for (float until = Time.time + 5f; Time.time < until;) {
                if (animator.GetCurrentAnimatorStateInfo(0).IsTag("attack")) {
                    foreach (AnimatorClipInfo clip in animator.GetCurrentAnimatorClipInfo(0)) { clips.Add(clip.clip.name); }
                    speeds.Add(Mathf.Round(animator.speed * 100f) / 100f);
                }
                yield return null;
            }
            AutoTest.Log($"multi swings seen: {string.Join(", ", clips)} at speeds {string.Join(", ", speeds)}");
            if (clips.Count(clip => clip.StartsWith("Greatsword")) < 2) { AutoTest.Fail("multi: the other player's longsword swings do not show"); }
            if (speeds.Contains(0.9f) == false) { AutoTest.Fail("multi: the other player's swings play at the wrong speed"); }
            yield return Meet("swung");
        }

        // The second player stabs with a spear and throws it; the first one watches it turn over, fly and lie there.
        private static IEnumerator Spear() {
            WeaponBuild build = WeaponBuild.Default(WeaponType.Spear, PartMaterial.Iron).With(Gem.Iolite).With(1, Part(4, PartMaterial.Gold)).With(3, Part(5, PartMaterial.Bronze));
            if (First == false) {
                Me.EquipItem(CoreSteps.Give(build));
                yield return new WaitForSeconds(1.5f);
                yield return Meet("spear");
                for (float until = Time.time + 1.5f; Time.time < until;) {
                    Me.m_queuedAttackTimer = 0.5f;
                    Me.m_stamina = Me.GetMaxStamina();
                    yield return null;
                }
                Me.m_queuedAttackTimer = 0f;
                yield return new WaitForSeconds(2.5f);
                yield return Meet("stabbed");
                yield return SpearSteps.Throw(0.6f);
                yield return Meet("thrown");
                yield return Meet("found");
                yield break;
            }
            yield return Meet("spear");
            yield return new WaitForSeconds(0.2f);
            VisEquipment seen = Other.GetComponent<VisEquipment>();
            Shows("spear in hand", seen.m_rightItemInstance, build);
            float most = 0f, after = 180f;
            for (float until = Time.time + 3.5f; Time.time < until;) {
                after = Quaternion.Angle(seen.m_rightItemInstance.transform.localRotation, Quaternion.identity);
                most = Mathf.Max(most, after);
                yield return null;
            }
            Near("spear turned over while the other player stabs", most, 180f, 1f);
            Near("spear turned back afterwards", after, 0f, 1f);
            yield return Meet("stabbed");
            ThrownSpear flying = null;
            for (float until = Time.time + 5f; Time.time < until && flying == null;) {
                flying = Object.FindFirstObjectByType<ThrownSpear>();
                yield return null;
            }
            if (flying == null) { AutoTest.Fail("multi: the other player's thrown spear is not in sight"); }
            else {
                yield return null;
                Shows("spear in flight", flying.GetComponentInChildren<WeaponAssembler>().gameObject, build);
                if (seen.m_rightItemInstance != null) { AutoTest.Log("multi: the thrown spear still shows in the hand"); }
                GameCamera.instance.enabled = false;
                for (int i = 0; i < 3 && flying != null; i++) {
                    Vector3 at = flying.transform.position;
                    GameCamera.instance.transform.SetPositionAndRotation(at + flying.transform.right * 3f, Quaternion.LookRotation(-flying.transform.right));
                    AutoTest.Shot("multi_flight" + i);
                    yield return new WaitForSeconds(0.2f);
                }
                GameCamera.instance.enabled = true;
            }
            yield return Meet("thrown");
            yield return new WaitForSeconds(6f);
            ItemDrop landed = ItemDrop.s_instances.FirstOrDefault(drop => WeaponItems.TryGetBuild(drop.m_itemData, out WeaponBuild got) && got == build);
            if (landed == null) { AutoTest.Fail("multi: the other player's spear does not lie here"); }
            else {
                Shows("spear that landed", landed.GetComponentInChildren<WeaponAssembler>().gameObject, build);
                landed.m_nview.ClaimOwnership();
                landed.m_nview.Destroy();
            }
            yield return Meet("found");
        }

        // The second player swings a two-handed weapon, which puts its pair away; the first one watches it turn for swings
        // borrowed from another weapon, from its lean at rest to the lean it has while swinging, and back afterwards.
        private static IEnumerator TwoHanded(string name, WeaponBuild build, float rest, float swung) {
            if (First == false) {
                Me.EquipItem(CoreSteps.Give(build));
                yield return new WaitForSeconds(1.5f);
                yield return Meet(name);
                yield return new WaitForSeconds(1f);
                for (float until = Time.time + 3f; Time.time < until;) {
                    Me.m_queuedAttackTimer = 0.5f;
                    Me.m_stamina = Me.GetMaxStamina();
                    yield return null;
                }
                Me.m_queuedAttackTimer = 0f;
                yield return new WaitForSeconds(3f);
                yield return Meet("swung " + name);
                yield break;
            }
            yield return Meet(name);
            yield return new WaitForSeconds(0.2f);
            VisEquipment seen = Other.GetComponent<VisEquipment>();
            Shows(name + " in hand", seen.m_rightItemInstance, build);
            if (seen.m_leftItemInstance != null) { AutoTest.Fail($"multi: the other player still shows an off-hand weapon beside the {name}"); }
            float Lean() => Quaternion.Angle(seen.m_rightItemInstance.transform.localRotation, Quaternion.identity);
            float before = Lean(), furthest = before, after = before, start = Time.time;
            bool shot = false;
            for (float until = Time.time + 6.5f; Time.time < until;) {
                after = Lean();
                if (Mathf.Abs(after - rest) > Mathf.Abs(furthest - rest)) { furthest = after; }
                if (shot == false && Time.time - start > 1.2f && Mathf.Abs(after - swung) < 1f) {
                    shot = true;
                    AutoTest.Shot("multi_" + name.Replace(' ', '_'));
                }
                yield return null;
            }
            Near($"{name} at rest in the other player's hands", before, rest, 1f);
            Near($"{name} while the other player swings it", furthest, swung, 1f);
            Near($"{name} at rest again afterwards", after, rest, 1f);
            yield return Meet("swung " + name);
        }

        private static readonly Vector3 place = new Vector3(0f, 0f, 4f);

        private static List<Character> Creatures(string name) => Character.GetAllCharacters().Where(c => c.IsPlayer() == false && c.name.StartsWith(name)).ToList();

        // The first player's game runs every creature here; the second one marks them.
        private static IEnumerator Marks() {
            Me.m_baseHP = 1000f;
            Me.m_baseStamina = 1000f;
            float regen = Me.m_staminaRegen;
            Me.m_staminaRegen = 0f;
            if (First) {
                Arena.Spawn("Troll", place);
                Arena.Spawn("Greyling", place + Vector3.right * 5f);
            }
            yield return Meet("spawned");
            yield return new WaitForSeconds(3f);
            Character troll = Creatures("Troll").FirstOrDefault(), greyling = Creatures("Greyling").FirstOrDefault();
            if (troll == null || greyling == null) { AutoTest.Fail("multi: the creatures are not in sight"); yield break; }
            AutoTest.Log($"multi: the troll is {(troll.IsOwner() ? "run here" : "run by the other game")}");

            // Both siphon one target.
            yield return Meet("siphon");
            Me.SetHealth(500f);
            Me.m_stamina = 100f;
            messages = 0;
            GemSteps.Hit(troll, Gem.AncientGreen);
            yield return new WaitForSeconds(7f);
            AutoTest.Log($"multi siphon: {Me.GetHealth() - 500f:0} health and {Me.m_stamina - 100f:0} stamina in 7 s, {messages} messages sent");
            Near("siphon stamina for each of two", Me.m_stamina - 100f, 8f, 2.1f);
            yield return new WaitForSeconds(5f);

            // The game makes creatures tougher for every player near, so hits are measured against an unmarked one.
            float plain = 0f;
            if (First) {
                float full = troll.GetHealth();
                GemSteps.Hit(troll, Gem.None, 100f);
                plain = full - troll.GetHealth();
            }
            yield return Meet("sunder");
            if (First == false) {
                for (int i = 0; i < 5; i++) { GemSteps.Hit(troll, Gem.AncientOrange); }
                GemSteps.Hit(troll, Gem.AncientBlack);
            }
            yield return Meet("sundered");
            yield return new WaitForSeconds(0.5f);
            string skins = string.Join(", ", troll.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(mesh => mesh.name).Where(name => name.StartsWith("VAE_")).Distinct().OrderBy(name => name));
            AutoTest.Log($"multi glows on the troll: {skins}");
            if (skins != "VAE_DarkMist, VAE_Sunder") { AutoTest.Fail($"multi: the troll wears {(skins == "" ? "no glow" : skins)}"); }
            yield return LookSteps.Photo("multi_marks", troll.GetCenterPoint() - Vector3.forward * 8f, troll.GetCenterPoint());
            if (First) {
                AutoTest.Log("multi marks on the troll: " + string.Join(", ", troll.GetSEMan().GetStatusEffects().Select(e => $"{e.name} [{e.GetIconText()}] {e.GetRemaningTime():0.0} s")));
                float before = troll.GetHealth();
                GemSteps.Hit(troll, Gem.None, 100f);
                yield return new WaitForSeconds(0.3f);
                Near("sunder put on by the other player", (before - troll.GetHealth()) / plain, 1.3f, 0.02f);
                HitData blow = new HitData();
                blow.m_damage.m_slash = 100f;
                troll.GetSEMan().ModifyAttack(Skills.SkillType.Swords, ref blow);
                Near("dark mist put on by the other player", blow.GetTotalDamage(), 80f, 0.1f);
            }

            yield return Meet("gravity");
            float apart = Vector3.Distance(troll.transform.position, greyling.transform.position);
            yield return Meet("measured");
            if (First == false) { GemSteps.Hit(troll, Gem.AncientPurple); }
            yield return new WaitForSeconds(4f);
            float nearer = Vector3.Distance(troll.transform.position, greyling.transform.position);
            AutoTest.Log($"multi gravity: greyling {apart:0.0} to {nearer:0.0} m from the troll");
            if (apart - nearer < 1.5f) { AutoTest.Fail("multi: gravity put on by the other player did not pull"); }

            // A crowd costs one message an interval, however large it is.
            yield return Meet("crowd");
            if (First) {
                Arena.Clear();
                for (int i = 0; i < 20; i++) { Arena.Spawn("Greyling", place + new Vector3(i % 5 * 2f - 4f, 0f, i / 5 * 2f)); }
            }
            yield return Meet("crowded");
            yield return new WaitForSeconds(4f);
            Me.SetHealth(500f);
            Me.m_stamina = 100f;
            messages = 0;
            if (First == false) { foreach (Character one in Creatures("Greyling")) { GemSteps.Hit(one, Gem.AncientGreen); } }
            yield return new WaitForSeconds(7f);
            AutoTest.Log($"multi crowd: {Creatures("Greyling").Count} creatures, {messages} messages sent, {Me.m_stamina - 100f:0} stamina");
            if (First && messages > 4) { AutoTest.Fail($"multi: {messages} siphon messages for one player in 7 s"); }
            if (First == false) { Near("siphon from a crowd, at most six count", Me.m_stamina - 100f, 48f, 12.1f); }
            yield return Meet("drained");
            Me.m_baseHP = 25f;
            Me.m_baseStamina = 75f;
            Me.m_staminaRegen = regen;
            if (First) { Arena.Clear(); }
        }
    }
}
