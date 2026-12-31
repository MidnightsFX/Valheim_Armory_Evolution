using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    internal partial class ForgeWindow {
        private const float StatsWide = 448f, PanelWide = 616f, Edge = 32f, Wood = 10f, Head = 72f, TabsTall = 36f, NameTall = 74f, PriceTall = 194f, FlapStep = 70f, PanelTop = Edge + Head + 4f, DragTurn = 0.35f;

        private static readonly Color wellColor = new Color(0f, 0f, 0f, 0.565f), gold = new Color(1f, 0.807f, 0f);

        private RectTransform root, rail, shelf, panel, tabs, stats, price, bill, board, well, naming, separator, closeFlap, mendFlap, chestFlap, chestSpot;
        private RawImage view;
        private Lines lines;
        private Image stationIcon, weaponIcon, hammer;
        private Button mend;
        private CanvasGroup panelFade;
        private TMP_Text title, weaponName, quality, dualNote, tipName, tipCount, level;
        private Plate layDown, tip, close;
        private Steps scroll, shelfScroll;
        private float scrolled, shelved;
        // How high the board would have to be for all of the stats, and for the open part's lines.
        private float needed, listed;
        // The weapon type under the pointer.
        private int? pointed;

        private Vector2 BoardSize => new Vector2(StatsWide + 2f * Wood + (open == null ? 0f : PanelWide + 8f), Mathf.Min(Tall - 2f * Edge, Mathf.Max(840f, needed, open == null ? 0f : listed)));
        private float WellTop => Head + 4f + (open == null ? TabsTall : 0f);
        private float RowTall => open == null && picked != null ? 74f : 0f;

        private void Build() {
            fade = gameObject.AddComponent<CanvasGroup>();
            view = Kit.Drawn(transform, "Stage", 0f, 0f, 0f);
            RectTransform whole = view.rectTransform;
            (whole.anchorMin, whole.anchorMax, whole.offsetMin, whole.offsetMax) = (Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            view.raycastTarget = true;
            EventTrigger drag = view.gameObject.AddComponent<EventTrigger>();
            On(drag, EventTriggerType.BeginDrag, _ => stage.Held = true);
            On(drag, EventTriggerType.Drag, pointer => stage.Drag(pointer.delta / (view.canvas.scaleFactor * root.localScale.x) * DragTurn, pointer.button == PointerEventData.InputButton.Right));
            On(drag, EventTriggerType.EndDrag, _ => stage.Held = false);
            On(drag, EventTriggerType.PointerClick, pointer => { if (pointer.dragging == false && open != null) { OpenPart(null); } });

            TopShade shade = Kit.Box(transform, "Shade", 0f, 0f, 0f, 0f).gameObject.AddComponent<TopShade>();
            (shade.rectTransform.anchorMin, shade.rectTransform.anchorMax, shade.rectTransform.offsetMin, shade.rectTransform.offsetMax) = (new Vector2(0f, 0.8f), Vector2.one, Vector2.zero, Vector2.zero);
            (shade.color, shade.raycastTarget) = (new Color(0.03f, 0.022f, 0.016f, 0.85f), false);

            root = Kit.Box(transform, "Root", 0f, 0f, 1920f, 1080f);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            lines = Kit.Box(root, "Lines", 0f, 0f, 0f, 0f).gameObject.AddComponent<Lines>();
            lines.rectTransform.anchorMin = lines.rectTransform.anchorMax = lines.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            lines.rectTransform.anchoredPosition = Vector2.zero;
            lines.raycastTarget = false;

            RectTransform name = Kit.Box(root, "Name", 0f, 0f, 0f, 0f);
            tabs = Kit.Box(name, "Tabs", 0f, Edge, 0f, 36f);
            dualNote = Kit.Text(name, "DualNote", -300f, Edge + 42f, 600f, 24f, 16f, Kit.Soft, align: TextAlignmentOptions.Center);

            for (int i = 0; i <= Extra; i++) {
                int part = i;
                Callout one = callouts[i] = new Callout();
                one.Box = Kit.Box(root, "Part" + i, 0f, 0f, 88f, 88f);
                Plate press = one.Box.gameObject.AddComponent<Plate>().Paint(Kit.Clear);
                one.Picture = Kit.Drawn(one.Box, "Picture", 0f, 0f, 0f);
                one.Icon = Kit.Picture(one.Box, "Icon", 0f, 0f, 0f);
                foreach ((RectTransform inside, float edge) in new[] { (one.Picture.rectTransform, 11f), (one.Icon.rectTransform, 14f) }) {
                    (inside.anchorMin, inside.anchorMax, inside.pivot) = (Vector2.zero, Vector2.one, Vector2.one / 2f);
                    (inside.anchoredPosition, inside.sizeDelta) = (Vector2.zero, new Vector2(-2f * edge, -2f * edge));
                }
                one.Slot = new WoodSlot(one.Box, 11f, backed: true);
                one.Fade = one.Box.gameObject.AddComponent<CanvasGroup>();
                Kit.Press(press, () => { if (converts == false) { OpenPart(open == part ? null : part); } }, over => { hot = over ? part : hot == part ? null : hot; if (over == false || open == null) { ShowNumbers(); } });
                if (i < Extra) { partTextures[i] = new RenderTexture(PartPicture, PartPicture, 24) { antiAliasing = 4 }; one.Picture.texture = partTextures[i]; }
            }

            BuildBoard();
            layDown = Kit.Plate(root, "LayDown", 0f, 0f, 150f, 36f, Kit.Dark, Kit.Rim, 1f, new Vector2(0f, 0f));
            Kit.Text(layDown.transform, "Text", 0f, 0f, 150f, 36f, 17f, Kit.Words, align: TextAlignmentOptions.Center).text = Kit.Say("$vae_forge_laydown");
            Kit.Press(layDown, () => stage.LayDown(), over => layDown.Paint(over ? Kit.Warm : Kit.Dark, over ? Kit.Orange : Kit.Rim, 1f));
            rail = Kit.Box(root, "Rail", 0f, 0f, 0f, 0f);
            tip = Kit.Plate(root, "Tip", 0f, 0f, 260f, 50f, new Color(0.09f, 0.066f, 0.047f, 0.98f), Kit.Orange, 1f, blocks: false);
            tipName = Kit.Text(tip.transform, "Name", 18f, 0f, 300f, 50f, 23f, Kit.Words, bold: true);
            tipCount = Kit.Text(tip.transform, "Count", 0f, 0f, 160f, 50f, 17f, Kit.Soft);
            tip.gameObject.SetActive(false);
            selected = new Selected(root);
        }

        // The board on the right, in the shape of the game's crafting panel: the station on top, then the tabs, what is made, its
        // price and the button. With a part open it grows to the left by a list, as the game's has one.
        private void BuildBoard() {
            board = Kit.Box(root, "Board", Edge, Edge, 100f, 100f, Vector2.one);
            GamePieces.Stretched(board, "Darken", "darken_blob", -40f, -40f, -40f, -40f);
            GamePieces.Stretched(board, "Wood", "woodpanel_crafting_240", -8f, -8f, -8f, -8f, blocks: true);
            stationIcon = Kit.Picture(board, "StationIcon", 10f, 9f, 54f);
            title = Kit.Text(board, "Title", 0f, 10f, 0f, 52f, 40f, Kit.Orange, align: TextAlignmentOptions.Center);
            // This font is bold already: made bold once more its letters run together.
            Kit.SetFont(title, "Valheim-Norsebold");
            (title.rectTransform.anchorMin, title.rectTransform.anchorMax, title.rectTransform.pivot) = (new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f));
            (title.rectTransform.anchoredPosition, title.rectTransform.sizeDelta) = (new Vector2(0f, -10f), new Vector2(-140f, 52f));
            Image star = GamePieces.Image(board, "Level", "craft_icon_64", 10f, 8f, 56f, 56f, new Color(1f, 0.713f, 0.361f), Vector2.one);
            level = Kit.Text(star.transform, "Text", 0f, 2f, 56f, 54f, 26f, gold, align: TextAlignmentOptions.Center);
            Image line = GamePieces.Image(board, "Line", "panel_separator", 0f, 0f, 0f, 3f);
            (line.rectTransform.anchorMin, line.rectTransform.anchorMax, line.rectTransform.pivot) = (new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f));
            well = GamePieces.Image(board, "Well", "item_background", 0f, 0f, 0f, 0f, wellColor).rectTransform;
            (well.anchorMin, well.anchorMax, well.pivot) = (new Vector2(1f, 0f), Vector2.one, Vector2.one);
            separator = line.rectTransform;

            naming = Kit.Box(root, "Naming", Edge + Wood, 0f, StatsWide, NameTall, Vector2.one);
            weaponIcon = Kit.Picture(naming, "Icon", 14f, 10f, 56f);
            weaponIcon.color = Kit.Orange;
            weaponName = Kit.Text(naming, "WeaponName", 80f, 8f, StatsWide - 96f, 36f, 28f, gold, bold: true);
            quality = Kit.Text(naming, "Quality", 80f, 42f, StatsWide - 96f, 26f, 19f, Kit.Soft);

            panel = GamePieces.Image(root, "Panel", "item_background", 0f, PanelTop, PanelWide, 100f, wellColor, blocks: true).rectTransform;
            panelFade = panel.gameObject.AddComponent<CanvasGroup>();
            shelf = Kit.Box(root, "Shelf", Edge + Wood, Edge + Head + 4f, StatsWide, TabsTall, Vector2.one);
            stats = Kit.Box(root, "Stats", Edge + Wood, 0f, StatsWide, 100f, Vector2.one);
            price = Kit.Box(root, "Price", Edge + Wood, 0f, StatsWide, PriceTall, Vector2.one);
            bill = Kit.Box(price, "Bill", 0f, 0f, StatsWide, 0f);

            // They hang off the board's left side, as the game's repair button does.
            closeFlap = GamePieces.Image(root, "FlapClose", "woodpanel_flik_repair", 0f, 0f, 104f, 52f, corner: Vector2.one).rectTransform;
            closeFlap.SetSiblingIndex(board.GetSiblingIndex());
            close = Kit.Plate(root, "Close", 0f, 0f, 38f, 44f, Kit.Clear);
            TMP_Text cross = Kit.Text(close.transform, "Text", 0f, 0f, 38f, 44f, 26f, Kit.Orange, bold: true, TextAlignmentOptions.Center);
            cross.text = "X";
            Kit.Press(close, Close, over => cross.color = over ? Kit.Words : Kit.Orange);
            mendFlap = GamePieces.Image(root, "FlapMend", "woodpanel_flik_repair", 0f, 0f, 128f, 66f, corner: Vector2.one).rectTransform;
            mendFlap.SetSiblingIndex(board.GetSiblingIndex());
            mend = GamePieces.Button(root, "Repair", 0f, 0f, 50f, 50f, null, 0f, () => { ForgeWork.Repair(player, forge, picked); Refresh(); });
            hammer = Kit.Picture(mend.transform, "Hammer", 6f, 6f, 38f);
            (hammer.sprite, hammer.color) = (GamePieces.Sprite("repair2"), Kit.Orange);
            Kit.Tooltip(mend.gameObject, "$vae_forge_repair");
            chestFlap = GamePieces.Image(root, "FlapChests", "woodpanel_flik_repair", 0f, 0f, 128f, 66f, corner: Vector2.one).rectTransform;
            chestFlap.SetSiblingIndex(board.GetSiblingIndex());
            chestSpot = Kit.Box(root, "Chests", 0f, 0f, 50f, 50f, Vector2.one);
        }

        private void LayBoard() {
            separator.anchoredPosition = new Vector2(0f, -(WellTop - 3f));
            (well.offsetMin, well.offsetMax) = (new Vector2(-Wood - StatsWide, Wood), new Vector2(-Wood, -WellTop));
            naming.anchoredPosition = new Vector2(-Edge - Wood, -Edge - WellTop - RowTall);
            stats.anchoredPosition = new Vector2(-Edge - Wood, -Edge - WellTop - RowTall - NameTall);
        }

        private void MoveBoard(float by) {
            Vector2 to = BoardSize, size = Vector2.Lerp(board.sizeDelta, to, by);
            board.sizeDelta = size = (size - to).sqrMagnitude < 1f ? to : size;
            price.anchoredPosition = new Vector2(-Edge - Wood, -Edge - size.y + Wood + PriceTall);
            panelFade.alpha = parted;
            panel.sizeDelta = new Vector2(PanelWide, size.y - Head - 4f - Wood);
            float side = Edge + size.x;
            Kit.At(closeFlap, side - 60f, Edge + 12f, 104f, 52f, Vector2.one);
            Kit.At(close.rectTransform, side + 7f, Edge + 16f, 34f, 44f, Vector2.one);
            // As the game's, it stays where it is when there is nothing to repair.
            mend.interactable = picked != null && converts == false && ForgeWork.CanRepair(picked);
            hammer.color = mend.interactable ? Kit.Orange : new Color(0f, 0f, 0f, 0.5f);
            Kit.At(mendFlap, side - 60f, Edge + 78f, 128f, 66f, Vector2.one);
            Kit.At((RectTransform)mend.transform, side + 6f, Edge + 86f, 50f, 50f, Vector2.one);
            Kit.At(chestFlap, side - 60f, Edge + 78f + FlapStep, 128f, 66f, Vector2.one);
            Kit.At(chestSpot, side + 6f, Edge + 86f + FlapStep, 50f, 50f, Vector2.one);
        }

        private void ShowLayDown() {
            layDown.gameObject.SetActive(stage.IsTurned);
            // Over the weapon types, wherever on the screen those are.
            Kit.At(layDown.rectTransform, Middle - 75f, open == null ? Tall - Screened(stage.Carved.KindAt(0)).yMin + 12f : Edge, 150f, 36f, new Vector2(0f, 0f));
        }

        private static void On(EventTrigger trigger, EventTriggerType kind, Action<PointerEventData> act) {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = kind };
            entry.callback.AddListener(data => act((PointerEventData)data));
            trigger.triggers.Add(entry);
        }

        private void AddSwitch() {
            bool added = LinkedChests.AddSwitch(chestSpot);
            chestSpot.gameObject.SetActive(added);
            chestFlap.gameObject.SetActive(added);
        }

        // Clear buttons over the types that are burnt into the table.
        private void ShowRail() {
            Kit.Empty(rail);
            rail.gameObject.SetActive(open == null);
            int[] counts = groups.Select(group => group.Sum(kind => carried[kind].Count())).ToArray();
            stage.Carved.ShowKinds(groups.Select(PictureOf).ToArray(), counts, PlaceOf(chosen.Kind));
            for (int i = 0; i < groups.Length; i++) {
                int place = i;
                Plate slot = Kit.Plate(rail, "Kind" + i, 0f, 0f, 10f, 10f, Kit.Clear);
                Kit.Press(slot, () => Turn(opened.TryGetValue(groups[place], out WeaponKind kind) ? kind : Face(groups[place])), over => PointKind(over ? place : null, place));
            }
            tip.gameObject.SetActive(false);
        }

        // The picture of the type that a group opens with.
        private static Sprite PictureOf(WeaponKind[] group) => ValheimArmoryEvolution.EmbeddedResourceBundle.LoadAsset<Sprite>($"Kind_{Face(group).Type}.png");

        private void PointKind(int? place, int from) {
            if (place == null && pointed != from) { return; }
            pointed = place;
            stage.Carved.PointKind(place);
            tip.gameObject.SetActive(place != null);
            if (place is not int at) { return; }
            int count = groups[at].Sum(kind => carried[kind].Count());
            tipName.text = Kit.Say(WeaponCatalog.Of(groups[at][0].Type).GroupToken);
            tipCount.text = count == 0 ? Kit.Say("$vae_forge_nonecarried") : Kit.Say("$vae_forge_carried", count.ToString());
            float name = tipName.GetPreferredValues(tipName.text, 1000f, 50f).x, number = tipCount.GetPreferredValues(tipCount.text, 1000f, 50f).x, wide = name + number + 56f;
            tipName.rectTransform.sizeDelta = new Vector2(name + 4f, 50f);
            Kit.At(tipCount.rectTransform, 18f + name + 16f, 0f, number + 4f, 50f);
            Rect over = Screened(stage.Carved.KindAt(at));
            Kit.At(tip.rectTransform, Mathf.Max(8f, over.center.x - wide / 2f), over.yMin - 58f, wide, 50f);
        }

        // Where something on the table is in the layout, from the top left.
        private Rect Screened((Vector3 Low, Vector3 High) place) {
            Vector2 a = Spot(place.Low), b = Spot(place.High);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private Vector2 Spot(Vector3 place) {
            Vector2 seen = stage.Seen(place);
            return new Vector2(Wide / 2f + seen.x * space.x / root.localScale.x, Tall / 2f - seen.y * Tall);
        }

        // With a part open: its panel, left of that the column of the parts, and the weapon in what is left.
        private float PanelLeft => Wide - Edge - Wood - StatsWide - 8f - PanelWide;
        private float Column => PanelLeft - 100f;
        private float Middle => open == null ? Wide * 0.408f : (Edge + Column) / 2f;

        // The tabs: something new, or the ones the player carries, which are then in a row under them.
        private void ShowShelf() {
            Kit.Empty(shelf);
            shelf.gameObject.SetActive(open == null);
            tooltips.Clear();
            shelfScroll = null;
            if (open != null) { return; }
            List<ItemDrop.ItemData> weapons = carried[chosen.Kind].ToList();
            Button fresh = GamePieces.Tab(shelf, "New", 0f, 0f, 130f, 32f, Kit.Say("$inventory_craftbutton").ToUpper(), picked == null, () => Pick(null));
            Kit.Tooltip(fresh.gameObject, $"$vae_forge_new_{chosen.Type}{(chosen.Dual ? "_dual" : "")}".ToLowerInvariant());
            string upgrade = Kit.Say("$inventory_upgradebutton").ToUpper();
            Button had = GamePieces.Tab(shelf, "Had", 136f, 0f, 170f, 32f, weapons.Count == 0 ? upgrade : $"{upgrade} ({weapons.Count})", picked != null, () => { if (picked == null) { Pick(weapons[0]); } });
            if (weapons.Count == 0) {
                had.interactable = false;
                had.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
            }
            shelf.sizeDelta = new Vector2(StatsWide, TabsTall + RowTall);
            if (picked == null) { return; }
            const float Slot = 58f, Step = 64f;
            float all = weapons.Count * Step - (Step - Slot), port = Mathf.Min(all, StatsWide - 24f);
            Plate row = Kit.Plate(shelf, "Row", 12f, TabsTall + 8f, port, Slot, Kit.Clear);
            RectTransform view = Kit.Box(row.transform, "Viewport", 0f, 0f, port, Slot), content = Kit.Box(view, "Content", 0f, 0f, all, Slot);
            view.gameObject.AddComponent<RectMask2D>();
            for (int i = 0; i < weapons.Count; i++) {
                ItemDrop.ItemData weapon = weapons[i];
                bool on = weapon == picked;
                Plate slot = Kit.Plate(content, "Weapon", i * Step, 0f, Slot, Slot, on ? Kit.Warm : Kit.Well, on ? Kit.Orange : Kit.Rim, on ? 2f : 1f);
                Kit.Picture(slot.transform, "Icon", 4f, 4f, 50f).sprite = weapon.GetIcon();
                Kit.Text(slot.transform, "Quality", 0f, 35f, 54f, 22f, 17f, Conversions.TryGet(weapon, out _) ? Kit.Orange : Kit.Words, bold: true, TextAlignmentOptions.Right).text = weapon.m_quality.ToString();
                Kit.Press(slot, () => Pick(weapon), over => slot.Paint(on || over ? Kit.Warm : Kit.Well, on || over ? Kit.Orange : Kit.Rim, on || over ? 2f : 1f));
                Kit.Tooltip(slot.gameObject, weapon.m_shared.m_name, weapon.GetTooltip());
                tooltips.Add((slot.gameObject, weapon));
            }
            if (all <= port) { return; }
            shelfScroll = Steps.Add(row, view, content, Step, true, Kit.Plate(shelf, "Track", 12f, TabsTall + 69f, port, 4f, Kit.Well, blocks: false));
            shelfScroll.At = shelved;
            shelfScroll.Reveal((RectTransform)content.GetChild(weapons.IndexOf(picked)));
            shelved = shelfScroll.At;
            shelfScroll.onValueChanged.AddListener(_ => shelved = shelfScroll.At);
        }

        private void ShowName() {
            ((RectTransform)tabs.parent).anchoredPosition = new Vector2(Middle, 0f);
            dualNote.text = open == null && chosen.Definition.ComesDual ? DualWield.HowTo(chosen.Type) : "";
            Kit.Empty(tabs);
            WeaponKind[] kinds = groups[PlaceOf(chosen.Kind)].Where(IsOffered).ToArray();
            if (open != null || kinds.Length < 2) { return; }
            float x = 0f;
            foreach (WeaponKind kind in kinds) {
                WeaponDefinition weapon = WeaponCatalog.Of(kind.Type);
                bool on = kind == chosen.Kind;
                string text = Kit.Say($"$vae_shape_{(weapon.ComesDual == false ? kind.Type.ToString() : kind.Dual ? "dual" : "single")}".ToLowerInvariant());
                float wide = dualNote.GetPreferredValues(text, 1000f, 42f).x * 18f / dualNote.fontSize + 50f;
                GamePieces.Tab(tabs, kind.ToString(), x, 0f, wide, 36f, text, on, () => Turn(kind));
                x += wide + 6f;
            }
            tabs.anchoredPosition = new Vector2(-(x - 6f) / 2f, -Edge);
        }
    }
}
