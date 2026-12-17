using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Parts;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Forging {

    // The forge's window: at the far left the type of weapon being worked on, then the player's weapons of that type, the
    // weapon as chosen, and its parts, stats and price. Shields share one place in the column, with a tab for each shape
    // above the list, and so do bows, with a tab for each size. The one main button forges a new weapon, puts changed parts on the picked one, or upgrades it when
    // nothing is changed. Laid out in VAEUnity (VAE_ForgeWindow).
    internal class ForgeWindow : MonoBehaviour {
        [SerializeField] private Button backdrop;
        [SerializeField] private Button close;
        [SerializeField] private ItemSlot typeTemplate;
        [SerializeField] private TMP_Text listTitle;
        [SerializeField] private ItemSlot shapeTemplate;
        [SerializeField] private ItemSlot newWeapon;
        [SerializeField] private ItemSlot weaponTemplate;
        [SerializeField] private RawImage preview;
        [SerializeField] private TMP_Text weaponName;
        [SerializeField] private TMP_Text weaponInfo;
        [SerializeField] private PartRow[] parts;
        [SerializeField] private PartRow gem;
        [SerializeField] private PartRow paint;
        [SerializeField] private TMP_Text statNames;
        [SerializeField] private TMP_Text statValues;
        [SerializeField] private TMP_Text priceTitle;
        [SerializeField] private ItemSlot priceTemplate;
        [SerializeField] private Button work;
        [SerializeField] private TMP_Text workText;
        [SerializeField] private TMP_Text problem;
        [SerializeField] private Button repair;

        private static readonly Color missing = new Color(1f, 0.42f, 0.3f), returned = new Color(0.5f, 0.83f, 0.37f);
        private static readonly Dictionary<Metal, string> metalItems = new Dictionary<Metal, string> {
            { Metal.Bronze, "Bronze" }, { Metal.Iron, "Iron" }, { Metal.Silver, "Silver" }, { Metal.BlackMetal, "BlackMetal" },
            { Metal.Mistlands, "Eitr" }, { Metal.Flametal, "FlametalNew" }, { Metal.Embersteel, "VAE_Embersteel" }, { Metal.Gold, "Gold" },
        };

        private static ForgeWindow instance;

        // The weapon types, then the shields, bows and crossbows.
        private static readonly WeaponType[] column = PartCatalog.Weapons.Append(WeaponType.RoundShield).Append(WeaponType.Longbow).Append(WeaponType.Crossbow).ToArray();

        private readonly List<ItemSlot> typeSlots = new List<ItemSlot>(), shapeSlots = new List<ItemSlot>(), weaponSlots = new List<ItemSlot>(), priceSlots = new List<ItemSlot>();
        private CraftingStation forge;
        private Player player;
        private WeaponPreview stage;
        private RenderTexture stageTexture;
        private ItemDrop.ItemData picked;
        private WeaponBuild chosen = WeaponBuild.Default(WeaponType.Sword, Metal.Bronze);
        // What was being worked on when the player turned to another type.
        private readonly Dictionary<WeaponType, (ItemDrop.ItemData Picked, WeaponBuild Chosen)> left = new Dictionary<WeaponType, (ItemDrop.ItemData, WeaponBuild)>();
        // The tab a shared place in the column opens.
        private readonly Dictionary<WeaponType[], WeaponType> opened = new Dictionary<WeaponType[], WeaponType> {
            { PartCatalog.Shields, WeaponType.RoundShield }, { PartCatalog.Bows, WeaponType.Longbow }, { PartCatalog.Crossbows, WeaponType.Crossbow },
        };
        private ForgeWork current;
        private bool stale;
        // The part last chosen, which the preview draws close to; none shows the whole weapon.
        private int? focus;

        internal static void Open(CraftingStation forge) {
            if (instance == null) {
                // Lives and dies with the game's GUI, which is built anew with every world.
                GameObject window = Instantiate(ValheimArmoryEvolution.EmbeddedResourceBundle.LoadAsset<GameObject>("VAE_ForgeWindow"), GUIManager.CustomGUIFront.transform, false);
                window.SetActive(false);
                UiStyle.Apply(window);
                instance = window.GetComponent<ForgeWindow>();
                instance.Build();
            }
            instance.forge = forge;
            instance.player = Player.m_localPlayer;
            instance.gameObject.SetActive(true);
        }

        private void Build() {
            backdrop.onClick.AddListener(Close);
            close.onClick.AddListener(Close);
            newWeapon.Button.onClick.AddListener(() => Pick(null));
            work.onClick.AddListener(Work);
            repair.onClick.AddListener(Repair);
            foreach (ItemSlot template in new[] { typeTemplate, shapeTemplate, weaponTemplate, priceTemplate }) { template.gameObject.SetActive(false); }
            Fill(typeSlots, typeTemplate, column.Length);
            for (int i = 0; i < typeSlots.Count; i++) {
                WeaponType type = column[i];
                typeSlots[i].Button.onClick.AddListener(() => Turn(PartCatalog.Family(type) is WeaponType[] family ? opened[family] : type));
            }
            Fill(shapeSlots, shapeTemplate, opened.Keys.Max(family => family.Length));
            for (int i = 0; i < shapeSlots.Count; i++) {
                int tab = i;
                shapeSlots[i].Button.onClick.AddListener(() => Turn(PartCatalog.Family(chosen.Type)[tab]));
            }
            foreach (int part in WeaponBuild.Parts) {
                parts[part].Listen(
                    step => Choose(chosen.With(part, new PartChoice(Wrap(chosen[part].Style + step, PartCatalog.Styles(chosen.Kind(part)).Count), chosen[part].Metal)), part),
                    option => Choose(chosen.With(part, new PartChoice(chosen[part].Style, PartCatalog.Metals[option])), part));
            }
            gem.Listen(null, option => Choose(chosen.With(PartCatalog.Gems[option]), WeaponAssembler.GemPart(chosen.Type)));
            paint.Listen(null, option => Choose(chosen.Painted(option), null));
            Rect size = preview.rectTransform.rect;
            stageTexture = new RenderTexture((int)size.width * 2, (int)size.height * 2, 24) { antiAliasing = 4 };
            preview.texture = stageTexture;
        }

        private static int Wrap(int value, int count) => (value + count) % count;

        private void OnEnable() {
            if (player == null) { return; }
            GUIManager.BlockInput(true);
            player.HideHandItems();
            player.m_zanim.SetInt("crafting", forge.m_useAnimation);
            player.GetInventory().m_onChanged += Changed;
            stage = WeaponPreview.Create(stageTexture);
            Pick(Weapons(chosen.Type).Contains(picked) ? picked : null);
            if (ZInput.IsGamepadActive()) { EventSystem.current.SetSelectedGameObject(newWeapon.Button.gameObject); }
        }

        private void OnDisable() {
            if (player == null) { return; }
            GUIManager.BlockInput(false);
            player.m_zanim.SetInt("crafting", 0);
            player.GetInventory().m_onChanged -= Changed;
            Destroy(stage.gameObject);
            UITooltip.HideTooltip();
        }

        private void OnDestroy() {
            if (stageTexture != null) { stageTexture.Release(); }
        }

        private void Close() => gameObject.SetActive(false);

        // The inventory reports every stack it touches, so the window only redraws once a frame.
        private void Changed() => stale = true;

        private void Update() {
            if (player == null || player.IsDead() || forge == null || forge.InUseDistance(player) == false
                || ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("JoyButtonB") || ZInput.GetButtonDown("Inventory")) {
                Close();
                return;
            }
            forge.PokeInUse();
            if (stale) { Refresh(); }
        }

        private List<ItemDrop.ItemData> Weapons(WeaponType type) {
            return player.GetInventory().GetAllItems().Where(item => WeaponItems.TryGetBuild(item, out WeaponBuild build) && build.Type == type).ToList();
        }

        private int Carried(WeaponType type) => PartCatalog.Family(type)?.Sum(shape => Weapons(shape).Count) ?? Weapons(type).Count;

        private void Turn(WeaponType type) {
            if (PartCatalog.Family(type) is WeaponType[] family) { opened[family] = type; }
            if (type == chosen.Type) { return; }
            left[chosen.Type] = (picked, chosen);
            (picked, chosen) = left.TryGetValue(type, out (ItemDrop.ItemData, WeaponBuild) kept) ? kept : (null, WeaponBuild.Default(type, Metal.Bronze));
            focus = null;
            Refresh();
        }

        private void Pick(ItemDrop.ItemData weapon) {
            picked = weapon;
            if (weapon != null) { WeaponItems.TryGetBuild(weapon, out chosen); }
            focus = null;
            Refresh();
        }

        private void Choose(WeaponBuild build, int? part) {
            chosen = build;
            focus = part;
            Refresh();
        }

        private void Work() {
            ItemDrop.ItemData made = current.Do(player, forge);
            if (made != null) { Pick(made); }
        }

        private void Repair() {
            ForgeWork.Repair(player, forge, picked);
            Refresh();
        }

        private void Refresh() {
            stale = false;
            bool shielding = PartCatalog.IsShield(chosen.Type);
            WeaponType[] tabs = PartCatalog.Family(chosen.Type);
            for (int i = 0; i < typeSlots.Count; i++) {
                WeaponType type = column[i];
                Sprite icon = WeaponCompiler.Get(WeaponBuild.Default(type, Metal.Iron)).Shared.m_icons[0];
                int carried = Carried(type);
                WeaponType[] family = PartCatalog.Family(type);
                bool open = family != null ? family == tabs : type == chosen.Type;
                string name = family == null ? PartCatalog.NameToken(type) : PartCatalog.IsShield(type) ? "$vae_type_shields" : PartCatalog.IsBow(type) ? "$vae_type_bows" : "$vae_type_crossbows";
                typeSlots[i].Set(icon, carried == 0 ? "" : carried.ToString(), Color.white, name, open);
            }
            for (int i = 0; i < shapeSlots.Count; i++) {
                bool shown = tabs != null && i < tabs.Length;
                shapeSlots[i].gameObject.SetActive(shown);
                if (shown) { shapeSlots[i].Set(null, $"$vae_shape_{tabs[i]}".ToLowerInvariant(), Color.white, PartCatalog.NameToken(tabs[i]), tabs[i] == chosen.Type); }
            }

            List<ItemDrop.ItemData> weapons = Weapons(chosen.Type);
            if (picked != null && weapons.Contains(picked) == false) { picked = null; }
            listTitle.gameObject.SetActive(tabs == null);
            listTitle.text = Localization.instance.Localize(PartCatalog.NameToken(chosen.Type));
            newWeapon.Set(null, $"$vae_forge_new_{chosen.Type}".ToLowerInvariant(), Color.white, "", chosen: picked == null);
            Fill(weaponSlots, weaponTemplate, weapons.Count);
            for (int i = 0; i < weapons.Count; i++) {
                ItemDrop.ItemData weapon = weapons[i];
                weaponSlots[i].Set(weapon.GetIcon(), $"{weapon.m_shared.m_name} {weapon.m_quality}", Color.white, weapon.GetTooltip(), weapon == picked);
                weaponSlots[i].Button.onClick.RemoveAllListeners();
                weaponSlots[i].Button.onClick.AddListener(() => Pick(weapon));
            }

            foreach (int part in WeaponBuild.Parts) {
                PartKind kind = chosen.Kind(part);
                PartRow row = parts[part];
                row.SetText(PartCatalog.NameToken(kind), PartCatalog.NameToken(kind, chosen[part].Style), WeaponStats.Describe(WeaponSettings.Style(chosen, part)));
                for (int i = 0; i < PartCatalog.Metals.Length; i++) {
                    Metal metal = PartCatalog.Metals[i];
                    row.SetOption(i, WeaponItems.SharedOf(metalItems[metal]).m_icons[0], ForgeWork.Knows(player, kind, metal), metal == chosen[part].Metal, WeaponStats.Describe(kind, metal));
                }
            }
            gem.gameObject.SetActive(shielding == false);
            gem.SetText("$vae_gem", PartCatalog.NameToken(chosen.Gem), chosen.Gem == Gem.None ? "" : PartCatalog.NameToken(chosen.Gem) + "_effect");
            for (int i = 0; i < PartCatalog.Gems.Length; i++) {
                Gem option = PartCatalog.Gems[i];
                Sprite icon = option == Gem.None ? null : WeaponItems.SharedOf(WeaponSettings.Stats(option).Item).m_icons[0];
                string name = PartCatalog.NameToken(option);
                gem.SetOption(i, icon, ForgeWork.Knows(player, option), option == chosen.Gem, option == Gem.None ? name : $"<color=orange>{name}</color>\n{(GemMarks.Of(option) is GemMark mark ? mark.GetTooltipString() : name + "_effect")}");
            }
            paint.gameObject.SetActive(shielding);
            paint.SetText("$vae_paint", ShieldPaints.Name(chosen.Paint), "");
            for (int i = 0; i < Mathf.Min(paint.Options, ShieldPaints.Count + 1); i++) {
                paint.SetOption(i, ShieldPaints.Swatch(i), true, i == chosen.Paint, ShieldPaints.Name(i));
            }

            WeaponBuild now = default;
            bool changed = picked != null && WeaponItems.TryGetBuild(picked, out now) && now != chosen;
            bool upgrade = picked != null && changed == false;
            bool finished = upgrade && picked.m_quality >= picked.m_shared.m_maxQuality;
            current = picked == null ? ForgeWork.New(chosen) : changed || finished ? ForgeWork.Change(picked, now, chosen) : ForgeWork.Upgrade(picked, chosen);

            CompiledWeapon compiled = WeaponCompiler.Get(chosen);
            weaponName.text = Localization.instance.Localize(compiled.Shared.m_name);
            weaponInfo.text = Localization.instance.Localize("$item_quality") + $": {current.Quality}";
            (string names, string values) = WeaponStats.Compare(compiled, current.Quality, picked == null ? null : WeaponCompiler.Get(now), picked?.m_quality ?? 1);
            statNames.text = Localization.instance.Localize(names);
            statValues.text = Localization.instance.Localize(values);
            // The names shrink to fit when there are many, and the values have to stay beside them.
            statNames.ForceMeshUpdate();
            statValues.fontSize = statNames.fontSize;
            stage.Show(chosen, current.Quality, focus);

            string title = picked == null ? "$vae_forge_make" : upgrade ? "$vae_forge_upgrade" : "$vae_forge_change";
            workText.text = Localization.instance.Localize(title);
            ShowPrice();

            string reason = finished ? "$vae_forge_finished" : upgrade || KnowsChanges(now) ? current.Problem(player, forge) : "$vae_forge_unknown";
            problem.text = Localization.instance.Localize(reason ?? "");
            work.interactable = reason == null;
            repair.gameObject.SetActive(ForgeWork.CanRepair(picked));
        }

        // Parts a weapon already has may be of metals the player has yet to find: it can come from someone else.
        private bool KnowsChanges(WeaponBuild now) {
            return WeaponBuild.Parts.All(part => (picked != null && chosen[part].Metal == now[part].Metal) || ForgeWork.Knows(player, chosen.Kind(part), chosen[part].Metal))
                && (chosen.Gem == now.Gem || ForgeWork.Knows(player, chosen.Gem));
        }

        private void ShowPrice() {
            bool free = ForgeWork.IsFree(player);
            List<(ItemDrop item, int amount)> entries = current.Price.Select(cost => (cost.m_resItem, cost.m_amount))
                .Concat(current.Returned.Select(back => (back.Key, -back.Value))).ToList();
            priceTitle.gameObject.SetActive(entries.Count > 0);
            Fill(priceSlots, priceTemplate, entries.Count);
            for (int i = 0; i < entries.Count; i++) {
                (ItemDrop item, int amount) = entries[i];
                string name = item.m_itemData.m_shared.m_name;
                int held = player.GetInventory().CountItems(name);
                Color color = amount < 0 ? returned : free || held >= amount ? Color.white : missing;
                priceSlots[i].Set(item.m_itemData.GetIcon(), amount < 0 ? $"+{-amount}" : $"{held}/{amount}", color, amount < 0 ? name + " $vae_forge_returned" : name);
            }
        }

        private static void Fill(List<ItemSlot> slots, ItemSlot template, int count) {
            while (slots.Count < count) { slots.Add(Instantiate(template, template.transform.parent)); }
            for (int i = 0; i < slots.Count; i++) { slots[i].gameObject.SetActive(i < count); }
        }
    }
}
