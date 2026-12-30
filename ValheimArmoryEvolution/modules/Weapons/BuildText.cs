using System;
using System.Linq;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // A build as a text, which is how it is saved in an item and reaches other players. It all goes by name, as
    // numbers differ from version to version and with what other mods add. After the gem is a shield's paint, and
    // after that the word for two made as one item:
    // Sword.Ruby.None/Arming:Iron/Bar:Bronze/Leather:TrollHide+Iron/Disc:Iron
    // Sword.Ruby.None.Dual/Arming:Iron/Bar:Bronze/Leather:TrollHide+Iron/Disc:Iron
    internal static class BuildText {
        private const string Dual = "Dual";

        internal static string Write(WeaponBuild build) {
            return $"{build.Type}.{build.Gem}.{ShieldPaints.Key(build.Paint)}{(build.Dual ? "." + Dual : "")}" + string.Concat(build.Parts.Select(part => $"/{build.Component(part).Shapes[build[part].Style]}:{string.Join("+", build[part].Materials)}"));
        }

        // Whether it can be read at all; whether a weapon can be made like that is for WeaponBuild.IsSound.
        internal static bool TryRead(string text, out WeaponType type, out Gem gem, out byte paint, out bool dual, out PartChoice[] parts) {
            (type, gem, paint, dual, parts) = (default, default, default, default, null);
            string[] sections = text.Split('/'), whole = sections[0].Split('.');
            dual = whole.Length == 4 && whole[3] == Dual;
            if (whole.Length != (dual ? 4 : 3) || TryName(whole[0], out type) == false || TryName(whole[1], out gem) == false) { return false; }
            paint = (byte)ShieldPaints.Numbered(whole[2]);
            parts = new PartChoice[WeaponCatalog.Of(type).Components.Count];
            if (sections.Length != 1 + parts.Length) { return false; }
            for (int part = 0; part < parts.Length; part++) {
                string[] halves = sections[part + 1].Split(':');
                if (halves.Length != 2) { return false; }
                WeaponComponent component = WeaponCatalog.Of(type).Components[part];
                int style = component.Find(halves[0]);
                PartMaterial[] materials = halves[1].Split('+').Select(PartMaterial.Find).ToArray();
                if (materials.Length > PartChoice.Slots || materials.Contains(null)) { return false; }
                PartChoice? choice = style < 0 ? null : new PartChoice(style, materials);
                if (style < 0 || component.Takes(style, materials[0]) == false) { choice = component.Replacing(halves[0], materials) ?? choice; }
                if (choice == null) { return false; }
                parts[part] = choice.Value;
            }
            return true;
        }

        // Enum.TryParse takes any number as well.
        private static bool TryName<T>(string text, out T value) where T : struct, Enum => Enum.TryParse(text, out value) && Enum.IsDefined(typeof(T), value);
    }
}
