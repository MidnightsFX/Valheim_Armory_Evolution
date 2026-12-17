using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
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

        // The stations' extensions, two levels' worth of each kind.
        private static IEnumerator Extend(CraftingStation vanilla) {
            foreach ((string extension, float angle) in new[] { ("forge_ext1", 40f), ("forge_ext2", 80f), ("forge_ext3", 120f), ("forge_ext4", 160f), ("forge_ext5", 200f), ("forge_ext6", 240f) }) {
                PlaceAt(extension, vanilla.transform.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 2.5f);
            }
            yield return new WaitForSeconds(2.5f);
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
            yield return Extend(Place("forge", ahead + Me.transform.right * 3f));

            foreach ((WeaponType shape, string made, string price, string upgrade) in new[] {
                (WeaponType.Buckler, "$vae_metal_iron $vae_bucklerface_plate", "ElderBark:4 Iron:10", "ElderBark:1 Iron:5"),
                (WeaponType.RoundShield, "$vae_metal_iron $vae_roundshieldface_banded", "FineWood:10 Iron:8", "FineWood:10 Iron:4"),
                (WeaponType.KiteShield, "$vae_metal_iron $vae_kiteshieldface_banded", "FineWood:15 Iron:10", "FineWood:10 Iron:5"),
                (WeaponType.TowerShield, "$vae_metal_iron $vae_towershieldface_bound", "FineWood:15 Iron:10", "FineWood:10 Iron:5") }) {
                WeaponBuild iron = WeaponBuild.Default(shape, Metal.Iron);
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
            string Side() => $"{Tabs().Length} tabs, {Labels(window)}, {Shown(window, "WeaponName")}, title {window.transform.Find("Panel/ListTitle").gameObject.activeSelf}, " +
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
            Expect("shields open on round shields", Side(), "4 tabs, Face Boss Rim Emblem, Bronze Banded Round Shield, title False, gem False, 2 rows");
            foreach ((int tab, string name) in new[] { (0, "Bronze Plate Buckler"), (3, "Bronze Bound Tower Shield"), (2, "Bronze Banded Kite Shield") }) {
                Tabs()[tab].Button.onClick.Invoke();
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot("window_" + name.Split(' ')[2].ToLowerInvariant());
                yield return new WaitForSeconds(0.2f);
                Expect(name, Side(), $"4 tabs, Face Boss Rim Emblem, {name}, title False, gem False, 2 rows");
            }
            Press(window, "Part0/Next");
            for (int i = 0; i < 3; i++) { Press(window, "Part2/Next"); }
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_kite_changed");
            yield return new WaitForSeconds(0.2f);
            AutoTest.Log("forge kite stats: " + Shown(window, "StatNames").Replace("\n", " | ") + " = " + Shown(window, "StatValues").Replace("\n", " | "));
            string kite = $"{Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "Part2/Style")}";
            Expect("kite as chosen", kite, "Bronze Plated Kite Shield, Plated Kite Shield, Double Band");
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

            // Paint takes the gem's place, and repainting a shield costs nothing.
            Expect("paint row on shields", $"{window.transform.Find("Panel/Paint").gameObject.activeSelf} {Shown(window, "Paint/Style")}", "True Unpainted");
            Press(window, "Paint/Option3");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_paint");
            yield return new WaitForSeconds(0.2f);
            Expect("paint chosen", Shown(window, "Paint/Style"), "Red and Black Quarters");
            ItemSlot[] Price() => window.transform.Find("Panel/Price").GetComponentsInChildren<ItemSlot>().Where(s => s.isActiveAndEnabled).ToArray();
            Slots(window, "Weapons").Last().Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Press(window, "Paint/Option5");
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
            yield return Extend(Place("forge", ahead + Me.transform.right * 3f));

            // A plain longbow costs the game's Huntsman bow without its upgrade item, a shortbow about two thirds of it and a
            // greatbow one and a half times.
            ItemDrop.ItemData longbow = null;
            foreach ((WeaponType size, string price, string upgrade) in new[] {
                (WeaponType.Shortbow, "DeerHide:1 Feathers:7 FineWood:7 Iron:14", "DeerHide:1 Feathers:3 FineWood:3 Iron:6"),
                (WeaponType.Longbow, "DeerHide:2 Feathers:10 FineWood:10 Iron:20", "DeerHide:2 Feathers:5 FineWood:5 Iron:10"),
                (WeaponType.Greatbow, "DeerHide:3 Feathers:15 FineWood:15 Iron:30", "DeerHide:3 Feathers:8 FineWood:8 Iron:15") }) {
                WeaponBuild iron = WeaponBuild.Default(size, Metal.Iron);
                ForgeWork make = ForgeWork.New(iron);
                Expect($"price of a plain iron {size}", Priced(make), price);
                Give(make.Price.Select(r => (r.m_resItem.name, r.m_amount)).ToArray());
                ItemDrop.ItemData bow = make.Do(Me, forge);
                Expect($"iron {size} made", $"{bow?.m_shared.m_itemType} {bow?.m_quality} held '{Held()}'", "Bow 1 held ''");
                Expect($"price of an iron {size} at quality 2", Priced(ForgeWork.Upgrade(bow, iron)), upgrade);
                if (size == WeaponType.Longbow) { longbow = bow; }
            }

            // New limbs in hand: half of the old limbs and tips comes back, and the new ones still bend with the draw.
            WeaponBuild plain = WeaponBuild.Default(WeaponType.Longbow, Metal.Iron);
            WeaponBuild next = plain.With(0, new PartChoice(3, Metal.Bronze)).With(2, new PartChoice(1, Metal.Iron)).With(Gem.Amber);
            ForgeWork change = ForgeWork.Change(longbow, plain, next);
            Expect("price of bronze limbs, other tips and an amber for the longbow", Priced(change), "Amber:1 FineWood:5 Iron:-2 RoundLog:10");
            Pay(Priced(change));
            Me.EquipItem(longbow);
            yield return new WaitForSeconds(1.5f);
            change.Do(Me, forge);
            yield return new WaitForSeconds(0.5f);
            GameObject held = Me.m_visEquipment.m_leftItemInstance;
            ValheimArmoryEvolution.modules.Visuals.WeaponAssembler shown = held == null ? null : held.GetComponentInChildren<ValheimArmoryEvolution.modules.Visuals.WeaponAssembler>();
            Expect("longbow limbs changed in hand", $"{longbow.m_dropPrefab.name} {longbow.m_equipped} shown {shown != null && shown.Shown == next.Code} held '{Held()}'", "VAE_LongbowBronze True shown True held 'Iron:2'");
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
            string Side() => $"{Tabs().Length} tabs, {Labels(window)}, title {window.transform.Find("Panel/ListTitle").gameObject.activeSelf}, " +
                $"gem {window.transform.Find("Panel/Gem").gameObject.activeSelf}, paint {window.transform.Find("Panel/Paint").gameObject.activeSelf}, {Slots(window, "Weapons").Length} rows";
            Expect("type column", Slots(window, "Types").Length.ToString(), "13");
            Expect("bows carried, counted on the bows slot", Slots(window, "Types")[11].GetComponentInChildren<TMP_Text>(true)?.text ?? "", "3");
            Slots(window, "Types")[11].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_bows");
            yield return new WaitForSeconds(0.2f);
            Expect("tab names", string.Join(" ", Tabs().Select(tab => tab.GetComponentInChildren<TMP_Text>().text)), "Short Long Great");
            Expect("bows open on longbows", Side(), "3 tabs, Limbs Grip Tips Wraps, title False, gem True, paint False, 2 rows");
            AutoTest.Log("forge longbow: " + Shown(window, "WeaponName") + " | " + Shown(window, "StatNames").Replace("\n", " / ") + " = " + Shown(window, "StatValues").Replace("\n", " / "));
            foreach (int tab in new[] { 0, 2 }) {
                Tabs()[tab].Button.onClick.Invoke();
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot("window_bows_" + tab);
                yield return new WaitForSeconds(0.2f);
                Expect($"bow tab {tab}", Side(), "3 tabs, Limbs Grip Tips Wraps, title False, gem True, paint False, 2 rows");
                AutoTest.Log($"forge bow tab {tab}: " + Shown(window, "WeaponName") + " | " + Shown(window, "StatNames").Replace("\n", " / ") + " = " + Shown(window, "StatValues").Replace("\n", " / "));
            }
            Press(window, "Part0/Next");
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
            yield return Extend(Place("forge", ahead + Me.transform.right * 3f));

            ItemDrop.ItemData standard = null;
            foreach ((WeaponType kind, string price, string upgrade) in new[] {
                (WeaponType.LightCrossbow, "ElderBark:3 FineWood:14 Iron:7 IronNails:1", "ElderBark:3 FineWood:6 Iron:2 IronNails:1"),
                (WeaponType.Crossbow, "ElderBark:5 FineWood:20 Iron:10 IronNails:2", "ElderBark:5 FineWood:10 Iron:2 IronNails:2"),
                (WeaponType.HeavyCrossbow, "ElderBark:8 FineWood:30 Iron:15 IronNails:3", "ElderBark:8 FineWood:16 Iron:4 IronNails:3") }) {
                WeaponBuild iron = WeaponBuild.Default(kind, Metal.Iron);
                ForgeWork make = ForgeWork.New(iron);
                Expect($"price of a plain iron {kind}", Priced(make), price);
                Give(make.Price.Select(r => (r.m_resItem.name, r.m_amount)).ToArray());
                ItemDrop.ItemData crossbow = make.Do(Me, forge);
                Expect($"iron {kind} made", $"{crossbow?.m_shared.m_itemType} {crossbow?.m_quality} held '{Held()}'", "Bow 1 held ''");
                Expect($"price of an iron {kind} at quality 2", Priced(ForgeWork.Upgrade(crossbow, iron)), upgrade);
                if (kind == WeaponType.Crossbow) { standard = crossbow; }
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
            string Side() => $"{Tabs().Length} tabs, {Labels(window)}, title {window.transform.Find("Panel/ListTitle").gameObject.activeSelf}, " +
                $"gem {window.transform.Find("Panel/Gem").gameObject.activeSelf}, paint {window.transform.Find("Panel/Paint").gameObject.activeSelf}, {Slots(window, "Weapons").Length} rows";
            Expect("type column", Slots(window, "Types").Length.ToString(), "13");
            Expect("crossbows carried, counted on the crossbows slot", Slots(window, "Types")[12].GetComponentInChildren<TMP_Text>(true)?.text ?? "", "3");
            Slots(window, "Types")[12].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_crossbows");
            yield return new WaitForSeconds(0.2f);
            Expect("tab names", string.Join(" ", Tabs().Select(tab => tab.GetComponentInChildren<TMP_Text>().text)), "Light Standard Heavy");
            Expect("crossbows open on the standard", Side(), "3 tabs, Prod Stock Stirrup Spanner, title False, gem True, paint False, 2 rows");
            AutoTest.Log("forge crossbow: " + Shown(window, "WeaponName") + " | " + Shown(window, "StatNames").Replace("\n", " / ") + " = " + Shown(window, "StatValues").Replace("\n", " / "));
            foreach (int tab in new[] { 0, 2 }) {
                Tabs()[tab].Button.onClick.Invoke();
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot("window_crossbows_" + tab);
                yield return new WaitForSeconds(0.2f);
                Expect($"crossbow tab {tab}", Side(), "3 tabs, Prod Stock Stirrup Spanner, title False, gem True, paint False, 2 rows");
                AutoTest.Log($"forge crossbow tab {tab}: " + Shown(window, "WeaponName") + " | " + Shown(window, "StatNames").Replace("\n", " / ") + " = " + Shown(window, "StatValues").Replace("\n", " / "));
            }
            Press(window, "Part0/Next");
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

            WeaponBuild iron = WeaponBuild.Default(WeaponType.Sword, Metal.Iron);
            ForgeWork make = ForgeWork.New(iron);
            Expect("price of a plain iron sword", Priced(make), "Iron:20 LeatherScraps:3 Wood:2");
            Expect("no forge near", make.Problem(Me, forge), "Needs a Forge of level 2 close by.");
            CraftingStation vanilla = Place("forge", ahead + Me.transform.right * 3f);
            yield return new WaitForSeconds(0.5f);
            Expect("forge too low", make.Problem(Me, forge), "Needs a Forge of level 2 close by.");
            yield return Extend(vanilla);
            AutoTest.Log($"forge level is {vanilla.GetLevel()}, the weapon forge's {forge.GetLevel()}");
            Expect("nothing to forge with", make.Problem(Me, forge), "$msg_missingrequirement");
            Give(("Iron", 20), ("LeatherScraps", 3), ("Wood", 1));
            Expect("one wood short", make.Problem(Me, forge), "$msg_missingrequirement");
            Expect("refused work does nothing", make.Do(Me, forge) == null ? Held() : "made a sword", "Iron:20 LeatherScraps:3 Wood:1");
            Give(("Wood", 1));
            ItemDrop.ItemData sword = make.Do(Me, forge);
            Expect("iron sword made", $"{sword?.m_shared.m_name} {sword?.m_quality} {sword?.m_crafterName == Me.GetPlayerName()} held '{Held()}'", "$vae_metal_iron $vae_swordblade_arming 1 True held ''");

            ForgeWork upgrade = ForgeWork.Upgrade(sword, iron);
            Expect("price of quality 2", Priced(upgrade), "Iron:10 LeatherScraps:2 Wood:1");
            Give(("Iron", 10), ("LeatherScraps", 2), ("Wood", 1));
            sword.m_durability = 50f;
            sword.m_customData["other.mod"] = "kept";
            upgrade.Do(Me, forge);
            Expect("upgraded", $"{sword.m_quality} {sword.m_durability}/{sword.GetMaxDurability()} {sword.m_customData["other.mod"]} held '{Held()}'", "2 250/250 kept held ''");
            Expect("price of quality 3", Priced(ForgeWork.Upgrade(sword, iron)), "Iron:20 LeatherScraps:4 Wood:2");

            // A new guard at quality 2 costs 4 + 2 iron, half of the old one's 6 comes back; the gem is put in whole.
            WeaponBuild wolf = iron.With(1, new PartChoice(6, Metal.Iron)).With(Gem.Ruby);
            ForgeWork guard = ForgeWork.Change(sword, iron, wolf);
            Expect("price of a new guard and a ruby", Priced(guard), "Iron:3 Ruby:1");
            Give(("Iron", 3), ("Ruby", 1));
            Me.EquipItem(sword);
            yield return new WaitForSeconds(1.5f);
            sword.m_durability = 125f;
            guard.Do(Me, forge);
            yield return new WaitForSeconds(0.5f);
            ValheimArmoryEvolution.modules.Visuals.WeaponAssembler shown = Me.m_visEquipment.m_rightHand.GetComponentInChildren<ValheimArmoryEvolution.modules.Visuals.WeaponAssembler>();
            Expect("guard changed in hand", $"{sword.m_quality} {sword.m_durability} {sword.m_equipped} shown {shown != null && shown.Shown == wolf.Code} held '{Held()}'", "2 125 True shown True held ''");

            ForgeWork bronze = ForgeWork.Change(sword, wolf, wolf.With(0, new PartChoice(0, Metal.Bronze)).With(Gem.Amber));
            Expect("price of a bronze blade and an amber", Priced(bronze), "Amber:1 Bronze:7 Iron:-9 Ruby:-1");
            Give(("Bronze", 7), ("Amber", 1));
            bronze.Do(Me, forge);
            yield return new WaitForSeconds(0.5f);
            Expect("blade metal changed in hand", $"{sword.m_dropPrefab.name} {sword.m_equipped} {Me.m_visEquipment.m_rightItem == "VAE_SwordBronze".GetStableHashCode()} held '{Held()}'", "VAE_SwordBronze True True held 'Iron:9 Ruby:1'");

            Me.UnequipAllItems();
            Bag.RemoveAll();
            yield return Headed(WeaponType.Axe, "$vae_axehead_bearded", "Iron:20 LeatherScraps:2 Wood:4", "Iron:10 LeatherScraps:1", 3, "Amber:1 Bronze:5 Iron:-6 LeatherScraps:1 Wood:2");
            yield return Headed(WeaponType.Mace, "$vae_macehead_flanged", "Iron:20 LeatherScraps:3 Wood:4", "Iron:10", 3, "Amber:1 Bronze:5 Iron:-6 LeatherScraps:2 Wood:2");
            yield return Headed(WeaponType.Knife, "$vae_knifeblade_dagger", "Iron:12 LeatherScraps:4 Wood:2", "Iron:6 LeatherScraps:2 Wood:1", 3, "Amber:1 Bronze:2 Iron:-4 LeatherScraps:2 Wood:1");
            yield return Headed(WeaponType.Fist, "$vae_fisthead_claws", "Iron:6 LeatherScraps:3", "Iron:3 LeatherScraps:3", 3, "Amber:1 BjornPaw:1 Bronze:1 Iron:-2 LeatherScraps:2");
            yield return Headed(WeaponType.Spear, "$vae_spearhead_leaf", "ElderBark:10 Iron:10 TrollHide:4", "ElderBark:5 Iron:5 TrollHide:1", 3, "Amber:1 Bronze:3 ElderBark:5 Iron:-3 TrollHide:2");
            yield return Headed(WeaponType.Atgeir, "$vae_atgeirhead_atgeir", "Iron:30 LeatherScraps:2 Wood:10", "Iron:15 LeatherScraps:1", 3, "Amber:1 Bronze:5 Iron:-10 LeatherScraps:1 Wood:5");
            yield return Headed(WeaponType.Greatsword, "$vae_greatswordblade_greatsword", "ElderBark:15 Iron:30 LeatherScraps:4", "ElderBark:5 Iron:15", 3, "Amber:1 Bronze:13 ElderBark:8 Iron:-10 LeatherScraps:2");
            yield return Headed(WeaponType.Battleaxe, "$vae_battleaxehead_dane", "ElderBark:30 Iron:35 LeatherScraps:4", "ElderBark:5 Iron:15", 3, "Amber:1 Bronze:6 ElderBark:15 Iron:-11 LeatherScraps:2");
            yield return Headed(WeaponType.Sledge, "$vae_sledgehead_maul", "ElderBark:10 Iron:30 YmirRemains:4", "ElderBark:2 Iron:15 YmirRemains:2", 3, "Amber:1 Bronze:5 ElderBark:5 Iron:-10 Stone:25 YmirRemains:-2");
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
            WeaponBuild iron = WeaponBuild.Default(type, Metal.Iron);
            ForgeWork make = ForgeWork.New(iron);
            Expect($"price of a plain iron {type}", Priced(make), price);
            Pay(price);
            ItemDrop.ItemData item = make.Do(Me, forge);
            Expect($"iron {type} made", $"{item?.m_shared.m_name} {item?.m_dropPrefab.name} held '{Held()}'", $"$vae_metal_iron {name} VAE_{type}Iron held ''");
            Expect($"price of the {type}'s quality 2", Priced(ForgeWork.Upgrade(item, iron)), upgrade);
            WeaponBuild next = iron.With(0, new PartChoice(head, Metal.Bronze)).With(2, new PartChoice(1, Metal.Iron)).With(Gem.Amber);
            ForgeWork work = ForgeWork.Change(item, iron, next);
            Expect($"price of a bronze head, a haft and an amber for the {type}", Priced(work), change);
            Pay(change);
            Me.EquipItem(item);
            yield return new WaitForSeconds(1.5f);
            work.Do(Me, forge);
            yield return new WaitForSeconds(0.5f);
            ValheimArmoryEvolution.modules.Visuals.WeaponAssembler shown = Me.m_visEquipment.m_rightHand.GetComponentInChildren<ValheimArmoryEvolution.modules.Visuals.WeaponAssembler>();
            Expect($"{type} head changed in hand", $"{item.m_dropPrefab.name} {item.m_equipped} shown {shown != null && shown.Shown == next.Code} held '{Held()}'", $"VAE_{type}Bronze True shown True held '{string.Join(" ", change.Split(' ').Where(part => part.Contains(":-")).Select(part => part.Replace("-", "")))}'");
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

            ForgeWork make = ForgeWork.New(WeaponBuild.Default(type, Metal.Gold));
            Expect($"price of a gold {type}", Priced(make), price);
            foreach (Piece.Requirement need in make.Price.Where(need => need.m_resItem.name != part)) { Give((need.m_resItem.name, need.m_amount)); }
            Vector3 home = forge.transform.position;
            forge.transform.position = blackForge.transform.position + Vector3.back * 2f;
            ItemDrop.ItemData made = make.Do(Me, forge);
            Expect($"gold {type} made", $"{made?.m_dropPrefab.name} held '{Held()}' {make.Problem(Me, forge)}", $"{prefab} held '' $msg_missingrequirement");
            forge.transform.position = home;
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
            Give(("FlametalNew", 12), ("FrozenFuel", 13));
            Me.SetCraftingStation(blackForge);
            Expect("black forge too low for embersteel", Me.HaveRequirements(recipe, discover: false, 1).ToString(), "False");
            foreach ((string extension, float angle) in new[] { ("blackforge_ext1", 40f), ("blackforge_ext2_vise", 130f), ("blackforge_ext3_metalcutter", 220f) }) {
                PlaceAt(extension, blackForge.transform.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 3f);
            }
            yield return new WaitForSeconds(2.5f);
            Me.SetCraftingStation(blackForge);
            InventoryGui gui = InventoryGui.instance;
            for (int i = 0; i < 12; i++) {
                gui.m_craftRecipe = recipe;
                gui.m_craftUpgradeItem = null;
                gui.DoCrafting(Me);
            }
            Me.SetCraftingStation(null);
            ItemDrop.ItemData bar = Bag.GetAllItems().FirstOrDefault(i => i.m_dropPrefab.name == "VAE_Embersteel");
            // The crafting skill can add bars for free, so there may be more than 12.
            Expect("embersteel made", $"{bar?.m_shared.m_name} {bar?.m_stack >= 12} left '{string.Join(" ", Bag.GetAllItems().Where(i => i != bar).Select(i => $"{i.m_dropPrefab.name}:{i.m_stack}"))}'", "$vae_embersteel True left 'FrozenFuel:1'");
            Bag.RemoveAll();

            WeaponBuild ember = WeaponBuild.Default(WeaponType.Sword, Metal.Embersteel);
            ForgeWork make = ForgeWork.New(ember);
            Expect("price of an embersteel sword", Priced(make), "AskHide:2 CharredBone:3 VAE_Embersteel:12");
            Give(("AskHide", 2), ("CharredBone", 3), ("VAE_Embersteel", 12), ("FlametalNew", 1));
            Vector3 home = forge.transform.position;
            forge.transform.position = blackForge.transform.position + Vector3.back * 2f;
            ItemDrop.ItemData sword = make.Do(Me, forge);
            Expect("embersteel sword made", $"{sword?.m_dropPrefab.name} {sword?.m_shared.m_damages.m_slash} {make.Problem(Me, forge)}", "VAE_SwordEmbersteel 135 $msg_missingrequirement");
            forge.transform.position = home;
            AutoTest.Log($"after the embersteel sword the player is at {Me.transform.position}, the forge at {home}");
            Give(("VAE_Embersteel", 5), ("FrozenFuel", 1), ("Gold", 1));
            yield return new WaitForSeconds(12f);
            InventoryGui.instance.Show(null);
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("embersteel_bag");
            yield return new WaitForSeconds(0.5f);
            InventoryGui.instance.Hide();
            Bag.RemoveAll();

            yield return Gold(blackForge, "VAE_GoldBlade", "MoldSword", WeaponType.Sword, "Frostwood:10 Gold:7 VAE_GoldBlade:1", "VAE_SwordGold");
            yield return Gold(blackForge, "VAE_GoldAxeHead", "MoldAxe", WeaponType.Axe, "Frostwood:10 Gold:7 VAE_GoldAxeHead:1", "VAE_AxeGold");
            yield return Gold(blackForge, "VAE_GoldMaceHead", "MoldMace", WeaponType.Mace, "Frostwood:10 Gold:7 VAE_GoldMaceHead:1", "VAE_MaceGold");
            yield return Gold(blackForge, "VAE_GoldKnifeBlade", "MoldKnife", WeaponType.Knife, "Frostwood:10 Gold:7 VAE_GoldKnifeBlade:1", "VAE_KnifeGold");
            yield return Gold(blackForge, "VAE_GoldFistHead", "MoldFistweapon", WeaponType.Fist, "Frostwood:5 Gold:4 VAE_GoldFistHead:1", "VAE_FistGold", gold: 12, casts: 2);
            yield return Gold(blackForge, "VAE_GoldSpearHead", "MoldSpear", WeaponType.Spear, "Frostwood:10 Gold:7 VAE_GoldSpearHead:1", "VAE_SpearGold");
            yield return Gold(blackForge, "VAE_GoldAtgeirHead", "MoldAtgeir", WeaponType.Atgeir, "Frostwood:10 Gold:7 VAE_GoldAtgeirHead:1", "VAE_AtgeirGold");
            foreach (Recipe game in ObjectDB.instance.m_recipes.Where(r => r.m_item != null && r.m_item.name.EndsWith("GoldUncooked"))) {
                AutoTest.Log($"forge the game's {game.m_item.name}: {string.Join(" ", game.m_resources.Select(r => $"{r.m_resItem.name}:{r.m_amount}"))} at {game.m_craftingStation?.name} {game.m_minStationLevel}");
            }
            yield return Gold(blackForge, "VAE_GoldGreatswordBlade", "MoldSword2H", WeaponType.Greatsword, "BarkaBranch:2 Gold:7 VAE_GoldGreatswordBlade:1", "VAE_GreatswordGold");
            yield return Gold(blackForge, "VAE_GoldBattleaxeHead", "MoldAxe2H", WeaponType.Battleaxe, "Frostwood:10 Gold:7 VAE_GoldBattleaxeHead:1", "VAE_BattleaxeGold");
            yield return Gold(blackForge, "VAE_GoldSledgeHead", "MoldMace2H", WeaponType.Sledge, "Frostwood:10 Gold:7 VAE_GoldSledgeHead:1", "VAE_SledgeGold");
            yield return Gold(blackForge, "VAE_GoldBucklerFace", "MoldShieldBuckler", WeaponType.Buckler, "Frostwood:10 Gold:3 VAE_GoldBucklerFace:1", "VAE_BucklerGold", gold: 7);
            yield return Gold(blackForge, "VAE_GoldRoundShieldFace", "MoldShieldRound", WeaponType.RoundShield, "Frostwood:10 Gold:4 VAE_GoldRoundShieldFace:1", "VAE_RoundShieldGold", gold: 11);
            yield return Gold(blackForge, "VAE_GoldKiteShieldFace", "MoldShieldTower", WeaponType.KiteShield, "Frostwood:20 Gold:5 VAE_GoldKiteShieldFace:1", "VAE_KiteShieldGold", gold: 15);
            yield return Gold(blackForge, "VAE_GoldTowerShieldFace", "MoldShieldTower", WeaponType.TowerShield, "Frostwood:20 Gold:5 VAE_GoldTowerShieldFace:1", "VAE_TowerShieldGold", gold: 15);
            yield return Gold(blackForge, "VAE_GoldShortbowLimb", "MoldBow", WeaponType.Shortbow, "Frostwood:6 Gold:2 VAE_GoldShortbowLimb:1", "VAE_ShortbowGold", gold: 11);
            yield return Gold(blackForge, "VAE_GoldLongbowLimb", "MoldBow", WeaponType.Longbow, "Frostwood:10 Gold:4 VAE_GoldLongbowLimb:1", "VAE_LongbowGold", gold: 16);
            yield return Gold(blackForge, "VAE_GoldGreatbowLimb", "MoldBow", WeaponType.Greatbow, "Frostwood:15 Gold:6 VAE_GoldGreatbowLimb:1", "VAE_GreatbowGold", gold: 24);
            yield return Gold(blackForge, "VAE_GoldLightCrossbowProd", "MoldCrossbow", WeaponType.LightCrossbow, "Frostwood:6 Gold:2 VAE_GoldLightCrossbowProd:1", "VAE_LightCrossbowGold", gold: 11);
            yield return Gold(blackForge, "VAE_GoldCrossbowProd", "MoldCrossbow", WeaponType.Crossbow, "Frostwood:10 Gold:4 VAE_GoldCrossbowProd:1", "VAE_CrossbowGold", gold: 16);
            yield return Gold(blackForge, "VAE_GoldHeavyCrossbowProd", "MoldCrossbow", WeaponType.HeavyCrossbow, "Frostwood:16 Gold:6 VAE_GoldHeavyCrossbowProd:1", "VAE_HeavyCrossbowGold", gold: 24);
        }

        private static void Press(ForgeWindow window, string path) => window.transform.Find("Panel/" + path).GetComponent<Button>().onClick.Invoke();

        private static ItemSlot[] Slots(ForgeWindow window, string list) => window.transform.Find($"Panel/{list}/Content").GetComponentsInChildren<ItemSlot>().Where(s => s.isActiveAndEnabled).ToArray();

        private static string Shown(ForgeWindow window, string path) => window.transform.Find("Panel/" + path).GetComponent<TMP_Text>().text;

        private static string Labels(ForgeWindow window) => string.Join(" ", Enumerable.Range(0, 4).Select(i => Shown(window, $"Part{i}/Label")));

        // From one type to another and back: each side keeps its own list, and what was picked and chosen there.
        private static IEnumerator Types(ForgeWindow window) {
            string swords = $"{Shown(window, "ListTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "WeaponInfo")}";
            AutoTest.Log("forge swords side: " + swords);
            Slots(window, "Types")[1].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_axes_new");
            yield return new WaitForSeconds(0.7f);
            Expect("axes side", $"{Shown(window, "ListTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "WeaponName")}", "Axes, 2 rows, Head Collar Haft Cap, Bronze Bearded Axe");
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Press(window, "Part0/Previous");
            Press(window, "Part0/Option2");
            Press(window, "Part1/Next");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_axes_change");
            yield return new WaitForSeconds(0.7f);
            string axes = $"{Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "Part1/Style")}, {Shown(window, "WeaponInfo")}";
            Expect("axe as chosen", axes, "Silver Broad Axe, Broad Axe, Dragon Head, Quality: 2");

            Slots(window, "Types")[0].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("swords side kept", $"{Shown(window, "ListTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "WeaponInfo")}", swords);
            Slots(window, "Types")[1].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Expect("axes side kept", $"{Shown(window, "WeaponName")}, {Shown(window, "Part0/Style")}, {Shown(window, "Part1/Style")}, {Shown(window, "WeaponInfo")}", axes);

            Slots(window, "Types")[2].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Press(window, "Part0/Previous");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_maces");
            yield return new WaitForSeconds(0.7f);
            Expect("maces side", $"{Shown(window, "ListTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}, {Shown(window, "Part0/Effect").Split(',')[0]}", "Maces, 2 rows, Head Collar Haft Cap, Spiked Mace, Pierce 47%");

            Slots(window, "Types")[3].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Press(window, "Part0/Previous");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_knives");
            yield return new WaitForSeconds(0.7f);
            Expect("knives side", $"{Shown(window, "ListTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", "Knives, 2 rows, Blade Guard Handle Pommel, Seax");

            Slots(window, "Types")[4].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Press(window, "Part0/Previous");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_fists");
            yield return new WaitForSeconds(0.7f);
            Expect("fists side", $"{Shown(window, "ListTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", "Fists, 2 rows, Head Plate Grip Cuff, Punch Blade");

            Slots(window, "Types")[5].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_spears_new");
            yield return new WaitForSeconds(0.7f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Press(window, "Part0/Previous");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_spears");
            yield return new WaitForSeconds(0.7f);
            Expect("spears side", $"{Shown(window, "ListTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", "Spears, 2 rows, Head Collar Shaft Butt, Winged Spear");

            Slots(window, "Types")[6].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_atgeirs_new");
            yield return new WaitForSeconds(0.7f);
            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Press(window, "Part0/Previous");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_atgeirs");
            yield return new WaitForSeconds(0.7f);
            Expect("atgeirs side", $"{Shown(window, "ListTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", "Atgeirs, 2 rows, Head Collar Shaft Butt, Glaive");
            foreach ((int slot, string side) in new[] { (7, "Greatswords, 2 rows, Blade Guard Grip Pommel, Messer"), (8, "Battleaxes, 2 rows, Head Collar Haft Cap, Double Battleaxe"), (9, "Sledges, 2 rows, Head Collar Haft Cap, Beaked Sledge") }) {
                string name = side.Split(',')[0].ToLowerInvariant();
                Slots(window, "Types")[slot].Button.onClick.Invoke();
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot($"window_{name}_new");
                yield return new WaitForSeconds(0.7f);
                Slots(window, "Weapons")[1].Button.onClick.Invoke();
                Press(window, "Part0/Previous");
                yield return new WaitForSeconds(0.7f);
                AutoTest.Shot($"window_{name}");
                yield return new WaitForSeconds(0.7f);
                Expect($"{name} side", $"{Shown(window, "ListTitle")}, {Slots(window, "Weapons").Length} rows, {Labels(window)}, {Shown(window, "Part0/Style")}", side);
            }
            // Choosing a part draws the view close to it, a gem to the part that holds it, and picking a weapon shows it whole.
            Transform camera = GameObject.Find("VAE_ForgePreview").transform.Find("camera");
            foreach ((int slot, string name) in new[] { (0, "sword"), (4, "fist"), (6, "atgeir"), (8, "battleaxe"), (9, "sledge"), (11, "bow") }) {
                Slots(window, "Types")[slot].Button.onClick.Invoke();
                Slots(window, "Weapons")[0].Button.onClick.Invoke();
                yield return new WaitForSeconds(1f);
                AutoTest.Shot($"zoom_{name}_whole");
                float whole = -camera.localPosition.z;
                List<float> near = new List<float>();
                for (int part = 0; part <= 4; part++) {
                    Press(window, part < 4 ? $"Part{part}/Next" : "Gem/Option1");
                    yield return new WaitForSeconds(1f);
                    AutoTest.Shot($"zoom_{name}_{(part < 4 ? part.ToString() : "gem")}");
                    near.Add(-camera.localPosition.z / whole);
                }
                Slots(window, "Weapons")[0].Button.onClick.Invoke();
                yield return new WaitForSeconds(1f);
                float again = -camera.localPosition.z / whole;
                AutoTest.Log($"forge {name} view against the whole, part by part and the gem: {string.Join(" ", near.Select(share => share.ToString("0.00")))}, whole again {again:0.00}");
                // A blade or shaft is nearly the whole weapon, and a fist weapon's parts are nearly all of it, but none is seen from
                // farther away, and the small parts from close by.
                Expect($"{name} view draws close and back", $"{near.All(share => share < 1.05f)} {near.Min() < (name == "fist" ? 0.9f : 0.5f)} {Mathf.Abs(again - 1f) < 0.1f}", "True True True");
            }

            Vector3[] last = new Vector3[4], column = new Vector3[4];
            ((RectTransform)Slots(window, "Types").Last().transform).GetWorldCorners(last);
            ((RectTransform)window.transform.Find("Panel/Types")).GetWorldCorners(column);
            Expect("every type shows", $"{Slots(window, "Types").Length} types, the last inside {last[0].y >= column[0].y - 0.5f}", $"{Families.Melee.Length + 3} types, the last inside True");
            Slots(window, "Types")[1].Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);

            // A new one, forged through the window.
            Slots(window, "Weapons")[0].Button.onClick.Invoke();
            for (int part = 0; part < 4; part++) { Press(window, $"Part{part}/Option1"); }
            Press(window, "Gem/Option0");
            Give(("Iron", 20), ("Wood", 4), ("LeatherScraps", 2));
            yield return new WaitForSeconds(0.3f);
            Press(window, "Work");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_axes_forged");
            yield return new WaitForSeconds(0.7f);
            Expect("window forged an axe", $"{Slots(window, "Weapons").Length} rows, {Shown(window, "Work/Text")}, {Shown(window, "WeaponName")}", "3 rows, Upgrade, Iron Broad Axe");
        }

        private static IEnumerator Window() {
            Me.m_knownMaterial.Clear();
            foreach (string known in new[] { "Wood", "ElderBark", "Crystal", "LeatherScraps", "Bronze", "Iron", "Silver", "Ruby", "Amber", "DragonTear", "GemstoneRed", "AncientGemstoneBlack", "AncientGemstoneGreen", "FlametalNew", "VAE_Embersteel" }) {
                Me.m_knownMaterial.Add(ObjectDB.instance.GetItemPrefab(known).GetComponent<ItemDrop>().m_itemData.m_shared.m_name);
            }
            Give(("Iron", 14), ("Wood", 10), ("LeatherScraps", 10), ("Ruby", 2), ("Silver", 30));
            CoreSteps.Give(CoreSteps.Mixed, 2);
            CoreSteps.Give(WeaponBuild.Default(WeaponType.Sword, Metal.Silver).With(Gem.AncientGreen), 1).m_durability = 40f;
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

            Press(window, "Part0/Next");
            Press(window, "Part0/Option1");
            Press(window, "Part1/Next");
            Press(window, "Part1/Next");
            Press(window, "Part1/Option1");
            Press(window, "Part2/Option1");
            Press(window, "Part3/Next");
            Press(window, "Part3/Option0");
            Press(window, "Gem/Option1");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_chosen");
            yield return new WaitForSeconds(0.7f);
            int before = Bag.NrOfItems();
            Give(("Iron", 20), ("Bronze", 5));
            yield return new WaitForSeconds(0.3f);
            Press(window, "Work");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_forged");
            ItemDrop.ItemData made = Bag.GetAllItems().FirstOrDefault(i => WeaponItems.TryGetBuild(i, out WeaponBuild b) && b[1].Style == 2);
            Expect("window forged", made == null ? "nothing" : $"{made.m_shared.m_name} {made.m_quality}", "$vae_metal_iron $vae_swordblade_broad 1");
            yield return new WaitForSeconds(0.7f);

            Slots(window, "Weapons")[1].Button.onClick.Invoke();
            Press(window, "Part0/Next");
            Press(window, "Part0/Option2");
            yield return new WaitForSeconds(0.7f);
            AutoTest.Shot("window_change");
            yield return new WaitForSeconds(0.7f);
            Press(window, "Part0/Option6");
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
                Press(window, "Gem/Option" + (int)gem);
                yield return new WaitForSeconds(3f);
                AutoTest.Shot("window_aura_" + gem);
                yield return new WaitForSeconds(0.7f);
            }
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
