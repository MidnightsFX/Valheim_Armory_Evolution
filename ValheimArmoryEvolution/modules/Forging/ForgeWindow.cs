using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // The forge's window: at the far left the types of weapon under the name of the one being worked on, then the weapon as
    // chosen with the player's weapons of that type below it, and at the right a row for each part, its stats and its price.
    // Shields share one place in the column, with a tab for each shape above the picture, and so do bows and crossbows. A
    // part's picture opens, in place of the rows, a list of the part's shapes and of the materials it comes in, which stays
    // open until the player goes back. The one main button forges a new weapon, puts changed parts on the picked one, or
    // upgrades it when nothing is changed. Dragging on the picture of the weapon turns it, and a button in its corner stops
    // it turning by itself. Laid out in VAEUnity (VAE_ForgeWindow), but for that button.
    internal class ForgeWindow : MonoBehaviour {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button backdrop;
        [SerializeField] private Button close;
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
        private const int Extra = 4;

        private static readonly Color missing = new Color(1f, 0.42f, 0.3f), returned = new Color(0.5f, 0.83f, 0.37f), faint = new Color(0.6f, 0.6f, 0.6f);
        // The items whose pictures stand for the materials.
        private static readonly Dictionary<PartMaterial, string> swatchItems = new Dictionary<PartMaterial, string> {
            { PartMaterial.Bronze, "Bronze" }, { PartMaterial.Iron, "Iron" }, { PartMaterial.Silver, "Silver" }, { PartMaterial.BlackMetal, "BlackMetal" },
            { PartMaterial.Mistlands, "Eitr" }, { PartMaterial.Flametal, "FlametalNew" }, { PartMaterial.Embersteel, "VAE_Embersteel" }, { PartMaterial.Gold, "Gold" },
            { PartMaterial.Wood, "Wood" }, { PartMaterial.Corewood, "RoundLog" }, { PartMaterial.Finewood, "FineWood" }, { PartMaterial.AncientBark, "ElderBark" },
            { PartMaterial.TarredWood, "Tar" }, { PartMaterial.YggdrasilWood, "YggdrasilWood" }, { PartMaterial.Ashwood, "Blackwood" }, { PartMaterial.Timberwood, "Frostwood" },
            { PartMaterial.Bone, "BoneFragments" }, { PartMaterial.WitheredBone, "WitheredBone" }, { PartMaterial.UndeadBjornRibcage, "UndeadBjornRibcage" }, { PartMaterial.CharredBone, "CharredBone" },
            { PartMaterial.Chitin, "Chitin" }, { PartMaterial.Carapace, "Carapace" }, { PartMaterial.SerpentScale, "SerpentScale" },
            { PartMaterial.DeerHide, "DeerHide" }, { PartMaterial.BearHide, "BjornHide" }, { PartMaterial.TrollHide, "TrollHide" }, { PartMaterial.RedJute, "JuteRed" },
            { PartMaterial.Linen, "LinenThread" }, { PartMaterial.BlueJute, "JuteBlue" }, { PartMaterial.MorgenSinew, "MorgenSinew" }, { PartMaterial.MooseSinew, "MooseSinew" },
        };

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
        private Player player;
        private WeaponPreview stage;
        private RenderTexture stageTexture;
        private readonly RenderTexture[] partTextures = new RenderTexture[WeaponBuild.Parts.Length];
        private readonly List<RenderTexture> shapeTextures = new List<RenderTexture>();
        // The part and the build the shapes' pictures were last drawn for.
        private (int Part, WeaponBuild Build)? shapesDrawn;
        private ItemDrop.ItemData picked;
        private WeaponBuild chosen = WeaponBuild.Default(WeaponType.Sword, PartMaterial.Bronze);
        // What was being worked on when the player turned to another type.
        private readonly Dictionary<WeaponType, (ItemDrop.ItemData Picked, WeaponBuild Chosen)> left = new Dictionary<WeaponType, (ItemDrop.ItemData, WeaponBuild)>();
        // The weapon type each place in the column shows, and the one it opens.
        private readonly WeaponDefinition[] faces = WeaponCatalog.Groups.Select(group => group.FirstOrDefault(weapon => weapon.LeadsGroup) ?? group[0]).ToArray();
        private readonly WeaponType[] opened = new WeaponType[WeaponCatalog.Groups.Count];
        // The player's forged weapons, of every type.
        private ILookup<WeaponType, ItemDrop.ItemData> carried;
        private ForgeWork current;
        private bool stale;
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
            instance.gameObject.SetActive(true);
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
            Fill(typeSlots, typeTemplate, WeaponCatalog.Groups.Count);
            for (int i = 0; i < typeSlots.Count; i++) {
                int place = i;
                opened[place] = faces[place].Type;
                typeSlots[i].Button.onClick.AddListener(() => Turn(opened[place]));
            }
            Fill(shapeSlots, shapeTemplate, WeaponCatalog.Groups.Max(group => group.Count));
            for (int i = 0; i < shapeSlots.Count; i++) {
                int tab = i;
                shapeSlots[i].Button.onClick.AddListener(() => Turn(WeaponCatalog.Groups[PlaceOf(chosen.Type)][tab].Type));
            }
            foreach (int part in WeaponBuild.Parts) {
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
            IReadOnlyList<MaterialSlot> had = component.SlotsOf(now.Style), slots = component.SlotsOf(shape);
            PartMaterial[] of = new PartMaterial[slots.Count];
            for (int slot = 0; slot < slots.Count; slot++) {
                MaterialSlot wanted = slots[slot];
                int kept = Enumerable.Range(0, had.Count).Where(one => wanted.Takes(now[one])).OrderBy(one => had[one].Name != wanted.Name).DefaultIfEmpty(-1).First();
                if (kept >= 0) {
                    of[slot] = now[kept];
                    continue;
                }
                PartMaterial[] taken = WeaponCatalog.Materials.Where(wanted.Takes).ToArray();
                of[slot] = taken.Prepend(WeaponCatalog.Beside(now.Material, wanted.Kinds)).Where(material => ForgeWork.Knows(player, component, wanted, material)).DefaultIfEmpty(taken[0]).First();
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
            stage = WeaponPreview.Create(stageTexture, partTextures);
            shapesDrawn = null;
            stage.Paused = paused;
            Fit();
            Pick(player.GetInventory().ContainsItem(picked) ? picked : null);
            if (ZInput.IsGamepadActive()) { EventSystem.current.SetSelectedGameObject(newWeapon.Button.gameObject); }
        }

        private void OnDisable() {
            if (player == null) { return; }
            GUIManager.BlockInput(false);
            player.m_zanim.SetInt("crafting", 0);
            player.GetInventory().m_onChanged -= Changed;
            WeaponIcons.Drawn -= Changed;
            Destroy(stage.gameObject);
            UITooltip.HideTooltip();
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
            if (stale) { Refresh(); }
        }

        // The window is laid out larger than the smallest screens at the largest GUI scale, where it shrinks to fit.
        private void Fit() {
            Rect room = ((RectTransform)transform).rect;
            float scale = Mathf.Min(1f, (room.width - ScreenEdge) / panel.sizeDelta.x, (room.height - ScreenEdge) / panel.sizeDelta.y);
            panel.localScale = new Vector3(scale, scale, 1f);
        }

        private static int PlaceOf(WeaponType type) {
            int place = 0;
            while (WeaponCatalog.Groups[place].Contains(WeaponCatalog.Of(type)) == false) { place++; }
            return place;
        }

        private void Turn(WeaponType type) {
            opened[PlaceOf(type)] = type;
            if (type == chosen.Type) { return; }
            left[chosen.Type] = (picked, chosen);
            (picked, chosen) = left.TryGetValue(type, out (ItemDrop.ItemData, WeaponBuild) kept) ? kept : (null, WeaponBuild.Default(type, PartMaterial.Bronze));
            focus = null;
            choosing = null;
            Refresh();
        }

        private void Pick(ItemDrop.ItemData weapon) {
            picked = weapon;
            if (weapon != null) { WeaponItems.TryGetBuild(weapon, out chosen); }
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
            focus = row is int one ? one == Extra ? chosen.Definition.TakesGem ? chosen.Definition.GemPart : (int?)null : one : null;
            Refresh();
            if (row != null) { materials.verticalNormalizedPosition = 1f; }
            if (ZInput.IsGamepadActive()) {
                GameObject selected = row == null ? Row(was ?? 0).Open.gameObject : tiles.Take(options.Count).FirstOrDefault(tile => tile.Button.interactable)?.gameObject;
                EventSystem.current.SetSelectedGameObject(selected);
            }
        }

        private void Work() {
            ItemDrop.ItemData made = current.Do(player, forge);
            if (made != null) { Pick(made); }
        }

        private void Repair() {
            ForgeWork.Repair(player, forge, picked);
            Refresh();
        }

        private PartRow Row(int row) => row < Extra ? parts[row] : chosen.Definition.TakesGem ? gem : paint;

        private void Refresh() {
            stale = false;
            carried = player.GetInventory().GetAllItems()
                .Select(item => (Item: item, Ours: WeaponItems.TryGetBuild(item, out WeaponBuild build), build.Type))
                .Where(entry => entry.Ours).ToLookup(entry => entry.Type, entry => entry.Item);
            ShowColumn();
            ShowWeapons();
            ShowParts();
            ShowPicker();

            WeaponBuild now = default;
            bool changed = picked != null && WeaponItems.TryGetBuild(picked, out now) && now != chosen;
            bool upgrade = picked != null && changed == false;
            bool finished = upgrade && picked.m_quality >= picked.m_shared.m_maxQuality;
            current = picked == null ? ForgeWork.New(chosen) : changed || finished ? ForgeWork.Change(picked, now, chosen) : ForgeWork.Upgrade(picked, chosen);
            ShowStats(now);
            stage.Show(chosen, current.Quality, focus);
            ShowPrice();

            string title = picked == null ? "$vae_forge_make" : upgrade ? "$vae_forge_upgrade" : "$vae_forge_change";
            workText.text = Localization.instance.Localize(title);
            string reason = finished ? "$vae_forge_finished" : upgrade || KnowsChanges(now) ? current.Problem(player, forge) : "$vae_forge_unknown";
            problem.text = Localization.instance.Localize(reason ?? "");
            work.interactable = reason == null;
            repair.gameObject.SetActive(ForgeWork.CanRepair(picked));
        }

        private void ShowColumn() {
            int open = PlaceOf(chosen.Type);
            for (int i = 0; i < typeSlots.Count; i++) {
                CompiledWeapon face = WeaponCompiler.Get(WeaponBuild.Default(faces[i].Type, PartMaterial.Iron));
                WeaponIcons.Request(face);
                int count = WeaponCatalog.Groups[i].Sum(weapon => carried[weapon.Type].Count());
                typeSlots[i].Set(face.Shared.m_icons[0], count == 0 ? "" : count.ToString(), Color.white, faces[i].GroupToken, i == open);
            }
            IReadOnlyList<WeaponDefinition> tabs = WeaponCatalog.Groups[open];
            for (int i = 0; i < shapeSlots.Count; i++) {
                bool shown = tabs.Count > 1 && i < tabs.Count;
                shapeSlots[i].gameObject.SetActive(shown);
                if (shown) { shapeSlots[i].Set(null, $"$vae_shape_{tabs[i].Type}".ToLowerInvariant(), Color.white, tabs[i].NameToken, tabs[i].Type == chosen.Type); }
            }
            typeTitle.text = Localization.instance.Localize(faces[open].GroupToken);
        }

        private void ShowWeapons() {
            List<ItemDrop.ItemData> weapons = carried[chosen.Type].ToList();
            if (picked != null && weapons.Contains(picked) == false) { picked = null; }
            newWeapon.Set(null, $"$vae_forge_new_{chosen.Type}".ToLowerInvariant(), Color.white, "", chosen: picked == null);
            Fill(weaponSlots, weaponTemplate, weapons.Count);
            for (int i = 0; i < weapons.Count; i++) {
                ItemDrop.ItemData weapon = weapons[i];
                weaponSlots[i].Set(weapon.GetIcon(), $"{weapon.m_shared.m_name} {weapon.m_quality}", Color.white, weapon.GetTooltip(), weapon == picked);
                weaponSlots[i].Button.onClick.RemoveAllListeners();
                weaponSlots[i].Button.onClick.AddListener(() => Pick(weapon));
            }
        }

        private void ShowParts() {
            foreach (int part in WeaponBuild.Parts) {
                WeaponComponent component = chosen.Component(part);
                restingEffects[part] = WeaponStats.Describe(WeaponSettings.Style(chosen, part));
                restingStats[part] = MaterialText(component, chosen[part], chosen[part].Material);
                parts[part].SetText(component.NameToken, component.ShapeToken(chosen[part].Style), restingEffects[part], restingStats[part]);
            }
            restingEffects[Extra] = "";
            if (chosen.Definition.TakesGem) {
                restingStats[Extra] = GemText(chosen.Gem);
                gem.SetText("$vae_gem", WeaponCatalog.NameToken(chosen.Gem), "", restingStats[Extra]);
                gem.Show(GemIcon(chosen.Gem));
            } else {
                restingStats[Extra] = "";
                paint.SetText("$vae_paint", ShieldPaints.Name(chosen.Paint), "", "");
                paint.Show(ShieldPaints.Swatch(chosen.Paint));
            }
        }

        // Everything a part is made of, and what its first material gives it, with how far each number is from the material
        // the part has.
        private static string MaterialText(WeaponComponent component, PartChoice choice, PartMaterial against) =>
            $"<color=orange>{string.Join(", ", choice.Materials.Select(WeaponCatalog.NameToken))}</color>   " +
            WeaponStats.Line(WeaponStats.Of(component, choice.Material), choice.Material == against ? null : WeaponStats.Of(component, against));

        private static string GemText(Gem gem) {
            string name = WeaponCatalog.NameToken(gem);
            return gem == Gem.None ? "" : $"<color=orange>{name}</color>   {name}_effect";
        }

        private static Sprite GemIcon(Gem gem) => gem == Gem.None ? null : WeaponItems.SharedOf(WeaponSettings.Stats(gem).Item).m_icons[0];

        // Every row but the one whose list is open hides while it is, and that one moves to the top.
        private void ShowPicker() {
            for (int row = 0; row <= Extra; row++) {
                ((RectTransform)Row(row).transform).anchoredPosition = choosing == row ? homes[0] : homes[row];
                Row(row).gameObject.SetActive(choosing == null || choosing == row);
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
                // The plain shape first: the stats' changes are measured from it.
                foreach (int shape in Enumerable.Range(0, shapes.Length).OrderBy(shape => shape != component.Plain)) {
                    WeaponBuild build = shapes[shape];
                    options.Add(new Option("$vae_forge_shapes", null, component.ShapeToken(shape), shape == now.Style, MaterialText(component, build[open], now.Material),
                        () => Choose(build, open), picture: shapeTextures[shape], effect: WeaponStats.Describe(WeaponSettings.Style(build, open))));
                }
                // What the shape is made of. The one chosen here is the one the materials below are for.
                IReadOnlyList<MaterialSlot> slots = component.SlotsOf(now.Style);
                slotOpen = Mathf.Min(slotOpen, slots.Count - 1);
                for (int i = 0; i < slots.Count && slots.Count > 1; i++) {
                    int slot = i;
                    options.Add(new Option("$vae_forge_materials", WeaponItems.SharedOf(swatchItems[now[slot]]).m_icons[0], slots[slot].NameToken, slot == slotOpen,
                        $"{slots[slot].NameToken}: <color=orange>{WeaponCatalog.NameToken(now[slot])}</color>", () => OpenSlot(slot)));
                }
                MaterialSlot filling = slots[slotOpen];
                foreach (PartMaterial material in WeaponCatalog.Materials.Where(filling.Takes)) {
                    string kind = WeaponCatalog.KindOf(material) == MaterialKind.Metal ? "$vae_forge_metals" : "$vae_forge_others";
                    if (ForgeWork.Knows(player, component, filling, material) == false) {
                        options.Add(Option.Unknown(kind));
                        continue;
                    }
                    WeaponBuild build = chosen.With(open, now.With(slotOpen, material));
                    options.Add(new Option(kind, WeaponItems.SharedOf(swatchItems[material]).m_icons[0], WeaponCatalog.NameToken(material), material == now[slotOpen],
                        MaterialText(component, build[open], now.Material), () => Choose(build, open), isShort: Locked(material) || Short(build, WeaponSettings.Cost(component, filling, material).Keys)));
                }
            } else if (chosen.Definition.TakesGem) {
                foreach (Gem option in WeaponCatalog.Gems) {
                    if (ForgeWork.Knows(player, option) == false) {
                        options.Add(Option.Unknown("$vae_gem"));
                        continue;
                    }
                    WeaponBuild build = chosen.With(option);
                    string item = WeaponSettings.Stats(option)?.Item;
                    options.Add(new Option("$vae_gem", GemIcon(option), WeaponCatalog.NameToken(option), option == chosen.Gem, GemText(option), () => Choose(build, chosen.Definition.GemPart),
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
            tile.Button.onClick.RemoveAllListeners();
            tile.Button.onClick.AddListener(() => option.Take?.Invoke());
            Hover hover = tile.GetComponent<Hover>();
            if (hover == null) { hover = tile.gameObject.AddComponent<Hover>(); }
            hover.Changed = over => Hovered(over ? index : hovered == index ? null : hovered);
        }

        private bool Locked(PartMaterial material) => ForgeWork.IsFree(player) == false && ForgeAddon.LevelOf(forge) < ForgeWork.LevelFor(material);

        // Whether the player carries less of any of these items than the work would cost with the build chosen.
        private bool Short(WeaponBuild build, ICollection<string> items) {
            if (ForgeWork.IsFree(player)) { return false; }
            WeaponBuild now = default;
            if (picked != null && WeaponItems.TryGetBuild(picked, out now) == false) { return false; }
            ForgeWork work = picked == null ? ForgeWork.New(build) : ForgeWork.Change(picked, now, build);
            return work.Price.Any(cost => items.Contains(cost.m_resItem.name) && player.GetInventory().CountItems(cost.m_resItem.m_itemData.m_shared.m_name) < cost.m_amount);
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

        private void ShowStats(WeaponBuild now) {
            CompiledWeapon compiled = WeaponCompiler.Get(chosen);
            weaponName.text = Localization.instance.Localize(compiled.Shared.m_name);
            weaponInfo.text = Localization.instance.Localize("$item_quality") + $": {current.Quality}";
            (string names, string values, string changes) = WeaponStats.Compare(compiled, current.Quality, picked == null ? null : WeaponCompiler.Get(now), picked?.m_quality ?? 1, WeaponCompiler.Plain(chosen));
            statNames.text = Localization.instance.Localize(names);
            statValues.text = Localization.instance.Localize(values);
            statChanges.text = Localization.instance.Localize(changes);
            // The names shrink to fit when there are many, and the other columns have to stay beside them.
            statNames.ForceMeshUpdate();
            statValues.fontSize = statChanges.fontSize = statNames.fontSize;
        }

        // Parts a weapon already has may be of materials the player has yet to find: it can come from someone else.
        private bool KnowsChanges(WeaponBuild now) {
            return WeaponBuild.Parts.All(part => KnowsPart(chosen.Component(part), chosen[part], picked == null ? default : now[part])) && (chosen.Gem == now.Gem || ForgeWork.Knows(player, chosen.Gem));
        }

        private bool KnowsPart(WeaponComponent component, PartChoice part, PartChoice had) {
            IReadOnlyList<MaterialSlot> slots = component.SlotsOf(part.Style);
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
