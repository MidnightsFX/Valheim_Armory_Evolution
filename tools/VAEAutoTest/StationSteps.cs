using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // The Weapon Forge and its add-ons as pieces: building them, the levels they give, how they look new, worn and broken,
    // and what they show while the forge is used.
    internal static class StationSteps {
        private static Player Me => Player.m_localPlayer;
        private static Inventory Bag => Me.GetInventory();
        private static readonly string[] pieces = new[] { WeaponForge.PrefabName }.Concat(ForgeAddon.All.Select(addon => addon.PrefabName)).ToArray();

        private static void Expect(string what, string got, string want) {
            AutoTest.Log($"stations {what}: {(got == want ? "ok" : $"FAILED, got '{got}', want '{want}'")}");
            if (got != want) { AutoTest.Fail($"stations {what}: got '{got}', want '{want}'"); }
        }

        // On the arena's floor, turned to the player. Nothing holds them up there, and that is not what is tested.
        internal static GameObject Put(string prefab, Vector3 offset, float turn = 180f) {
            GameObject piece = Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), new Vector3(Arena.Floor.x + offset.x, Arena.Height, Arena.Floor.z + offset.z), Quaternion.Euler(0f, turn, 0f));
            WearNTear wear = piece.GetComponent<WearNTear>();
            wear.m_noSupportWear = wear.m_noRoofWear = false;
            if (piece.TryGetComponent(out CraftingStation station)) { station.m_craftRequireRoof = station.m_craftRequireFire = false; }
            return piece;
        }

        private static void Remove(IEnumerable<GameObject> built) {
            foreach (GameObject piece in built.Where(piece => piece != null)) { ZNetScene.instance.Destroy(piece); }
        }

        private static IEnumerator Picture(string name, Vector3 from, Vector3 at, float wait = 0.6f) {
            GameCamera camera = GameCamera.instance;
            camera.enabled = false;
            Hud.instance.m_rootObject.SetActive(false);
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return new WaitForSeconds(wait);
            AutoTest.Shot(name);
            yield return new WaitForSeconds(0.4f);
            Hud.instance.m_rootObject.SetActive(true);
            camera.enabled = true;
        }

        private static IEnumerator Begin() {
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            Raven.m_tutorialsEnabled = false;
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.45");
            // The start temple lets nothing be built near it, and from high up the game snows on what stands there.
            ZoneSystem.instance.GetLocationIcon("StartTemple", out Vector3 temple);
            Vector3 at = temple + new Vector3(70f, 0f, 0f);
            at.y = Mathf.Max(ZoneSystem.instance.GetGroundHeight(at), 30f) + 28f;
            AutoTest.Log($"stations on a platform at {at}");
            yield return Arena.Enter(at);
        }

        internal static IEnumerator Looks() {
            yield return Begin();
            Vector3 floor = new Vector3(Arena.Floor.x, Arena.Height, Arena.Floor.z);
            Arena.Place(Me, new Vector3(0f, 0f, -14f), Vector3.forward);

            // Ours in front, the game's behind them.
            string[] vanilla = { "forge", "forge_ext1", "forge_ext3", "forge_ext5", "blackforge", "blackforge_ext1", "blackforge_ext3_metalcutter" };
            List<GameObject> built = pieces.Select((piece, i) => Put(piece, new Vector3((i - 3f) * 3.2f, 0f, 0f))).ToList();
            List<GameObject> theirs = vanilla.Select((piece, i) => Put(piece, new Vector3((i - 3f) * 3.2f, 0f, 4.5f))).ToList();
            yield return new WaitForSeconds(2f);
            foreach (GameObject piece in built) {
                MeshRenderer[] shown = piece.GetComponentsInChildren<MeshRenderer>().Where(drawn => drawn.enabled).ToArray();
                Bounds solid = piece.transform.Find("Collider").GetComponents<BoxCollider>().Select(box => box.bounds).Aggregate((all, box) => { all.Encapsulate(box); return all; });
                Renderer look = piece.GetComponent<WearNTear>().m_new.transform.GetChild(0).GetComponent<Renderer>();
                AutoTest.Log($"stations {piece.name}: drawn {look.bounds.size} at {look.bounds.center - piece.transform.position}, solid {solid.size} at {solid.center - piece.transform.position}, {shown.Length} meshes, " +
                    $"rotation {look.transform.localEulerAngles}, icon {piece.GetComponent<Piece>().m_icon?.name}");
            }
            yield return Picture("lineup", floor + new Vector3(0f, 6f, -13f), floor + new Vector3(0f, 0.8f, 1.5f));
            Remove(theirs);
            yield return new WaitForSeconds(0.5f);
            IEnumerator Each(string look, float back = 2.6f) {
                for (int i = 0; i < built.Count; i++) {
                    Vector3 at = built[i].transform.position + Vector3.up * (i == 0 ? 0.95f : 0.65f);
                    yield return Picture($"{pieces[i].Substring(4).ToLowerInvariant()}_{look}", at + new Vector3(-0.55f, 0.45f, -1f).normalized * (i == 0 ? back * 1.35f : back), at);
                }
                // The light by which the moulds are worked hangs over the jar.
                Vector3 jar = built[6].GetComponentInChildren<Light>(true).transform.position + Vector3.down * 0.2f;
                yield return Picture("jar_" + look, jar + new Vector3(-0.3f, 0.4f, -0.8f), jar);
                Vector3 coals = built[0].transform.position + Vector3.up * 0.75f;
                yield return Picture("hearth_" + look, coals + new Vector3(-0.9f, 1.1f, -1.5f), coals);
            }
            yield return Each("idle");

            // As the game does while a player works at a forge.
            CraftingStation forge = built[0].GetComponent<CraftingStation>();
            foreach (GameObject piece in built.Skip(1)) { piece.GetComponent<StationExtension>().m_maxStationDistance = 40f; }
            bool working = true;
            IEnumerator Work() { while (working && forge != null) { forge.PokeInUse(); yield return new WaitForSeconds(0.2f); } }
            Me.StartCoroutine(Work());
            yield return new WaitForSeconds(3f);
            Expect("effects while used", string.Join(" ", built.Skip(1).Select(piece => piece.transform.Find("Effects") is Transform effects && effects != null ? effects.gameObject.activeSelf.ToString() : "none")), "True none True True True True");
            yield return Each("used");
            SkinnedMeshRenderer bag = built[3].GetComponentInChildren<SkinnedMeshRenderer>();
            List<float> breaths = new List<float>();
            for (int i = 0; i < 12; i++) { breaths.Add(bag.GetBlendShapeWeight(0)); yield return new WaitForSeconds(0.2f); }
            Expect("the bellows breathe", $"{breaths.Max() > 90f} {breaths.Min() < 10f}", "True True");
            AutoTest.RunCommand("tod 0");
            yield return new WaitForSeconds(3f);
            yield return Picture("lineup_night_used", floor + new Vector3(0f, 4.5f, -11f), floor + new Vector3(0f, 0.8f, 0f));
            yield return Each("night");
            working = false;
            yield return new WaitForSeconds(4f);
            Expect("effects after", string.Join(" ", built.Skip(1).Select(piece => piece.transform.Find("Effects") is Transform effects && effects != null ? effects.gameObject.activeSelf.ToString() : "none")), "False none False False False False");
            Expect("the bellows rest", bag.GetBlendShapeWeight(0).ToString("0"), "0");
            yield return Picture("lineup_night_idle", floor + new Vector3(0f, 4.5f, -11f), floor + new Vector3(0f, 0.8f, 0f));
            AutoTest.RunCommand("tod 0.45");
            yield return new WaitForSeconds(3f);

            foreach ((string look, float health) in new[] { ("worn", 0.6f), ("broken", 0.15f) }) {
                foreach (GameObject piece in built) {
                    WearNTear wear = piece.GetComponent<WearNTear>();
                    piece.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_health, wear.m_health * health);
                    wear.m_healthPercentage = health;
                    wear.SetHealthVisual(health, triggerEffects: false);
                }
                Expect(look + " models", string.Join(" ", built.Select(piece => piece.GetComponent<WearNTear>()).Select(wear => $"{(wear.m_new.activeSelf ? "n" : "")}{(wear.m_worn.activeSelf ? "w" : "")}{(wear.m_broken.activeSelf ? "b" : "")}")),
                    string.Join(" ", built.Select(_ => look.Substring(0, 1))));
                yield return Each(look);
            }
            foreach (GameObject piece in built) { piece.GetComponent<WearNTear>().Destroy(); }
            yield return new WaitForSeconds(0.25f);
            yield return Picture("lineup_falling", floor + new Vector3(0f, 4.5f, -9f), floor + new Vector3(0f, 0.5f, 0f), 0f);
            yield return new WaitForSeconds(1.5f);
            Expect("destroyed", built.Count(piece => piece != null).ToString(), "0");
            foreach (ItemDrop drop in Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None)) { ZNetScene.instance.Destroy(drop.gameObject); }
            yield return Icons();
            Arena.Leave();
        }

        // Each as large as the build menu's, beside the game's own.
        private static IEnumerator Icons() {
            GameObject canvas = new GameObject("icons", typeof(Canvas));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 100;
            string[] shown = pieces.Concat(new[] { "forge", "forge_ext1", "forge_ext3", "forge_ext5", "blackforge", "blackforge_ext1", "blackforge_ext3_metalcutter" }).ToArray();
            for (int i = 0; i < shown.Length; i++) {
                UnityEngine.UI.Image back = new GameObject("back", typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
                back.color = new Color(0.16f, 0.13f, 0.11f);
                UnityEngine.UI.Image icon = new GameObject("icon", typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
                icon.sprite = ZNetScene.instance.GetPrefab(shown[i]).GetComponent<Piece>().m_icon;
                foreach (UnityEngine.UI.Image image in new[] { back, icon }) {
                    image.transform.SetParent(canvas.transform, false);
                    image.rectTransform.sizeDelta = Vector2.one * (image == back ? 140f : 128f);
                    image.rectTransform.anchoredPosition = new Vector2((i % 7 - 3) * 150f, i < 7 ? 80f : -80f);
                }
            }
            yield return new WaitForSeconds(0.3f);
            AutoTest.Shot("piece_icons");
            yield return new WaitForSeconds(0.4f);
            Object.Destroy(canvas);
        }

        // With the hammer, as a player builds: near what, at what cost, and how close together.
        internal static IEnumerator Building() {
            yield return Begin();
            Arena.Place(Me, new Vector3(0f, 0f, -3f), Vector3.forward);
            Piece Kind(string prefab) => ZNetScene.instance.GetPrefab(prefab).GetComponent<Piece>();
            string Cost(Piece piece) => string.Join(" ", piece.m_resources.Select(need => $"{need.m_resItem.name}:{need.m_amount}"));
            string[] costs = {
                "Stone:6 Wood:10 Bronze:4", "ElderBark:10 Iron:8 Guck:4", "FineWood:10 Obsidian:8 Silver:5 WolfPelt:2", "FineWood:10 BlackMetal:6 LoxPelt:4 Tar:4",
                "BlackMarble:10 Copper:6 Eitr:5 Bronze:2", "Grausten:10 FlametalNew:5 Blackwood:5 CharredBone:4", "Frostwood:10 Gold:5 Ice:5 FrozenFuel:4",
            };
            PieceTable hammer = ObjectDB.instance.GetItemPrefab("Hammer").GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces;
            for (int i = 0; i < pieces.Length; i++) {
                Piece kind = Kind(pieces[i]);
                Expect(pieces[i], $"{Cost(kind)} at {kind.m_craftingStation?.name}, in the hammer {hammer.m_pieces.Count(piece => piece.name == pieces[i])}", $"{costs[i]} at {(i == 0 ? "forge" : WeaponForge.PrefabName)}, in the hammer 1");
                AutoTest.Log($"stations {pieces[i]} is \"{Localization.instance.Localize(kind.m_name)}\": {Localization.instance.Localize(kind.m_description)}");
            }

            void Give(Piece piece) {
                foreach (Piece.Requirement need in piece.m_resources) { Bag.AddItem(need.m_resItem.gameObject, need.m_amount); }
            }
            Bag.AddItem("Hammer", 1, 1, 0, 0L, "", false);
            foreach (string piece in pieces.Concat(new[] { "forge" })) {
                Give(Kind(piece));
                foreach (Piece.Requirement need in Kind(piece).m_resources) { Me.m_knownMaterial.Add(need.m_resItem.m_itemData.m_shared.m_name); }
            }
            Me.m_knownStations["$piece_forge"] = 1;
            Me.m_knownStations[Kind(WeaponForge.PrefabName).m_name] = 1;
            Me.UpdateKnownRecipesList();
            Me.EquipItem(Bag.GetAllItems().First(item => item.m_dropPrefab.name == "Hammer"));
            yield return new WaitForSeconds(1.5f);

            // Looking at the place keeps the ghost there.
            IEnumerator Aim(string prefab, Vector3 offset) {
                Me.SetSelectedPiece(Kind(prefab));
                Vector3 at = new Vector3(Arena.Floor.x + offset.x, Arena.Height, Arena.Floor.z + offset.z);
                for (int i = 0; i < 60; i++) {
                    Vector3 look = at - GameCamera.instance.transform.position;
                    Me.m_lookYaw = Quaternion.LookRotation(new Vector3(look.x, 0f, look.z));
                    Me.m_lookPitch = Quaternion.LookRotation(look).eulerAngles.x;
                    if (Me.m_lookPitch > 180f) { Me.m_lookPitch -= 360f; }
                    Me.SetLookDir(look.normalized);
                    yield return null;
                }
                yield return new WaitForSeconds(0.3f);
                Vector3 miss = Me.m_placementGhost.transform.position - at;
                Me.PieceRayTest(out Vector3 hit, out _, out _, out _, out _, false);
                AutoTest.Log($"stations ghost of {prefab} is {miss} off, and {Me.m_placementGhost.transform.position - hit} from where the player looks");
            }
            string Status() => $"{Me.GetPlacementStatus()} {Me.HaveRequirements(Me.GetSelectedPiece(), Player.RequirementMode.CanBuild)}";
            bool Build() {
                Piece piece = Me.GetSelectedPiece();
                if (Me.TryPlacePiece(piece) == false) { return false; }
                Me.ConsumeResources(piece.m_resources, 0);
                return true;
            }

            yield return Aim(WeaponForge.PrefabName, Vector3.zero);
            Expect("selected", Me.GetSelectedPiece()?.name, WeaponForge.PrefabName);
            Expect("no forge of the game's near", Status(), "Valid False");
            GameObject old = Put("forge", new Vector3(8f, 0f, 2f));
            yield return new WaitForSeconds(1f);
            Expect("with one near", Status(), "Valid True");
            yield return new WaitForSeconds(0.3f);
            AutoTest.Shot("ghost_forge");
            yield return new WaitForSeconds(0.4f);
            yield return Aim(ForgeAddon.All[0].PrefabName, new Vector3(0f, 0f, 0f));
            Expect("an add-on without its forge", Status(), "ExtensionMissingStation False");
            yield return Aim(WeaponForge.PrefabName, Vector3.zero);
            Expect("forge built", Build().ToString(), "True");
            yield return new WaitForSeconds(1f);
            CraftingStation forge = CraftingStation.m_allStations.FirstOrDefault(station => station.m_name == Kind(WeaponForge.PrefabName).m_name && Mathf.Abs(station.transform.position.y - Arena.Height) < 1f);
            if (forge == null) { AutoTest.Fail("stations: no forge was built"); yield break; }
            Remove(new[] { old });
            AutoTest.Log($"stations forge under its own rack: roof {Roofed(forge)}");
            Expect("its own rack is no roof", Roofed(forge).ToString(), "False");

            Vector3[] places = { new Vector3(-2.8f, 0f, -0.4f), new Vector3(2.8f, 0f, -0.4f), new Vector3(-3.2f, 0f, 2.3f), new Vector3(3.2f, 0f, 2.3f), new Vector3(-1.1f, 0f, 3.2f), new Vector3(1.3f, 0f, 3.4f) };
            for (int i = 0; i < ForgeAddon.All.Length; i++) {
                ForgeAddon addon = ForgeAddon.All[i];
                Vector3 place = forge.transform.position - Arena.Floor + places[i];
                Arena.Place(Me, new Vector3(place.x * 1.6f, 0f, place.z < 1f ? place.z - 3f : place.z + 3f), Vector3.forward);
                if (i == 1) {
                    Arena.Place(Me, places[0] + forge.transform.position - Arena.Floor + new Vector3(0f, 0f, 4f), Vector3.back);
                    yield return Aim(addon.PrefabName, places[0] + forge.transform.position - Arena.Floor + Vector3.forward);
                    Expect("too close to another", Me.GetPlacementStatus().ToString(), "MoreSpace");
                    Arena.Place(Me, new Vector3(place.x * 1.6f, 0f, place.z - 3f), Vector3.forward);
                }
                yield return Aim(addon.PrefabName, place);
                string before = Cost(Kind(addon.PrefabName));
                Expect($"{addon.PrefabName} can be built", Status(), "Valid True");
                if (i == 3) { AutoTest.Shot("ghost_etcher"); yield return new WaitForSeconds(0.4f); }
                Expect($"{addon.PrefabName} built", $"{Build()} {Kind(addon.PrefabName).m_resources.Sum(need => Bag.CountItems(need.m_resItem.m_itemData.m_shared.m_name))}", "True " + new[] { 0, 10, 0, 6, 0, 0 }[i]);
                yield return new WaitForSeconds(0.5f);
                Expect($"level with {i + 1}", ForgeAddon.LevelOf(forge).ToString(), (i + 2).ToString());
            }
            AutoTest.Log("stations left over: " + string.Join(" ", Bag.GetAllItems().Select(item => $"{item.m_dropPrefab.name}:{item.m_stack}")));
            Arena.Place(Me, forge.transform.position - Arena.Floor + new Vector3(0f, 0f, -1.3f), Vector3.forward);
            yield return new WaitForSeconds(2.2f);
            Expect("the game's own count", $"{forge.GetLevel()} \"{Localization.instance.Localize(forge.GetHoverText()).Split('\n')[0]}\"", "7 \"Weapon Forge\"");
            Me.UnequipAllItems();
            Arena.Place(Me, new Vector3(0f, 0f, -14f), Vector3.forward);
            yield return Picture("built", forge.transform.position + new Vector3(-4f, 4f, -7f), forge.transform.position + new Vector3(0f, 0.7f, 1f));
            yield return Roof(forge);
            Arena.Leave();
        }

        private static bool Roofed(CraftingStation forge) {
            Cover.GetCoverForPoint(forge.m_roofCheckPoint.position, out _, out bool roofed);
            return roofed;
        }

        private static IEnumerator Roof(CraftingStation forge) {
            List<GameObject> roof = new List<GameObject>();
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) { roof.Add(Object.Instantiate(ZNetScene.instance.GetPrefab("stone_floor_2x2"), forge.transform.position + new Vector3(x * 2f, 3.5f, z * 2f), Quaternion.identity)); }
            for (int x = -2; x <= 2; x++) for (int z = -1; z <= 1; z++) { foreach (int side in new[] { -5, 5 }) {
                roof.Add(Object.Instantiate(ZNetScene.instance.GetPrefab("woodwall"), forge.transform.position + new Vector3(x * 2f, (z + 1) * 1f + 0.5f, side), Quaternion.identity));
                roof.Add(Object.Instantiate(ZNetScene.instance.GetPrefab("woodwall"), forge.transform.position + new Vector3(side, (z + 1) * 1f + 0.5f, x * 2f), Quaternion.Euler(0f, 90f, 0f)));
            } }
            foreach (GameObject piece in roof) { piece.GetComponent<WearNTear>().m_noSupportWear = false; }
            yield return new WaitForSeconds(1f);
            Cover.GetCoverForPoint(forge.m_roofCheckPoint.position, out float cover, out bool roofed);
            Expect("in a house", $"{roofed} {cover >= 0.7f}", "True True");
            AutoTest.Log($"stations in a house the forge is {cover:0.00} covered");
            Remove(roof);
        }

        // What each level lets a player forge, whichever add-ons give it.
        internal static IEnumerator Levels() {
            yield return Begin();
            CraftingStation forge = Put(WeaponForge.PrefabName, new Vector3(0f, 0f, -6.2f)).GetComponent<CraftingStation>();
            yield return new WaitForSeconds(0.5f);
            Dictionary<PartMaterial, int> levels = new Dictionary<PartMaterial, int>();
            foreach ((int level, string materials) in new[] {
                (1, "Bronze Wood Corewood Finewood Bone DeerHide BearHide TrollHide"), (2, "Iron AncientBark"), (3, "Silver RedJute SerpentScale"), (4, "BlackMetal TarredWood Linen"),
                (5, "Mistlands YggdrasilWood BlueJute"), (6, "Flametal Embersteel Ashwood MorgenSinew"), (7, "Gold Timberwood MooseSinew") }) {
                foreach (string material in materials.Split(' ')) { levels[(PartMaterial)System.Enum.Parse(typeof(PartMaterial), material)] = level; }
            }
            Expect("materials without a level", string.Join(" ", WeaponCatalog.Materials.Where(material => levels.TryGetValue(material, out int level) == false || ForgeWork.LevelFor(material) != level)), "");

            List<GameObject> addons = new List<GameObject>();
            for (int level = 1; level <= 7; level++) {
                if (level > 1) {
                    addons.Add(Put(ForgeAddon.All[level - 2].PrefabName, Quaternion.Euler(0f, (level - 4.5f) * 33f, 0f) * Vector3.forward * 3.8f + new Vector3(0f, 0f, -6.2f)));
                    yield return new WaitForSeconds(0.2f);
                }
                string wrong = "";
                foreach (PartMaterial material in Families.Metals) {
                    string problem = ForgeWork.New(WeaponBuild.Default(WeaponType.Sword, material)).Problem(Me, forge);
                    int need = Mathf.Max(levels[material], WeaponBuild.Parts.Max(part => WeaponBuild.Default(WeaponType.Sword, material)[part].Materials.Max(one => levels[one])));
                    string want = level >= need ? "$msg_missingrequirement" : $"Needs the forge at level {need}. Build a {Localization.instance.Localize(ForgeAddon.All[level - 1].NameToken)} near it.";
                    if (problem != want) { wrong += $"{material}: {problem} "; }
                }
                Expect($"swords at level {level}", wrong, "");
            }

            // A second of the same kind adds nothing, and the level goes by how many kinds there are.
            GameObject twin = Put(ForgeAddon.All[0].PrefabName, new Vector3(3.5f, 0f, -8f));
            yield return new WaitForSeconds(0.2f);
            Expect("with a second trough", ForgeAddon.LevelOf(forge).ToString(), "7");
            Remove(new[] { twin, addons[2] });
            yield return new WaitForSeconds(0.2f);
            Expect("without the bellows", $"{ForgeAddon.LevelOf(forge)} {ForgeWork.New(WeaponBuild.Default(WeaponType.Sword, PartMaterial.Gold)).Problem(Me, forge)}", "6 Needs the forge at level 7. Build a Lox Bellows near it.");
            GameObject far = Put(ForgeAddon.All[2].PrefabName, new Vector3(0f, 0f, 0f));
            yield return new WaitForSeconds(0.2f);
            Expect("with bellows out of reach", ForgeAddon.LevelOf(forge).ToString(), "6");
            Remove(new[] { far });

            // Changing one part asks only for what the new part is made of, and repairs need no level.
            WeaponBuild gold = WeaponBuild.Default(WeaponType.Sword, PartMaterial.Gold);
            ItemDrop.ItemData sword = CoreSteps.Give(gold, 1);
            string Short(ForgeWork work) => work.Problem(Me, forge) == "$msg_missingrequirement" ? "allowed" : work.Problem(Me, forge);
            Expect("a bronze guard on a gold sword", Short(ForgeWork.Change(sword, gold, gold.With(1, new PartChoice(1, PartMaterial.Bronze)))), "allowed");
            Expect("a gold sword's next quality", Short(ForgeWork.Upgrade(sword, gold)), "Needs the forge at level 7. Build a Lox Bellows near it.");
            Remove(addons.Where(addon => addon != null));
            yield return new WaitForSeconds(0.2f);

            // The sword can be repaired at the bare forge, and nowhere else.
            sword.m_durability = 10f;
            GameObject theirs = Put("forge", new Vector3(4f, 0f, -6f));
            yield return new WaitForSeconds(0.5f);
            Me.SetCraftingStation(theirs.GetComponent<CraftingStation>());
            bool there = InventoryGui.instance.CanRepair(sword);
            Me.SetCraftingStation(forge);
            bool here = InventoryGui.instance.CanRepair(sword);
            Me.SetCraftingStation(null);
            Expect("repaired at the game's forge, at the bare weapon forge", $"{there} {here}", "False True");
            Remove(new[] { theirs, forge.gameObject });
            Bag.RemoveAll();

            // Pictures of the window come from the forge itself, which shows what it cannot work yet.
            yield return Locked();
            Arena.Leave();
        }

        // The material list of a forge without add-ons, for a player who carries enough of every metal.
        private static IEnumerator Locked() {
            CraftingStation forge = Put(WeaponForge.PrefabName, new Vector3(0f, 0f, -6.5f)).GetComponent<CraftingStation>();
            foreach (string item in Families.Metals.SelectMany(metal => WeaponSettings.Costs(WeaponBuild.Default(WeaponType.Sword, metal), 0)).SelectMany(cost => cost.Keys)) {
                Bag.AddItem(ObjectDB.instance.GetItemPrefab(item), 30);
                Me.m_knownMaterial.Add(ObjectDB.instance.GetItemPrefab(item).GetComponent<ItemDrop>().m_itemData.m_shared.m_name);
            }
            yield return new WaitForSeconds(0.5f);
            forge.Interact(Me, false, false);
            yield return new WaitForSeconds(1.5f);
            ForgeWindow window = Object.FindFirstObjectByType<ForgeWindow>(FindObjectsInactive.Include);
            if (window == null || window.gameObject.activeSelf == false) { AutoTest.Fail("stations: the window did not open"); yield break; }
            window.transform.Find("Panel/Part0/Open").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_locked");
            yield return new WaitForSeconds(0.4f);
            window.transform.Find("Panel/Picker/Back").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            window.transform.Find("Panel/Close").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Remove(new[] { forge.gameObject });
        }
    }
}
