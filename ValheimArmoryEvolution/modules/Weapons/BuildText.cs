using System;
using System.Globalization;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // A build as a text, which is how it is saved in an item and reaches other players. All but a shield's paint goes by name,
    // as the numbers of what other mods add differ from game to game:
    // Sword.Ruby.0/Arming:Iron/Bar:Bronze/Leather:TrollHide+Iron/Disc:Iron
    internal static class BuildText {
        internal static string Write(WeaponBuild build) {
            return $"{build.Type}.{build.Gem}.{build.Paint}" + string.Concat(WeaponBuild.Parts.Select(part => $"/{build.Component(part).Shapes[build[part].Style]}:{string.Join("+", build[part].Materials)}"));
        }

        // Whether it can be read at all; whether a weapon can be made like that is for WeaponBuild.IsSound.
        internal static bool TryRead(string text, out WeaponType type, out Gem gem, out byte paint, out PartChoice[] parts) {
            (type, gem, paint) = (default, default, default);
            parts = new PartChoice[WeaponBuild.Parts.Length];
            string[] sections = text.Split('/'), whole = sections[0].Split('.');
            if (sections.Length != 1 + parts.Length || whole.Length != 3 || TryName(whole[0], out type) == false || TryName(whole[1], out gem) == false
                || byte.TryParse(whole[2], NumberStyles.None, CultureInfo.InvariantCulture, out paint) == false) {
                return false;
            }
            for (int part = 0; part < parts.Length; part++) {
                string[] halves = sections[part + 1].Split(':');
                if (halves.Length != 2) { return false; }
                WeaponComponent component = WeaponCatalog.Of(type).Components[part];
                int style = component.Find(halves[0]);
                PartMaterial[] materials = halves[1].Split('+').Select(PartMaterial.Find).ToArray();
                if (materials.Length > PartChoice.Slots || materials.Contains(null)) { return false; }
                PartChoice? choice = style < 0 ? component.Replacing(halves[0], materials) : new PartChoice(style, materials);
                if (choice == null) { return false; }
                parts[part] = choice.Value;
            }
            return true;
        }

        // Enum.TryParse takes any number as well.
        private static bool TryName<T>(string text, out T value) where T : struct, Enum => Enum.TryParse(text, out value) && Enum.IsDefined(typeof(T), value);
    }
}
