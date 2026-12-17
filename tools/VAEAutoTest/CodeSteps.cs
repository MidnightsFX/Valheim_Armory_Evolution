using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Reads weapons as earlier versions of the mod saved them (saved_weapons.txt), which has to keep giving the same ones.
    // Their stats go into stats.txt beside the pictures, to compare the runs of two versions.
    internal static class CodeSteps {

        internal static IEnumerator Run() {
            using StreamReader reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("VAEAutoTest.saved_weapons.txt"));
            string[] lines = reader.ReadToEnd().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int wrong = 0;
            using StreamWriter stats = new StreamWriter(Path.Combine(AutoTest.ShotDir, "stats.txt"));
            foreach (string line in lines) {
                string code = line.Substring(0, line.IndexOf(' ')), want = line.Substring(code.Length + 1).Trim();
                if (WeaponBuild.TryParse(code, out WeaponBuild build) == false || build.ToString() != want || build.ToText() != code) {
                    if (wrong++ < 5) { AutoTest.Log($"codes {code} is {build}, not {want}"); }
                    continue;
                }
                ItemDrop.ItemData item = WeaponItems.Make(build, 2, 0L, "");
                Recipe recipe = ObjectDB.instance.GetRecipe(item);
                stats.WriteLine($"== {line}\nprefab {item.m_dropPrefab.name}\n{Text(item.m_shared, "")}costs {recipe.m_craftingStation?.name} {recipe.m_minStationLevel}: "
                    + string.Join(", ", recipe.m_resources.Select(r => $"{r.m_resItem.name} {r.m_amount}/{r.m_amountPerLevel}")));
            }
            AutoTest.Log($"codes: {lines.Length} saved weapons read, {wrong} wrong");
            if (wrong > 0) { AutoTest.Fail($"{wrong} saved weapons changed"); }
            yield break;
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
