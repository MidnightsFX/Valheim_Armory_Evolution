using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    internal partial class ForgeWindow {
        private const int PartPicture = 176, ShapePicture = 152;

        internal sealed class Option {
            internal string Name, Note;
            internal Color NoteColor = Kit.Faint;
            internal Sprite Icon;
            internal Texture Picture;
            internal WeaponBuild Build;
            internal bool Chosen, Shut;
        }

        // One thing a part is made of, or its shape, with what it can be instead.
        internal sealed class Line {
            internal string Label, Value;
            // Says how many more there are to find.
            internal string More;
            internal Sprite Icon;
            internal Texture Picture;
            internal readonly List<Option> Options = new List<Option>();
            internal int Unknown;
        }

        private sealed class Callout {
            internal RectTransform Box;
            internal WoodSlot Slot;
            internal RawImage Picture;
            internal Image Icon;
            internal string Name;
            internal CanvasGroup Fade;
            internal bool Shown;
            internal Vector2 At, Size;
        }

        private readonly Callout[] callouts = new Callout[Extra + 1];
        private readonly RenderTexture[] partTextures = new RenderTexture[Extra];
        private readonly List<RenderTexture> shapeTextures = new List<RenderTexture>();
        // The open part in each of its shapes, in the order of their pictures.
        private WeaponBuild[] shapeBuilds;
        internal List<Line> list = new List<Line>();
        // The stats that the open part and its options have a hand in.
        private List<string> touched = new List<string>();
        private TMP_Text effect;

        private void ShowCallouts() {
            for (int i = 0; i <= Extra; i++) {
                Callout one = callouts[i];
                one.Shown = i < chosen.Parts.Length || (i == Extra && (chosen.Definition.TakesGem || chosen.Definition.TakesPaint));
                one.Box.gameObject.SetActive(one.Shown);
                if (one.Shown == false) { continue; }
                TableTop.Hollow hollow = stage.Carved.Hollows[i];
                if (i < Extra) {
                    WeaponComponent component = chosen.Component(i);
                    (one.Name, hollow.Shape.text, hollow.Of.text) = (Kit.Say(component.NameToken), Kit.Say(component.ShapeToken(chosen[i].Style)), Kit.Say(string.Join(", ", chosen[i].Materials.Select(material => material.NameToken).Distinct())));
                    (hollow.Label.text, hollow.Picture.texture) = (one.Name, partTextures[i]);
                    one.Icon.enabled = hollow.Icon.enabled = false;
                    continue;
                }
                bool gem = chosen.Definition.TakesGem;
                one.Picture.enabled = hollow.Picture.enabled = false;
                hollow.Label.text = one.Name = Kit.Say(gem ? "$vae_gem" : "$vae_paint");
                hollow.Shape.text = Kit.Say(gem ? WeaponCatalog.NameToken(chosen.Gem) : ShieldPaints.Name(chosen.Paint));
                hollow.Of.text = "";
                one.Icon.sprite = hollow.Icon.sprite = gem ? chosen.Gem == Gem.None ? null : WeaponItems.IconOf(chosen.Gem) : ShieldPaints.Swatch(chosen.Paint);
                one.Icon.enabled = hollow.Icon.enabled = one.Icon.sprite != null;
            }
            placedFor = "";
        }

        private PartChoice InShape(int part, int shape) {
            WeaponComponent component = chosen.Component(part);
            PartChoice now = chosen[part];
            IReadOnlyList<MaterialSlot> had = component.SlotsOf(now), slots = component.SlotsOf(shape);
            PartMaterial[] of = new PartMaterial[slots.Count];
            for (int slot = 0; slot < slots.Count; slot++) {
                MaterialSlot wanted = slots[slot];
                int kept = Enumerable.Range(0, had.Count).Where(one => wanted.Takes(now[one])).OrderBy(one => had[one].Name != wanted.Name).DefaultIfEmpty(-1).First();
                if (kept >= 0) { of[slot] = now[kept]; continue; }
                PartMaterial[] taken = WeaponCatalog.Materials.Where(wanted.Takes).ToArray();
                of[slot] = taken.Prepend(wanted.Beside(now.Material)).Where(material => ForgeWork.Knows(player, component, wanted, material)).DefaultIfEmpty(taken[0]).First();
            }
            return new PartChoice(shape, of);
        }

        private bool Opened(int level) => ForgeWork.IsFree(player) || forgeLevels.Contains(level);

        // What the work would lack with a build, of what it takes more of than it does now.
        private string Lack(WeaponBuild build, ForgeWork now) {
            if (ForgeWork.IsFree(player)) { return null; }
            foreach (Piece.Requirement cost in WorkOf(build, out _, out _).Price) {
                int before = now.Price.Where(one => one.m_resItem == cost.m_resItem).Sum(one => one.m_amount);
                if (cost.m_amount <= before || ForgeWork.Has(player, forge, cost)) { continue; }
                return $"{Held(cost.m_resItem)}/{cost.m_amount}";
            }
            return null;
        }

        private int Held(ItemDrop item) => player.GetInventory().CountItems(item.m_itemData.m_shared.m_name) + LinkedChests.Count(forge, item.m_itemData.m_shared.m_name);

        private void MakeList() {
            list = new List<Line>();
            touched = new List<string>();
            if (open is not int part) { return; }
            ForgeWork now = WorkOf(chosen, out _, out _);
            void Add(Line line, string name, WeaponBuild build, bool on, bool opened, Sprite icon = null, Texture picture = null) {
                Option option = new Option { Name = Kit.Say(name), Build = build, Chosen = on, Shut = opened == false && on == false, Icon = icon, Picture = picture };
                string lack = option.Shut || on ? null : Lack(build, now);
                (option.Note, option.NoteColor) = on ? (Kit.Say("$vae_forge_inuse"), Kit.Orange) : option.Shut ? (Kit.Say("$vae_forge_notopened"), Kit.Faint) : lack != null ? (Kit.Say("$vae_forge_held", lack), Kit.Missing) : ("", Kit.Faint);
                line.Options.Add(option);
            }
            if (part < Extra) {
                WeaponComponent component = chosen.Component(part);
                PartChoice mine = chosen[part];
                PartChoice own = picked != null && WeaponItems.TryGetBuild(picked, out WeaponBuild made) ? made[part] : mine;
                Line shapes = new Line { Label = Kit.Say("$vae_forge_shapes"), Value = Kit.Say(component.ShapeToken(mine.Style)), Picture = partTextures[part], More = "$vae_forge_more_shapes" };
                int[] order = Enumerable.Range(0, component.Shapes.Count).OrderBy(shape => shape == component.Plain ? 0 : ForgeWork.LevelFor(WeaponSettings.Style(component, shape))).ToArray();
                shapeBuilds = order.Select(shape => chosen.With(part, InShape(part, shape))).ToArray();
                while (shapeTextures.Count < order.Length) { shapeTextures.Add(new RenderTexture(ShapePicture, ShapePicture, 24) { antiAliasing = 4 }); }
                for (int i = 0; i < order.Length; i++) {
                    PartStyle style = WeaponSettings.Style(component, order[i]);
                    bool opened = Opened(ForgeWork.LevelFor(style));
                    if (order[i] != mine.Style && order[i] != own.Style && (opened == false || ForgeWork.Knows(player, style) == false)) { shapes.Unknown++; continue; }
                    Add(shapes, component.ShapeToken(order[i]), shapeBuilds[i], order[i] == mine.Style, true, picture: shapeTextures[i]);
                }
                list.Add(shapes);
                IReadOnlyList<MaterialSlot> slots = component.SlotsOf(mine);
                for (int slot = 0; slot < slots.Count; slot++) {
                    Line line = new Line { Label = Kit.Say(slots.Count == 1 ? "$vae_forge_materials" : slots[slot].NameToken), Value = Kit.Say(mine[slot].NameToken), Icon = WeaponItems.IconOf(mine[slot]), More = "$vae_forge_more_materials" };
                    foreach (PartMaterial material in WeaponCatalog.Materials.Where(slots[slot].Takes)) {
                        if (ForgeWork.Knows(player, component, slots[slot], material) == false && material != mine[slot]) { line.Unknown++; continue; }
                        bool opened = Opened(ForgeWork.LevelFor(material)) || own.Materials.Contains(material);
                        Add(line, material.NameToken, chosen.With(part, mine.With(slot, material)), material == mine[slot], opened, WeaponItems.IconOf(material));
                    }
                    list.Add(line);
                }
            } else if (chosen.Definition.TakesGem) {
                Line line = new Line { Label = Kit.Say("$vae_gem"), Value = Kit.Say(WeaponCatalog.NameToken(chosen.Gem)), Icon = chosen.Gem == Gem.None ? null : WeaponItems.IconOf(chosen.Gem), More = "$vae_forge_more_gems" };
                foreach (Gem gem in WeaponCatalog.Gems) {
                    if (ForgeWork.Knows(player, gem) == false && gem != chosen.Gem) { line.Unknown++; continue; }
                    Add(line, WeaponCatalog.NameToken(gem), chosen.With(gem), gem == chosen.Gem, true, gem == Gem.None ? null : WeaponItems.IconOf(gem));
                }
                list.Add(line);
            } else {
                Line line = new Line { Label = Kit.Say("$vae_paint"), Value = Kit.Say(ShieldPaints.Name(chosen.Paint)), Icon = ShieldPaints.Swatch(chosen.Paint) };
                for (int i = 0; i <= ShieldPaints.Count; i++) { Add(line, ShieldPaints.Name(i), chosen.Painted(i), i == chosen.Paint, true, ShieldPaints.Swatch(i)); }
                list.Add(line);
            }
            // All that any option would change is listed from the start, so that the rows stay in place under the pointer.
            HashSet<string> all = Touches(part);
            List<StatLine> had = StatsOf(chosen);
            foreach (Option option in list.SelectMany(line => line.Options).Where(option => option.Chosen == false && option.Shut == false)) { all.UnionWith(Differing(StatsOf(option.Build), had)); }
            touched = had.Select(line => line.Name).Where(all.Contains).Concat(all).Distinct().ToList();
        }

        private void ShowPanel() {
            Kit.Empty(panel);
            panel.gameObject.SetActive(open != null);
            scroll = null;
            if (open is not int part) { return; }
            if (row == 0 && part < Extra) { stage.DrawShapes(part, shapeBuilds, shapeTextures.Take(shapeBuilds.Length).ToArray()); }
            Kit.Text(panel, "Label", 24f, 14f, 360f, 44f, 29f, Kit.Orange, bold: true).text = callouts[part].Name;
            Plate back = Kit.Plate(panel, "Back", 12f, 12f, 190f, 48f, Kit.Clear, corner: Vector2.one);
            Kit.Text(back.transform, "Text", 0f, 0f, 178f, 48f, 18f, Kit.Words, bold: true, TextAlignmentOptions.Right).text = "<  " + Kit.Say("$vae_forge_whole");
            Kit.Press(back, () => OpenPart(null), over => back.Paint(over ? Kit.Hot : Kit.Clear));
            effect = Kit.Text(panel, "Effect", 24f, 58f, PanelWide - 48f, 44f, 17f, Kit.Soft, align: TextAlignmentOptions.TopLeft);
            effect.textWrappingMode = TextWrappingModes.Normal;
            float y = 108f;
            for (int i = 0; i < list.Count; i++) {
                int line = i;
                Line one = list[i];
                bool isOpen = row == i;
                Plate head = Kit.Plate(panel, "Line" + i, 12f, y, PanelWide - 24f, 88f, isOpen ? Kit.Open : Kit.Row);
                Kit.Plate(head.transform, "Well", 12f, 12f, 64f, 64f, Kit.Well, blocks: false);
                Pictured(head.transform, one.Icon, one.Picture, 12f, 12f, 64f);
                Kit.Text(head.transform, "Name", 94f, 15f, 400f, 24f, 18f, Kit.Soft).text = one.Label;
                Kit.Text(head.transform, "Value", 94f, 39f, 420f, 34f, 25f, Kit.Words, bold: true).text = one.Value;
                Chevron(head.transform, isOpen);
                Kit.Press(head, () => OpenLine(row == line ? null : line), over => head.Paint(isOpen ? Kit.Open : over ? Kit.Hot : Kit.Row));
                y += 88f;
                if (isOpen) { y += Options(one, y, Tall - PanelTop - Edge - Wood - y - (list.Count - i - 1) * 96f - 20f); }
                y += 8f;
            }
            listed = Head + 4f + y + 12f + Wood;
            Kit.At(panel, PanelLeft, PanelTop, PanelWide, 100f);
        }

        private static void Chevron(Transform parent, bool up) {
            Lines mark = Kit.Box(parent, "Arrow", 0f, 0f, 20f, 20f, new Vector2(1f, 0.5f)).gameObject.AddComponent<Lines>();
            mark.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            mark.rectTransform.anchoredPosition = new Vector2(-32f, 0f);
            mark.raycastTarget = false;
            mark.Arrow = up ? 1 : -1;
            mark.color = Kit.Orange;
        }

        private static void Pictured(Transform parent, Sprite icon, Texture picture, float x, float y, float size) {
            if (picture != null) { Kit.Drawn(parent, "Picture", x, y, size).texture = picture; }
            else if (icon != null) { Kit.Picture(parent, "Icon", x + size * 0.06f, y + size * 0.06f, size * 0.88f).sprite = icon; }
        }

        // The options of the open line, which scroll inside it where there are more than there is room for.
        private float Options(Line line, float top, float room) {
            const float Wide = 140f, High = 142f, Gap = 6f;
            int rows = (line.Options.Count + 3) / 4;
            float all = rows * (High + Gap) - Gap, more = line.Unknown > 0 ? 34f : 6f, shown = Mathf.Min(all, Mathf.Max(High, room - more - 14f));
            Plate well = Kit.Plate(panel, "Options", 12f, top, PanelWide - 24f, shown + 12f + more, new Color(0f, 0f, 0f, 0.32f));
            RectTransform port = Kit.Box(well.transform, "Viewport", 6f, 8f, PanelWide - 36f, shown);
            port.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Kit.Box(port, "Content", 0f, 0f, PanelWide - 36f, all);
            if (all > shown) {
                scroll = Steps.Add(well, port, content, High + Gap, false, Kit.Plate(well.transform, "Track", 2f, 8f, 5f, shown, Kit.Row, corner: Vector2.one, blocks: false));
            }
            for (int i = 0; i < line.Options.Count; i++) {
                int option = i;
                Option one = line.Options[i];
                Plate tile = Kit.Plate(content, "Option", i % 4 * (Wide + Gap), i / 4 * (High + Gap), Wide, High, one.Chosen ? Kit.Warm : Kit.Row, one.Chosen ? Kit.Orange : Kit.Clear, 2f);
                Pictured(tile.transform, one.Icon, one.Picture, (Wide - 76f) / 2f, 8f, 76f);
                TMP_Text name = Kit.Text(tile.transform, "Name", 6f, 84f, Wide - 12f, 34f, 18f, Kit.Words, bold: true, TextAlignmentOptions.Center);
                (name.textWrappingMode, name.lineSpacing, name.text) = (TextWrappingModes.Normal, -25f, one.Name);
                Kit.Text(tile.transform, "Note", 4f, 117f, Wide - 8f, 22f, 16f, one.NoteColor, align: TextAlignmentOptions.Center).text = one.Note;
                if (one.Shut) { tile.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f; }
                Kit.Press(tile, () => Take(option), over => {
                    if (one.Chosen == false && one.Shut == false) { tile.Paint(over ? Kit.Hot : Kit.Row, over ? Kit.Words : Kit.Clear, 2f); }
                    if (over || tried == one.Build) { Try(over ? option : null); }
                });
            }
            if (line.Unknown > 0) { Kit.Text(well.transform, "More", 12f, shown + 14f, PanelWide - 60f, 26f, 17f, Kit.Faint).text = Kit.Say(line.More, line.Unknown.ToString()); }
            if (scroll != null) {
                scroll.At = scrolled;
                scroll.onValueChanged.AddListener(_ => scrolled = scroll == null ? 0f : scroll.At);
            }
            return shown + 12f + more;
        }
    }
}
