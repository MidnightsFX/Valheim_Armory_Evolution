using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // Laid out in VAEUnity (VAE_ForgeWindow), but for the button that stops the weapon turning and the note on dual wielding.
    internal class ForgeWindow : MonoBehaviour {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button backdrop;
        [SerializeField] private Button close;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text typeTitle;
        [SerializeField] private ItemSlot typeTemplate;
        [SerializeField] private ItemSlot shapeTemplate;
        [SerializeField] private ItemSlot newWeapon;
        [SerializeField] private ItemSlot weaponTemplate;
        [SerializeField] private RawImage preview;
        [SerializeField] private TMP_Text weaponName;
        [SerializeField] private TMP_Text weaponInfo;
        [SerializeField] private PartRow[] parts;
        [SerializeField] private PartRow gem;
        [SerializeField] private PartRow paint;
        [SerializeField] private GameObject picker;
        [SerializeField] private ScrollRect materials;
        [SerializeField] private TMP_Text kindTemplate;
        [SerializeField] private ItemSlot materialTemplate;
        [SerializeField] private Button back;
        [SerializeField] private TMP_Text statNames;
        [SerializeField] private TMP_Text statValues;
        [SerializeField] private TMP_Text statChanges;
        [SerializeField] private TMP_Text priceTitle;
        [SerializeField] private ItemSlot priceTemplate;
        [SerializeField] private Button work;
        [SerializeField] private TMP_Text workText;
        [SerializeField] private TMP_Text problem;
        [SerializeField] private Button repair;

        // How far the weapon turns for a drag as long as the picture is wide.
        private const float DragTurn = 240f;
        // The room the window leaves at the edges of a screen too small for it.
        private const float ScreenEdge = 16f;
        // The list a part's picture opens: a column of kinds, and beside each its shapes, materials, gems or paints in rows.
        private const float KindWidth = 84f, TileWidth = 92f, TileHeight = 84f, TileGap = 4f, ListEdge = 6f;
        private const int PartPicture = 160, ShapePicture = 104;
        // The fifth row, the gem's or the paint's.
        private const int Extra = WeaponBuild.MostParts;

        private static readonly Color missing = new Color(1f, 0.42f, 0.3f), returned = new Color(0.5f, 0.83f, 0.37f), faint = new Color(0.6f, 0.6f, 0.6f), convertible = new Color(1f, 0.75f, 0.4f);
        // One entry of the list a part's picture opens. A shape has a picture of the part in place of an icon, and changes
        // what the part's shape does as well as what its material gives.
        private readonly struct Option {
            internal readonly string Kind, Name, Tooltip, Effect, Stats;
            internal readonly Sprite Icon;
            internal readonly Texture Picture;
            internal readonly bool Known, Chosen, Short;
            internal readonly Action Take;

            internal Option(string kind, Sprite icon, string name, bool chosen, string stats, Action take, string tooltip = "", Texture picture = null, string effect = null, bool isShort = false) {
                (Kind, Icon, Name, Known, Chosen, Stats, Take, Tooltip, Picture, Effect, Short) = (kind, icon, name, true, chosen, stats, take, tooltip, picture, effect, isShort);
            }

            // Something the player has yet to find, which tells nothing of itself.
            private Option(string kind) : this() => Kind = kind;

            internal static Option Unknown(string kind) => new Option(kind);
        }

        private static ForgeWindow instance;

        private readonly List<ItemSlot> typeSlots = new List<ItemSlot>(), shapeSlots = new List<ItemSlot>(), weaponSlots = new List<ItemSlot>(), priceSlots = new List<ItemSlot>();
        private readonly List<ItemSlot> tiles = new List<ItemSlot>();
        private readonly List<TMP_Text> kindLabels = new List<TMP_Text>();
        private readonly List<Option> options = new List<Option>();
        private CraftingStation forge;
        private Station station;
        private Player player;
        private WeaponPreview stage;
        private RenderTexture stageTexture;
        private readonly RenderTexture[] partTextures = new RenderTexture[WeaponBuild.MostParts];
        private readonly List<RenderTexture> shapeTextures = new List<RenderTexture>();
        // The part and the build the shapes' pictures were last drawn for.
        private (int Part, WeaponBuild Build)? shapesDrawn;
        private ItemDrop.ItemData picked;
        private WeaponBuild chosen = WeaponBuild.Default(WeaponType.Sword, PartMaterial.Bronze);
        // What was being worked on when the player turned to another kind.
        private readonly Dictionary<WeaponKind, (ItemDrop.ItemData Picked, WeaponBuild Chosen)> left = new Dictionary<WeaponKind, (ItemDrop.ItemData, WeaponBuild)>();
        // The station's kinds of weapon, by the place in the column they share.
        private WeaponKind[][] groups;
        // The kind last open in each of those places, and at each station.
        private readonly Dictionary<WeaponKind[], WeaponKind> opened = new Dictionary<WeaponKind[], WeaponKind>();
        private readonly Dictionary<Station, WeaponKind> openedAt = new Dictionary<Station, WeaponKind>();
        private ILookup<WeaponKind, ItemDrop.ItemData> carried;
        private ForgeWork current;
        private bool stale;
        // Whether the tooltips of the weapons were last written with their details.
        private bool detailed;
        // The button does something else as soon as its work is done, so a double click would buy that as well.
        private const float WorkPause = 0.5f;
        private float workedAt = -WorkPause;
        // Work that waits for materials from another player's chest, and until when.
        private const float FetchPatience = 3f;
        private (ItemDrop.ItemData Picked, WeaponBuild Chosen, float Until)? fetching;
        // The linked chests as last drawn, and when to look at them again.
        private const float ChestPause = 0.25f;
        private int chests;
        private float chestsAt;
        // Kept for the tiles, as the game looks through every add-on in the world for it.
        private HashSet<int> forgeLevels;
        // The part last chosen, which the preview draws close to; none shows the whole weapon.
        private int? focus;
        // The row whose list shows, or none while the rows show.
        private int? choosing;
        // Which of the open part's materials the list offers others for.
        private int slotOpen;
        // The list's entry under the pointer, whose stats the row shows in place of those of the one chosen.
        private int? hovered;
        private readonly Vector2[] homes = new Vector2[Extra + 1];
        private readonly string[] restingEffects = new string[Extra + 1], restingStats = new string[Extra + 1];
        private TMP_Text pauseText;
        // Takes its room from the list of weapons below it.
        private const float NoteHeight = 36f;
        private TMP_Text dualNote;
        private RectTransform weaponList;
        private Vector2 listHome, listSize;
        private bool paused;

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
            instance.TurnTo(Station.Of(forge));
            instance.gameObject.SetActive(true);
            LinkedChests.AddSwitch(instance.priceTitle.rectTransform);
        }

        private void Build() {
            backdrop.onClick.AddListener(Close);
            close.onClick.AddListener(Close);
            newWeapon.Button.onClick.AddListener(() => Pick(null));
            work.onClick.AddListener(Work);
            repair.onClick.AddListener(Repair);
            back.onClick.AddListener(() => Choosing(null));
            foreach (ItemSlot template in new[] { typeTemplate, shapeTemplate, weaponTemplate, priceTemplate, materialTemplate }) { template.gameObject.SetActive(false); }
            kindTemplate.gameObject.SetActive(false);
            Fill(typeSlots, typeTemplate, WeaponCatalog.Groups.Max(at => at.Count()));
            for (int i = 0; i < typeSlots.Count; i++) {
                int place = i;
                typeSlots[i].Button.onClick.AddListener(() => Turn(opened.TryGetValue(groups[place], out WeaponKind kind) ? kind : Face(groups[place])));
            }
            Fill(shapeSlots, shapeTemplate, WeaponCatalog.Groups.SelectMany(at => at).Max(group => group.Length));
            for (int i = 0; i < shapeSlots.Count; i++) {
                int tab = i;
                shapeSlots[i].Button.onClick.AddListener(() => Turn(groups[PlaceOf(chosen.Kind)][tab]));
            }
            for (int i = 0; i < WeaponBuild.MostParts; i++) {
                int part = i;
                parts[part].Listen(() => Choosing(choosing == part ? null : part));
                partTextures[part] = new RenderTexture(PartPicture, PartPicture, 24) { antiAliasing = 4 };
                parts[part].Show(partTextures[part]);
                homes[part] = Home(parts[part]);
            }
            gem.Listen(() => Choosing(choosing == Extra ? null : Extra));
            paint.Listen(() => Choosing(choosing == Extra ? null : Extra));
            homes[Extra] = Home(gem);
            Rect size = preview.rectTransform.rect;
            stageTexture = new RenderTexture((int)size.width * 2, (int)size.height * 2, 24) { antiAliasing = 4 };
            preview.texture = stageTexture;

            preview.raycastTarget = true;
            EventTrigger drag = preview.gameObject.AddComponent<EventTrigger>();
            On(drag, EventTriggerType.BeginDrag, _ => stage.Held = true);
            On(drag, EventTriggerType.Drag, pointer => stage.Drag(pointer.delta / (preview.canvas.scaleFactor * panel.localScale.x) * (DragTurn / size.width)));
            On(drag, EventTriggerType.EndDrag, _ => stage.Held = false);
            Button pause = Instantiate(close, preview.transform);
            pause.name = "Pause";
            RectTransform corner = (RectTransform)pause.transform;
            corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(1f, 0f);
            corner.anchoredPosition = new Vector2(-4f, 4f);
            corner.sizeDelta = new Vector2(72f, 24f);
            pauseText = pause.GetComponentInChildren<TMP_Text>();
            pauseText.fontSize = 14f;
            pause.onClick.AddListener(() => Pause(paused == false));
            Pause(false);

            dualNote = Instantiate(weaponInfo, weaponInfo.transform.parent);
            dualNote.name = "DualNote";
            dualNote.rectTransform.anchoredPosition -= new Vector2(0f, weaponInfo.rectTransform.sizeDelta.y);
            dualNote.rectTransform.sizeDelta = new Vector2(weaponInfo.rectTransform.sizeDelta.x, NoteHeight);
            dualNote.textWrappingMode = TextWrappingModes.Normal;
            (dualNote.enableAutoSizing, dualNote.fontSizeMin, dualNote.fontSizeMax) = (true, 10f, 14f);
            weaponList = (RectTransform)weaponTemplate.GetComponentInParent<ScrollRect>(includeInactive: true).transform;
            (listHome, listSize) = (weaponList.anchoredPosition, weaponList.sizeDelta);
        }

        private static Vector2 Home(PartRow row) => ((RectTransform)row.transform).anchoredPosition;

        private static void On(EventTrigger trigger, EventTriggerType kind, Action<PointerEventData> act) {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = kind };
            entry.callback.AddListener(data => act((PointerEventData)data));
            trigger.triggers.Add(entry);
        }

        private void Pause(bool pause) {
            paused = pause;
            pauseText.text = Localization.instance.Localize(paused ? "$vae_forge_turn" : "$vae_forge_pause");
            if (stage != null) { stage.Paused = paused; }
        }

        // A part in another shape keeps each material that shape has a place for, one of the same name before any other. What
        // it has none for is of what is found beside the part's material, or of the first the player has found.
        private PartChoice InShape(int part, int shape) {
            WeaponComponent component = chosen.Component(part);
            PartChoice now = chosen[part];
            IReadOnlyList<MaterialSlot> had = component.SlotsOf(now), slots = component.SlotsOf(shape);
            PartMaterial[] of = new PartMaterial[slots.Count];
            for (int slot = 0; slot < slots.Count; slot++) {
                MaterialSlot wanted = slots[slot];
                int kept = Enumerable.Range(0, had.Count).Where(one => wanted.Takes(now[one])).OrderBy(one => had[one].Name != wanted.Name).DefaultIfEmpty(-1).First();
                if (kept >= 0) {
                    of[slot] = now[kept];
                    continue;
                }
                PartMaterial[] taken = WeaponCatalog.Materials.Where(wanted.Takes).ToArray();
                of[slot] = taken.Prepend(wanted.Beside(now.Material)).Where(material => ForgeWork.Knows(player, component, wanted, material)).DefaultIfEmpty(taken[0]).First();
            }
            return new PartChoice(shape, of);
        }

        private void OnEnable() {
            if (player == null) { return; }
            GUIManager.BlockInput(true);
            player.HideHandItems();
            player.m_zanim.SetInt("crafting", forge.m_useAnimation);
            player.GetInventory().m_onChanged += Changed;
            WeaponIcons.Drawn += Changed;
            WeaponSettings.Changed += Changed;
            stage = WeaponPreview.Create(stageTexture, partTextures);
            shapesDrawn = null;
            stage.Paused = paused;
            Fit();
            Pick(player.GetInventory().ContainsItem(picked) ? picked : null);
            if (ZInput.IsGamepadActive()) { EventSystem.current.SetSelectedGameObject(newWeapon.Button.gameObject); }
        }

        // The player may be gone before the window is, when a world is left with it open.
        private void OnDisable() {
            if (stage == null) { return; }
            fetching = null;
            // A frame late, or the key that closed the window would also open the menu or the inventory.
            if (ZNetScene.instance == null) { GUIManager.BlockInput(false); } else { RelicEffects.Later(0f, () => GUIManager.BlockInput(false)); }
            WeaponIcons.Drawn -= Changed;
            WeaponSettings.Changed -= Changed;
            Destroy(stage.gameObject);
            stage = null;
            UITooltip.HideTooltip();
            if (player == null) { return; }
            player.m_zanim.SetInt("crafting", 0);
            player.GetInventory().m_onChanged -= Changed;
        }

        private void OnDestroy() {
            foreach (RenderTexture texture in partTextures.Append(stageTexture).Concat(shapeTextures)) {
                if (texture != null) { texture.Release(); }
            }
        }

        private void Close() => gameObject.SetActive(false);

        // The inventory reports every stack it touches, so the window only redraws once a frame. A new weapon's icon is drawn
        // after the weapon is made.
        private void Changed() => stale = true;

        private void Update() {
            if (player == null || player.IsDead() || forge == null || forge.InUseDistance(player) == false || ZInput.GetButtonDown("Inventory")) {
                Close();
                return;
            }
            if (ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("JoyButtonB")) {
                if (choosing == null) {
                    Close();
                    return;
                }
                Choosing(null);
            }
            forge.PokeInUse();
            Fit();
            if (Time.unscaledTime >= chestsAt) {
                chestsAt = Time.unscaledTime + ChestPause;
                if (LinkedChests.Stamp(forge) != chests) { stale = true; }
            }
            if (stale) { Refresh(); }
            if (fetching != null) { Fetch(); }
            if (detailed != WeaponTooltip.Detailed) { ShowTooltips(); }
        }

        // The window is laid out larger than the smallest screens at the largest GUI scale, where it shrinks to fit.
        private void Fit() {
            Rect room = ((RectTransform)transform).rect;
            float scale = Mathf.Min(1f, (room.width - ScreenEdge) / panel.sizeDelta.x, (room.height - ScreenEdge) / panel.sizeDelta.y);
            panel.localScale = new Vector3(scale, scale, 1f);
        }

        // The kind whose picture stands for all that share a place.
        private static WeaponKind Face(WeaponKind[] group) => group.Where(kind => WeaponCatalog.Of(kind.Type).LeadsGroup).DefaultIfEmpty(group[0]).First();

        private int PlaceOf(WeaponKind kind) => Array.FindIndex(groups, group => group.Contains(kind));

        // Where dual wielding is turned off, pairs made before that can still be worked on.
        private bool IsOffered(WeaponKind kind) => kind.Dual == false || ValConfig.DualWielding.Value || kind == chosen.Kind || carried[kind].Any();

        // Each station opens where it was left.
        private void TurnTo(Station at) {
            station = at;
            groups = WeaponCatalog.Groups[at].ToArray();
            title.text = Localization.instance.Localize(at.NameToken);
            if (chosen.Definition.Station != at) { TakeUp(openedAt.TryGetValue(at, out WeaponKind kind) ? kind : Face(groups[0])); }
        }

        // The first pair of a type starts as two of the single weapon that was open.
        private void TakeUp(WeaponKind kind) {
            left[chosen.Kind] = (picked, chosen);
            WeaponBuild start = kind.Type == chosen.Type ? chosen : WeaponBuild.Default(kind.Type, PartMaterial.Bronze);
            (picked, chosen) = left.TryGetValue(kind, out (ItemDrop.ItemData, WeaponBuild) kept) ? kept : (null, start.Paired(kind.Dual));
        }

        private void Turn(WeaponKind kind) {
            opened[groups[PlaceOf(kind)]] = openedAt[station] = kind;
            if (kind == chosen.Kind) { return; }
            TakeUp(kind);
            focus = null;
            choosing = null;
            Refresh();
        }

        private void Pick(ItemDrop.ItemData weapon) {
            picked = weapon;
            if (weapon != null && Conversions.TryGet(weapon, out chosen) == false) { WeaponItems.TryGetBuild(weapon, out chosen); }
            focus = null;
            choosing = null;
            Refresh();
        }

        private void Choose(WeaponBuild build, int? part) {
            chosen = build;
            focus = part;
            Refresh();
        }

        private void OpenSlot(int slot) {
            slotOpen = slot;
            hovered = null;
            Refresh();
        }

        // Opens a row's list, or with none goes back to the rows.
        private void Choosing(int? row) {
            int? was = choosing;
            choosing = row;
            slotOpen = 0;
            hovered = null;
            focus = row is int one ? one == Extra ? chosen.Definition.TakesGem ? chosen.Definition.GemPartOf(chosen) : (int?)null : one : null;
            Refresh();
            if (row != null) { materials.verticalNormalizedPosition = 1f; }
            if (ZInput.IsGamepadActive()) {
                GameObject selected = row == null ? Row(was ?? 0).Open.gameObject : tiles.Take(options.Count).FirstOrDefault(tile => tile.Button.interactable)?.gameObject;
                EventSystem.current.SetSelectedGameObject(selected);
            }
        }

        private void Work() {
            if (Time.unscaledTime < workedAt + WorkPause) { return; }
            ItemDrop.ItemData made = current.Do(player, forge);
            if (made == null) {
                if (fetching == null && current.Ready(player, forge) == false) { fetching = (picked, chosen, Time.unscaledTime + FetchPatience); }
                return;
            }
            fetching = null;
            workedAt = Time.unscaledTime;
            Pick(made);
        }

        // Tries the work again until its materials are here, unless the player has turned to something else.
        private void Fetch() {
            (ItemDrop.ItemData item, WeaponBuild build, float until) = fetching.Value;
            if (item != picked || build != chosen) {
                fetching = null;
            } else if (Time.unscaledTime > until) {
                fetching = null;
                player.Message(MessageHud.MessageType.Center, "$DA_storage_waiting");
            } else {
                Work();
            }
        }

        private void Repair() {
            ForgeWork.Repair(player, forge, picked);
            Refresh();
        }

        private PartRow Row(int row) => row < Extra ? parts[row] : chosen.Definition.TakesGem ? gem : paint;

        private void Refresh() {
            stale = false;
            chests = LinkedChests.Stamp(forge);
            forgeLevels = Station.LevelsOf(forge);
            carried = player.GetInventory().GetAllItems()
                .Select(item => (Item: item, Ours: WeaponItems.TryGetBuild(item, out WeaponBuild build) || Conversions.TryGet(item, out build), build.Kind))
                .Where(entry => entry.Ours).OrderBy(entry => Conversions.TryGet(entry.Item, out _)).ToLookup(entry => entry.Kind, entry => entry.Item);
            ShowColumn();
            ShowWeapons();
            bool converts = Conversions.TryGet(picked, out WeaponBuild design);
            // It is converted as it is designed; its parts can be swapped after.
            if (converts) { (chosen, choosing) = (design, null); }
            ShowParts();
            ShowPicker();
            for (int row = 0; row <= Extra; row++) { Row(row).Open.interactable = converts == false; }

            WeaponBuild now = default;
            bool changed = picked != null && WeaponItems.TryGetBuild(picked, out now) && now != chosen;
            bool upgrade = picked != null && converts == false && changed == false;
            bool finished = upgrade && picked.m_quality >= picked.m_shared.m_maxQuality;
            current = picked == null ? ForgeWork.New(chosen) : converts ? ForgeWork.Convert(picked, chosen) : changed || finished ? ForgeWork.Change(picked, now, chosen) : ForgeWork.Upgrade(picked, chosen);
            ShowStats(picked == null ? null : converts ? WeaponStats.Vanilla(picked, chosen) : WeaponCompiler.Get(now));
            stage.Show(chosen, current.Quality, focus);
            ShowPrice();

            string kind = picked == null ? station.NameToken + "_make" : converts ? "$vae_forge_convert" : upgrade ? "$vae_forge_upgrade" : "$vae_forge_change";
            workText.text = Localization.instance.Localize(kind);
            string reason = WeaponItems.IsUnreadable(picked) ? "$vae_forge_unreadable" : finished ? "$vae_forge_finished" : upgrade || converts || KnowsChanges(now) ? current.Problem(player, forge) : "$vae_forge_unknown";
            problem.text = Localization.instance.Localize(reason ?? "");
            work.interactable = reason == null;
            repair.gameObject.SetActive(converts == false && ForgeWork.CanRepair(picked));
        }

        private void ShowColumn() {
            int open = PlaceOf(chosen.Kind);
            for (int i = 0; i < typeSlots.Count; i++) {
                typeSlots[i].gameObject.SetActive(i < groups.Length);
                if (i >= groups.Length) { continue; }
                CompiledWeapon face = WeaponCompiler.Get(WeaponBuild.Default(Face(groups[i]).Type, PartMaterial.Iron));
                WeaponIcons.Request(face);
                int count = groups[i].Sum(kind => carried[kind].Count());
                typeSlots[i].Set(face.Shared.m_icons[0], count == 0 ? "" : count.ToString(), Color.white, WeaponCatalog.Of(groups[i][0].Type).GroupToken, i == open);
            }
            WeaponKind[] tabs = groups[open];
            for (int i = 0; i < shapeSlots.Count; i++) {
                bool shown = tabs.Count(IsOffered) > 1 && i < tabs.Length && IsOffered(tabs[i]);
                shapeSlots[i].gameObject.SetActive(shown);
                if (shown == false) { continue; }
                WeaponDefinition weapon = WeaponCatalog.Of(tabs[i].Type);
                string shape = weapon.ComesDual == false ? weapon.Type.ToString() : tabs[i].Dual ? "dual" : "single";
                shapeSlots[i].Set(null, $"$vae_shape_{shape}".ToLowerInvariant(), Color.white, weapon.NameToken + Suffix(tabs[i]), tabs[i] == chosen.Kind);
            }
            typeTitle.text = Localization.instance.Localize(chosen.Definition.GroupToken);
        }

        // Of the texts that a pair has its own of.
        private static string Suffix(WeaponKind kind) => kind.Dual ? "_dual" : "";

        private void ShowWeapons() {
            List<ItemDrop.ItemData> weapons = carried[chosen.Kind].ToList();
            if (picked != null && weapons.Contains(picked) == false) { picked = null; }
            newWeapon.Set(null, $"$vae_forge_new_{chosen.Type}{Suffix(chosen.Kind)}".ToLowerInvariant(), Color.white, "", chosen: picked == null);
            Fill(weaponSlots, weaponTemplate, weapons.Count);
            for (int i = 0; i < weapons.Count; i++) {
                ItemDrop.ItemData weapon = weapons[i];
                weaponSlots[i].Set(weapon.GetIcon(), $"{weapon.m_shared.m_name} {weapon.m_quality}", weapon != picked && Conversions.TryGet(weapon, out _) ? convertible : Color.white, weapon.GetTooltip(), weapon == picked);
                weaponSlots[i].Button.onClick.RemoveAllListeners();
                weaponSlots[i].Button.onClick.AddListener(() => Pick(weapon));
            }
        }

        private void ShowTooltips() {
            detailed = WeaponTooltip.Detailed;
            List<ItemDrop.ItemData> weapons = carried[chosen.Kind].ToList();
            for (int i = 0; i < weapons.Count; i++) { UiStyle.Tooltip(weaponSlots[i].gameObject, weapons[i].GetTooltip()); }
        }

        private void ShowParts() {
            foreach (int part in chosen.Parts) {
                WeaponComponent component = chosen.Component(part);
                restingEffects[part] = chosen.Definition.EffectOf(chosen, part);
                restingStats[part] = MaterialText(component, chosen[part], chosen[part].Material);
                parts[part].SetText(component.NameToken, component.ShapeToken(chosen[part].Style), restingEffects[part], restingStats[part]);
            }
            restingEffects[Extra] = "";
            if (chosen.Definition.TakesGem) {
                restingStats[Extra] = GemText(chosen.Gem);
                gem.SetText("$vae_gem", WeaponCatalog.NameToken(chosen.Gem), "", restingStats[Extra]);
                gem.Show(chosen.Gem == Gem.None ? null : WeaponItems.IconOf(chosen.Gem));
            } else if (chosen.Definition.TakesPaint) {
                restingStats[Extra] = "";
                paint.SetText("$vae_paint", ShieldPaints.Name(chosen.Paint), "", "");
                paint.Show(ShieldPaints.Swatch(chosen.Paint));
            }
        }

        // Everything a part is made of, and what its first material gives it, with how far each number is from the material
        // the part has.
        private static string MaterialText(WeaponComponent component, PartChoice choice, PartMaterial against) =>
            $"<color=orange>{string.Join(", ", choice.Materials.Select(material => material.NameToken))}</color>   " +
            WeaponStats.Line(WeaponStats.Of(component, choice.Style, choice.Material), choice.Material == against ? null : WeaponStats.Of(component, choice.Style, against));

        private static string GemText(Gem gem) {
            string name = WeaponCatalog.NameToken(gem);
            return gem == Gem.None ? "" : $"<color=orange>{name}</color>   {name}_effect";
        }

        // Every row but the one whose list is open hides while it is, and that one moves to the top.
        private void ShowPicker() {
            bool extra = chosen.Definition.TakesGem || chosen.Definition.TakesPaint;
            for (int row = 0; row <= Extra; row++) {
                ((RectTransform)Row(row).transform).anchoredPosition = homes[choosing == row ? 0 : row == Extra ? chosen.Parts.Length : row];
                Row(row).gameObject.SetActive((choosing == null || choosing == row) && (row == Extra ? extra : row < chosen.Parts.Length));
            }
            (chosen.Definition.TakesGem ? paint : gem).gameObject.SetActive(false);
            picker.SetActive(choosing != null);
            if (choosing is not int open) { return; }

            options.Clear();
            if (open < Extra) {
                WeaponComponent component = chosen.Component(open);
                PartChoice now = chosen[open];
                WeaponBuild[] shapes = Enumerable.Range(0, component.Shapes.Count).Select(shape => chosen.With(open, InShape(open, shape))).ToArray();
                while (shapeTextures.Count < shapes.Length) { shapeTextures.Add(new RenderTexture(ShapePicture, ShapePicture, 24) { antiAliasing = 4 }); }
                if (shapesDrawn != (open, chosen)) {
                    shapesDrawn = (open, chosen);
                    stage.DrawShapes(open, shapes, shapeTextures.Take(shapes.Length).ToArray());
                }
                // What the weapon was made with can always be gone back to.
                PartChoice own = picked != null && WeaponItems.TryGetBuild(picked, out WeaponBuild made) ? made[open] : now;
                bool Opened(int level) => ForgeWork.IsFree(player) || forgeLevels.Contains(level);
                // The plain shape first, which the stats' changes are measured from, then in the order the add-ons open them.
                foreach (int shape in Enumerable.Range(0, shapes.Length).OrderBy(shape => shape == component.Plain ? 0 : ForgeWork.LevelFor(WeaponSettings.Style(component, shape)))) {
                    WeaponBuild build = shapes[shape];
                    PartStyle style = WeaponSettings.Style(build, open);
                    bool opened = Opened(ForgeWork.LevelFor(style));
                    if (shape != now.Style && shape != own.Style && (opened == false || ForgeWork.Knows(player, style) == false)) {
                        options.Add(Option.Unknown("$vae_forge_shapes"));
                        continue;
                    }
                    options.Add(new Option("$vae_forge_shapes", null, component.ShapeToken(shape), shape == now.Style, MaterialText(component, build[open], now.Material),
                        () => Choose(build, open), picture: shapeTextures[shape], effect: build.Definition.EffectOf(build, open), isShort: opened == false || (style.Items != null && Short(build, style.Items.Keys))));
                }
                // What the shape is made of. The one chosen here is the one the materials below are for.
                IReadOnlyList<MaterialSlot> slots = component.SlotsOf(now);
                slotOpen = Mathf.Min(slotOpen, slots.Count - 1);
                for (int i = 0; i < slots.Count && slots.Count > 1; i++) {
                    int slot = i;
                    options.Add(new Option("$vae_forge_materials", WeaponItems.IconOf(now[slot]), slots[slot].NameToken, slot == slotOpen,
                        $"{slots[slot].NameToken}: <color=orange>{now[slot].NameToken}</color>", () => OpenSlot(slot)));
                }
                MaterialSlot filling = slots[slotOpen];
                foreach (PartMaterial material in WeaponCatalog.Materials.Where(filling.Takes)) {
                    string kind = material.Kind == MaterialKind.Metal ? "$vae_forge_metals" : "$vae_forge_others";
                    if (ForgeWork.Knows(player, component, filling, material) == false) {
                        options.Add(Option.Unknown(kind));
                        continue;
                    }
                    bool opened = Opened(ForgeWork.LevelFor(material));
                    if (opened == false && material != now[slotOpen] && own.Materials.Contains(material) == false) {
                        options.Add(new Option(kind, WeaponItems.IconOf(material), material.NameToken, false, null, null, isShort: true));
                        continue;
                    }
                    WeaponBuild build = chosen.With(open, now.With(slotOpen, material));
                    options.Add(new Option(kind, WeaponItems.IconOf(material), material.NameToken, material == now[slotOpen],
                        MaterialText(component, build[open], now.Material), () => Choose(build, open), isShort: opened == false || Short(build, WeaponSettings.Cost(component, filling, material).Keys)));
                }
            } else if (chosen.Definition.TakesGem) {
                foreach (Gem option in WeaponCatalog.Gems) {
                    if (ForgeWork.Knows(player, option) == false) {
                        options.Add(Option.Unknown("$vae_gem"));
                        continue;
                    }
                    WeaponBuild build = chosen.With(option);
                    string item = WeaponSettings.Stats(option)?.Item;
                    options.Add(new Option("$vae_gem", option == Gem.None ? null : WeaponItems.IconOf(option), WeaponCatalog.NameToken(option), option == chosen.Gem, GemText(option), () => Choose(build, build.Definition.GemPartOf(build)),
                        GemMarks.Of(option) is GemMark mark ? mark.GetTooltipString() : "", isShort: item != null && Short(build, new[] { item })));
                }
            } else {
                for (int i = 0; i <= ShieldPaints.Count; i++) {
                    int option = i;
                    options.Add(new Option("$vae_paint", ShieldPaints.Swatch(option), ShieldPaints.Name(option), option == chosen.Paint, "", () => Choose(chosen.Painted(option), null)));
                }
            }

            Fill(tiles, materialTemplate, options.Count);
            List<string> kinds = options.Select(option => option.Kind).Distinct().ToList();
            while (kindLabels.Count < kinds.Count) { kindLabels.Add(Instantiate(kindTemplate, kindTemplate.transform.parent)); }
            for (int i = 0; i < kindLabels.Count; i++) { kindLabels[i].gameObject.SetActive(i < kinds.Count); }
            int columns = Mathf.Max(1, (int)((materials.viewport.rect.width - KindWidth - ListEdge * 2f + TileGap) / (TileWidth + TileGap)));
            float top = ListEdge;
            int tile = 0;
            for (int kind = 0; kind < kinds.Count; kind++) {
                Place(kindLabels[kind].rectTransform, ListEdge, top, KindWidth - 8f, TileHeight);
                kindLabels[kind].text = Localization.instance.Localize(kinds[kind]);
                int count = 0;
                for (; tile < options.Count && options[tile].Kind == kinds[kind]; tile++, count++) {
                    Place((RectTransform)tiles[tile].transform, ListEdge + KindWidth + count % columns * (TileWidth + TileGap), top + count / columns * (TileHeight + TileGap), TileWidth, TileHeight);
                    ShowTile(tile);
                }
                top += (count + columns - 1) / columns * (TileHeight + TileGap);
            }
            materials.content.sizeDelta = new Vector2(materials.content.sizeDelta.x, top - TileGap + ListEdge);
            Hovered(hovered);
        }

        private void ShowTile(int index) {
            Option option = options[index];
            ItemSlot tile = tiles[index];
            // A grey name is hard to read on the chosen tile's highlight.
            if (option.Known) { tile.Set(option.Icon, option.Name, option.Short && option.Chosen == false ? faint : Color.white, option.Tooltip, option.Chosen, option.Picture, option.Short); }
            else { tile.SetUnknown(faint); }
            tile.Button.interactable = option.Take != null;
            tile.Button.onClick.RemoveAllListeners();
            tile.Button.onClick.AddListener(() => option.Take?.Invoke());
            Hover hover = tile.GetComponent<Hover>();
            if (hover == null) { hover = tile.gameObject.AddComponent<Hover>(); }
            hover.Changed = over => Hovered(over ? index : hovered == index ? null : hovered);
        }

        // Whether the player has less of any of these items than the work would cost with the build chosen.
        private bool Short(WeaponBuild build, ICollection<string> items) {
            if (ForgeWork.IsFree(player)) { return false; }
            WeaponBuild now = default;
            if (picked != null && WeaponItems.TryGetBuild(picked, out now) == false) { return false; }
            ForgeWork work = picked == null ? ForgeWork.New(build) : ForgeWork.Change(picked, now, build);
            return work.Price.Any(cost => items.Contains(cost.m_resItem.name) && ForgeWork.Has(player, forge, cost) == false);
        }

        private void Hovered(int? index) {
            hovered = index;
            if (choosing is not int open) { return; }
            Option? over = hovered is int one && one < options.Count ? options[one] : null;
            Row(open).SetStats(over?.Effect ?? restingEffects[open], over?.Stats ?? restingStats[open]);
        }

        private static void Place(RectTransform box, float x, float y, float width, float height) {
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0f, 1f);
            box.anchoredPosition = new Vector2(x, -y);
            box.sizeDelta = new Vector2(width, height);
        }

        // before: what the weapon worked on is now, or null for a new one.
        private void ShowStats(CompiledWeapon before) {
            CompiledWeapon compiled = WeaponCompiler.Get(chosen);
            weaponName.text = Localization.instance.Localize(compiled.Shared.m_name);
            weaponInfo.text = Localization.instance.Localize("$item_quality") + $": {current.Quality}";
            dualNote.text = chosen.Definition.ComesDual ? DualWield.HowTo(chosen.Type) : "";
            Vector2 room = new Vector2(0f, dualNote.text == "" ? 0f : NoteHeight);
            (weaponList.anchoredPosition, weaponList.sizeDelta) = (listHome - room, listSize - room);
            (string names, string values, string changes) = WeaponStats.Compare(compiled, current.Quality, before, picked?.m_quality ?? 1, WeaponCompiler.Plain(chosen));
            statNames.text = Localization.instance.Localize(names);
            statValues.text = Localization.instance.Localize(values);
            statChanges.text = Localization.instance.Localize(changes);
            // The names shrink to fit when there are many, and the other columns have to stay beside them.
            statNames.ForceMeshUpdate();
            statValues.fontSize = statChanges.fontSize = statNames.fontSize;
        }

        // Parts a weapon already has may be of materials the player has yet to find: it can come from someone else.
        private bool KnowsChanges(WeaponBuild now) {
            return chosen.Parts.All(part => KnowsPart(chosen.Component(part), chosen[part], picked == null ? default : now[part])) && (chosen.Gem == now.Gem || ForgeWork.Knows(player, chosen.Gem));
        }

        private bool KnowsPart(WeaponComponent component, PartChoice part, PartChoice had) {
            IReadOnlyList<MaterialSlot> slots = component.SlotsOf(part);
            return Enumerable.Range(0, slots.Count).All(slot => had.Materials.Contains(part[slot]) || ForgeWork.Knows(player, component, slots[slot], part[slot]));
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
                int stored = LinkedChests.Count(forge, name), held = player.GetInventory().CountItems(name) + stored;
                Color color = amount < 0 ? returned : free || ForgeWork.Has(player, forge, current.Price[i]) ? Color.white : missing;
                priceSlots[i].Set(item.m_itemData.GetIcon(), amount < 0 ? $"+{-amount}" : $"{held}/{amount}", color,
                    amount < 0 ? name + " $vae_forge_returned" : stored > 0 ? name + "\n" + Localization.instance.Localize("$DA_storage_count", stored.ToString()) : name);
            }
        }

        private static void Fill(List<ItemSlot> slots, ItemSlot template, int count) {
            while (slots.Count < count) { slots.Add(Instantiate(template, template.transform.parent)); }
            for (int i = 0; i < slots.Count; i++) { slots[i].gameObject.SetActive(i < count); }
        }
    }
}
