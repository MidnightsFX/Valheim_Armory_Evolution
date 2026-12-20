using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Forging, changing, upgrading and repairing weapons: exact costs and refunds, every reason it is refused, and the
    // window itself, driven through its own buttons.
    internal static class ForgeSteps {
        private static Player Me => Player.m_localPlayer;
        private static Inventory Bag => Me.GetInventory();
        private static CraftingStation forge;

        private static void Expect(string what, string got, string want) {
            AutoTest.Log($"forge {what}: {(got == want ? "ok" : $"FAILED, got '{got}', want '{want}'")}");
            if (got != want) { AutoTest.Fail($"forge {what}: got '{got}', want '{want}'"); }
        }

        private static string Held() => string.Join(" ", Bag.GetAllItems().Where(i => WeaponItems.TryGetBuild(i, out _) == false)
            .GroupBy(i => i.m_dropPrefab.name).OrderBy(g => g.Key, System.StringComparer.Ordinal).Select(g => $"{g.Key}:{g.Sum(i => i.m_stack)}"));

        private static string Priced(ForgeWork work) => string.Join(" ", work.Price.Select(r => $"{r.m_resItem.name}:{r.m_amount}").Concat(work.Returned.Select(r => $"{r.Key.name}:-{r.Value}"))
            .OrderBy(t => t, System.StringComparer.Ordinal));

        private static void Give(params (string item, int amount)[] items) {
            foreach ((string item, int amount) in items) {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(item);
                int stack = prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize;
                for (int left = amount; left > 0; left -= stack) { Bag.AddItem(prefab, Mathf.Min(left, stack)); }
            }
        }

        // What nothing holds up would fall down during the longer steps.
        private static CraftingStation Place(string prefab, Vector3 offset) => PlaceAt(prefab, Me.transform.position + offset).GetComponent<CraftingStation>();

        private static GameObject PlaceAt(string prefab, Vector3 at) {
            GameObject piece = Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), at, Quaternion.identity);
            if (piece.GetComponent<WearNTear>() is WearNTear wear && wear != null) { wear.m_noSupportWear = false; }
            return piece;
        }

        // The test world keeps what earlier runs built.
        private static void ClearBuilt() {
            foreach (Piece old in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None).Where(p => Vector3.Distance(p.transform.position, Me.transform.position) < 40f)) {
                old.GetComponent<ZNetView>()?.ClaimOwnership();
                ZNetScene.instance.Destroy(old.gameObject);
            }
        }

        // Every add-on, on the far side of the forge.
        private static IEnumerator Extend() {
            for (int i = 0; i < ForgeAddon.All.Length; i++) {
                PlaceAt(ForgeAddon.All[i].PrefabName, forge.transform.position + Quaternion.Euler(0f, (i - 2.5f) * 33f, 0f) * Me.transform.forward * 3.8f);
            }
            yield return new WaitForSeconds(0.5f);
        }

        // Shields: making, upgrading, and the window's one place for them, with a tab for each shape that keeps its own choice.
        internal static IEnumerator Shields() {
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            Me.UnequipAllItems();
            Bag.RemoveAll();
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            ClearBuilt();
            yield return new WaitForSeconds(0.5f);
            Vector3 ahead = Me.transform.forward * 1.5f;
            forge = Place(WeaponForge.PrefabName, ahead);
            forge.m_craftRequireRoof = forge.m_craftRequireFire = false;
            yield return Extend();

            foreach ((WeaponType shape, string made, string price, string upgrade) in new[] {
                (WeaponType.Buckler, "$vae_material_iron $vae_bucklerface_plain", "ElderBark:4 Iron:10", "ElderBark:1 Iron:5"),
                (WeaponType.RoundShield, "$vae_material_iron $vae_roundshieldface_banded", "FineWood:10 Iron:8", "FineWood:10 Iron:4"),
                (WeaponType.KiteShield, "$vae_material_iron $vae_kiteshieldface_banded", "FineWood:15 Iron:10", "FineWood:10 Iron:5"),
                (WeaponType.TowerShield, "$vae_material_iron $vae_towershieldface_bound", "FineWood:15 Iron:10", "FineWood:10 Iron:5") }) {
                WeaponBuild iron = WeaponBuild.Default(shape, PartMaterial.Iron);
                ForgeWork make = ForgeWork.New(iron);
                Expect($"price of a plain iron {shape}", Priced(make), price);
                Give(make.Price.Select(r => (r.m_resItem.name, r.m_amount)).ToArray());
                ItemDrop.ItemData shield = make.Do(Me, forge);
                Expect($"iron {shape} made", $"{shield?.m_shared.m_name} {shield?.m_quality} {shield?.m_shared.m_itemType} held '{Held()}'", $"{made} 1 Shield held ''");
                Expect($"price of an iron {shape} at quality 2", Priced(ForgeWork.Upgrade(shield, iron)), upgrade);
            }
            CoreSteps.Give(CoreSteps.Mixed, 2);

            Vector3 apart = forge.transform.position - Me.transform.position;
            forge.transform.position = Me.transform.position + apart.normalized * Mathf.Min(apart.magnitude - 0.2f, 1.3f);
            forge.Interact(Me, false, false);
            yield return new WaitForSeconds(1.5f);
            ForgeWindow window = Object.FindFirstObjectByType<ForgeWindow>(FindObjectsInactive.Include);
            if (window == null || window.gameObject.activeSelf == false) { AutoTest.Fail("the window did not open"); yield break; }
            ItemSlot[] Tabs() => window.transform.Find("Panel/Shapes").GetComponentsInChildren<ItemSlot>().Where(s => s.isActiveAndEnabled).ToArray();
            string Side() => $"{Tabs().Length} tabs, {Labels(window)}, {Shown(window, "WeaponName")}, {Shown(window, "TypeTitle")}, " +
                $"gem {window.transform.Find("Panel/Gem").gameObject.activeSelf}, {Slots(window, "Weapons").Length} rows";
            Slots(window, "Types")[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            // The window keeps each type's choice while the game runs, so the swords side shows whatever was chosen on it last.
            string swords = Side();
            Expect("type column", $"{Slots(window, "Types").Length} slots, {swords.Split(',')[0]}", "13 slots, 0 tabs");

            Slots(window, "Types")[10].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_shields");
            yield return new WaitForSeconds(0.2f);
            Expect("tab names", string.Join(" ", Tabs().Select(tab => tab.GetComponentInChildren<TMP_Text>().text)), "Buckler Round Kite Tower");
            Expect("shields open on round shields", Side(), "4 tabs, Face Boss Rim Emblem, Bronze Banded Round Shield, Shields, gem False, 2 rows");
            foreach ((int tab, string name) in new[] { (0, "Bronze Plain Buckler"), (3, "Bronze Bound Tower Shield"), (2, "Bronze Banded Kite Shield") }) {
                Tabs()[tab].Button.onClick.Invoke();
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot("window_" + name.Split(' ')[2].ToLowerInvariant());
                yield return new WaitForSeconds(0.2f);
                Expect(name, Side(), $"4 tabs, Face Boss Rim Emblem, {name}, Shields, gem False, 2 rows");
            }
            Step(window, "Part0", 1);
            for (int i = 0; i < 3; i++) { Step(window, "Part2", 1); }
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_kite_changed");
            yield return new WaitForSeconds(0.2f);
            AutoTest.Log("forge kite stats: " + Shown(window, "StatNames").Replace("\n", " | ") + " = " + Shown(window, "StatValues").Replace("\n", " | "));
            string kite = $"{Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "Part2/Style")}";
            Expect("kite as chosen", kite, "Bronze Plated Kite Shield, Plated Kite Shield, Bones");
            Tabs()[1].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("round kept", Shown(window, "WeaponName"), "Bronze Banded Round Shield");
            Slots(window, "Types")[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("back on swords", Side(), swords);
            Slots(window, "Types")[10].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("shields open on the last tab", $"{Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "Part2/Style")}", "Bronze Banded Round Shield, Banded Round Shield, Band");
            Tabs()[2].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("kite kept", $"{Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "Part2/Style")}", kite);

            // A buckler's face comes in metals, woods and serpent scale and its rim in metals and bone, each kind a group of the list. Its chained
            // rim comes in metal only and its rim of bones in bone only, so stepping to one changes the material too.
            Tabs()[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("buckler lists", string.Join(", ", Enumerable.Range(0, 4).Select(part => Kinds(window, $"Part{part}"))), "Metals 8 Non-metals 9, Metals 8, Metals 8 Non-metals 1, Metals 8");
            Press(window, "Part0/Open");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_buckler_face_list");
            yield return new WaitForSeconds(0.2f);
            Press(window, "Picker/Back");
            // A material the character has yet to find shows only as a question mark, and cannot be taken.
            Me.m_knownMaterial.Add(ObjectDB.instance.GetItemPrefab("BoneFragments").GetComponent<ItemDrop>().m_itemData.m_shared.m_name);
            Take(window, "Part0", "Fine Wood");
            Take(window, "Part2", "Bone");
            yield return new WaitForSeconds(0.3f);
            Expect("wooden face and bone rim", $"{Shown(window, "WeaponName")}, {Shown(window, "Part2/Label")} {Material(window, "Part2")}", "Fine Wood Plain Buckler, Rim Bone");
            for (int i = 0; i < 3; i++) { Step(window, "Part2", 1); }
            yield return new WaitForSeconds(0.3f);
            Expect("chained rim left bone", $"{Shown(window, "Part2/Style")}, {Kinds(window, "Part2")}", "Chained, Metals 8");
            Step(window, "Part2", 1);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_buckler_wood");
            yield return new WaitForSeconds(0.2f);
            Expect("rim of bones took bone", $"{Shown(window, "Part2/Style")}, {Kinds(window, "Part2")}, {Material(window, "Part2")}", "Bones, Non-metals 1, Bone");
            AutoTest.Log("forge wooden buckler stats: " + Shown(window, "StatNames").Replace("\n", " | ") + " = " + Shown(window, "StatValues").Replace("\n", " | "));
            Tabs()[2].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);

            // Paint takes the gem's place, and repainting a shield costs nothing.
            Expect("paint row on shields", $"{window.transform.Find("Panel/Paint").gameObject.activeSelf} {Shown(window, "Paint/Style")}", "True Unpainted");
            Take(window, "Paint", 3);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_paint");
            yield return new WaitForSeconds(0.2f);
            Expect("paint chosen", Shown(window, "Paint/Style"), "Red and Black Quarters");
            ItemSlot[] Price() => window.transform.Find("Panel/Price").GetComponentsInChildren<ItemSlot>().Where(s => s.isActiveAndEnabled).ToArray();
            Slots(window, "Weapons").Last().Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Take(window, "Paint", 5);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_repaint");
            yield return new WaitForSeconds(0.2f);
            int held = Bag.GetAllItems().Sum(item => item.m_stack);
            Expect("repaint price", $"{Price().Length} slots, '{Shown(window, "Problem")}'", "0 slots, ''");
            Press(window, "Work");
            yield return new WaitForSeconds(0.3f);
            ItemDrop.ItemData repainted = Bag.GetAllItems().FirstOrDefault(item => WeaponItems.TryGetBuild(item, out WeaponBuild b) && b.Type == WeaponType.KiteShield);
            Expect("repainted", repainted != null && WeaponItems.TryGetBuild(repainted, out WeaponBuild after) ? $"paint {after.Paint}, {Bag.GetAllItems().Sum(item => item.m_stack) - held} items more" : "no kite shield", "paint 5, 0 items more");
            Slots(window, "Types")[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("no paint row on swords", window.transform.Find("Panel/Paint").gameObject.activeSelf.ToString(), "False");
            Press(window, "Close");
            Me.UnequipAllItems();
            Bag.RemoveAll();
        }

        // Bows: one place in the window for the three sizes, a tab for each that keeps its own choice, and the gem row.
        internal static IEnumerator Bows() {
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            Me.UnequipAllItems();
            Bag.RemoveAll();
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            ClearBuilt();
            yield return new WaitForSeconds(0.5f);
            Vector3 ahead = Me.transform.forward * 1.5f;
            forge = Place(WeaponForge.PrefabName, ahead);
            forge.m_craftRequireRoof = forge.m_craftRequireFire = false;
            yield return Extend();

            // A plain longbow costs the game's Huntsman bow without its upgrade item, a shortbow about two thirds of it and a
            // greatbow one and a half times.
            ItemDrop.ItemData longbow = null;
            foreach ((WeaponType size, string price, string upgrade) in new[] {
                (WeaponType.Shortbow, "Feathers:7 FineWood:7 Iron:12 TrollHide:3", "Feathers:3 FineWood:3 Iron:5 TrollHide:1"),
                (WeaponType.Longbow, "Feathers:10 FineWood:10 Iron:17 TrollHide:5", "Feathers:5 FineWood:5 Iron:8 TrollHide:2"),
                (WeaponType.Greatbow, "Feathers:15 FineWood:15 Iron:25 TrollHide:7", "Feathers:8 FineWood:8 Iron:12 TrollHide:3") }) {
                WeaponBuild iron = WeaponBuild.Default(size, PartMaterial.Iron);
                ForgeWork make = ForgeWork.New(iron);
                Expect($"price of a plain iron {size}", Priced(make), price);
                Give(make.Price.Select(r => (r.m_resItem.name, r.m_amount)).ToArray());
                ItemDrop.ItemData bow = make.Do(Me, forge);
                Expect($"iron {size} made", $"{bow?.m_shared.m_itemType} {bow?.m_quality} held '{Held()}'", "Bow 1 held ''");
                Expect($"price of an iron {size} at quality 2", Priced(ForgeWork.Upgrade(bow, iron)), upgrade);
                if (size == WeaponType.Longbow) { longbow = bow; }
            }

            // New limbs in hand: half of the old limbs and tips comes back, and the new ones still bend with the draw.
            WeaponBuild plain = WeaponBuild.Default(WeaponType.Longbow, PartMaterial.Iron);
            WeaponBuild next = plain.With(0, new PartChoice(3, PartMaterial.Bronze)).With(2, new PartChoice(1, PartMaterial.Iron)).With(Gem.Amber);
            ForgeWork change = ForgeWork.Change(longbow, plain, next);
            Expect("price of bronze limbs, other tips and an amber for the longbow", Priced(change), "Amber:1 Feathers:-5 FineWood:5 Iron:-2 RoundLog:10");
            Pay(Priced(change));
            Me.EquipItem(longbow);
            yield return new WaitForSeconds(1.5f);
            change.Do(Me, forge);
            yield return new WaitForSeconds(0.5f);
            GameObject held = Me.m_visEquipment.m_leftItemInstance;
            ValheimArmoryEvolution.modules.Visuals.WeaponAssembler shown = held == null ? null : held.GetComponentInChildren<ValheimArmoryEvolution.modules.Visuals.WeaponAssembler>();
            Expect("longbow limbs changed in hand", $"{longbow.m_dropPrefab.name} {longbow.m_equipped} shown {shown != null && shown.Shown == next} held '{Held()}'", "VAE_LongbowBronze True shown True held 'Feathers:5 Iron:2'");
            Give(("ArrowWood", 20));
            // The game's own controller would let go of the string on the next physics step.
            PlayerController controller = Me.GetComponent<PlayerController>();
            controller.enabled = false;
            float start = Time.time;
            while (Time.time - start < 2.5f) {
                Me.SetControls(Vector3.zero, false, true, false, false, false, false, false, false, false, false);
                Me.m_stamina = Me.GetMaxStamina();
                yield return null;
            }
            if (held != null) { BowSteps.AtHand("forge changed longbow", held); }
            AutoTest.Shot("forge_bow_changed_drawn");
            Me.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false);
            controller.enabled = true;
            yield return new WaitForSeconds(1f);
            Me.UnequipAllItems();

            Vector3 apart = forge.transform.position - Me.transform.position;
            forge.transform.position = Me.transform.position + apart.normalized * Mathf.Min(apart.magnitude - 0.2f, 1.3f);
            forge.Interact(Me, false, false);
            yield return new WaitForSeconds(1.5f);
            ForgeWindow window = Object.FindFirstObjectByType<ForgeWindow>(FindObjectsInactive.Include);
            if (window == null || window.gameObject.activeSelf == false) { AutoTest.Fail("the window did not open"); yield break; }
            ItemSlot[] Tabs() => window.transform.Find("Panel/Shapes").GetComponentsInChildren<ItemSlot>().Where(s => s.isActiveAndEnabled).ToArray();
            string Side() => $"{Tabs().Length} tabs, {Labels(window)}, {Shown(window, "TypeTitle")}, " +
                $"gem {window.transform.Find("Panel/Gem").gameObject.activeSelf}, paint {window.transform.Find("Panel/Paint").gameObject.activeSelf}, {Slots(window, "Weapons").Length} rows";
            Expect("type column", Slots(window, "Types").Length.ToString(), "13");
            Expect("bows carried, counted on the bows slot", Slots(window, "Types")[11].GetComponentInChildren<TMP_Text>(true)?.text ?? "", "3");
            Slots(window, "Types")[11].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_bows");
            yield return new WaitForSeconds(0.2f);
            Expect("tab names", string.Join(" ", Tabs().Select(tab => tab.GetComponentInChildren<TMP_Text>().text)), "Short Long Great");
            Expect("bows open on longbows", Side(), "3 tabs, Limbs Grip Tips Wraps, Bows, gem True, paint False, 2 rows");
            // The tips and the wraps are in pieces at either end of the bow, and their pictures show one of them. A bow's limbs
            // are thin, and fill little of theirs.
            float[] filled = Enumerable.Range(0, 4).Select(part => Drawn(window.transform.Find($"Panel/Part{part}/Open/Render").GetComponent<RawImage>().texture)).ToArray();
            AutoTest.Log($"forge longbow part pictures, how much is drawn: {string.Join(" ", filled.Select(share => share.ToString("0.00")))}");
            Expect("bow part pictures filled", string.Join(" ", filled.Select(share => share > 0.015f)), "True True True True");
            AutoTest.Log("forge longbow: " + Shown(window, "WeaponName") + " | " + Shown(window, "StatNames").Replace("\n", " / ") + " = " + Shown(window, "StatValues").Replace("\n", " / "));
            foreach (int tab in new[] { 0, 2 }) {
                Tabs()[tab].Button.onClick.Invoke();
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot("window_bows_" + tab);
                yield return new WaitForSeconds(0.2f);
                Expect($"bow tab {tab}", Side(), "3 tabs, Limbs Grip Tips Wraps, Bows, gem True, paint False, 2 rows");
                AutoTest.Log($"forge bow tab {tab}: " + Shown(window, "WeaponName") + " | " + Shown(window, "StatNames").Replace("\n", " / ") + " = " + Shown(window, "StatValues").Replace("\n", " / "));
            }
            Step(window, "Part0", 1);
            yield return new WaitForSeconds(0.5f);
            string great = Shown(window, "WeaponName");
            Tabs()[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Types")[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Types")[11].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Tabs()[2].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("greatbow kept", Shown(window, "WeaponName"), great);
            longbow.m_durability = 40f;
            Tabs()[1].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            GameObject repair = window.transform.Find("Panel/Repair").gameObject;
            string offered = $"{Shown(window, "WeaponName")}, offered {repair.activeInHierarchy}";
            Press(window, "Repair");
            yield return new WaitForSeconds(0.3f);
            Expect("longbow repaired", $"{offered}, then {longbow.m_durability / longbow.GetMaxDurability():0.##} and offered {repair.activeInHierarchy}", $"{Localization.instance.Localize(longbow.m_shared.m_name)}, offered True, then 1 and offered False");
            Press(window, "Close");
            Me.UnequipAllItems();
            Bag.RemoveAll();
        }

        // Crossbows: making each kind, and one place in the window for the three, with a tab for each that keeps its own choice.
        internal static IEnumerator Crossbows() {
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            Me.UnequipAllItems();
            Bag.RemoveAll();
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            ClearBuilt();
            yield return new WaitForSeconds(0.5f);
            Vector3 ahead = Me.transform.forward * 1.5f;
            forge = Place(WeaponForge.PrefabName, ahead);
            forge.m_craftRequireRoof = forge.m_craftRequireFire = false;
            yield return Extend();

            ItemDrop.ItemData standard = null;
            foreach ((WeaponType kind, string price, string upgrade) in new[] {
                (WeaponType.LightCrossbow, "ElderBark:7 FineWood:7 Iron:8 IronNails:1", "ElderBark:3 FineWood:3 Iron:2 IronNails:1"),
                (WeaponType.Crossbow, "ElderBark:10 FineWood:10 Iron:11 IronNails:2", "ElderBark:5 FineWood:5 Iron:2 IronNails:2"),
                (WeaponType.HeavyCrossbow, "ElderBark:15 FineWood:15 Iron:16 IronNails:3", "ElderBark:8 FineWood:8 Iron:4 IronNails:3") }) {
                WeaponBuild iron = WeaponBuild.Default(kind, PartMaterial.Iron);
                ForgeWork make = ForgeWork.New(iron);
                Expect($"price of a plain iron {kind}", Priced(make), price);
                Give(make.Price.Select(r => (r.m_resItem.name, r.m_amount)).ToArray());
                ItemDrop.ItemData crossbow = make.Do(Me, forge);
                Expect($"iron {kind} made", $"{crossbow?.m_shared.m_itemType} {crossbow?.m_quality} held '{Held()}'", "Bow 1 held ''");
                Expect($"price of an iron {kind} at quality 2", Priced(ForgeWork.Upgrade(crossbow, iron)), upgrade);
                if (kind == WeaponType.Crossbow) { standard = crossbow; }
            }
            foreach ((WeaponType kind, int part, string shape, string price) in new[] {
                (WeaponType.LightCrossbow, 0, "Fanged", "ElderBark:7 FineWood:7 Iron:8 IronNails:1"),
                (WeaponType.LightCrossbow, 0, "Antler", "BoneFragments:7 ElderBark:7 Iron:6 IronNails:1"),
                (WeaponType.LightCrossbow, 0, "Forked", "ElderBark:14 Iron:6 IronNails:1"),
                (WeaponType.LightCrossbow, 1, "Bone", "BoneFragments:3 ElderBark:7 FineWood:7 Iron:8 IronNails:1"),
                (WeaponType.LightCrossbow, 1, "Raven", "ElderBark:7 FineWood:7 Iron:8 IronNails:1"),
                (WeaponType.LightCrossbow, 2, "Clawed", "ElderBark:7 FineWood:7 Iron:8 IronNails:1"),
                (WeaponType.LightCrossbow, 2, "Horned", "ElderBark:7 FineWood:7 Iron:8 IronNails:1"),
                (WeaponType.LightCrossbow, 2, "Anchor", "ElderBark:7 FineWood:7 Iron:8 IronNails:1"),
                (WeaponType.LightCrossbow, 2, "Jawed", "ElderBark:7 FineWood:7 Iron:8 IronNails:1"),
                (WeaponType.Crossbow, 0, "Rooted", "ElderBark:20 Iron:8 IronNails:2"),
                (WeaponType.Crossbow, 0, "Jagged", "ElderBark:10 FineWood:10 Iron:11 IronNails:2"),
                (WeaponType.Crossbow, 0, "Bladed", "ElderBark:20 Iron:8 IronNails:2"),
                (WeaponType.Crossbow, 1, "Bone", "BoneFragments:4 ElderBark:10 FineWood:10 Iron:11 IronNails:2"),
                (WeaponType.Crossbow, 1, "Wolf", "ElderBark:10 FineWood:10 Iron:11 IronNails:2"),
                (WeaponType.Crossbow, 2, "Clawed", "ElderBark:10 FineWood:10 Iron:11 IronNails:2"),
                (WeaponType.Crossbow, 2, "Horned", "ElderBark:10 FineWood:10 Iron:11 IronNails:2"),
                (WeaponType.Crossbow, 2, "Anchor", "ElderBark:10 FineWood:10 Iron:11 IronNails:2"),
                (WeaponType.Crossbow, 2, "Jawed", "ElderBark:10 FineWood:10 Iron:11 IronNails:2"),
                (WeaponType.HeavyCrossbow, 0, "Wheeled", "ElderBark:15 FineWood:15 Iron:16 IronNails:3"),
                (WeaponType.HeavyCrossbow, 0, "Skeletal", "BoneFragments:15 ElderBark:15 Iron:12 IronNails:3"),
                (WeaponType.HeavyCrossbow, 0, "Chained", "ElderBark:15 FineWood:15 Iron:16 IronNails:3"),
                (WeaponType.HeavyCrossbow, 0, "Scythed", "ElderBark:15 FineWood:15 Iron:16 IronNails:3"),
                (WeaponType.HeavyCrossbow, 1, "Beast", "ElderBark:15 FineWood:15 Iron:16 IronNails:3"),
                (WeaponType.HeavyCrossbow, 1, "Boar", "ElderBark:15 FineWood:15 Iron:16 IronNails:3"),
                (WeaponType.HeavyCrossbow, 2, "Clawed", "ElderBark:15 FineWood:15 Iron:16 IronNails:3"),
                (WeaponType.HeavyCrossbow, 2, "Horned", "ElderBark:15 FineWood:15 Iron:16 IronNails:3"),
                (WeaponType.HeavyCrossbow, 2, "Anchor", "ElderBark:15 FineWood:15 Iron:16 IronNails:3"),
                (WeaponType.HeavyCrossbow, 2, "Jawed", "ElderBark:15 FineWood:15 Iron:16 IronNails:3"),
            }) {
                WeaponBuild iron = WeaponBuild.Default(kind, PartMaterial.Iron);
                WeaponComponent component = iron.Component(part);
                Expect($"price of an iron {kind} with a {shape} {component.Name}", Priced(ForgeWork.New(iron.With(part, component.Beside(component.Find(shape), PartMaterial.Iron)))), price);
            }
            Me.EquipItem(standard);
            yield return new WaitForSeconds(1f);

            Vector3 apart = forge.transform.position - Me.transform.position;
            forge.transform.position = Me.transform.position + apart.normalized * Mathf.Min(apart.magnitude - 0.2f, 1.3f);
            forge.Interact(Me, false, false);
            yield return new WaitForSeconds(1.5f);
            ForgeWindow window = Object.FindFirstObjectByType<ForgeWindow>(FindObjectsInactive.Include);
            if (window == null || window.gameObject.activeSelf == false) { AutoTest.Fail("the window did not open"); yield break; }
            ItemSlot[] Tabs() => window.transform.Find("Panel/Shapes").GetComponentsInChildren<ItemSlot>().Where(s => s.isActiveAndEnabled).ToArray();
            string Side() => $"{Tabs().Length} tabs, {Labels(window)}, {Shown(window, "TypeTitle")}, " +
                $"gem {window.transform.Find("Panel/Gem").gameObject.activeSelf}, paint {window.transform.Find("Panel/Paint").gameObject.activeSelf}, {Slots(window, "Weapons").Length} rows";
            Expect("type column", Slots(window, "Types").Length.ToString(), "13");
            Expect("crossbows carried, counted on the crossbows slot", Slots(window, "Types")[12].GetComponentInChildren<TMP_Text>(true)?.text ?? "", "3");
            Slots(window, "Types")[12].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_crossbows");
            yield return new WaitForSeconds(0.2f);
            Expect("tab names", string.Join(" ", Tabs().Select(tab => tab.GetComponentInChildren<TMP_Text>().text)), "Light Standard Heavy");
            Expect("crossbows open on the standard", Side(), "3 tabs, Prod Stock Stirrup Spanner, Crossbows, gem True, paint False, 2 rows");
            AutoTest.Log("forge crossbow: " + Shown(window, "WeaponName") + " | " + Shown(window, "StatNames").Replace("\n", " / ") + " = " + Shown(window, "StatValues").Replace("\n", " / "));
            foreach (int tab in new[] { 0, 2 }) {
                Tabs()[tab].Button.onClick.Invoke();
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot("window_crossbows_" + tab);
                yield return new WaitForSeconds(0.2f);
                Expect($"crossbow tab {tab}", Side(), "3 tabs, Prod Stock Stirrup Spanner, Crossbows, gem True, paint False, 2 rows");
                AutoTest.Log($"forge crossbow tab {tab}: " + Shown(window, "WeaponName") + " | " + Shown(window, "StatNames").Replace("\n", " / ") + " = " + Shown(window, "StatValues").Replace("\n", " / "));
            }
            Step(window, "Part0", 1);
            yield return new WaitForSeconds(0.5f);
            string heavy = Shown(window, "WeaponName");
            Tabs()[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Types")[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Types")[12].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Tabs()[2].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("heavy crossbow kept", Shown(window, "WeaponName"), heavy);
            Press(window, "Close");
            Me.UnequipAllItems();
            Bag.RemoveAll();
        }

        internal static IEnumerator Run() {
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            Me.UnequipAllItems();
            Bag.RemoveAll();
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            ClearBuilt();
            yield return new WaitForSeconds(0.5f);
            Vector3 ahead = Me.transform.forward * 1.5f;
            forge = Place(WeaponForge.PrefabName, ahead);
            // Roof and fire are the game's own checks; the test stands in the open.
            forge.m_craftRequireRoof = forge.m_craftRequireFire = false;
            yield return new WaitForSeconds(1f);

            Piece piece = forge.GetComponent<Piece>();
            AutoTest.Log("forge piece costs " + string.Join(", ", piece.m_resources.Select(r => $"{r.m_resItem.name}:{r.m_amount}")) + $" near {piece.m_craftingStation?.name}; in the hammer: " +
                ObjectDB.instance.GetItemPrefab("Hammer").GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces.m_pieces.Any(p => p.name == WeaponForge.PrefabName));

            WeaponBuild iron = WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron);
            ForgeWork make = ForgeWork.New(iron);
            Expect("price of a plain iron sword", Priced(make), "Iron:20 TrollHide:3");
            Expect("forge too low", make.Problem(Me, forge), "Needs the forge at level 2. Build a Bog Quench Trough near it.");
            yield return Extend();
            Expect("nothing to forge with", make.Problem(Me, forge), "$msg_missingrequirement");
            Give(("Iron", 20), ("TrollHide", 2));
            Expect("one hide short", make.Problem(Me, forge), "$msg_missingrequirement");
            Expect("refused work does nothing", make.Do(Me, forge) == null ? Held() : "made a sword", "Iron:20 TrollHide:2");
            Give(("TrollHide", 1));
            ItemDrop.ItemData sword = make.Do(Me, forge);
            Expect("iron sword made", $"{sword?.m_shared.m_name} {sword?.m_quality} {sword?.m_crafterName == Me.GetPlayerName()} held '{Held()}'", "$vae_material_iron $vae_swordblade_arming 1 True held ''");

            ForgeWork upgrade = ForgeWork.Upgrade(sword, iron);
            Expect("price of quality 2", Priced(upgrade), "Iron:9 TrollHide:2");
            Give(("Iron", 9), ("TrollHide", 2));
            sword.m_durability = 50f;
            sword.m_customData["other.mod"] = "kept";
            upgrade.Do(Me, forge);
            Expect("upgraded", $"{sword.m_quality} {sword.m_durability}/{sword.GetMaxDurability()} {sword.m_customData["other.mod"]} held '{Held()}'", "2 250/250 kept held ''");
            Expect("price of quality 3", Priced(ForgeWork.Upgrade(sword, iron)), "Iron:18 TrollHide:4");

            // A new guard at quality 2 costs 4 + 2 iron, half of the old one's 6 comes back; the gem is put in whole.
            WeaponBuild wolf = iron.With(1, new PartChoice(6, PartMaterial.Iron)).With(Gem.Ruby);
            ForgeWork guard = ForgeWork.Change(sword, iron, wolf);
            Expect("price of a new guard and a ruby", Priced(guard), "Iron:3 Ruby:1");
            Give(("Iron", 3), ("Ruby", 1));
            Me.EquipItem(sword);
            yield return new WaitForSeconds(1.5f);
            sword.m_durability = 125f;
            guard.Do(Me, forge);
            yield return new WaitForSeconds(0.5f);
            ValheimArmoryEvolution.modules.Visuals.WeaponAssembler shown = Me.m_visEquipment.m_rightHand.GetComponentInChildren<ValheimArmoryEvolution.modules.Visuals.WeaponAssembler>();
            Expect("guard changed in hand", $"{sword.m_quality} {sword.m_durability} {sword.m_equipped} shown {shown != null && shown.Shown == wolf} held '{Held()}'", "2 125 True shown True held ''");

            ForgeWork bronze = ForgeWork.Change(sword, wolf, wolf.With(0, new PartChoice(0, PartMaterial.Bronze)).With(Gem.Amber));
            Expect("price of a bronze blade and an amber", Priced(bronze), "Amber:1 Bronze:7 Iron:-9 Ruby:-1");
            Give(("Bronze", 7), ("Amber", 1));
            bronze.Do(Me, forge);
            yield return new WaitForSeconds(0.5f);
            Expect("blade material changed in hand", $"{sword.m_dropPrefab.name} {sword.m_equipped} {Me.m_visEquipment.m_rightItem == "VAE_SwordBronze".GetStableHashCode()} held '{Held()}'", "VAE_SwordBronze True True held 'Iron:9 Ruby:1'");

            Me.UnequipAllItems();
            Bag.RemoveAll();
            yield return Headed(WeaponType.Axe, "$vae_axehead_bearded", "ElderBark:6 Iron:21", "ElderBark:2 Iron:10", 3, "Amber:1 Bronze:5 ElderBark:3 Iron:-5");
            yield return Headed(WeaponType.Mace, "$vae_macehead_flanged", "ElderBark:6 Iron:21", "ElderBark:2 Iron:10", 3, "Amber:1 Bronze:5 ElderBark:3 Iron:-5 TrollHide:3");
            yield return Headed(WeaponType.Knife, "$vae_knifeblade_dagger", "Iron:13 TrollHide:4", "Iron:6 TrollHide:2", 3, "Amber:1 Bronze:2 ElderBark:4 Iron:-3 TrollHide:-2");
            yield return Headed(WeaponType.Fist, "$vae_fisthead_claws", "Iron:12 TrollHide:7", "Iron:6 TrollHide:6", 3, "Amber:1 BjornPaw:1 Bronze:1 Iron:-4 TrollHide:3");
            yield return Headed(WeaponType.Spear, "$vae_spearhead_leaf", "ElderBark:10 Iron:11", "ElderBark:5 Iron:5", 3, "Amber:1 Bronze:3 ElderBark:5 Iron:-2 TrollHide:2");
            yield return Headed(WeaponType.Atgeir, "$vae_atgeirhead_atgeir", "ElderBark:10 Iron:32", "Iron:15", 3, "Amber:1 Bronze:5 ElderBark:5 Iron:-9 TrollHide:3");
            yield return Headed(WeaponType.Greatsword, "$vae_greatswordblade_greatsword", "Iron:32 TrollHide:6", "Iron:15 TrollHide:3", 3, "Amber:1 Bronze:13 Iron:-7 TrollHide:-3");
            yield return Headed(WeaponType.Battleaxe, "$vae_battleaxehead_dane", "ElderBark:20 Iron:37", "ElderBark:5 Iron:15", 3, "Amber:1 Bronze:6 ElderBark:10 Iron:-10 TrollHide:4");
            yield return Headed(WeaponType.Sledge, "$vae_sledgehead_maul", "ElderBark:10 Iron:32 YmirRemains:4", "ElderBark:5 Iron:15 YmirRemains:2", 3, "Amber:1 Bronze:5 ElderBark:5 Iron:-9 Stone:25 TrollHide:4 YmirRemains:-2");
            while (Bag.HaveEmptySlot()) { Bag.AddItem(ObjectDB.instance.GetItemPrefab("SwordWood") ?? ObjectDB.instance.GetItemPrefab("Club"), 1); }
            Me.m_noPlacementCost = true;
            Expect("full inventory", ForgeWork.New(iron).Problem(Me, forge), "$inventory_full");
            Me.m_noPlacementCost = false;
            Bag.RemoveAll();

            yield return Embersteel(ahead + Me.transform.right * 9f);
            yield return Window();
        }

        // What a price names, except for what it gives back.
        private static void Pay(string price) {
            foreach (string[] need in price.Split(' ').Select(need => need.Split(':')).Where(need => need[1].StartsWith("-") == false)) { Give((need[0], int.Parse(need[1]))); }
        }

        // The same for a weapon with a head: each part's price, and the head changed in hand for a bronze one.
        private static IEnumerator Headed(WeaponType type, string name, string price, string upgrade, int head, string change) {
            WeaponBuild iron = WeaponBuild.Default(type, PartMaterial.Iron);
            ForgeWork make = ForgeWork.New(iron);
            Expect($"price of a plain iron {type}", Priced(make), price);
            Pay(price);
            ItemDrop.ItemData item = make.Do(Me, forge);
            Expect($"iron {type} made", $"{item?.m_shared.m_name} {item?.m_dropPrefab.name} held '{Held()}'", $"$vae_material_iron {name} VAE_{type}Iron held ''");
            Expect($"price of the {type}'s quality 2", Priced(ForgeWork.Upgrade(item, iron)), upgrade);
            WeaponBuild next = iron.With(2, iron.Component(2).Beside(1, PartMaterial.Iron)).With(0, new PartChoice(head, PartMaterial.Bronze)).With(Gem.Amber);
            ForgeWork work = ForgeWork.Change(item, iron, next);
            Expect($"price of a bronze head, a haft and an amber for the {type}", Priced(work), change);
            Pay(change);
            Me.EquipItem(item);
            yield return new WaitForSeconds(1.5f);
            work.Do(Me, forge);
            yield return new WaitForSeconds(0.5f);
            ValheimArmoryEvolution.modules.Visuals.WeaponAssembler shown = Me.m_visEquipment.m_rightHand.GetComponentInChildren<ValheimArmoryEvolution.modules.Visuals.WeaponAssembler>();
            Expect($"{type} head changed in hand", $"{item.m_dropPrefab.name} {item.m_equipped} shown {shown != null && shown.Shown == next} held '{Held()}'", $"VAE_{type}Bronze True shown True held '{string.Join(" ", change.Split(' ').Where(part => part.Contains(":-")).Select(part => part.Replace("-", "")))}'");
            Me.UnequipAllItems();
            Bag.RemoveAll();
        }

        // Cast at the black forge, hardened in the frost foundry, and forged into a weapon.
        private static IEnumerator Gold(CraftingStation blackForge, string part, string mold, WeaponType type, string price, string prefab, int gold = 13, int casts = 1) {
            string cast = part + "Cast";
            Recipe recipe = ObjectDB.instance.m_recipes.FirstOrDefault(r => r.m_item != null && r.m_item.name == cast);
            Expect(cast + " recipe", recipe == null ? "none" : $"{recipe.m_craftingStation.name} {recipe.m_minStationLevel} for {string.Join(" ", recipe.m_resources.Select(r => $"{r.m_resItem.name}:{r.m_amount}"))}",
                $"blackforge 4 for Gold:{gold} {mold}:1");
            Give(("Gold", gold), (mold, 1));
            Me.SetCraftingStation(blackForge);
            InventoryGui.instance.m_craftRecipe = recipe;
            InventoryGui.instance.m_craftUpgradeItem = null;
            InventoryGui.instance.DoCrafting(Me);
            Me.SetCraftingStation(null);
            Expect(cast + " made", $"{Held().Split(':')[0]} {Bag.GetAllItems().Sum(i => i.m_stack) >= casts}", cast + " True");

            CookingStation foundry = Object.Instantiate(ZNetScene.instance.GetPrefab("piece_FrostFoundry"), blackForge.transform.position + Vector3.back * 5f, Quaternion.identity).GetComponent<CookingStation>();
            yield return new WaitForSeconds(0.5f);
            foundry.SetFuel(foundry.m_maxFuel);
            Expect("foundry takes the " + cast, foundry.OnUseItem(Me, Bag.GetAllItems().First(i => i.m_dropPrefab.name == cast)).ToString(), "True");
            yield return new WaitForSeconds(0.5f);
            Bag.RemoveAll();
            // All but the last second of the hardening.
            foundry.m_nview.GetZDO().Set("slot0", 49f);
            yield return new WaitForSeconds(4f);
            foundry.GetSlot(0, out string inside, out _, out _, out _);
            Expect("hardened", inside, part);
            foundry.m_nview.InvokeRPC("RPC_RemoveDoneItem", Me.transform.position, 1);
            yield return new WaitForSeconds(1f);
            ItemDrop dropped = ItemDrop.s_instances.FirstOrDefault(drop => drop.name.StartsWith(part) && drop.name.StartsWith(cast) == false);
            if (dropped == null) { AutoTest.Fail($"forge: no {part} came out of the foundry"); yield break; }
            Me.Pickup(dropped.gameObject, false, false);
            yield return new WaitForSeconds(0.5f);
            Expect("out of the foundry", Held(), part + ":1");
            ZNetScene.instance.Destroy(foundry.gameObject);

            ForgeWork make = ForgeWork.New(WeaponBuild.Default(type, PartMaterial.Gold));
            Expect($"price of a gold {type}", Priced(make), price);
            foreach (Piece.Requirement need in make.Price.Where(need => need.m_resItem.name != part)) { Give((need.m_resItem.name, need.m_amount)); }
            ItemDrop.ItemData made = make.Do(Me, forge);
            Expect($"gold {type} made", $"{made?.m_dropPrefab.name} held '{Held()}' {make.Problem(Me, forge)}", $"{prefab} held '' $msg_missingrequirement");
            Bag.RemoveAll();
        }

        // The alloy through the game's own crafting at a black forge, then a sword of it.
        private static IEnumerator Embersteel(Vector3 offset) {
            Recipe recipe = ObjectDB.instance.m_recipes.FirstOrDefault(r => r.m_item != null && r.m_item.name == "VAE_Embersteel");
            Expect("embersteel recipe", recipe == null ? "none" : $"{recipe.m_amount} at {recipe.m_craftingStation.name} {recipe.m_minStationLevel} for {string.Join(" ", recipe.m_resources.Select(r => $"{r.m_resItem.name}:{r.m_amount}"))}",
                "1 at blackforge 3 for FlametalNew:1 FrozenFuel:1");
            AutoTest.Log($"before the black forge the player is at {Me.transform.position}");
            CraftingStation blackForge = Place("blackforge", offset);
            blackForge.m_craftRequireRoof = blackForge.m_craftRequireFire = false;
            yield return new WaitForSeconds(0.5f);
            Give(("FlametalNew", 13), ("FrozenFuel", 14));
            Me.SetCraftingStation(blackForge);
            Expect("black forge too low for embersteel", Me.HaveRequirements(recipe, discover: false, 1).ToString(), "False");
            foreach ((string extension, float angle) in new[] { ("blackforge_ext1", 40f), ("blackforge_ext2_vise", 130f), ("blackforge_ext3_metalcutter", 220f) }) {
                PlaceAt(extension, blackForge.transform.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 3f);
            }
            yield return new WaitForSeconds(2.5f);
            Me.SetCraftingStation(blackForge);
            InventoryGui gui = InventoryGui.instance;
            for (int i = 0; i < 13; i++) {
                gui.m_craftRecipe = recipe;
                gui.m_craftUpgradeItem = null;
                gui.DoCrafting(Me);
            }
            Me.SetCraftingStation(null);
            ItemDrop.ItemData bar = Bag.GetAllItems().FirstOrDefault(i => i.m_dropPrefab.name == "VAE_Embersteel");
            // The crafting skill can add bars for free, so there may be more than 13.
            Expect("embersteel made", $"{bar?.m_shared.m_name} {bar?.m_stack >= 13} left '{string.Join(" ", Bag.GetAllItems().Where(i => i != bar).Select(i => $"{i.m_dropPrefab.name}:{i.m_stack}"))}'", "$vae_embersteel True left 'FrozenFuel:1'");
            Bag.RemoveAll();

            WeaponBuild ember = WeaponBuild.Default(WeaponType.Sword, PartMaterial.Embersteel);
            ForgeWork make = ForgeWork.New(ember);
            Expect("price of an embersteel sword", Priced(make), "MorgenSinew:3 VAE_Embersteel:13");
            Give(("MorgenSinew", 3), ("VAE_Embersteel", 13), ("FlametalNew", 1));
            ItemDrop.ItemData sword = make.Do(Me, forge);
            Expect("embersteel sword made", $"{sword?.m_dropPrefab.name} {sword?.m_shared.m_damages.m_slash} {make.Problem(Me, forge)}", "VAE_SwordEmbersteel 135 $msg_missingrequirement");
            AutoTest.Log($"after the embersteel sword the player is at {Me.transform.position}, the forge at {forge.transform.position}");
            Give(("VAE_Embersteel", 5), ("FrozenFuel", 1), ("Gold", 1));
            yield return new WaitForSeconds(12f);
            InventoryGui.instance.Show(null);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("embersteel_bag");
            yield return new WaitForSeconds(0.5f);
            InventoryGui.instance.Hide();
            Bag.RemoveAll();

            yield return Gold(blackForge, "VAE_GoldBlade", "MoldSword", WeaponType.Sword, "Gold:8 MooseSinew:3 VAE_GoldBlade:1", "VAE_SwordGold");
            yield return Gold(blackForge, "VAE_GoldAxeHead", "MoldAxe", WeaponType.Axe, "Frostwood:6 Gold:8 VAE_GoldAxeHead:1", "VAE_AxeGold");
            yield return Gold(blackForge, "VAE_GoldMaceHead", "MoldMace", WeaponType.Mace, "Frostwood:6 Gold:8 VAE_GoldMaceHead:1", "VAE_MaceGold");
            yield return Gold(blackForge, "VAE_GoldKnifeBlade", "MoldKnife", WeaponType.Knife, "Gold:8 MooseSinew:4 VAE_GoldKnifeBlade:1", "VAE_KnifeGold");
            yield return Gold(blackForge, "VAE_GoldFistHead", "MoldFistweapon", WeaponType.Fist, "Gold:8 MooseSinew:6 VAE_GoldFistHead:1", "VAE_FistGold", gold: 12, casts: 2);
            yield return Gold(blackForge, "VAE_GoldSpearHead", "MoldSpear", WeaponType.Spear, "Frostwood:10 Gold:8 VAE_GoldSpearHead:1", "VAE_SpearGold");
            yield return Gold(blackForge, "VAE_GoldAtgeirHead", "MoldAtgeir", WeaponType.Atgeir, "Frostwood:10 Gold:9 VAE_GoldAtgeirHead:1", "VAE_AtgeirGold");
            foreach (Recipe game in ObjectDB.instance.m_recipes.Where(r => r.m_item != null && r.m_item.name.EndsWith("GoldUncooked"))) {
                AutoTest.Log($"forge the game's {game.m_item.name}: {string.Join(" ", game.m_resources.Select(r => $"{r.m_resItem.name}:{r.m_amount}"))} at {game.m_craftingStation?.name} {game.m_minStationLevel}");
            }
            yield return Gold(blackForge, "VAE_GoldGreatswordBlade", "MoldSword2H", WeaponType.Greatsword, "Gold:9 MooseSinew:6 VAE_GoldGreatswordBlade:1", "VAE_GreatswordGold");
            yield return Gold(blackForge, "VAE_GoldBattleaxeHead", "MoldAxe2H", WeaponType.Battleaxe, "Frostwood:20 Gold:9 VAE_GoldBattleaxeHead:1", "VAE_BattleaxeGold");
            yield return Gold(blackForge, "VAE_GoldSledgeHead", "MoldMace2H", WeaponType.Sledge, "Frostwood:10 Gold:9 VAE_GoldSledgeHead:1", "VAE_SledgeGold");
            yield return Gold(blackForge, "VAE_GoldBucklerFace", "MoldShieldBuckler", WeaponType.Buckler, "Frostwood:10 Gold:3 VAE_GoldBucklerFace:1", "VAE_BucklerGold", gold: 7);
            yield return Gold(blackForge, "VAE_GoldRoundShieldFace", "MoldShieldRound", WeaponType.RoundShield, "Frostwood:10 Gold:4 VAE_GoldRoundShieldFace:1", "VAE_RoundShieldGold", gold: 11);
            yield return Gold(blackForge, "VAE_GoldKiteShieldFace", "MoldShieldTower", WeaponType.KiteShield, "Frostwood:20 Gold:5 VAE_GoldKiteShieldFace:1", "VAE_KiteShieldGold", gold: 15);
            yield return Gold(blackForge, "VAE_GoldTowerShieldFace", "MoldShieldTower", WeaponType.TowerShield, "Frostwood:20 Gold:5 VAE_GoldTowerShieldFace:1", "VAE_TowerShieldGold", gold: 15);
            yield return Gold(blackForge, "VAE_GoldShortbowLimb", "MoldBow", WeaponType.Shortbow, "Frostwood:5 Gold:2 MooseSinew:3 VAE_GoldShortbowLimb:1", "VAE_ShortbowGold", gold: 11);
            yield return Gold(blackForge, "VAE_GoldLongbowLimb", "MoldBow", WeaponType.Longbow, "Frostwood:8 Gold:3 MooseSinew:5 VAE_GoldLongbowLimb:1", "VAE_LongbowGold", gold: 16);
            yield return Gold(blackForge, "VAE_GoldGreatbowLimb", "MoldBow", WeaponType.Greatbow, "Frostwood:12 Gold:4 MooseSinew:7 VAE_GoldGreatbowLimb:1", "VAE_GreatbowGold", gold: 24);
            yield return Gold(blackForge, "VAE_GoldLightCrossbowProd", "MoldCrossbow", WeaponType.LightCrossbow, "Frostwood:10 Gold:3 VAE_GoldLightCrossbowProd:1", "VAE_LightCrossbowGold", gold: 11);
            yield return Gold(blackForge, "VAE_GoldCrossbowProd", "MoldCrossbow", WeaponType.Crossbow, "Frostwood:15 Gold:5 VAE_GoldCrossbowProd:1", "VAE_CrossbowGold", gold: 16);
            yield return Gold(blackForge, "VAE_GoldHeavyCrossbowProd", "MoldCrossbow", WeaponType.HeavyCrossbow, "Frostwood:23 Gold:7 VAE_GoldHeavyCrossbowProd:1", "VAE_HeavyCrossbowGold", gold: 24);
        }

        // Opening the window must leave the world behind it as it was: at night, when a stray light shows most.
        internal static IEnumerator World() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0");
            // The same view in every run, so their screenshots can be laid side by side.
            if (ZoneSystem.instance.GetLocationIcon("StartTemple", out Vector3 temple)) {
                Me.TeleportTo(temple + new Vector3(0f, 2f, 12f), Quaternion.identity, distantTeleport: true);
                yield return new WaitForSeconds(1f);
                while (Me.IsTeleporting()) { yield return null; }
                Me.SetLookDir(Vector3.forward);
            }
            ClearBuilt();
            yield return new WaitForSeconds(0.5f);
            forge = Place(WeaponForge.PrefabName, Me.transform.forward * 1.3f);
            forge.m_craftRequireRoof = forge.m_craftRequireFire = false;
            yield return new WaitForSeconds(2f);
            float[] before = new float[1], open = new float[1], closed = new float[1];
            // A forge in use burns, which lights the grass around it with or without the window.
            for (float until = Time.time + 2f; Time.time < until;) {
                forge.PokeInUse();
                yield return null;
            }
            yield return Brightness(before);
            AutoTest.Shot("world_before");
            yield return new WaitForSeconds(0.3f);

            forge.Interact(Me, false, false);
            yield return new WaitForSeconds(1.5f);
            ForgeWindow window = Object.FindFirstObjectByType<ForgeWindow>(FindObjectsInactive.Include);
            if (window == null || window.gameObject.activeSelf == false) { AutoTest.Fail("the window did not open"); yield break; }
            AutoTest.Shot("world_window");
            yield return new WaitForSeconds(0.3f);
            CanvasGroup hidden = window.gameObject.AddComponent<CanvasGroup>();
            hidden.alpha = 0f;
            yield return new WaitForSeconds(0.3f);
            yield return Brightness(open);
            AutoTest.Shot("world_open");
            yield return new WaitForSeconds(0.3f);
            Object.Destroy(hidden);
            Press(window, "Close");
            yield return new WaitForSeconds(0.3f);
            yield return Brightness(closed);
            AutoTest.Shot("world_closed");
            yield return new WaitForSeconds(0.3f);
            AutoTest.RunCommand("tod 0.5");

            string seen = $"before {before[0]:0.000}, open {open[0]:0.000}, closed {closed[0]:0.000}";
            bool same = Mathf.Abs(open[0] - before[0]) < 0.15f * before[0] && Mathf.Abs(closed[0] - before[0]) < 0.15f * before[0];
            AutoTest.Log($"forge world brightness: {(same ? "ok" : "FAILED")}, {seen}");
            if (same == false) { AutoTest.Fail("the world's brightness changed with the forge window: " + seen); }
        }

        // The picture of the weapon: it stops turning while paused or held, a drag turns and tilts it, and it still draws
        // close to a part.
        internal static IEnumerator Turning() {
            Me.SetGodMode(true);
            AutoTest.RunCommand("env Clear");
            AutoTest.RunCommand("tod 0.5");
            ClearBuilt();
            yield return new WaitForSeconds(0.5f);
            forge = Place(WeaponForge.PrefabName, Me.transform.forward * 1.3f);
            forge.m_craftRequireRoof = forge.m_craftRequireFire = false;
            yield return new WaitForSeconds(1f);
            forge.Interact(Me, false, false);
            yield return new WaitForSeconds(1.5f);
            ForgeWindow window = Object.FindFirstObjectByType<ForgeWindow>(FindObjectsInactive.Include);
            if (window == null || window.gameObject.activeSelf == false) { AutoTest.Fail("the window did not open"); yield break; }
            Slots(window, "Types")[0].Button.onClick.Invoke();
            Slots(window, "Weapons")[0].Button.onClick.Invoke();

            RectTransform picture = (RectTransform)window.transform.Find("Panel/Preview");
            Button pause = picture.Find("Pause").GetComponent<Button>();
            float scale = picture.GetComponentInParent<Canvas>().scaleFactor * window.transform.Find("Panel").localScale.x;
            Transform table = null, camera = null;
            void Stage() {
                table = GameObject.Find("VAE_ForgePreview").transform.Find("table");
                camera = table.parent.Find("camera");
            }
            (float turn, float tilt) Pose() {
                Vector3 up = table.localRotation * Vector3.up;
                float tilt = Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg;
                return ((Quaternion.Inverse(Quaternion.Euler(tilt, 0f, 0f)) * table.localRotation).eulerAngles.y, tilt);
            }
            float[] turned = new float[1];
            IEnumerator Watch(float seconds) {
                float from = Pose().turn;
                yield return new WaitForSeconds(seconds);
                turned[0] = Mathf.DeltaAngle(from, Pose().turn);
            }
            string Moved() => Mathf.Abs(turned[0]) < 0.01f ? "still" : turned[0] > 0f ? "turning" : "turning back";
            PointerEventData pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            (float turn, float tilt) Drag(float turn, float tilt) {
                (float turn, float tilt) from = Pose();
                pointer.delta = new Vector2(turn, tilt) * scale * picture.rect.width / 240f;
                ExecuteEvents.Execute(picture.gameObject, pointer, ExecuteEvents.dragHandler);
                return from;
            }

            Stage();
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, picture.TransformPoint(picture.rect.center));
            List<RaycastResult> under = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, under);
            Expect("the pointer over the picture reaches it", under.Count == 0 ? "nothing" : under[0].gameObject.name, "Preview");

            yield return Watch(1f);
            Expect("turns by itself", $"{Moved()}, {Shown(window, "Preview/Pause/Text")}, about 40 a second {turned[0] > 30f && turned[0] < 50f}", "turning, Pause, about 40 a second True");
            pause.onClick.Invoke();
            yield return Watch(1f);
            Expect("paused", $"{Moved()}, {Shown(window, "Preview/Pause/Text")}", "still, Turn");
            AutoTest.Shot("turn_paused");
            yield return new WaitForSeconds(0.3f);

            ExecuteEvents.Execute(picture.gameObject, pointer, ExecuteEvents.beginDragHandler);
            (float turn, float tilt) was = Drag(60f, 30f);
            yield return null;
            yield return null;
            Expect("a drag right and up while paused", $"turn {Mathf.DeltaAngle(was.turn, Pose().turn):0}, tilt {Pose().tilt - was.tilt:0}", "turn -60, tilt 30");
            AutoTest.Shot("turn_dragged");
            yield return new WaitForSeconds(0.3f);
            Drag(0f, 200f);
            yield return null;
            yield return null;
            Expect("tilt stops", $"{Pose().tilt:0}", "60");
            Drag(0f, -400f);
            yield return null;
            yield return null;
            Expect("tilt stops the other way", $"{Pose().tilt:0}", "-60");
            Drag(0f, 85f);
            ExecuteEvents.Execute(picture.gameObject, pointer, ExecuteEvents.endDragHandler);
            yield return Watch(0.5f);
            Expect("still paused after the drag", $"{Moved()}, tilt {Pose().tilt:0}", "still, tilt 25");

            float whole = -camera.localPosition.z;
            Step(window, "Part3", 1, back: false);
            yield return new WaitForSeconds(1f);
            Expect("draws close to a part while tilted and paused", $"{-camera.localPosition.z < whole * 0.95f}, tilt {Pose().tilt:0}", "True, tilt 25");
            AutoTest.Shot("turn_tilted_part");
            yield return new WaitForSeconds(0.3f);
            Press(window, "Picker/Back");
            Step(window, "Part3", -1);
            Slots(window, "Weapons")[0].Button.onClick.Invoke();

            pause.onClick.Invoke();
            yield return Watch(0.5f);
            Expect("turns again", $"{Moved()}, {Shown(window, "Preview/Pause/Text")}", "turning, Pause");
            ExecuteEvents.Execute(picture.gameObject, pointer, ExecuteEvents.beginDragHandler);
            yield return Watch(0.5f);
            Expect("held", Moved(), "still");
            was = Drag(-90f, 0f);
            yield return null;
            yield return null;
            Expect("a drag left while turning", $"turn {Mathf.DeltaAngle(was.turn, Pose().turn):0}", "turn 90");
            ExecuteEvents.Execute(picture.gameObject, pointer, ExecuteEvents.endDragHandler);
            yield return Watch(0.5f);
            Expect("let go", $"{Moved()}, tilt {Pose().tilt:0}", "turning, tilt 25");
            AutoTest.Shot("turn_let_go");
            yield return new WaitForSeconds(0.3f);

            pause.onClick.Invoke();
            Press(window, "Close");
            yield return new WaitForSeconds(0.5f);
            forge.Interact(Me, false, false);
            yield return new WaitForSeconds(1f);
            Stage();
            yield return Watch(0.5f);
            Expect("opened again paused, upright", $"{Moved()}, {Shown(window, "Preview/Pause/Text")}, tilt {Pose().tilt:0}", "still, Turn, tilt 0");
            pause.onClick.Invoke();
            yield return Watch(0.5f);
            Expect("and turning once asked", Moved(), "turning");
            Press(window, "Close");
            yield return new WaitForSeconds(0.3f);
        }

        // The mean brightness of the frame on screen, 0 to 1.
        private static IEnumerator Brightness(float[] result) {
            yield return new WaitForEndOfFrame();
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            result[0] = frame.GetPixels32().Average(pixel => (pixel.r + pixel.g + pixel.b) / 765f);
            Object.Destroy(frame);
        }

        private static void Press(ForgeWindow window, string path) => window.transform.Find("Panel/" + path).GetComponent<Button>().onClick.Invoke();

        private static ItemSlot[] Slots(ForgeWindow window, string list) => window.transform.Find($"Panel/{list}/Viewport/Content").GetComponentsInChildren<ItemSlot>().Where(s => s.isActiveAndEnabled).ToArray();

        private static string Name(ItemSlot slot) => slot.GetComponentInChildren<TMP_Text>().text;

        private static bool Marked(ItemSlot slot) => slot.transform.Find("Mark").gameObject.activeSelf;

        // A shape's tile has a picture of the part drawn in place of an item's icon.
        private static RawImage Picture(ItemSlot slot) => slot.transform.Find("Render").GetComponent<RawImage>();

        private static ItemSlot[] Shapes(ForgeWindow window) => Slots(window, "Picker/Materials").Where(slot => Picture(slot).enabled).ToArray();

        // Opens a row's list, takes the material, gem or paint of that name, or at that place, and goes back to the rows.
        private static void Take(ForgeWindow window, string row, string name, string of = null) {
            Press(window, row + "/Open");
            if (of != null) { Slots(window, "Picker/Materials").First(slot => Picture(slot).enabled == false && Name(slot) == of).Button.onClick.Invoke(); }
            ItemSlot tile = Slots(window, "Picker/Materials").FirstOrDefault(slot => Picture(slot).enabled == false && Name(slot) == name);
            if (tile == null) { AutoTest.Fail($"{row}'s list has no {name}"); }
            else { tile.Button.onClick.Invoke(); }
            Press(window, "Picker/Back");
        }

        private static void Take(ForgeWindow window, string row, int place, bool back = true) {
            Press(window, row + "/Open");
            Slots(window, "Picker/Materials")[place].Button.onClick.Invoke();
            if (back) { Press(window, "Picker/Back"); }
        }

        private static readonly FieldInfo chosenField = AccessTools.Field(typeof(ForgeWindow), "chosen");

        private static WeaponComponent Component(ForgeWindow window, string row) => ((WeaponBuild)chosenField.GetValue(window)).Component(row[row.Length - 1] - '0');

        private static string ShapeName(WeaponComponent component, int shape) => Localization.instance.Localize(component.ShapeToken(shape));

        // Opens a row's list, takes the shape declared after the one the part has, or before it, whatever the list's order,
        // and goes back to the rows.
        private static void Step(ForgeWindow window, string row, int step, bool back = true) {
            Press(window, row + "/Open");
            WeaponComponent component = Component(window, row);
            ItemSlot[] shapes = Shapes(window);
            int now = Enumerable.Range(0, component.Shapes.Count).First(shape => ShapeName(component, shape) == Name(shapes.First(Marked)));
            string next = ShapeName(component, (now + step + component.Shapes.Count) % component.Shapes.Count);
            shapes.First(slot => Name(slot) == next).Button.onClick.Invoke();
            if (back) { Press(window, "Picker/Back"); }
        }

        // How much of a drawn picture is not its background, which its corner shows.
        private static float Drawn(Texture picture) {
            RenderTexture texture = (RenderTexture)picture;
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = texture;
            Texture2D read = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            RenderTexture.active = before;
            Color[] pixels = read.GetPixels();
            Object.Destroy(read);
            Color corner = pixels[0];
            return pixels.Count(pixel => Mathf.Abs(pixel.r - corner.r) + Mathf.Abs(pixel.g - corner.g) + Mathf.Abs(pixel.b - corner.b) > 0.06f) / (float)pixels.Length;
        }

        // The kinds of material a row's list shows, each with how many are placed beside it. The shapes above them are left out.
        private static string Kinds(ForgeWindow window, string row) {
            Press(window, row + "/Open");
            Transform content = window.transform.Find("Panel/Picker/Materials/Viewport/Content");
            RectTransform[] labels = content.Cast<Transform>().Where(child => child.gameObject.activeSelf && child.GetComponent<ItemSlot>() == null)
                .Select(child => (RectTransform)child).OrderByDescending(label => label.anchoredPosition.y).ToArray();
            ItemSlot[] tiles = Slots(window, "Picker/Materials");
            bool Beside(ItemSlot tile, int kind) {
                float y = ((RectTransform)tile.transform).anchoredPosition.y;
                return y <= labels[kind].anchoredPosition.y + 0.5f && (kind + 1 == labels.Length || y > labels[kind + 1].anchoredPosition.y + 0.5f);
            }
            string kinds = string.Join(" ", labels.Select((label, kind) => $"{label.GetComponent<TMP_Text>().text} {tiles.Count(tile => Beside(tile, kind))}").Where(kind => kind.StartsWith("Shape ") == false));
            Press(window, "Picker/Back");
            return kinds;
        }

        // The material a part has, the first word of its stats.
        private static string Material(ForgeWindow window, string row) => Regex.Replace(Shown(window, row + "/Stats"), "<[^>]*>", "").Split(new[] { "   " }, System.StringSplitOptions.None)[0];

        // A part's picture opens its list in place of the other rows, the material under the pointer shows its stats against
        // the one the part has, taking a material or a shape leaves the list open with it marked, and Back goes to the rows
        // with the part's picture in it.
        private static IEnumerator Picker(ForgeWindow window) {
            string[] rows = { "Part0", "Part1", "Part2", "Part3", "Gem" };
            string Shows() => string.Join(" ", rows.Where(row => window.transform.Find("Panel/" + row).gameObject.activeSelf)) + $", list {window.transform.Find("Panel/Picker").gameObject.activeSelf}";
            Expect("rows at rest", Shows(), "Part0 Part1 Part2 Part3 Gem, list False");
            Vector2 home = ((RectTransform)window.transform.Find("Panel/Part0")).anchoredPosition;
            Press(window, "Part2/Open");
            yield return new WaitForSeconds(0.7f);
            Expect("the handle's list", $"{Shows()}, at the top {((RectTransform)window.transform.Find("Panel/Part2")).anchoredPosition == home}", "Part2, list True, at the top True");
            string resting = Shown(window, "Part2/Stats");
            ItemSlot jute = Slots(window, "Picker/Materials").First(slot => slot.GetComponentInChildren<TMP_Text>().text == "Red Jute");
            jute.GetComponent<Hover>().Changed(true);
            string hovered = Shown(window, "Part2/Stats");
            AutoTest.Shot("window_picker_handle");
            yield return new WaitForSeconds(0.2f);
            AutoTest.Log($"forge handle stats at rest: {resting} | over red jute: {hovered}");
            Expect("over red jute", $"{Material(window, "Part2")}, compared {hovered.Contains("(+") || hovered.Contains("(-")}", "Red Jute, Bronze, compared True");
            jute.GetComponent<Hover>().Changed(false);
            Expect("off red jute", Shown(window, "Part2/Stats"), resting);
            Press(window, "Part2/Open");
            Expect("the picture closes it", Shows(), "Part0 Part1 Part2 Part3 Gem, list False");
            Press(window, "Gem/Open");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_picker_gem");
            yield return new WaitForSeconds(0.2f);
            string shown = Shows();
            Press(window, "Picker/Back");
            Expect("the gem's list", $"{shown}, {Kinds(window, "Gem")}", "Gem, list True, Gem 13");
            Press(window, "Part2/Open");
            Slots(window, "Picker/Materials").First(slot => Name(slot) == "Red Jute").Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            ItemSlot[] shapes = Shapes(window);
            string style = Shown(window, "Part2/Style");
            AutoTest.Log($"forge handle shapes and how much of their pictures is drawn: {string.Join(", ", shapes.Select(slot => $"{Name(slot)} {Drawn(Picture(slot).texture):0.00}"))}");
            Expect("taking one keeps the list", $"{Shows()}, {Material(window, "Part2")}, marked {string.Join(" ", Slots(window, "Picker/Materials").Where(Marked).Select(Name))}",
                $"Part2, list True, Red Jute, Bronze, marked {style} Wrap Red Jute");
            Expect("handle shapes drawn", $"{shapes.Length > 1} {shapes.All(slot => Drawn(Picture(slot).texture) > 0.02f)}", "True True");
            AutoTest.Shot("window_picker_taken");
            yield return new WaitForSeconds(0.2f);
            // Each material the shape is made of has a tile, and the one taken says which materials are listed under it.
            ItemSlot Tile(string name) => Slots(window, "Picker/Materials").First(slot => Picture(slot).enabled == false && Name(slot) == name);
            Tile("Fittings").Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Tile("Iron").Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            Expect("the fittings' own metal", $"{Material(window, "Part2")}, marked {string.Join(" ", Slots(window, "Picker/Materials").Where(Marked).Select(Name))}, jute listed {Slots(window, "Picker/Materials").Any(slot => Name(slot) == "Red Jute")}",
                $"Red Jute, Iron, marked {style} Fittings Iron, jute listed False");
            AutoTest.Shot("window_picker_fittings");
            yield return new WaitForSeconds(0.2f);
            Tile("Bronze").Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Tile("Wrap").Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            shapes = Shapes(window);
            int now = System.Array.FindIndex(shapes, Marked);
            ItemSlot other = shapes[(now + 1) % shapes.Length];
            other.Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            Expect("taking a shape keeps the list", $"{Shows()}, {Shown(window, "Part2/Style")}, marked {Marked(other)} {Marked(shapes[now])}", $"Part2, list True, {Name(other)}, marked True False");
            AutoTest.Shot("window_picker_shape");
            yield return new WaitForSeconds(0.2f);
            shapes[now].Button.onClick.Invoke();
            Press(window, "Picker/Back");
            yield return new WaitForSeconds(0.7f);
            RawImage picture = window.transform.Find("Panel/Part2/Open/Render").GetComponent<RawImage>();
            Expect("back goes to the rows", $"{Shows()}, {Shown(window, "Part2/Style")}, picture {picture.enabled && picture.texture != null}", $"Part0 Part1 Part2 Part3 Gem, list False, {style}, picture True");
            Take(window, "Part2", "Bear Hide");

            // Each list starts with the plain shape, which the stats' changes are measured from.
            string firsts = string.Join(", ", rows.Take(4).Select(row => {
                Press(window, row + "/Open");
                string first = Name(Shapes(window)[0]);
                Press(window, "Picker/Back");
                return first;
            }));
            Expect("plain shapes first", firsts, string.Join(", ", rows.Take(4).Select(row => ShapeName(Component(window, row), Component(window, row).Plain))));

            // The character has found what the blade's first three metals take but has no bronze, holds enough iron and silver
            // for a blade of either, and has found nothing of black metal, mistforged metal or Nord gold. The blade is bronze,
            // and a chosen material keeps a white name when it is dimmed.
            Press(window, "Part0/Open");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_picker_found");
            yield return new WaitForSeconds(0.2f);
            ItemSlot[] metals = Slots(window, "Picker/Materials").Where(slot => Picture(slot).enabled == false).ToArray();
            string Looks(ItemSlot slot) => $"{Name(slot)}{(slot.transform.Find("Icon").GetComponent<Image>().color == Color.white ? "" : " dim")}" +
                $"{(slot.transform.Find("Text").GetComponent<TMP_Text>().color == Color.white ? "" : " grey")}{(slot.Button.interactable ? "" : " shut")}" +
                $"{(slot.transform.Find("Unknown").gameObject.activeSelf ? " glyph" : "")}{(string.IsNullOrEmpty(slot.GetComponent<UITooltip>()?.m_text) ? "" : " tip")}";
            AutoTest.Log($"forge blade metals as shown: {string.Join(", ", metals.Select(Looks))}");
            ItemSlot unknown = metals.First(slot => Name(slot) == "?");
            string before = Shown(window, "Part0/Stats");
            unknown.GetComponent<Hover>().Changed(true);
            string over = Shown(window, "Part0/Stats");
            unknown.GetComponent<Hover>().Changed(false);
            Expect("found, short and unknown metals", $"{string.Join(", ", metals.Take(3).Select(Looks))}, {Looks(metals.First(slot => Name(slot) == "Flametal"))}; " +
                $"{metals.Count(slot => Looks(slot) == "? grey shut glyph")} unknown; over one {over == before}", "Bronze dim, Iron, Silver, Flametal dim grey; 3 unknown; over one True");
            Press(window, "Picker/Back");
        }

        // The weapon list moves one row for each notch of the wheel, however far a wheel reports a notch to be.
        private static IEnumerator Scrolling(ForgeWindow window) {
            ScrollRect list = window.transform.Find("Panel/Weapons").GetComponent<ScrollRect>();
            // The test character has too few weapons of a kind to fill the list.
            GameObject spacer = new GameObject("spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(list.content, false);
            spacer.GetComponent<LayoutElement>().preferredHeight = 300f;
            LayoutRebuilder.ForceRebuildLayoutImmediate(list.content);
            float room = list.content.rect.height - list.viewport.rect.height;
            float Moved(float delta) {
                list.verticalNormalizedPosition = 1f;
                list.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0f, delta) });
                return (1f - list.verticalNormalizedPosition) * room;
            }
            string moves = $"{Moved(-1f):0} {Moved(-120f):0}";
            AutoTest.Log($"forge weapon list: {Slots(window, "Weapons").Length} rows, {room:0} beyond the view, a notch moves {moves}, bar {list.verticalScrollbar != null && list.verticalScrollbar.gameObject.activeInHierarchy}");
            Expect("a notch is a row", moves, "50 50");
            Object.DestroyImmediate(spacer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(list.content);
            list.verticalNormalizedPosition = 1f;
            yield return new WaitForSeconds(0.3f);
        }

        private static string Shown(ForgeWindow window, string path) => window.transform.Find("Panel/" + path).GetComponent<TMP_Text>().text;

        private static string Labels(ForgeWindow window) => string.Join(" ", Enumerable.Range(0, 4).Select(i => Shown(window, $"Part{i}/Label")));

        // From one type to another and back: each side keeps its own list, and what was picked and chosen there.
        private static IEnumerator Types(ForgeWindow window) {
            string swords = $"{Shown(window, "TypeTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "WeaponInfo")}";
            AutoTest.Log("forge swords side: " + swords);
            Slots(window, "Types")[1].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_axes_new");
            yield return new WaitForSeconds(0.7f);
            Expect("axes side", $"{Shown(window, "TypeTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "WeaponName")}", "Axes, 2 rows, Head Collar Haft Cap, Bronze Bearded Axe");
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Step(window, "Part0", -1);
            Take(window, "Part0", "Silver");
            Step(window, "Part1", 1);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_axes_change");
            yield return new WaitForSeconds(0.7f);
            string axes = $"{Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "Part1/Style")}, {Shown(window, "WeaponInfo")}";
            Expect("axe as chosen", axes, "Silver Broad Axe, Broad Axe, Dragon Head, Quality: 2");

            Slots(window, "Types")[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("swords side kept", $"{Shown(window, "TypeTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "WeaponInfo")}", swords);
            Slots(window, "Types")[1].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("axes side kept", $"{Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "Part1/Style")}, {Shown(window, "WeaponInfo")}", axes);

            Slots(window, "Types")[2].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Step(window, "Part0", -1);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_maces");
            yield return new WaitForSeconds(0.7f);
            Expect("maces side", $"{Shown(window, "TypeTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}, {Shown(window, "Part0/Effect").Split(',')[0]}", "Maces, 2 rows, Head Collar Haft Cap, Spiked Mace, Pierce 47%");

            Slots(window, "Types")[3].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Step(window, "Part0", -1);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_knives");
            yield return new WaitForSeconds(0.7f);
            Expect("knives side", $"{Shown(window, "TypeTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", "Knives, 2 rows, Blade Guard Handle Pommel, Seax");

            Slots(window, "Types")[4].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Step(window, "Part0", -1);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_fists");
            yield return new WaitForSeconds(0.7f);
            Expect("fists side", $"{Shown(window, "TypeTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", "Fists, 2 rows, Head Plate Grip Cuff, Punch Blade");

            Slots(window, "Types")[5].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_spears_new");
            yield return new WaitForSeconds(0.7f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Step(window, "Part0", -1);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_spears");
            yield return new WaitForSeconds(0.7f);
            Expect("spears side", $"{Shown(window, "TypeTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", "Spears, 2 rows, Head Collar Shaft Butt, Winged Spear");

            Slots(window, "Types")[6].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_atgeirs_new");
            yield return new WaitForSeconds(0.7f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Step(window, "Part0", -1);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_atgeirs");
            yield return new WaitForSeconds(0.7f);
            Expect("atgeirs side", $"{Shown(window, "TypeTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", "Atgeirs, 2 rows, Head Collar Shaft Butt, Glaive");
            foreach ((int slot, string side) in new[] { (7, "Greatswords, 2 rows, Blade Guard Grip Pommel, Messer"), (8, "Battleaxes, 2 rows, Head Collar Haft Cap, Double Battleaxe"), (9, "Sledges, 2 rows, Head Collar Haft Cap, Beaked Sledge") }) {
                string name = side.Split(',')[0].ToLowerInvariant();
                Slots(window, "Types")[slot].Button.onClick.Invoke();
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot($"window_{name}_new");
                yield return new WaitForSeconds(0.7f);
                Slots(window, "Weapons")[1].Button.onClick.Invoke();
                Step(window, "Part0", -1);
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot($"window_{name}");
                yield return new WaitForSeconds(0.7f);
                Expect($"{name} side", $"{Shown(window, "TypeTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", side);
            }
            // Opening a part's list draws the view close to it, a gem's to the part that holds it, and closing the list, by its
            // Back button or the part's picture, or picking a weapon shows it whole.
            Transform camera = GameObject.Find("VAE_ForgePreview").transform.Find("camera");
            foreach ((int slot, string name) in new[] { (0, "sword"), (4, "fist"), (6, "atgeir"), (8, "battleaxe"), (9, "sledge"), (11, "bow") }) {
                Slots(window, "Types")[slot].Button.onClick.Invoke();
                Slots(window, "Weapons")[0].Button.onClick.Invoke();
                yield return new WaitForSeconds(1f);
                AutoTest.Shot($"zoom_{name}_whole");
                float whole = -camera.localPosition.z;
                // A screenshot is taken at the end of the frame, and would show the next choice.
                yield return null;
                List<float> near = new List<float>(), closed = new List<float>();
                for (int part = 0; part <= 4; part++) {
                    string row = part < 4 ? $"Part{part}" : "Gem";
                    if (part < 4) { Step(window, row, 1, back: false); } else { Take(window, row, 1, back: false); }
                    yield return new WaitForSeconds(1f);
                    AutoTest.Shot($"zoom_{name}_{(part < 4 ? part.ToString() : "gem")}");
                    near.Add(-camera.localPosition.z / whole);
                    yield return null;
                    Press(window, part % 2 == 0 ? "Picker/Back" : row + "/Open");
                    yield return new WaitForSeconds(1f);
                    closed.Add(-camera.localPosition.z / whole);
                }
                Slots(window, "Weapons")[0].Button.onClick.Invoke();
                yield return new WaitForSeconds(1f);
                float again = -camera.localPosition.z / whole;
                AutoTest.Log($"forge {name} view against the whole, part by part and the gem: {string.Join(" ", near.Select(share => share.ToString("0.00")))}, " +
                    $"each list closed {string.Join(" ", closed.Select(share => share.ToString("0.00")))}, whole again {again:0.00}");
                // A blade or shaft is nearly the whole weapon, but none is seen from farther away, and the small parts from close by.
                // A whole fist weapon is already seen from as close as the camera comes, so its parts are only brought to the middle.
                Expect($"{name} view draws close and back", $"{near.All(share => share < 1.05f)} {name == "fist" || near.Min() < 0.5f} {closed.All(share => Mathf.Abs(share - 1f) < 0.1f)} {Mathf.Abs(again - 1f) < 0.1f}",
                    "True True True True");
            }

            Vector3[] last = new Vector3[4], column = new Vector3[4];
            ((RectTransform)Slots(window, "Types").Last().transform).GetWorldCorners(last);
            ((RectTransform)window.transform.Find("Panel/Types")).GetWorldCorners(column);
            Expect("every type shows", $"{Slots(window, "Types").Length} types, the last inside {last[0].y >= column[0].y - 0.5f}", $"{Families.Melee.Length + 3} types, the last inside True");
            Slots(window, "Types")[1].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);

            // A new one, forged through the window.
            Slots(window, "Weapons")[0].Button.onClick.Invoke();
            for (int part = 0; part < 4; part++) { Take(window, $"Part{part}", part == 2 ? "Ancient Bark" : "Iron"); }
            Take(window, "Part2", "Iron", of: "Fittings");
            Take(window, "Gem", 0);
            Give(("Iron", 21), ("ElderBark", 6));
            yield return new WaitForSeconds(0.3f);
            Press(window, "Work");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_axes_forged");
            yield return new WaitForSeconds(0.7f);
            Expect("window forged an axe", $"{Slots(window, "Weapons").Length} rows, {Shown(window, "Work/Text")}, {Shown(window, "WeaponName")}", "3 rows, Upgrade, Iron Broad Axe");
        }

        private static IEnumerator Window() {
            Me.m_knownMaterial.Clear();
            foreach (string known in new[] { "Wood", "ElderBark", "Crystal", "LeatherScraps", "BjornHide", "TrollHide", "JuteRed", "Bronze", "Iron", "Silver", "Ruby", "Amber", "DragonTear", "GemstoneRed", "AncientGemstoneBlack", "AncientGemstoneGreen", "FlametalNew", "VAE_Embersteel" }) {
                Me.m_knownMaterial.Add(ObjectDB.instance.GetItemPrefab(known).GetComponent<ItemDrop>().m_itemData.m_shared.m_name);
            }
            Give(("Iron", 14), ("Wood", 10), ("LeatherScraps", 10), ("Ruby", 2), ("Silver", 30));
            CoreSteps.Give(CoreSteps.Mixed, 2);
            CoreSteps.Give(WeaponBuild.Default(WeaponType.Sword, PartMaterial.Silver).With(Gem.AncientGreen), 1).m_durability = 40f;
            CoreSteps.Give(CoreSteps.MixedAxe, 2);
            CoreSteps.Give(CoreSteps.MixedMace, 2);
            CoreSteps.Give(CoreSteps.MixedKnife, 2);
            CoreSteps.Give(CoreSteps.MixedFist, 2);
            CoreSteps.Give(CoreSteps.MixedSpear, 2);
            CoreSteps.Give(CoreSteps.MixedAtgeir, 2);
            CoreSteps.Give(CoreSteps.MixedGreatsword, 2);
            CoreSteps.Give(CoreSteps.MixedBattleaxe, 2);
            CoreSteps.Give(CoreSteps.MixedSledge, 2);
            string At() => $"player {Me.transform.position}, forge {forge.transform.position}, {Vector3.Distance(Me.transform.position, forge.transform.position):0.0} of {forge.m_useDistance} m, usable {forge.CheckUsable(Me, showMessage: false)}";
            // The forge has pushed the player to the very end of its reach, from where on a slope the player slips out of it
            // while the window is open, and the window closes.
            Vector3 apart = forge.transform.position - Me.transform.position;
            forge.transform.position = Me.transform.position + apart.normalized * Mathf.Min(apart.magnitude - 0.2f, 1.3f);
            AutoTest.Log("opening the window: " + At());
            forge.Interact(Me, false, false);
            ForgeWindow window = Object.FindFirstObjectByType<ForgeWindow>(FindObjectsInactive.Include);
            AutoTest.Log($"asked: window {(window == null ? "was never made" : window.gameObject.activeInHierarchy ? "is open" : "is closed")}");
            yield return new WaitForSeconds(1.5f);
            if (window == null || window.gameObject.activeSelf == false) { AutoTest.Fail("the window did not open: " + At()); yield break; }
            AutoTest.Shot("window_new");
            yield return new WaitForSeconds(0.7f);

            Vector3[] screen = new Vector3[4];
            ((RectTransform)window.transform.Find("Panel")).GetWorldCorners(screen);
            Expect("window fits the screen", $"{screen[0].x >= 0f && screen[0].y >= 0f && screen[2].x <= Screen.width && screen[2].y <= Screen.height}", "True");
            AutoTest.Log($"forge window on a {Screen.width}x{Screen.height} screen from ({screen[0].x:0}, {screen[0].y:0}) to ({screen[2].x:0}, {screen[2].y:0})");
            yield return Picker(window);

            Step(window, "Part0", 1);
            Take(window, "Part0", "Iron");
            Step(window, "Part1", 1);
            Step(window, "Part1", 1);
            Take(window, "Part1", "Iron");
            Take(window, "Part2", "Troll Hide");
            Step(window, "Part3", 1);
            Take(window, "Part3", "Bronze");
            Take(window, "Gem", 1);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_chosen");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Log("forge chosen sword stats: " + Shown(window, "StatNames").Replace("\n", " | ") + " = " + Shown(window, "StatValues").Replace("\n", " | ") + " = " + Shown(window, "StatChanges").Replace("\n", " | "));
            Expect("what the parts change shows beside the stats", $"{Shown(window, "StatChanges").Contains("<color=#7fd35f>")} {Shown(window, "StatChanges").Contains("<color=#ff6a4d>")}", "True True");
            int before = Bag.NrOfItems();
            Give(("Iron", 20), ("Bronze", 5), ("TrollHide", 3));
            yield return new WaitForSeconds(0.3f);
            Press(window, "Work");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_forged");
            ItemDrop.ItemData made = Bag.GetAllItems().FirstOrDefault(i => WeaponItems.TryGetBuild(i, out WeaponBuild b) && b[1].Style == 2);
            Expect("window forged", made == null ? "nothing" : $"{made.m_shared.m_name} {made.m_quality}", "$vae_material_iron $vae_swordblade_broad 1");
            yield return new WaitForSeconds(0.7f);

            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Step(window, "Part0", 1);
            Take(window, "Part0", "Silver");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_change");
            yield return new WaitForSeconds(0.7f);
            Take(window, "Part0", "Embersteel");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_embersteel");
            yield return new WaitForSeconds(0.7f);
            ItemSlot[] swords = Slots(window, "Weapons");
            swords[swords.Length - 2].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            ItemDrop.ItemData worn = Bag.GetAllItems().First(i => i.m_durability == 40f);
            GameObject repair = window.transform.Find("Panel/Repair").gameObject;
            string offered = $"{Shown(window, "WeaponName")}, offered {repair.activeInHierarchy}";
            AutoTest.Shot("window_worn");
            yield return new WaitForSeconds(0.7f);
            Press(window, "Repair");
            yield return new WaitForSeconds(0.3f);
            Expect("window repaired", $"{offered}, then {worn.m_durability / worn.GetMaxDurability():0.##} and offered {repair.activeInHierarchy}", $"{Localization.instance.Localize(worn.m_shared.m_name)}, offered True, then 1 and offered False");
            foreach (Gem gem in new[] { Gem.AncientGreen, Gem.Bloodstone, Gem.AncientBlack }) {
                Take(window, "Gem", (int)gem);
                yield return new WaitForSeconds(3f);
                AutoTest.Shot("window_aura_" + gem);
                yield return new WaitForSeconds(0.7f);
            }
            yield return Scrolling(window);
            yield return Types(window);
            Press(window, "Close");
            yield return new WaitForSeconds(0.3f);
            Expect("window closed", window.gameObject.activeSelf.ToString(), "False");
            forge.Interact(Me, false, false);
            yield return new WaitForSeconds(0.5f);
            // The game sends a player back from a point inside a hillside, so this goes above the ground there.
            Vector3 away = Me.transform.position - Me.transform.forward * 6f;
            away.y = ZoneSystem.instance.GetGroundHeight(away) + 0.5f;
            bool moved = Me.TeleportTo(away, Me.transform.rotation, distantTeleport: false);
            yield return new WaitForSeconds(4f);
            AutoTest.Log($"walked off: {moved}, now {Vector3.Distance(Me.transform.position, forge.transform.position):0.0} m from the forge");
            Expect("window closes when the player walks off", window.gameObject.activeSelf.ToString(), "False");
            Bag.RemoveAll();
        }
    }
}
