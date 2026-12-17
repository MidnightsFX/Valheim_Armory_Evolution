using System;
using System.Collections.Generic;
using System.Linq;
using ValheimArmoryEvolution.modules.Weapons;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    internal static partial class TerminalManager {
        private static void RegisterCommands() {
            RegisterHelpCommand();
            foreach (WeaponDefinition weapon in WeaponCatalog.All) { AddWeaponCommand(weapon); }
        }

        private static void AddWeaponCommand(WeaponDefinition weapon) {
            string name = weapon.Type.ToString().ToLowerInvariant(), command = $"{CommandPrefix}-{name}";
            string components = string.Join(", ", weapon.Components.Select(component => component.Name.ToLowerInvariant()));
            string example = string.Join(" ", weapon.Components.Select(component => component.Shapes.Last() + (component.Part == 1 ? ":Silver" : "")));
            _ = new ModCommand(command, $"Format: <metal> [shape:metal for {components}]{(weapon.TakesGem ? " [gem]" : "")} [quality] Makes one of this type, eg {command} Iron {example}{(weapon.TakesGem ? " Ruby" : "")} 3. Parts left out are the plain ones.",
                args => Make(weapon, args), name + "s", input => WeaponOptions(weapon, input), isCheat: true);
        }

        private static List<string> WeaponOptions(WeaponDefinition weapon, string[] input) {
            int argument = input.Length - 2;
            if (argument == 0) { return WeaponCatalog.Metals.Select(metal => metal.ToString()).ToList(); }
            List<string> options = new List<string>();
            if (argument <= weapon.Components.Count) { options.AddRange(weapon.Components[argument - 1].Shapes); }
            if (weapon.TakesGem) { options.AddRange(WeaponCatalog.Gems.Select(gem => gem.ToString())); }
            return options;
        }

        private static void Make(WeaponDefinition weapon, ModCommandArgs args) {
            if (Player.m_localPlayer == null || WeaponItems.Ready == false) {
                args.Output.Error("You must be in a world to make a weapon.");
                return;
            }
            if (Enum.TryParse(args.Args.GetString(0, ""), true, out Metal metal) == false || WeaponCatalog.Has(metal) == false) {
                args.Output.Error($"Start with a metal: {string.Join(", ", WeaponCatalog.Metals)}.");
                return;
            }

            WeaponBuild build = WeaponBuild.Default(weapon.Type, metal);
            int quality = 1, next = 0;
            foreach (string word in args.Args.Skip(1)) {
                if (int.TryParse(word, out int level)) { quality = level; continue; }
                WeaponComponent component = next < weapon.Components.Count ? weapon.Components[next] : null;
                string[] halves = word.Split(':');
                Metal partMetal = metal;
                if (component != null && component.Find(halves[0]) >= 0 && (halves.Length == 1 || Enum.TryParse(halves[1], true, out partMetal))) {
                    build = build.With(next++, new PartChoice(component.Find(halves[0]), partMetal));
                    continue;
                }
                if (weapon.TakesGem && Enum.TryParse(word, true, out Gem gem)) { build = build.With(gem); continue; }
                List<string> expected = new List<string>();
                if (component != null) { expected.Add($"a {component.Name.ToLowerInvariant()} ({string.Join(", ", component.Shapes)})"); }
                if (weapon.TakesGem) { expected.Add($"a gem ({string.Join(", ", WeaponCatalog.Gems)})"); }
                args.Output.Error($"'{word}' is not {string.Join(", ", expected.Append("a quality"))}.");
                return;
            }

            Player player = Player.m_localPlayer;
            ItemDrop.ItemData item = WeaponItems.Make(build, quality, player.GetPlayerID(), player.GetPlayerName());
            if (player.GetInventory().AddItem(item) == false) {
                args.Output.Error("Your inventory is full.");
                return;
            }
            args.Output.Info($"Made {build} at quality {quality}.");
        }
    }
}
