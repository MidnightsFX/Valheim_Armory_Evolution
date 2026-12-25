using BepInEx.Bootstrap;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;

namespace ValheimArmoryEvolution.modules.Weapons {

    // Between the classes of API/API.cs and the mod's own. A Try method says what is wrong with what it was given.
    internal static class ApiData {
        // sourceId is a mod's GUID, and null for a call that reads.
        internal static string ModName(string sourceId) =>
            sourceId == null ? "Another mod" : string.IsNullOrWhiteSpace(sourceId) ? "A mod without a sourceId" : Chainloader.PluginInfos.TryGetValue(sourceId, out BepInEx.PluginInfo mod) ? mod.Metadata.Name : sourceId;

        // What a mod's copy of the file packed.
        internal static T Read<T>(string sourceId, object packed) where T : class {
            List<string> unknown = new List<string>();
            T made = (T)API.Unpack(packed, typeof(T), unknown);
            if (unknown.Count > 0) { Logger.LogWarning($"{ModName(sourceId)} sets {string.Join(", ", unknown.Distinct())}, which a newer version of this mod understands. It is left out."); }
            return made;
        }

        internal static bool TryWeapon(string sourceId, string name, out WeaponType weapon) {
            object found = API.Unpack(name, typeof(WeaponType));
            if (found == null) { Logger.LogWarning($"{ModName(sourceId)} names the weapon {name}, which a newer version of this mod understands. The call does nothing."); }
            weapon = found == null ? default : (WeaponType)found;
            return found != null;
        }

        internal static string Lacks(string what, string name, IEnumerable<string> known) => $"there is no {what} '{name}', only {string.Join(", ", known)}";

        internal static Dictionary<API.StyleStat, float> Style(PartStyle style) =>
            ((API.StyleStat[])Enum.GetValues(typeof(API.StyleStat))).ToDictionary(stat => stat, stat => (float)FieldOf(stat).GetValue(style));

        internal static PartStyle Style(Dictionary<API.StyleStat, float> stats) {
            PartStyle style = new PartStyle();
            foreach (KeyValuePair<API.StyleStat, float> stat in stats ?? new Dictionary<API.StyleStat, float>()) { FieldOf(stat.Key).SetValue(style, stat.Value); }
            return style;
        }

        private static FieldInfo FieldOf(API.StyleStat stat) => typeof(PartStyle).GetField(stat.ToString());

        // Every number of a PartStats, by its name in Materials.yaml with a dot for one inside another.
        internal static Dictionary<string, float> Numbers(object of) {
            Dictionary<string, float> numbers = new Dictionary<string, float>();
            foreach (FieldInfo field in of.GetType().GetFields()) {
                if (field.FieldType == typeof(float) || field.FieldType == typeof(int)) { numbers[field.Name] = Convert.ToSingle(field.GetValue(of)); }
                else if (typeof(NumberSet).IsAssignableFrom(field.FieldType)) {
                    foreach (KeyValuePair<string, float> one in Numbers(field.GetValue(of) ?? Activator.CreateInstance(field.FieldType))) { numbers[$"{field.Name}.{one.Key}"] = one.Value; }
                }
            }
            return numbers;
        }

        // Those there are none of are left out and returned: a later version may have them.
        internal static List<string> Set(object of, Dictionary<string, float> numbers) {
            Dictionary<string, float> known = Numbers(of);
            foreach (KeyValuePair<string, float> number in numbers.Where(number => known.ContainsKey(number.Key))) {
                // Sets that are all 0 stay out of the settings files.
                if (number.Value == known[number.Key]) { continue; }
                string[] names = number.Key.Split('.');
                object holder = of;
                FieldInfo field = of.GetType().GetField(names[0]);
                if (names.Length > 1) {
                    holder = field.GetValue(of) ?? Activator.CreateInstance(field.FieldType);
                    field.SetValue(of, holder);
                    field = holder.GetType().GetField(names[1]);
                }
                field.SetValue(holder, field.FieldType == typeof(int) ? Mathf.RoundToInt(number.Value) : (object)number.Value);
            }
            return numbers.Keys.Where(name => known.ContainsKey(name) == false).ToList();
        }

        internal static Dictionary<string, API.Cost> Cost(Dictionary<string, PartCost> cost) =>
            cost?.ToDictionary(item => item.Key, item => new API.Cost { Amount = item.Value.Amount, PerLevel = item.Value.PerLevel });

        internal static Dictionary<string, PartCost> Cost(Dictionary<string, API.Cost> cost) =>
            cost?.Where(item => item.Value != null).ToDictionary(item => item.Key, item => new PartCost { Amount = item.Value.Amount, PerLevel = item.Value.PerLevel });

        internal static API.Moves Moves(Moveset moves) => new API.Moves {
            Weight = moves.Weight,
            Combo = moves.Combo.Select(Swing).ToList(),
            Secondary = moves.Secondary == null ? null : Swing(moves.Secondary),
        };

        private static API.Swing Swing(Swing swing) => new API.Swing {
            Animation = swing.Animation, Hands = swing.Hands, Speed = swing.Speed, Damage = swing.Damage, Stamina = swing.Stamina, Stagger = swing.Stagger,
            Knockback = swing.Knockback, Range = swing.Range, Angle = swing.Angle, Radius = swing.Radius, Overhead = swing.Overhead, NextAfter = swing.NextAfter,
            Then = swing.Then, Shatter = swing.Shatter, Strikes = swing.Strikes,
        };

        // Null for null, which leaves them as the plain shape's.
        internal static bool TryMoves(API.Moves from, out Moveset moves, out string problem) {
            (moves, problem) = (null, null);
            if (from == null) { return true; }
            moves = new Moveset { Weight = from.Weight, Combo = from.Combo == null ? null : new List<Swing>() };
            for (int i = 0; i < (from.Combo?.Count ?? 0); i++) {
                if (TrySwing(from.Combo[i], $"swing {i + 1} of its combo", out Swing swing, out problem) == false) { return false; }
                moves.Combo.Add(swing);
            }
            return from.Secondary == null || TrySwing(from.Secondary, "its secondary swing", out moves.Secondary, out problem);
        }

        private static bool TrySwing(API.Swing from, string which, out Swing swing, out string problem) {
            (swing, problem) = (null, $"{which} names no animation");
            if (string.IsNullOrEmpty(from?.Animation)) { return false; }
            swing = new Swing {
                Animation = from.Animation, Hands = from.Hands, Speed = from.Speed, Damage = from.Damage, Stamina = from.Stamina, Stagger = from.Stagger,
                Knockback = from.Knockback, Range = from.Range, Angle = from.Angle, Radius = from.Radius, Overhead = from.Overhead, NextAfter = from.NextAfter,
                Then = from.Then, Shatter = from.Shatter, Strikes = from.Strikes,
            };
            problem = MovesetSettings.IsUsable(swing) ? null : $"{which} has a speed of {from.Speed}, which has to be at least {MovesetSettings.MinSpeed}";
            return problem == null;
        }
    }
}
