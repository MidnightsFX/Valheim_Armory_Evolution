using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // The window of the three stations. The camera looks down on the station's own table, where the weapon lies with a groove to
    // each of its parts, and the game's crafting panel is on the right. This file holds what is worked on; Board has the
    // panel, Parts the parts and what they can be made of, and Numbers the stats and the price.
    internal partial class ForgeWindow : MonoBehaviour {
        // The place after those of the parts: the gem's, or that of a shield's paint.
        private const int Extra = ForgeStage.Extra;
        // How long work waits for materials from another player's chest.
        private const float FetchPatience = 3f;

        private static ForgeWindow instance;

        private CraftingStation forge;
        private Station station;
        private Player player;
        internal ForgeStage stage;
        private CanvasGroup fade;
        private Selected selected;

        private WeaponKind[][] groups;
        internal ItemDrop.ItemData picked;
        internal WeaponBuild chosen = WeaponBuild.Default(WeaponType.Sword, PartMaterial.Bronze);
        // What was being made of each kind before the player turned to another.
        private readonly Dictionary<WeaponKind, (ItemDrop.ItemData, WeaponBuild)> left = new Dictionary<WeaponKind, (ItemDrop.ItemData, WeaponBuild)>();
        private readonly Dictionary<WeaponKind[], WeaponKind> opened = new Dictionary<WeaponKind[], WeaponKind>();
        private ILookup<WeaponKind, ItemDrop.ItemData> carried;
        private HashSet<int> forgeLevels;
        private bool converts, stale;
        // The part that is open, the line of it that is, and the part under the pointer.
        internal int? open, row, hot;
        // What the option under the pointer would make of it.
        internal WeaponBuild? tried;
        private string triedName;
        internal ForgeWork current;
        private float workedAt = -1f, chestsAt;
        private (ItemDrop.ItemData Picked, WeaponBuild Chosen, float Until)? fetching;
        // What went wrong with the last of it, and how long that shows.
        private (string Text, float Until) note;
        // Whether the tooltips of the weapons were last written with their details.
        private bool detailed;
        private readonly List<(GameObject Slot, ItemDrop.ItemData Weapon)> tooltips = new List<(GameObject, ItemDrop.ItemData)>();
        private int chests;

        internal static void Open(CraftingStation forge) {
            if (instance == null) {
                RectTransform window = Kit.Box(GUIManager.CustomGUIFront.transform, "VAE_ForgeWindow", 0f, 0f, 0f, 0f);
                (window.anchorMin, window.anchorMax, window.offsetMin, window.offsetMax) = (Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                window.gameObject.SetActive(false);
                instance = window.gameObject.AddComponent<ForgeWindow>();
                instance.Build();
            }
            if (instance.gameObject.activeSelf) { return; }
            instance.forge = forge;
            instance.player = Player.m_localPlayer;
            instance.TurnTo(Station.Of(forge));
            instance.gameObject.SetActive(true);
            instance.AddSwitch();
        }

        private void OnEnable() {
            if (player == null) { return; }
            GUIManager.BlockInput(true);
            player.HideHandItems();
            player.m_zanim.SetInt("crafting", forge.m_useAnimation);
            player.GetInventory().m_onChanged += Changed;
            player.m_onDamaged += Hurt;
            WeaponIcons.Drawn += Changed;
            WeaponSettings.Changed += SettingsChanged;
            full.Clear();
            stage = ForgeStage.Create(station);
            TableCamera.Over(forge);
            HudIcons.Raise(view.canvas);
            fade.alpha = 0f;
            Fit();
            Pick(player.GetInventory().ContainsItem(picked) ? picked : null);
            MoveBoard(1f);
            selected.Next = "Shelf/New";
        }

        private void OnDisable() {
            if (stage == null) { return; }
            fetching = null;
            if (ZNetScene.instance == null) { GUIManager.BlockInput(false); } else { RelicEffects.Later(0f, () => GUIManager.BlockInput(false)); }
            WeaponIcons.Drawn -= Changed;
            WeaponSettings.Changed -= SettingsChanged;
            TableCamera.On = false;
            HudIcons.Lower();
            Destroy(stage.gameObject);
            stage = null;
            view.texture = null;
            UITooltip.HideTooltip();
            if (player == null) { return; }
            player.m_zanim.SetInt("crafting", 0);
            player.GetInventory().m_onChanged -= Changed;
            player.m_onDamaged -= Hurt;
        }

        private void OnDestroy() {
            foreach (RenderTexture texture in partTextures.Concat(shapeTextures)) { if (texture != null) { texture.Release(); Destroy(texture); } }
        }

        internal void Close() => gameObject.SetActive(false);
        private void Hurt(float damage, Character by) { if (damage > 0f) { Close(); } }
        private void Changed() => stale = true;
        private void SettingsChanged() { full.Clear(); stale = true; }

        private void Update() {
            if (player == null || player.IsDead() || forge == null || forge.InUseDistance(player) == false || ZInput.GetButtonDown("Inventory")) { Close(); return; }
            if (ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("JoyButtonB")) {
                if (open == null) { Close(); return; }
                OpenPart(null);
            }
            forge.PokeInUse();
            Fit();
            if (Time.unscaledTime >= chestsAt) {
                chestsAt = Time.unscaledTime + 0.25f;
                if (LinkedChests.Stamp(forge) != chests) { stale = true; }
            }
            if (note.Text != null && Time.unscaledTime > note.Until) { (note, stale) = (default, true); }
            if (stale) { Refresh(); }
            if (fetching != null) { Fetch(); }
            if (detailed != WeaponTooltip.Detailed) {
                detailed = WeaponTooltip.Detailed;
                foreach ((GameObject slot, ItemDrop.ItemData weapon) in tooltips) { Kit.Tooltip(slot, weapon.m_shared.m_name, weapon.GetTooltip()); }
            }
        }

        // How large the window is, read in Update: by LateUpdate the GUI it is in has no size of its own.
        private Vector2 space;
        private float Wide => root.sizeDelta.x;
        private float Tall => root.sizeDelta.y;

        private void Fit() {
            view.texture = stage.Fit();
            Rect room = ((RectTransform)transform).rect;
            space = room.size;
            // Jotunn's GUI is as large as the screen in pixels and leaves out the game's GUI scale. The layout needs 1760 by 990.
            float wide = Mathf.Min(room.width, room.height * 16f / 9f), most = Mathf.Min(wide / 1760f, room.height / 990f);
            float scale = Mathf.Min(most, Mathf.Max(Mathf.Min(wide / 1920f, room.height / 1080f), Mathf.Min(1f, most)) * GuiScaler.m_largeGuiScale);
            Vector2 size = new Vector2(wide / scale, room.height / scale);
            if (root.sizeDelta == size && root.localScale.x == scale) { return; }
            root.sizeDelta = size;
            root.localScale = new Vector3(scale, scale, 1f);
            stale = true;
        }

        private int PlaceOf(WeaponKind kind) => Array.FindIndex(groups, group => group.Contains(kind));
        private static WeaponKind Face(WeaponKind[] group) => group.Where(kind => WeaponCatalog.Of(kind.Type).LeadsGroup).DefaultIfEmpty(group[0]).First();
        private bool IsOffered(WeaponKind kind) => kind.Dual == false || ValConfig.DualWielding.Value || kind == chosen.Kind || carried[kind].Any();

        private static string Remembered(Station at) => $"VAE_LastKind_{at.PrefabName}";

        private void TurnTo(Station at) {
            bool first = station == null || station != at;
            station = at;
            groups = WeaponCatalog.Groups[at].ToArray();
            title.text = Kit.Say(at.NameToken);
            stationIcon.sprite = forge.m_icon;
            if (first == false && chosen.Definition.Station == at) { return; }
            string[] last = PlayerPrefs.GetString(Remembered(at), "").Split('.');
            WeaponKind kind = groups.SelectMany(group => group).Where(one => one.Type.ToString() == last[0] && one.Dual == (last.Length > 1)).DefaultIfEmpty(Face(groups[0])).First();
            if (kind != chosen.Kind) { TakeUp(kind); }
        }

        private void TakeUp(WeaponKind kind) {
            left[chosen.Kind] = (picked, chosen);
            WeaponBuild start = kind.Type == chosen.Type ? chosen : WeaponBuild.Default(kind.Type, PartMaterial.Bronze);
            (picked, chosen) = left.TryGetValue(kind, out (ItemDrop.ItemData, WeaponBuild) kept) ? kept : (null, start.Paired(kind.Dual));
        }

        internal void Turn(WeaponKind kind) {
            opened[groups[PlaceOf(kind)]] = kind;
            PlayerPrefs.SetString(Remembered(station), kind.Type + (kind.Dual ? ".Dual" : ""));
            if (kind != chosen.Kind) { TakeUp(kind); }
            (open, row, tried, hot) = (null, null, null, null);
            Refresh();
        }

        internal void Pick(ItemDrop.ItemData weapon) {
            picked = weapon;
            if (weapon != null && Conversions.TryGet(weapon, out chosen) == false) { WeaponItems.TryGetBuild(weapon, out chosen); }
            (open, row, tried, hot) = (null, null, null, null);
            Refresh();
        }

        internal void Set(WeaponBuild build) { chosen = build; Refresh(); }

        internal void OpenPart(int? part) {
            int? was = open;
            (open, row, tried, hot, scrolled) = (part, null, null, null, 0f);
            Refresh();
            selected.Next = part != null ? "Panel/Line0" : was != null ? "Part" + was : null;
            if (part != null && list.Count == 1) { OpenLine(0); }
        }

        internal void OpenLine(int? line) {
            int? was = row;
            (row, tried, scrolled) = (line, null, 0f);
            ShowPanel();
            ShowNumbers();
            selected.Next = line is int one ? $"Panel/Options/Viewport/Content/Option:{Mathf.Max(0, list[one].Options.FindIndex(option => option.Chosen))}" : "Panel/Line" + was;
        }

        internal void Try(int? option) {
            Option one = option is int at && row is int line ? list[line].Options[at] : null;
            WeaponBuild? next = one == null || one.Shut || one.Build == chosen ? null : one.Build;
            if (next == tried) { return; }
            (tried, triedName) = (next, one?.Name);
            ShowNumbers();
        }

        internal void Take(int option) {
            Option one = list[row.Value].Options[option];
            if (one.Shut) { return; }
            int? was = row;
            (chosen, row, tried) = (one.Build, null, null);
            Refresh();
            selected.Next = "Panel/Line" + was;
        }

        private void Work() {
            if (Time.unscaledTime < workedAt + 0.5f) { return; }
            ItemDrop.ItemData made = current.Do(player, forge);
            if (made == null) {
                if (fetching == null && current.Ready(player, forge) == false) { fetching = (picked, chosen, Time.unscaledTime + FetchPatience); ShowNumbers(); }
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
                (fetching, stale) = (null, true);
            } else if (Time.unscaledTime > until) {
                (fetching, note, stale) = (null, ("$DA_storage_waiting", Time.unscaledTime + 5f), true);
            } else {
                Work();
            }
        }

        // Parts a weapon already has may be of materials the player has yet to find: it can come from someone else.
        private bool KnowsChanges() {
            WeaponBuild now = default;
            if (picked != null) { WeaponItems.TryGetBuild(picked, out now); }
            return chosen.Parts.All(part => KnowsPart(chosen.Component(part), chosen[part], picked == null ? default : now[part])) && (chosen.Gem == now.Gem || ForgeWork.Knows(player, chosen.Gem));
        }

        private bool KnowsPart(WeaponComponent component, PartChoice part, PartChoice had) {
            IReadOnlyList<MaterialSlot> slots = component.SlotsOf(part);
            return Enumerable.Range(0, slots.Count).All(slot => had.Materials.Contains(part[slot]) || ForgeWork.Knows(player, component, slots[slot], part[slot]));
        }

        private ForgeWork WorkOf(WeaponBuild build, out bool changed, out bool finished) {
            (changed, finished) = (false, false);
            if (picked == null) { return ForgeWork.New(build); }
            if (converts) { return ForgeWork.Convert(picked, build); }
            WeaponItems.TryGetBuild(picked, out WeaponBuild now);
            changed = now != build;
            finished = changed == false && picked.m_quality >= picked.m_shared.m_maxQuality;
            return changed || finished ? ForgeWork.Change(picked, now, build) : ForgeWork.Upgrade(picked, build);
        }

        private void Refresh() {
            stale = false;
            chests = LinkedChests.Stamp(forge);
            forgeLevels = Station.LevelsOf(forge);
            carried = player.GetInventory().GetAllItems()
                .Select(item => (Item: item, Ours: WeaponItems.TryGetBuild(item, out WeaponBuild build) || Conversions.TryGet(item, out build), build.Kind))
                .Where(entry => entry.Ours).OrderBy(entry => Conversions.TryGet(entry.Item, out _)).ToLookup(entry => entry.Kind, entry => entry.Item);
            if (picked != null && carried[chosen.Kind].Contains(picked) == false) { picked = null; }
            converts = Conversions.TryGet(picked, out WeaponBuild design);
            if (converts) { (chosen, open) = (design, null); }
            if (tried is WeaponBuild trying && trying == chosen) { tried = null; }

            ShowRail();
            level.text = forge.GetLevel().ToString();
            ShowShelf();
            ShowName();
            ShowCallouts();
            stage.DrawParts(chosen, partTextures);
            MakeList();
            ShowPanel();
            ShowNumbers();
        }

        private string placedFor = "";
        // How far a part is open.
        private float parted;

        private void LateUpdate() {
            if (stage == null) { return; }
            // Paint is over the whole of a shield.
            stage.Lit = (open ?? hot) == Extra && chosen.Definition.TakesGem == false ? null : open ?? hot;
            stage.Move();
            fade.alpha = TableCamera.Share;
            HudIcons.Keep();
            MoveBoard(1f - Mathf.Exp(-16f * Time.deltaTime));
            ShowLayDown();
            TableTop carved = stage.Carved;
            // In the order they have along the weapon, so that no two lines cross.
            string now = $"{chosen.Kind} {string.Join(",", chosen.Parts)} {stage.Settled}";
            if (placedFor != now) {
                placedFor = now;
                carved.PlaceParts(Enumerable.Range(0, Extra + 1).Where(i => callouts[i].Shown).OrderBy(i => Mathf.Round(stage.Along(i) * 50f)).ToList());
            }
            for (int i = 0; i < rail.childCount; i++) {
                Transform slot = rail.GetChild(i);
                if (slot.gameObject.activeSelf == false) { continue; }
                Rect over = Screened(carved.KindAt(int.Parse(slot.name.Substring(4))));
                Kit.At((RectTransform)slot, over.x, over.y, over.width, over.height);
            }
            float step = Time.deltaTime * 6f, eased = 1f - Mathf.Exp(-12f * Time.deltaTime);
            parted = Mathf.MoveTowards(parted, open == null ? 0f : 1f, step);
            carved.Finish(1f - parted, 1f - parted * 0.75f);
            carved.Clear();
            lines.All.Clear();
            int row = 0;
            for (int i = 0; i <= Extra; i++) {
                Callout one = callouts[i];
                if (one.Shown == false) { continue; }
                bool lit = i == open || i == hot;
                Rect over = Screened(carved.PartAt(i));
                (one.At, one.Size) = open == null ? (over.position, over.size) : (new Vector2(Column, Edge + 78f + FlapStep * (chestSpot.gameObject.activeSelf ? 2f : 1f) + 8f + row++ * 86f), new Vector2(78f, 78f));
                // They fade where they are when the part closes, and are over the table's own again once they are gone.
                float by = open != null ? eased : parted <= 0f ? 1f : 0f;
                one.Box.anchoredPosition = Vector2.Lerp(one.Box.anchoredPosition, new Vector2(one.At.x, -one.At.y), by);
                one.Box.sizeDelta = Vector2.Lerp(one.Box.sizeDelta, one.Size, by);
                one.Fade.alpha = Mathf.Max(0.004f, parted);
                one.Slot.Light(lit ? Kit.Orange : null);
                carved.Light(i, lit);
                if (stage.EndOf(i, out Vector3 end) == false) { continue; }
                Vector2 spot = Spot(end), from = new Vector2(spot.x - Wide / 2f, Tall / 2f - spot.y);
                if (open == null) {
                    carved.Groove(stage.AtRest(carved.Foot(i)), stage.AtRest(end), stage.Drop, lit, hot != null && lit == false);
                    Color ring = lit ? stage.Glow : Kit.Soft;
                    ring.a = (lit ? 1f : hot != null ? 0.25f : 0.6f) * (1f - parted);
                    lines.All.Add(new Lines.Line { From = from, Bend = from, To = from, Color = ring, Width = lit ? 3f : 2f });
                } else if (i == open) {
                    float x = one.Box.anchoredPosition.x - Wide / 2f, y = Tall / 2f + one.Box.anchoredPosition.y - one.Box.sizeDelta.y / 2f;
                    Color color = Kit.Orange;
                    color.a = parted;
                    lines.All.Add(new Lines.Line { From = from, Bend = new Vector2(x - 46f, y), To = new Vector2(x, y), Color = color, Width = 3f });
                }
            }
            lines.SetVerticesDirty();
            if (UITooltip.m_tooltip != null) { UITooltip.m_tooltip.transform.localScale = root.localScale; }
            selected.Keep(this.row != null ? "Panel/Line" + this.row : open != null ? "Panel/Line0" : "Rail/Kind" + PlaceOf(chosen.Kind));
            stage.Draw();
        }

        private void Aim() {
            Vector2 at = open == null ? new Vector2(Middle - Wide / 2f, Tall * (0.5f - stage.Down1080 / 1080f)) : new Vector2(Middle - Wide / 2f, Tall * 0.02f);
            stage.Frame(open, at, new Vector2(Column - Edge - 40f, Tall - 420f), Tall);
        }
    }
}
