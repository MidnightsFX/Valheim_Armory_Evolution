using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // A sword's grip: what each shape may be made of, what that gives and costs, and how it looks.
    internal static class SwordSteps {
        private static void Expect(string what, string got, string want) {
            AutoTest.Log($"swordgrips {what}: {(got == want ? "ok" : $"FAILED, got '{got}', want '{want}'")}");
            if (got != want) { AutoTest.Fail($"swordgrips {what}: got '{got}', want '{want}'"); }
        }

        private static WeaponBuild With(PartMaterial blade, SwordGrip grip, PartMaterial of) => WeaponBuild.Default(WeaponType.Sword, blade).With(2, new PartChoice((int)grip, of));

        private static string Costs(WeaponBuild build, params string[] items) {
            Recipe recipe = WeaponCompiler.Get(build).Recipe;
            return string.Join(" ", items.Select(item => recipe.m_resources.FirstOrDefault(r => r.m_resItem.name == item) is Piece.Requirement r ? $"{item}:{r.m_amount}/{r.m_amountPerLevel}" : $"{item}:none"));
        }

        internal static IEnumerator Run() {
            PartMaterial[] leathers = WeaponCatalog.Materials.Where(material => WeaponCatalog.KindOf(material) == MaterialKind.Leather).ToArray();
            PartMaterial[] woods = WeaponCatalog.Materials.Where(material => WeaponCatalog.KindOf(material) == MaterialKind.Wood).ToArray();
            Expect("leathers", string.Join(" ", leathers), "DeerHide BearHide TrollHide RedJute Linen BlueJute MorgenSinew MooseSinew");
            Expect("iron's plain grip", WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron)[2].Material.ToString(), "TrollHide");
            Expect("embersteel's plain grip", WeaponBuild.Default(WeaponType.Sword, PartMaterial.Embersteel)[2].Material.ToString(), "MorgenSinew");

            foreach ((string what, WeaponBuild build, bool valid) in new[] {
                ("a leather wrap of iron", With(PartMaterial.Iron, SwordGrip.Leather, PartMaterial.Iron), false),
                ("a long grip of wood", With(PartMaterial.Iron, SwordGrip.LongGrip, PartMaterial.Wood), false),
                ("ribbed wood of deer hide", With(PartMaterial.Iron, SwordGrip.Wood, PartMaterial.DeerHide), false),
                ("a wire wrap of linen", With(PartMaterial.Iron, SwordGrip.Wire, PartMaterial.Linen), false),
                ("a blade of troll hide", WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron).With(0, new PartChoice(1, PartMaterial.TrollHide)), false),
                ("a long grip of moose sinew", With(PartMaterial.Iron, SwordGrip.LongGrip, PartMaterial.MooseSinew), true),
                ("ribbed wood of ashwood", With(PartMaterial.Iron, SwordGrip.Wood, PartMaterial.Ashwood), true),
                ("a wire wrap of gold", With(PartMaterial.Iron, SwordGrip.Wire, PartMaterial.Gold), true),
            }) { Expect(what, build.IsSound.ToString(), valid.ToString()); }

            foreach ((PartMaterial metal, string game) in new[] { (PartMaterial.Bronze, "SwordBronze"), (PartMaterial.Iron, "SwordIron"), (PartMaterial.Silver, "SwordSilver"), (PartMaterial.BlackMetal, "SwordBlackmetal") }) {
                ItemDrop.ItemData.SharedData ours = WeaponCompiler.Get(WeaponBuild.Default(WeaponType.Sword, metal)).Shared, theirs = ObjectDB.instance.GetItemPrefab(game).GetComponent<ItemDrop>().m_itemData.m_shared;
                Expect($"plain {metal} sword against the game's", $"{ours.m_maxDurability} {ours.m_durabilityPerLevel} {ours.m_attack.m_attackStamina.ToString("0.##", CultureInfo.InvariantCulture)}",
                    $"{theirs.m_maxDurability} {theirs.m_durabilityPerLevel} {theirs.m_attack.m_attackStamina.ToString("0.##", CultureInfo.InvariantCulture)}");
            }
            Expect("deer hide durability", WeaponCompiler.Get(With(PartMaterial.Bronze, SwordGrip.Leather, PartMaterial.DeerHide)).Shared.m_maxDurability.ToString(CultureInfo.InvariantCulture), "175");
            Expect("ribbed timberwood durability", WeaponCompiler.Get(With(PartMaterial.Gold, SwordGrip.Wood, PartMaterial.Timberwood)).Shared.m_maxDurability.ToString(CultureInfo.InvariantCulture), "360");

            Expect("leather wrap cost", Costs(With(PartMaterial.Bronze, SwordGrip.Leather, PartMaterial.DeerHide), "DeerHide", "Wood", "LeatherScraps"), "DeerHide:3/2 Wood:none LeatherScraps:none");
            Expect("long grip cost", Costs(With(PartMaterial.Bronze, SwordGrip.LongGrip, PartMaterial.DeerHide), "DeerHide"), "DeerHide:6/4");
            Expect("long linen cost", Costs(With(PartMaterial.BlackMetal, SwordGrip.LongGrip, PartMaterial.Linen), "LinenThread", "FineWood"), "LinenThread:12/8 FineWood:none");
            Expect("tarred wood cost", Costs(With(PartMaterial.Iron, SwordGrip.Wood, PartMaterial.TarredWood), "Wood", "Tar"), "Wood:4/2 Tar:2/0");
            Expect("wire cost", Costs(With(PartMaterial.Silver, SwordGrip.Wire, PartMaterial.Iron), "Iron", "Wood", "LeatherScraps"), "Iron:2/1 Wood:none LeatherScraps:none");
            foreach (PartMaterial leather in leathers) {
                Recipe recipe = WeaponCompiler.Get(With(PartMaterial.Iron, SwordGrip.Leather, leather)).Recipe;
                AutoTest.Log($"swordgrips {leather} wrap on iron costs " + string.Join(" ", recipe.m_resources.Select(r => $"{r.m_resItem.name}:{r.m_amount}/{r.m_amountPerLevel}")));
                Expect($"{leather} has its item", recipe.m_resources.Length.ToString(), "2");
            }

            Expect("deer wrap on silver", string.Join(" ", PartModels.Materials(With(PartMaterial.Silver, SwordGrip.Leather, PartMaterial.DeerHide), 2).Select(m => m == null ? "none" : m.name)), "SwordMetal_Silver SwordGrip_DeerHide");
            Expect("ash ribs on gold", string.Join(" ", PartModels.Materials(With(PartMaterial.Gold, SwordGrip.Wood, PartMaterial.Ashwood), 2).Select(m => m == null ? "none" : m.name)), "SwordMetal_Gold SwordGrip_Ashwood");
            Expect("bronze wire on silver", string.Join(" ", PartModels.Materials(With(PartMaterial.Silver, SwordGrip.Wire, PartMaterial.Bronze), 2).Select(m => m == null ? "none" : m.name)), "SwordMetal_Bronze");

            AutoTest.RunCommand("tod 0.5");
            yield return new WaitForSeconds(3f);
            yield return LookSteps.Sheet("swordgrips_wraps", leathers.Select((leather, i) => LookSteps.Ours(With(Families.Metals[i], SwordGrip.Leather, leather), 1)));
            yield return LookSteps.Sheet("swordgrips_long", leathers.Select((leather, i) => LookSteps.Ours(With(Families.Metals[i], SwordGrip.LongGrip, leather), 1)));
            yield return LookSteps.Sheet("swordgrips_woods", woods.Select((wood, i) => LookSteps.Ours(With(Families.Metals[i], SwordGrip.Wood, wood), 1)));
        }
    }
}
