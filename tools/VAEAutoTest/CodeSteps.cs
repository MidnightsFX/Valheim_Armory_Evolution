using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Reads weapons as this version of the mod saves them (saved_weapons.txt), which has to keep giving the same ones.
    // Their stats go into stats.txt beside the pictures, to compare the runs of two versions.
    internal static class CodeSteps {

        internal static IEnumerator Run() {
            using StreamReader reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("VAEAutoTest.saved_weapons.txt"));
            string[] lines = reader.ReadToEnd().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int wrong = 0;
            List<int> stale = new List<int>();
            using StreamWriter stats = new StreamWriter(Path.Combine(AutoTest.ShotDir, "stats.txt"));
            foreach (string line in lines) {
                string code = line.Substring(0, line.IndexOf(' ')), want = line.Substring(code.Length + 1).Trim();
                if (WeaponBuild.TryParse(code, out WeaponBuild build) == false || build.ToString() != want || build.ToText() != code) {
                    stale.Add(Array.IndexOf(lines, line));
                    if (wrong++ < 5) { AutoTest.Log($"codes {code} is {(WeaponBuild.TryParse(code, out _) ? build.ToString() : "not a weapon")}, not {want}"); }
                    continue;
                }
                ItemDrop.ItemData item = WeaponItems.Make(build, 2, 0L, "");
                Recipe recipe = ObjectDB.instance.GetRecipe(item);
                stats.WriteLine($"== {line}\nprefab {item.m_dropPrefab.name}\n{Text(item.m_shared, "")}costs {recipe.m_craftingStation?.name} {recipe.m_minStationLevel}: "
                    + string.Join(", ", recipe.m_resources.Select(r => $"{r.m_resItem.name} {r.m_amount}/{r.m_amountPerLevel}")));
            }
            AutoTest.Log($"codes: {lines.Length} saved weapons read, {wrong} wrong");
            if (wrong > 0) {
                AutoTest.Fail($"{wrong} saved weapons changed");
                Renew(lines, stale);
            }
            yield break;
        }

        // When the bows' shapes or materials change on purpose, their saved weapons no longer read: this writes the file anew
        // beside the pictures, with other bows in their places, to copy over saved_weapons.txt.
        private static void Renew(string[] lines, List<int> stale) {
            System.Random random = new System.Random(7);
            Gem[] gems = ((Gem[])Enum.GetValues(typeof(Gem))).Where(WeaponCatalog.Has).ToArray();
            for (int n = 0; n < stale.Count; n++) {
                WeaponBuild build = WeaponBuild.Default(Families.Bows[n * Families.Bows.Length / stale.Count], PartMaterial.Iron).With(gems[random.Next(gems.Length)]);
                foreach (int part in WeaponBuild.Parts) {
                    WeaponComponent component = build.Component(part);
                    int shape = random.Next(component.Shapes.Count);
                    build = build.With(part, new PartChoice(shape, component.SlotsOf(shape).Select(slot => {
                        PartMaterial[] taken = WeaponCatalog.Materials.Where(slot.Takes).ToArray();
                        return taken[random.Next(taken.Length)];
                    }).ToArray()));
                }
                lines[stale[n]] = $"{build.ToText()} {build}";
            }
            File.WriteAllText(Path.Combine(AutoTest.ShotDir, "saved_weapons.txt"), string.Join("\n", lines.Select(line => line.Trim())) + "\n");
        }

        private static string Text(object data, string indent) {
            string text = "";
            foreach (FieldInfo field in data.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)) {
                object value = field.GetValue(data);
                string shown = value switch {
                    null => null,
                    EffectList effects => string.Join(", ", effects.m_effectPrefabs.Select(effect => effect.m_prefab == null ? "none" : effect.m_prefab.name)),
                    UnityEngine.Object thing => thing == null ? null : thing.name,
                    HitData.DamageTypes or Attack => "\n" + Text(value, indent + "  ").TrimEnd('\n'),
                    IEnumerable and not string => null,
                    _ => value.GetType().IsPrimitive || value is string || value is Enum ? value.ToString() : null,
                };
                if (string.IsNullOrEmpty(shown) == false && shown != "0" && shown != "False") { text += $"{indent}{field.Name} {shown}\n"; }
            }
            return text;
        }
    }
}
