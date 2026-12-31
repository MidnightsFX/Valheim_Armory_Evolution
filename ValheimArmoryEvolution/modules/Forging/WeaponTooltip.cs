using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // What a forged weapon's tooltip says of its parts. An enchanted weapon's text is Epic Loot's, which writes its stats as the
    // game does, turns what is orange or yellow into its own blue, and shows its details while the same keys are held.
    internal static class WeaponTooltip {
        private const string Plain = "orange", Dim = "#c0c0c0ff";

        // Four small diamonds, which the game's fonts have. Epic Loot marks its own lines with single diamonds and stars.
        internal const string Marker = "\u2756";

        internal const string LacksParts = "<color=#ffbf66>$vae_forge_lacksparts</color>";

        private const string Header = "$vae_tooltip_parts:";

        // The game's lines that this mod's stats go below: the last of them that a tooltip has.
        private static readonly string[] stats = { "$item_backstab", "$item_knockback", "$item_parryadrenaline", "$item_parrybonus", "$item_blockforce", "$item_blockarmor", "$item_repairlevel", "$item_durability", "$item_weight" };

        private sealed class Section {
            internal string Stats, Parts;
            internal StatChange[] Changes;
        }

        // The game asks for the text again every frame.
        private static readonly Dictionary<(WeaponBuild, int, bool), Section> sections = new Dictionary<(WeaponBuild, int, bool), Section>();

        internal static void Register() => WeaponSettings.Changed += sections.Clear;

        // The game's own inventory takes the left trigger for its Shift.
        internal static bool Detailed => ZInput.GetKey(KeyCode.LeftShift) || ZInput.GetKey(KeyCode.RightShift) || ZInput.GetButton("JoyLTrigger");

        internal static string Add(string tooltip, WeaponBuild build, int quality) {
            bool detailed = Detailed;
            if (sections.TryGetValue((build, quality, detailed), out Section section) == false) {
                sections[(build, quality, detailed)] = section = Write(build, quality, detailed);
            }
            StringBuilder text = new StringBuilder(tooltip.TrimEnd());
            string after = stats.FirstOrDefault(name => Find(tooltip, name) >= 0);
            text.Insert(after == null ? text.Length : EndOfLine(text.ToString(), Find(tooltip, after)), section.Stats);
            foreach (StatChange change in section.Changes) { Mark(text, change); }
            string key = ZInput.IsGamepadActive() ? "$KEY_LTrigger" : "$vae_tooltip_key";
            return text.Append(section.Parts).Append(detailed ? "" : $"\n[<color=yellow><b>{key}</b></color>] $vae_tooltip_hold").ToString();
        }

        // Other mods may leave a tooltip without a text.
        internal static bool IsIn(string text) => text?.Contains(Header) == true;

        private static Section Write(WeaponBuild build, int quality, bool detailed) {
            CompiledWeapon weapon = WeaponCompiler.Get(build);
            StringBuilder text = new StringBuilder($"\n\n{Header}");
            foreach (int i in build.Parts) {
                WeaponComponent component = build.Component(i);
                PartChoice part = build[i];
                text.Append($"\n{Marker} {component.NameToken}: <color={Plain}>{part.Material.NameToken} {component.ShapeToken(part.Style)}</color>");
                // What else it is made of, after the material that names it.
                if (part[1] != null) { text.Append($" ({string.Join(", ", part.Materials.Skip(1).Select(material => material.NameToken))})"); }
                if (detailed == false) { continue; }
                Detail(text, WeaponStats.Line(WeaponStats.Of(component, part.Style, part.Material, quality)));
                string effect = build.Definition.EffectOf(build, i);
                if (effect != WeaponStats.NoEffect) { Detail(text, effect); }
            }
            if (build.Gem != Gem.None) {
                string gem = WeaponCatalog.NameToken(build.Gem);
                text.Append($"\n{Marker} $vae_gem: <color={Plain}>{gem}</color>");
                if (detailed) { Detail(text, $"{gem}_effect"); }
            }
            return new Section {
                Stats = WeaponStats.InTooltip(weapon, quality), Parts = text.ToString(),
                Changes = detailed ? WeaponStats.Changes(weapon, quality, WeaponCompiler.Plain(build)).ToArray() : new StatChange[0],
            };
        }

        private static void Detail(StringBuilder text, string line) {
            if (line != "") { text.Append($"\n<indent=1.5em><color={Dim}>{line}</color></indent>"); }
        }

        // Colors a stat the shapes or the gem change, and says by how much. One an enchantment changes too keeps Epic Loot's color.
        private static void Mark(StringBuilder text, StatChange change) {
            string all = text.ToString();
            int line = Find(all, change.Name);
            if (line < 0) { return; }
            int end = EndOfLine(all, line);
            string plain = $"<color={Plain}>";
            int number = all.IndexOf(plain, line, end - line, StringComparison.Ordinal);
            // The game's lines of damage end in a space of their own.
            string space = string.CompareOrdinal(all, end - 9, " </color>", 0, 9) == 0 ? "" : " ";
            if (number < 0 || change.IsWhole == false) { text.Insert(end, $"{space}<color={change.Color}>{change.Text}</color>"); }
            if (number >= 0) { text.Remove(number, plain.Length).Insert(number, $"<color={change.Color}>"); }
        }

        // Where the line of a stat starts, or -1.
        private static int Find(string text, string name) => text.IndexOf($"\n{name}: ", StringComparison.Ordinal);

        private static int EndOfLine(string text, int line) {
            int end = text.IndexOf('\n', line + 1);
            if (end < 0) { return text.Length; }
            return text[end - 1] == '\r' ? end - 1 : end;
        }
    }
}
