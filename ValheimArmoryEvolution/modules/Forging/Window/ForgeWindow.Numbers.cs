using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    internal partial class ForgeWindow {
        // Listed only among all of them.
        private static readonly HashSet<string> lesser = new HashSet<string> {
            "$vae_stat_secondary", "$vae_stat_lungestamina", "$vae_stat_throwstamina", "$vae_stat_reach", "$item_blockforce", "$item_knockback", "$item_backstab", "$item_weight", "$vae_stat_stagger", "$vae_stat_sweep", "$vae_stat_dig",
            "$vae_stat_swingmove", "$vae_stat_adrenaline", "$vae_stat_parrystamina", "$vae_stat_hurtstamina", "$se_blockstamina", "$se_dodgestamina", "$se_runstamina", "$vae_stat_drawnwalk", "$vae_stat_drawnrun", "$vae_stat_reloadwalk",
            "$vae_stat_reloadrun", "$vae_stat_chargedcost", "$item_eitrregen_modifier", "$vae_stat_spread",
        };

        private bool allStats;
        // The best a type reaches in each stat with its plain shapes, in any material at top quality.
        private readonly Dictionary<WeaponKind, Dictionary<string, float>> full = new Dictionary<WeaponKind, Dictionary<string, float>>();

        private int Quality => current?.Quality ?? picked?.m_quality ?? 1;
        private List<StatLine> StatsOf(WeaponBuild build, int? without = null, int? at = null) => build.Definition.Stats(WeaponCompiler.Peek(build, without), at ?? Quality).ToList();

        private static IEnumerable<string> Differing(List<StatLine> one, List<StatLine> other) {
            foreach (string name in one.Concat(other).Select(number => number.Name).Distinct()) {
                if (Mathf.Abs(one.FirstOrDefault(number => number.Name == name).Value - other.FirstOrDefault(number => number.Name == name).Value) > 0.001f) { yield return name; }
            }
        }

        // The stats a part has a hand in: by its material, by its shape, or as a gem.
        private HashSet<string> Touches(int part) {
            List<StatLine> all = StatsOf(chosen);
            if (part == Extra) { return new HashSet<string>(chosen.Definition.TakesGem ? Differing(all, StatsOf(chosen.With(Gem.None))) : new string[0]); }
            HashSet<string> names = new HashSet<string>(Differing(all, StatsOf(chosen, part)));
            names.UnionWith(WeaponStats.Of(chosen.Component(part), chosen[part].Style, chosen[part].Material, Quality).Select(line => line.Name).Where(name => all.Any(number => number.Name == name)));
            return names;
        }

        // What of a stat comes from a part: from its material, and what its shape does to that.
        private string Source(int part, StatLine number) {
            if (part == Extra) { return chosen.Definition.TakesGem && chosen.Gem != Gem.None && Differing(StatsOf(chosen), StatsOf(chosen.With(Gem.None))).Contains(number.Name) ? Kit.Say(WeaponCatalog.NameToken(chosen.Gem)) : ""; }
            List<string> from = new List<string>();
            StatLine gives = WeaponStats.Of(chosen.Component(part), chosen[part].Style, chosen[part].Material, Quality).FirstOrDefault(line => line.Name == number.Name);
            if (gives.Name != null && gives.Format != WeaponStats.YesOrNo && gives.Value != 0f) { from.Add(Kit.Say(chosen[part].Material.NameToken) + (Mathf.Abs(gives.Value - number.Value) < 0.05f ? "" : " " + WeaponStats.Text(gives.Value, gives.Format))); }
            float bare = StatsOf(chosen, part).FirstOrDefault(one => one.Name == number.Name).Value;
            string shape = WeaponStats.ChangeText(number, bare);
            if (number.Name == "$item_weight") { shape = Mathf.Abs(number.Value - bare) < 0.05f ? "" : WeaponStats.Text(number.Value - bare, WeaponStats.Signed(number.Format)); }
            if (shape != "") { from.Add(Kit.Say("$vae_forge_shapedoes", shape)); }
            return string.Join(", ", from);
        }

        private float Full(string name) {
            if (full.TryGetValue(chosen.Kind, out Dictionary<string, float> most) == false) {
                full[chosen.Kind] = most = new Dictionary<string, float>();
                foreach (PartMaterial metal in WeaponCatalog.Materials.Where(material => material.Kind == MaterialKind.Metal)) {
                    WeaponBuild build = WeaponBuild.Default(chosen.Type, metal).Paired(chosen.Dual);
                    IEnumerable<WeaponBuild> builds = build.Definition.TakesGem && metal == WeaponCatalog.Materials.Last(material => material.Kind == MaterialKind.Metal) ? WeaponCatalog.Gems.Select(gem => build.With(gem)) : new[] { build };
                    foreach (StatLine number in builds.SelectMany(one => StatsOf(one, at: WeaponCompiler.Peek(one).Shared.m_maxQuality))) { most[number.Name] = Mathf.Max(number.Value, most.TryGetValue(number.Name, out float had) ? had : 0f); }
                }
            }
            return most.TryGetValue(name, out float best) ? best : 0f;
        }

        private static bool Barred(StatLine number) => number.Format != WeaponStats.YesOrNo && number.Format.StartsWith("+") == false;

        private void ShowNumbers() {
            if (stage == null) { return; }
            WeaponBuild build = tried ?? chosen;
            current = WorkOf(build, out bool changed, out bool finished);
            stage.Show(build, current.Quality);
            Aim();
            weaponName.text = Kit.Say(WeaponCompiler.Peek(build).Shared.m_name);
            weaponIcon.sprite = PictureOf(groups[PlaceOf(chosen.Kind)]);
            if (effect != null && open is int one) {
                effect.text = Kit.Say(one < Extra ? build.Definition.EffectOf(build, one) : build.Definition.TakesGem ? build.Gem == Gem.None ? "" : WeaponCatalog.NameToken(build.Gem) + "_effect" : "");
                if (effect.text == Kit.Say("$vae_effect_none")) { effect.text = ""; }
            }

            int? focus = open ?? hot;
            List<StatLine> after = StatsOf(build), before = after;
            if (tried != null) { before = StatsOf(chosen); }
            else if (open == null && converts) { before = chosen.Definition.Stats(WeaponStats.Vanilla(picked, chosen), picked.m_quality).ToList(); }
            else if (open == null && picked != null && WeaponItems.TryGetBuild(picked, out WeaponBuild now)) { before = StatsOf(now, at: picked.m_quality); }
            HashSet<string> moved = new HashSet<string>(Differing(before, after));
            IEnumerable<string> names = after.Concat(before).Select(number => number.Name).Distinct();
            HashSet<string> mine = open == null && hot is int over ? Touches(over) : null;
            names = open != null ? touched : mine != null ? names.Where(mine.Contains) : allStats ? names
                : names.Where(name => moved.Contains(name) || (lesser.Contains(name) == false && after.First(number => number.Name == name).Format != WeaponStats.YesOrNo));
            string heading = tried != null ? Kit.Say("$vae_forge_with", triedName) : focus is int part ? callouts[part].Name : converts ? Kit.Say("$vae_forge_converted") : changed && picked != null ? Kit.Say("$vae_forge_changed") : Kit.Say("$item_quality") + " " + current.Quality;
            quality.text = heading;
            quality.color = tried != null || focus != null ? Kit.Orange : Kit.Soft;
            int rows = names.Count();
            needed = WellTop + RowTall + NameTall + PriceTall + Wood + (open != null ? rows * 46f + 8f : allStats && focus == null ? rows * 30f + 52f : 0f);
            LayBoard();
            ShowPrice(build, changed, finished);
            ShowStats(names.ToList(), before, after, moved, focus);
        }

        private void ShowStats(List<string> names, List<StatLine> before, List<StatLine> after, HashSet<string> moved, int? focus) {
            Kit.Empty(stats);
            bool thin = allStats && focus == null, button = focus == null;
            float room = BoardSize.y - WellTop - RowTall - NameTall - PriceTall - Wood - (button ? 52f : 8f), high = Mathf.Min(thin ? 30f : 46f, room / Mathf.Max(1, names.Count)), y = 4f;
            foreach (string name in names) {
                StatLine to = after.FirstOrDefault(number => number.Name == name), from = before.FirstOrDefault(number => number.Name == name), any = to.Name != null ? to : from;
                // One that only some of the options have.
                bool absent = any.Name == null;
                if (absent) { any = to = new StatLine(name, 0f, "'-'"); }
                bool differs = moved.Contains(name), better = to.Value > from.Value != any.LowerIsBetter;
                Color color = differs ? better ? Kit.Better : Kit.Worse : Kit.Words;
                RectTransform line = Kit.Box(stats, "Stat", 24f, y, StatsWide - 48f, high);
                string value = Kit.Say(WeaponStats.Text(to.Value, any.Format)), old = differs ? Kit.Say(WeaponStats.Text(from.Value, any.Format)) + "  >" : focus is int part && tried == null && to.Name != null ? Source(part, to) : "";
                float texts = Mathf.Min(27f, high), delta = differs && any.Format != WeaponStats.YesOrNo ? 76f : 0f;
                TMP_Text shown = Kit.Text(line, "Value", StatsWide - 48f - delta - 90f, 0f, 90f, texts, 20f, color, bold: true, TextAlignmentOptions.Right);
                shown.text = value;
                float wide = shown.GetPreferredValues(value, 1000f, texts).x + 10f;
                if (delta > 0f) { Kit.Text(line, "Change", StatsWide - 48f - delta, 0f, delta, texts, 18f, color, bold: true, TextAlignmentOptions.Right).text = WeaponStats.Text(to.Value - from.Value, WeaponStats.Signed(any.Format)); }
                TMP_Text label = Kit.Text(line, "Name", 0f, 0f, 200f, texts, 18f, Kit.Words);
                label.text = Kit.Say(name);
                float named = Mathf.Min(label.GetPreferredValues(label.text, 1000f, texts).x + 4f, 210f);
                label.rectTransform.sizeDelta = new Vector2(named, texts);
                Kit.Text(line, "From", named + 8f, 0f, Mathf.Max(10f, StatsWide - 48f - delta - wide - named - 8f), texts, 16f, Kit.Faint, align: TextAlignmentOptions.Right).text = old;
                if (absent || (tried != null && differs == false)) { line.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f; }
                if (thin == false && high > 38f && absent == false && Full(name) > 0f && Barred(any)) {
                    float most = Mathf.Max(Full(name), to.Value, from.Value, 0.001f), a = Mathf.Clamp01(from.Value / most), b = Mathf.Clamp01(to.Value / most), whole = StatsWide - 48f;
                    Kit.Plate(line, "Bar", 0f, 29f, whole, 5f, new Color(1f, 0.92f, 0.8f, 0.13f), blocks: false);
                    Kit.Plate(line, "Has", 0f, 29f, whole * Mathf.Min(a, b), 5f, new Color(0.91f, 0.86f, 0.78f), blocks: false);
                    if (differs) { Kit.Plate(line, "Gains", whole * Mathf.Min(a, b), 29f, whole * Mathf.Abs(b - a), 5f, color, blocks: false); }
                }
                y += high;
            }
            if (names.Count == 0) { Kit.Text(stats, "None", 24f, y, 400f, 30f, 18f, Kit.Faint).text = Kit.Say(focus == Extra ? "$vae_forge_nostats" : "$vae_forge_looksonly"); y += 34f; }
            if (button) {
                Plate all = Kit.Plate(stats, "All", 12f, y + 2f, StatsWide - 24f, 40f, Kit.Clear);
                Kit.Text(all.transform, "Text", 0f, 0f, StatsWide - 24f, 40f, 18f, Kit.Orange, bold: true, TextAlignmentOptions.Center).text = Kit.Say(allStats ? "$vae_forge_mainstats" : "$vae_forge_allstats");
                Kit.Press(all, () => { allStats = allStats == false; ShowNumbers(); }, over => all.Paint(over ? Kit.Hot : Kit.Clear));
                y += 42f;
            }
            stats.sizeDelta = new Vector2(StatsWide, y);
        }

        private void ShowPrice(WeaponBuild build, bool changed, bool finished) {
            Kit.Empty(bill);
            bool free = ForgeWork.IsFree(player);
            Dictionary<ItemDrop, int> without = tried == null ? null : WorkOf(chosen, out _, out _).Price.ToDictionary(cost => cost.m_resItem, cost => cost.m_amount);
            List<(ItemDrop Item, int Amount, bool Short)> entries = current.Price.Select(cost => (cost.m_resItem, cost.m_amount, free == false && ForgeWork.Has(player, forge, cost) == false)).Concat(current.Returned.Select(back => (back.Key, -back.Value, false))).ToList();
            float size = Mathf.Min(66f, (StatsWide - 48f + 8f) / Mathf.Max(1, entries.Count) - 8f), y = 32f;
            for (int i = 0; i < entries.Count; i++) {
                (ItemDrop item, int amount, bool lacks) = entries[i];
                bool moved = without != null && (without.TryGetValue(item, out int had) ? had : 0) != amount;
                Plate tile = Kit.Plate(bill, "Cost", 24f + i * (size + 8f), y, size, 82f, Kit.Well, moved ? Kit.Orange : Kit.Rim, 1f);
                Kit.Picture(tile.transform, "Icon", (size - 46f) / 2f, 6f, 46f).sprite = item.m_itemData.GetIcon();
                Kit.Text(tile.transform, "Amount", 2f, 54f, size - 4f, 24f, 17f, amount < 0 ? Kit.Better : lacks ? Kit.Missing : Kit.Words, bold: true, TextAlignmentOptions.Center).text = amount < 0 ? $"+{-amount}" : $"{Held(item)}/{amount}";
                int stored = LinkedChests.Count(forge, item.m_itemData.m_shared.m_name);
                Kit.Tooltip(tile.gameObject, item.m_itemData.m_shared.m_name + (amount < 0 ? " $vae_forge_returned" : ""), amount > 0 && stored > 0 ? Kit.Say("$DA_storage_count", stored.ToString()) : "");
            }

            bool upgrade = picked != null && converts == false && changed == false;
            string kind = picked == null ? station.NameToken + "_make" : converts ? "$vae_forge_convert" : upgrade ? "$vae_forge_upgrade" : "$vae_forge_change";
            string reason = finished ? "$vae_forge_finished" : upgrade || converts || KnowsChanges() ? current.Problem(player, forge) : "$vae_forge_unknown";
            string lacking = string.Join(", ", entries.Where(entry => entry.Short).Select(entry => Kit.Say(entry.Item.m_itemData.m_shared.m_name)));
            TMP_Text why = Kit.Text(bill, "Why", 24f, -4f, StatsWide - 48f, 36f, 17f, Kit.Missing);
            why.textWrappingMode = TextWrappingModes.Normal;
            // Materials do not help where another reason stands in the way.
            bool onlyShort = lacking != "" && (reason == null || reason == "$msg_missingrequirement");
            why.text = fetching != null ? Kit.Say("$vae_forge_waiting") : note.Text != null ? Kit.Say(note.Text) : onlyShort ? Kit.Say("$vae_forge_short", lacking.ToLowerInvariant())
                : Kit.Say(reason ?? (WeaponItems.LacksParts(picked) ? WeaponTooltip.LacksParts : ""));
            if (fetching != null) { why.color = Kit.Soft; }
            bool can = reason == null && lacking == "" && finished == false;
            Button button = GamePieces.Button(bill, "Work", 8f, y + 92f, StatsWide - 16f, 62f, upgrade && finished == false ? Kit.Say("$vae_forge_upgradeto", current.Quality.ToString()) : Kit.Say(kind), 30f, Work);
            button.interactable = can;
            if (can == false) { button.GetComponentInChildren<TMP_Text>().color = new Color(0.62f, 0.62f, 0.62f); }
        }
    }
}
