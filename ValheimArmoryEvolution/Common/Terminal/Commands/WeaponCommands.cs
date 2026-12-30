using System;
using System.Collections.Generic;
using System.Linq;
using ValheimArmoryEvolution.modules.Weapons;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    internal static partial class TerminalManager {
        // Makes two as one item.
        private const string Dual = "dual";

        internal static void Init() {
            _ = new ModCommand($"{CommandPrefix}-help", "Lists this mod's console commands.", Help);
            foreach (WeaponDefinition weapon in WeaponCatalog.All) { AddWeaponCommand(weapon); }
        }

        private static void AddWeaponCommand(WeaponDefinition weapon) {
            string command = $"{CommandPrefix}-{weapon.Type}".ToLowerInvariant();
            string components = string.Join(", ", weapon.Components.Select(component => component.Name.ToLowerInvariant()));
            string example = string.Join(" ", weapon.Components.Select(component => component.Shapes.Last() + (component.Part == 1 ? ":Silver" : "")));
            _ = new ModCommand(command, $"Format: <material> [shape:material for {components}]{(weapon.TakesGem ? " [gem]" : "")}{(weapon.ComesDual ? " [dual]" : "")} [quality] Makes one of this type, eg {command} Iron {example}{(weapon.TakesGem ? " Ruby" : "")} 3. Parts left out are the plain ones.",
                (args, output) => Make(weapon, args, output), input => WeaponOptions(weapon, input), isCheat: true);
        }

        private static List<string> WeaponOptions(WeaponDefinition weapon, string[] input) {
            int argument = input.Length - 2;
            if (argument == 0) { return Taken(weapon).Select(material => material.ToString()).ToList(); }
            List<string> options = new List<string>();
            if (argument <= weapon.Components.Count) { options.AddRange(weapon.Components[argument - 1].Shapes); }
            if (weapon.TakesGem) { options.AddRange(WeaponCatalog.Gems.Select(gem => gem.ToString())); }
            if (weapon.ComesDual) { options.Add(Dual); }
            return options;
        }

        private static IEnumerable<PartMaterial> Taken(WeaponDefinition weapon) => WeaponCatalog.Materials.Where(material => weapon.Components.Any(component => component.Takes(material)));

        private static void Make(WeaponDefinition weapon, string[] args, TerminalOutput output) {
            if (Player.m_localPlayer == null || WeaponItems.Ready == false) {
                output.Error("You must be in a world to make a weapon.");
                return;
            }
            PartMaterial material = PartMaterial.Find(args.FirstOrDefault() ?? "");
            if (material == null || Taken(weapon).Contains(material) == false) {
                output.Error($"Start with a material: {string.Join(", ", Taken(weapon))}.");
                return;
            }

            WeaponBuild build = WeaponBuild.Default(weapon.Type, material);
            int quality = 1, next = 0;
            foreach (string word in args.Skip(1)) {
                if (int.TryParse(word, out int level)) { quality = level; continue; }
                WeaponComponent component = next < weapon.Components.Count ? weapon.Components[next] : null;
                string[] halves = word.Split(':');
                PartMaterial partMaterial = halves.Length > 1 ? PartMaterial.Find(halves[1]) : component != null ? build[next].Material : material;
                if (component != null && component.Find(halves[0]) >= 0 && partMaterial != null) {
                    int shape = component.Find(halves[0]);
                    if (component.Takes(shape, partMaterial) == false) {
                        output.Error($"{component.Shapes[shape]} does not come in {partMaterial}, only in {string.Join(", ", WeaponCatalog.Materials.Where(one => component.Takes(shape, one)))}.");
                        return;
                    }
                    build = build.With(next++, new PartChoice(shape, partMaterial));
                    continue;
                }
                if (weapon.ComesDual && word.Equals(Dual, StringComparison.OrdinalIgnoreCase)) { build = build.Paired(true); continue; }
                if (weapon.TakesGem && Enum.TryParse(word, true, out Gem gem)) { build = build.With(gem); continue; }
                List<string> expected = new List<string>();
                if (component != null) { expected.Add($"a {component.Name.ToLowerInvariant()} ({string.Join(", ", component.Shapes)})"); }
                if (weapon.TakesGem) { expected.Add($"a gem ({string.Join(", ", WeaponCatalog.Gems)})"); }
                if (weapon.ComesDual) { expected.Add($"'{Dual}'"); }
                output.Error($"'{word}' is not {string.Join(", ", expected.Append("a quality"))}.");
                return;
            }

            Player player = Player.m_localPlayer;
            ItemDrop.ItemData item = WeaponItems.Make(build, quality, player.GetPlayerID(), player.GetPlayerName());
            if (player.GetInventory().AddItem(item) == false) {
                output.Error("Your inventory is full.");
                return;
            }
            output.Info($"Made {build.ToText()} at quality {quality}.");
        }
    }
}
