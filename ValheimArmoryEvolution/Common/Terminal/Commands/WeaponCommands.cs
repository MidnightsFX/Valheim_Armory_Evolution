using System;
using System.Collections.Generic;
using System.Linq;
using ValheimArmoryEvolution.modules.Parts;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    internal static partial class TerminalManager {
        private static void RegisterCommands() {
            RegisterHelpCommand();
            AddWeaponCommand(WeaponType.Sword, "blade, guard, handle, pommel", "Iron Long Wolf:Silver Wire Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Axe, "head, collar, haft, cap", "Iron BroadAxe Wolf:Silver Curved Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Mace, "head, collar, haft, cap", "Iron WarHammer Wolf:Silver Wrapped Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Knife, "blade, guard, handle, pommel", "Iron Seax Wolf:Silver Antler Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Fist, "head, plate, grip, cuff", "Iron PunchBlade Wolf:Silver Fur Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Spear, "head, collar, shaft, butt", "Iron Winged Wolf:Silver Carved Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Atgeir, "head, collar, shaft, butt", "Iron Halberd Wolf:Silver Carved Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Greatsword, "blade, guard, grip, pommel", "Iron Flamberge Wolf:Silver Cord Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Battleaxe, "head, collar, haft, cap", "Iron Moon Wolf:Silver Carved Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Sledge, "head, collar, haft, cap", "Iron Spiked Wolf:Silver Banded Raven:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Buckler, "face, boss, rim, emblem", "Iron Ringed Wolf:Silver Studded Raven:Gold 3");
            AddWeaponCommand(WeaponType.RoundShield, "face, boss, rim, emblem", "Iron Plated Wolf:Silver Double Raven:Gold 3");
            AddWeaponCommand(WeaponType.KiteShield, "face, boss, rim, emblem", "Iron Scaled Wolf:Silver Studded Raven:Gold 3");
            AddWeaponCommand(WeaponType.TowerShield, "face, boss, rim, emblem", "Iron Plated Wolf:Silver Double Raven:Gold 3");
            AddWeaponCommand(WeaponType.Shortbow, "limbs, grip, tips, wraps", "Iron Horn Carved Wolf:Silver Fur:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Longbow, "limbs, grip, tips, wraps", "Iron Warbow Carved Wolf:Silver Fur:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Greatbow, "limbs, grip, tips, wraps", "Iron Heavy Carved Wolf:Silver Fur:Gold Ruby 3");
            AddWeaponCommand(WeaponType.LightCrossbow, "prod, stock, stirrup, spanner", "Iron LightSteel Carved Wolf:Silver GoatsFoot:Gold Ruby 3");
            AddWeaponCommand(WeaponType.Crossbow, "prod, stock, stirrup, spanner", "Iron Steel Carved Wolf:Silver Windlass:Gold Ruby 3");
            AddWeaponCommand(WeaponType.HeavyCrossbow, "prod, stock, stirrup, spanner", "Iron HeavyBoxed Braced Wolf:Silver Screw:Gold Ruby 3");
        }

        private static void AddWeaponCommand(WeaponType type, string parts, string example) {
            string name = type.ToString().ToLowerInvariant(), command = $"{CommandPrefix}-{name}";
            string gem = PartCatalog.IsShield(type) ? "" : " [gem]";
            _ = new ModCommand(command, $"Format: <metal> [style:metal for {parts}]{gem} [quality] Makes one of this type, eg {command} {example}. Parts left out are the plain ones.",
                args => Make(type, args), name + "s", input => WeaponOptions(type, input), isCheat: true);
        }

        private static List<string> WeaponOptions(WeaponType type, string[] input) {
            int argument = input.Length - 2;
            if (argument == 0) { return PartCatalog.Metals.Select(metal => metal.ToString()).ToList(); }
            List<string> options = new List<string>();
            if (argument <= WeaponBuild.Parts.Length) { options.AddRange(PartCatalog.Styles(WeaponBuild.Kind(type, argument - 1))); }
            if (PartCatalog.IsShield(type) == false) { options.AddRange(PartCatalog.Gems.Select(gem => gem.ToString())); }
            return options;
        }

        private static void Make(WeaponType type, ModCommandArgs args) {
            if (Player.m_localPlayer == null || WeaponItems.Ready == false) {
                args.Output.Error("You must be in a world to make a weapon.");
                return;
            }
            if (Enum.TryParse(args.Args.GetString(0, ""), true, out Metal metal) == false || Enum.IsDefined(typeof(Metal), metal) == false) {
                args.Output.Error($"Start with a metal: {string.Join(", ", PartCatalog.Metals)}.");
                return;
            }

            WeaponBuild build = WeaponBuild.Default(type, metal);
            int quality = 1, next = 0;
            foreach (string word in args.Args.Skip(1)) {
                if (int.TryParse(word, out int level)) { quality = level; continue; }
                if (next < WeaponBuild.Parts.Length) {
                    PartKind kind = build.Kind(next);
                    string[] halves = word.Split(':');
                    int style = PartCatalog.Styles(kind).ToList().FindIndex(name => name.Equals(halves[0], StringComparison.OrdinalIgnoreCase));
                    Metal partMetal = metal;
                    if (style >= 0 && (halves.Length == 1 || Enum.TryParse(halves[1], true, out partMetal))) {
                        build = build.With(next++, new PartChoice(style, partMetal));
                        continue;
                    }
                }
                bool shield = PartCatalog.IsShield(type);
                if (shield == false && Enum.TryParse(word, true, out Gem gem)) { build = build.With(gem); continue; }
                string gems = shield ? "" : ", a gem";
                args.Output.Error(next < WeaponBuild.Parts.Length
                    ? $"'{word}' is not a {build.Kind(next).ToString().ToLowerInvariant()} ({string.Join(", ", PartCatalog.Styles(build.Kind(next)))}){gems} or a quality."
                    : shield ? $"'{word}' is not a quality." : $"'{word}' is not a gem ({string.Join(", ", PartCatalog.Gems)}) or a quality.");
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
