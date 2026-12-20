using System.Collections;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // The grips, handles and hafts made of leather, wood or bone: what each shape may be made of, what that costs, and how it looks.
    internal static class HandleSteps {
        private static void Expect(string what, string got, string want) {
            AutoTest.Log($"handles {what}: {(got == want ? "ok" : $"FAILED, got '{got}', want '{want}'")}");
            if (got != want) { AutoTest.Fail($"handles {what}: got '{got}', want '{want}'"); }
        }

        private static WeaponBuild With(WeaponType type, PartMaterial head, string shape, PartMaterial of, int part = 2) {
            WeaponBuild plain = WeaponBuild.Default(type, head);
            return plain.With(part, new PartChoice(plain.Component(part).Find(shape), of));
        }

        private static string Costs(WeaponBuild build, params string[] items) {
            Recipe recipe = WeaponCompiler.Get(build).Recipe;
            return string.Join(" ", items.Select(item => recipe.m_resources.FirstOrDefault(r => r.m_resItem.name == item) is Piece.Requirement r ? $"{item}:{r.m_amount}/{r.m_amountPerLevel}" : $"{item}:none"));
        }

        private static string Drawn(WeaponBuild build, int part = 2) => string.Join(" ", PartModels.Materials(build, part).Select(material => material == null ? "none" : material.name));

        internal static IEnumerator Run() {
            PartMaterial[] leathers = WeaponCatalog.Materials.Where(material => WeaponCatalog.KindOf(material) == MaterialKind.Leather).ToArray();
            PartMaterial[] woods = WeaponCatalog.Materials.Where(material => WeaponCatalog.KindOf(material) == MaterialKind.Wood).ToArray();

            foreach ((WeaponType type, PartMaterial head, string plain) in new[] {
                (WeaponType.Axe, PartMaterial.Iron, "Straight:AncientBark"), (WeaponType.Mace, PartMaterial.Silver, "Straight:Finewood"),
                (WeaponType.Knife, PartMaterial.Iron, "Leather:TrollHide"), (WeaponType.Greatsword, PartMaterial.Bronze, "Leather:BearHide"),
                (WeaponType.Battleaxe, PartMaterial.BlackMetal, "Straight:TarredWood"), (WeaponType.Sledge, PartMaterial.Gold, "Straight:Timberwood"),
                (WeaponType.Axe, PartMaterial.Embersteel, "Straight:Ashwood"), (WeaponType.Sledge, PartMaterial.Mistlands, "Straight:YggdrasilWood"),
                (WeaponType.Spear, PartMaterial.Iron, "Straight:AncientBark"), (WeaponType.Atgeir, PartMaterial.Silver, "Straight:Finewood"),
            }) {
                WeaponBuild build = WeaponBuild.Default(type, head);
                Expect($"plain {head} {type}", $"{build.Component(2).Shapes[build[2].Style]}:{build[2].Material}", plain);
            }

            foreach ((string what, WeaponBuild build, bool valid) in new[] {
                ("a straight axe haft of iron", With(WeaponType.Axe, PartMaterial.Iron, "Straight", PartMaterial.Iron), false),
                ("a wrapped axe haft of wood", With(WeaponType.Axe, PartMaterial.Iron, "Wrapped", PartMaterial.Wood), false),
                ("an iron mace haft of troll hide", With(WeaponType.Mace, PartMaterial.Iron, "Iron", PartMaterial.TrollHide), false),
                ("an antler knife handle of iron", With(WeaponType.Knife, PartMaterial.Iron, "Antler", PartMaterial.Iron), false),
                ("a leather knife handle of bone", With(WeaponType.Knife, PartMaterial.Iron, "Leather", PartMaterial.Bone), false),
                ("a wire greatsword grip of linen", With(WeaponType.Greatsword, PartMaterial.Iron, "Wire", PartMaterial.Linen), false),
                ("a carved sledge haft of deer hide", With(WeaponType.Sledge, PartMaterial.Iron, "Carved", PartMaterial.DeerHide), false),
                ("a straight spear shaft of iron", With(WeaponType.Spear, PartMaterial.Iron, "Straight", PartMaterial.Iron), false),
                ("a wrapped atgeir shaft of wood", With(WeaponType.Atgeir, PartMaterial.Iron, "Wrapped", PartMaterial.Wood), false),
                ("a wrapped spear shaft of red jute", With(WeaponType.Spear, PartMaterial.Iron, "Wrapped", PartMaterial.RedJute), true),
                ("a banded atgeir shaft of timberwood", With(WeaponType.Atgeir, PartMaterial.Iron, "Banded", PartMaterial.Timberwood), true),
                ("an antler knife handle of bone", With(WeaponType.Knife, PartMaterial.Iron, "Antler", PartMaterial.Bone), true),
                ("an iron mace haft of gold", With(WeaponType.Mace, PartMaterial.Iron, "Iron", PartMaterial.Gold), true),
                ("a cord greatsword grip of linen", With(WeaponType.Greatsword, PartMaterial.Iron, "Cord", PartMaterial.Linen), true),
                ("a banded battleaxe haft of ashwood", With(WeaponType.Battleaxe, PartMaterial.Iron, "Banded", PartMaterial.Ashwood), true),
                ("a wrapped sledge haft of moose sinew", With(WeaponType.Sledge, PartMaterial.Iron, "Wrapped", PartMaterial.MooseSinew), true),
            }) { Expect(what, build.IsSound.ToString(), valid.ToString()); }

            Expect("wrapped axe haft cost", Costs(With(WeaponType.Axe, PartMaterial.Iron, "Wrapped", PartMaterial.TrollHide), "TrollHide", "ElderBark", "LeatherScraps", "Wood"), "TrollHide:2/1 ElderBark:6/2 LeatherScraps:none Wood:none");
            Expect("tarred axe haft cost", Costs(With(WeaponType.Axe, PartMaterial.Iron, "Long", PartMaterial.TarredWood), "Wood", "Tar", "LinenThread"), "Wood:6/2 Tar:2/0 LinenThread:none");
            Expect("linen battleaxe haft cost", Costs(With(WeaponType.Battleaxe, PartMaterial.Iron, "Wrapped", PartMaterial.Linen), "LinenThread", "ElderBark", "Tar"), "LinenThread:8/4 ElderBark:20/5 Tar:none");
            Expect("wrapped mace haft cost", Costs(With(WeaponType.Mace, PartMaterial.Iron, "Wrapped", PartMaterial.DeerHide), "DeerHide", "ElderBark"), "DeerHide:3/1 ElderBark:6/2");
            Expect("iron mace haft cost", Costs(With(WeaponType.Mace, PartMaterial.Silver, "Iron", PartMaterial.Iron), "Iron", "Wood", "LeatherScraps"), "Iron:4/2 Wood:none LeatherScraps:none");
            Expect("antler knife handle cost", Costs(With(WeaponType.Knife, PartMaterial.Iron, "Antler", PartMaterial.Bone), "BoneFragments", "Wood", "LeatherScraps"), "BoneFragments:4/2 Wood:none LeatherScraps:none");
            Expect("wire knife handle cost", Costs(With(WeaponType.Knife, PartMaterial.Silver, "Wire", PartMaterial.Iron), "Iron"), "Iron:2/1");
            Expect("cord greatsword grip cost", Costs(With(WeaponType.Greatsword, PartMaterial.Iron, "Cord", PartMaterial.DeerHide), "DeerHide", "ElderBark", "LeatherScraps"), "DeerHide:6/3 ElderBark:none LeatherScraps:none");
            Expect("wooden greatsword grip cost", Costs(With(WeaponType.Greatsword, PartMaterial.Iron, "Wood", PartMaterial.Finewood), "FineWood"), "FineWood:10/5");
            Expect("wire greatsword grip cost", Costs(With(WeaponType.Greatsword, PartMaterial.Bronze, "Wire", PartMaterial.Iron), "Iron"), "Iron:4/2");
            Expect("banded sledge haft cost", Costs(With(WeaponType.Sledge, PartMaterial.Iron, "Banded", PartMaterial.Corewood), "RoundLog", "BjornHide"), "RoundLog:10/5 BjornHide:none");

            Expect("wrapped spear shaft cost", Costs(With(WeaponType.Spear, PartMaterial.Bronze, "Wrapped", PartMaterial.TrollHide), "TrollHide", "RoundLog", "DeerHide", "Wood"), "TrollHide:2/1 RoundLog:10/5 DeerHide:none Wood:none");
            Expect("linen atgeir shaft cost", Costs(With(WeaponType.Atgeir, PartMaterial.Bronze, "Wrapped", PartMaterial.Linen), "LinenThread", "RoundLog", "LeatherScraps"), "LinenThread:6/2 RoundLog:10/0 LeatherScraps:none");
            Expect("long spear shaft cost", Costs(With(WeaponType.Spear, PartMaterial.Silver, "Long", PartMaterial.TarredWood), "Wood", "Tar", "JuteRed", "Silver"), "Wood:10/5 Tar:2/0 JuteRed:1/0 Silver:8/4");
            WeaponBuild atgeir = WeaponBuild.Default(WeaponType.Atgeir, PartMaterial.Iron);
            WeaponBuild Shaped(int part, string shape, params PartMaterial[] of) => atgeir.With(part, new PartChoice(atgeir.Component(part).Find(shape), of));
            WeaponBuild antlered = Shaped(1, "Antler", PartMaterial.Iron, PartMaterial.Bone), charmed = Shaped(1, "Charms", PartMaterial.Iron, PartMaterial.DeerHide, PartMaterial.CharredBone);
            WeaponBuild spined = Shaped(2, "Boned", PartMaterial.Ashwood, PartMaterial.WitheredBone, PartMaterial.Silver), forged = Shaped(2, "Forged", PartMaterial.BlackMetal);
            Expect("antlers on an iron atgeir", $"{antlered.IsSound} {Drawn(antlered, 1)} {Costs(antlered, "BoneFragments")}", "True AtgeirMetal_Iron AtgeirShaft_Bone BoneFragments:3/0");
            Expect("charred charms on an iron atgeir", $"{charmed.IsSound} {Drawn(charmed, 1)} {Costs(charmed, "DeerHide", "CharredBone")}", "True AtgeirMetal_Iron AtgeirShaft_CharredBone AtgeirShaft_DeerHide DeerHide:1/0 CharredBone:1/0");
            Expect("the bone of an atgeir's charms", Costs(Shaped(1, "Charms", PartMaterial.Iron, PartMaterial.DeerHide, PartMaterial.Bone), "BoneFragments"), "BoneFragments:2/0");
            Expect("a withered backbone on an ash shaft", $"{spined.IsSound} {Drawn(spined)} {Costs(spined, "WitheredBone")}", "True AtgeirMetal_Silver AtgeirShaft_Ashwood AtgeirShaft_WitheredBone WitheredBone:1/0");
            Expect("the bone of an atgeir's backbone", Costs(Shaped(2, "Boned", PartMaterial.Ashwood, PartMaterial.Bone, PartMaterial.Silver), "BoneFragments"), "BoneFragments:6/0");
            Expect("a shaft forged of black metal", $"{forged.IsSound} {Drawn(forged)} {Costs(forged, "BlackMetal", "Wood")}", "True AtgeirMetal_BlackMetal BlackMetal:6/3 Wood:none");
            Expect("ash shaft on a gold atgeir", Drawn(With(WeaponType.Atgeir, PartMaterial.Gold, "Banded", PartMaterial.Ashwood)), "AtgeirMetal_Gold AtgeirShaft_Ashwood AtgeirShaft_MooseSinew");

            Expect("troll wrap on a silver axe", Drawn(With(WeaponType.Axe, PartMaterial.Silver, "Wrapped", PartMaterial.TrollHide)).Split(' ').Last(), "AxeHaft_TrollHide");
            Expect("ash haft on a gold battleaxe", Drawn(With(WeaponType.Battleaxe, PartMaterial.Gold, "Banded", PartMaterial.Ashwood)), "BattleaxeMetal_Gold BattleaxeHaft_Ashwood BattleaxeHaft_MooseSinew");
            Expect("bone handle on an iron knife", Drawn(With(WeaponType.Knife, PartMaterial.Iron, "Antler", PartMaterial.Bone)).Split(' ').Last(), "KnifeHandle_Bone");
            Expect("gold haft on an iron mace", Drawn(With(WeaponType.Mace, PartMaterial.Iron, "Iron", PartMaterial.Gold)), "MaceMetal_Gold MaceHaft_TrollHide");

            Expect("linen fist grip cost", Costs(With(WeaponType.Fist, PartMaterial.Bronze, "Leather", PartMaterial.Linen), "LinenThread", "BjornHide", "LeatherScraps"), "LinenThread:6/3 BjornHide:1/0 LeatherScraps:none");
            Expect("mail fist grip cost", Costs(With(WeaponType.Fist, PartMaterial.Iron, "Mail", PartMaterial.Iron).With(3, new PartChoice(1, PartMaterial.Iron)), "TrollHide"), "TrollHide:1/0");
            Expect("blue jute wrap on a bronze fist", Drawn(With(WeaponType.Fist, PartMaterial.Bronze, "Linen", PartMaterial.BlueJute)), "FistGrip_BlueJute");
            Expect("linen grip on an iron longbow", Drawn(With(WeaponType.Longbow, PartMaterial.Iron, "Wrapped", PartMaterial.Linen, 1), 1), "LongbowMetal_Iron BowGrip_Linen");
            Expect("laced ash grip on an iron greatbow", Drawn(With(WeaponType.Greatbow, PartMaterial.Iron, "Laced", PartMaterial.Ashwood, 1), 1), "GreatbowMetal_Iron BowGrip_Ashwood BowGrip_TrollHide");
            Expect("scaled grip on a shortbow", Drawn(With(WeaponType.Shortbow, PartMaterial.Iron, "Scaled", PartMaterial.SerpentScale, 1), 1), "ShortbowMetal_Iron BowGrip_SerpentScale");
            Expect("charred charms on a longbow", Drawn(With(WeaponType.Longbow, PartMaterial.Iron, "Charms", PartMaterial.CharredBone, 3), 3), "BowGrip_CharredBone");
            WeaponBuild longbow = WeaponBuild.Default(WeaponType.Longbow, PartMaterial.Iron), greatbow = WeaponBuild.Default(WeaponType.Greatbow, PartMaterial.Iron);
            WeaponBuild shelled = longbow.With(0, new PartChoice(longbow.Component(0).Find("Carapace"), PartMaterial.Iron, PartMaterial.Carapace));
            WeaponBuild ribbed = greatbow.With(0, new PartChoice(greatbow.Component(0).Find("Ribbed"), PartMaterial.Iron, PartMaterial.UndeadBjornRibcage));
            Expect("what a Carapace longbow's limbs are made of", string.Join(" ", longbow.Component(0).SlotsOf(shelled[0].Style).Select(slot => slot.Name)), "Material Shell");
            Expect("carapace on an iron longbow's limbs", $"{shelled.IsSound} {Drawn(shelled, 0)} {Costs(shelled, "Carapace")}", "True BowGrip_Carapace Carapace:6/3");
            Expect("vile ribs on an iron greatbow's limbs", $"{ribbed.IsSound} {Drawn(ribbed, 0)} {Costs(ribbed, "UndeadBjornRibcage")}", "True BowGrip_UndeadBjornRibcage UndeadBjornRibcage:2/1");
            Expect("a shell of bone", longbow.With(0, new PartChoice(shelled[0].Style, PartMaterial.Iron, PartMaterial.Bone)).IsSound.ToString(), "False");
            Expect("moose sinew wraps on a longbow", Drawn(With(WeaponType.Longbow, PartMaterial.Iron, "Sinew", PartMaterial.MooseSinew, 3), 3), "BowGrip_MooseSinew");
            Expect("a laced bow grip of hide", With(WeaponType.Longbow, PartMaterial.Iron, "Laced", PartMaterial.DeerHide, 1).IsSound.ToString(), "False");
            Expect("a fur fist grip of hide", With(WeaponType.Fist, PartMaterial.Iron, "Fur", PartMaterial.DeerHide).IsSound.ToString(), "False");
            Expect("linen longbow grip cost", Costs(With(WeaponType.Longbow, PartMaterial.Bronze, "Wrapped", PartMaterial.Linen, 1), "LinenThread"), "LinenThread:5/5");

            WeaponBuild axe = WeaponBuild.Default(WeaponType.Axe, PartMaterial.Iron);
            int wrapped = axe.Component(2).Find("Wrapped");
            WeaponBuild own = axe.With(2, new PartChoice(wrapped, PartMaterial.TrollHide, PartMaterial.Ashwood, PartMaterial.Gold));
            Expect("what a wrapped axe haft is made of", string.Join(" ", axe.Component(2).SlotsOf(wrapped).Select(slot => slot.Name)), "Wrap Wood Fittings");
            Expect("what a plain axe blade is made of", string.Join(" ", axe.Component(0).SlotsOf(0).Select(slot => slot.Name)), "Material");
            Expect("a wrapped haft's materials filled in", axe.With(2, new PartChoice(wrapped, PartMaterial.TrollHide)).ToString().Split(' ')[2], "Wrapped:TrollHide+AncientBark+Iron");
            Expect("a haft of three chosen materials", $"{own.IsSound} {own.ToString().Split(' ')[2]}", "True Wrapped:TrollHide+Ashwood+Gold");
            Expect("it reads back from its text", (WeaponBuild.TryParse(own.ToText(), out WeaponBuild read) && read == own).ToString(), "True");
            Expect("iron where the wood goes", axe.With(2, new PartChoice(wrapped, PartMaterial.TrollHide, PartMaterial.Iron, PartMaterial.Gold)).IsSound.ToString(), "False");
            Expect("wood where the fittings go", axe.With(2, new PartChoice(wrapped, PartMaterial.TrollHide, PartMaterial.Ashwood, PartMaterial.Wood)).IsSound.ToString(), "False");
            Expect("a third material on a blade", axe.With(0, new PartChoice(0, PartMaterial.Iron, default, PartMaterial.Gold)).IsSound.ToString(), "False");
            Expect("its three materials drawn", Drawn(own), "AxeMetal_Gold AxeHaft_Ashwood AxeHaft_TrollHide");
            Expect("its three materials paid for", Costs(own, "TrollHide", "Blackwood", "ElderBark", "Gold"), "TrollHide:2/1 Blackwood:6/2 ElderBark:none Gold:1/0");
            foreach (WeaponType type in new[] { WeaponType.Axe, WeaponType.Mace, WeaponType.Knife, WeaponType.Greatsword, WeaponType.Battleaxe, WeaponType.Sledge, WeaponType.Spear, WeaponType.Atgeir }) {
                WeaponComponent handle = WeaponBuild.Default(type, PartMaterial.Iron).Component(2);
                foreach (string shape in handle.Shapes) {
                    PartMaterial of = WeaponCatalog.Materials.Last(material => handle.Takes(handle.Find(shape), material));
                    AutoTest.Log($"handles {type} {shape} of {of} on iron draws {Drawn(With(type, PartMaterial.Iron, shape, of))}");
                }
            }

            // The numbers of the README's table.
            foreach (WeaponDefinition weapon in WeaponCatalog.All) {
                WeaponType type = weapon.Type;
                double weapons = Families.Shields.Contains(type) ? 16 : 13;
                foreach (WeaponComponent component in weapon.Components) {
                    weapons *= Enumerable.Range(0, component.Shapes.Count).Sum(shape => component.SlotsOf(shape)
                        .Aggregate(1.0, (ways, slot) => ways * WeaponCatalog.Materials.Count(slot.Takes)));
                }
                AutoTest.Log($"handles {type} comes in {weapons:N0}");
            }

            AutoTest.RunCommand("tod 0.5");
            yield return new WaitForSeconds(3f);
            foreach ((WeaponType type, string wrap, string wooden, int size) in new[] {
                (WeaponType.Axe, "Wrapped", "Long", 1), (WeaponType.Mace, "Wrapped", "Long", 1), (WeaponType.Knife, "Leather", "Wood", 1),
                (WeaponType.Greatsword, "Cord", "Wood", 1), (WeaponType.Battleaxe, "Wrapped", "Banded", 1), (WeaponType.Sledge, "Wrapped", "Carved", 1),
                (WeaponType.Spear, "Wrapped", "Long", 1), (WeaponType.Atgeir, "Wrapped", "Banded", 1),
            }) {
                yield return LookSteps.Sheet($"handles_{type}_leathers", leathers.Select((leather, i) => LookSteps.Ours(With(type, Families.Metals[i], wrap, leather), size)));
                yield return LookSteps.Sheet($"handles_{type}_woods", woods.Select((wood, i) => LookSteps.Ours(With(type, Families.Metals[i], wooden, wood), size)));
            }
            yield return LookSteps.Sheet("handles_Fist_leathers", leathers.Select((leather, i) => LookSteps.Ours(With(WeaponType.Fist, Families.Metals[i], i % 2 == 0 ? "Leather" : "Linen", leather), 1)));
            yield return LookSteps.Sheet("handles_Fist_bindings", leathers.Select((leather, i) => LookSteps.Ours(With(WeaponType.Fist, Families.Metals[i], "Mail", Families.Metals[i])
                .With(3, new PartChoice(0, Families.Metals[i], leather)), 1)));
            foreach (WeaponType bow in Families.Bows) {
                yield return LookSteps.Sheet($"handles_{bow}_leathers", leathers.Select((leather, i) => LookSteps.Ours(
                    With(bow, Families.Metals[i], i % 2 == 0 ? "Wrapped" : "Roped", leather, 1).With(3, new PartChoice(WeaponCatalog.Of(bow).Components[3].Find(i % 2 == 0 ? "Sinew" : "Ribbons"), leather)), 1)), 0.4f);
                yield return LookSteps.Sheet($"handles_{bow}_woods", woods.Select((wood, i) => LookSteps.Ours(With(bow, Families.Metals[i], "Laced", wood, 1), 1)), 0.4f);
                string boned = bow == WeaponType.Longbow ? "Spine" : "Ribbed";
                PartMaterial[] bones = { PartMaterial.Bone, PartMaterial.WitheredBone, PartMaterial.UndeadBjornRibcage, PartMaterial.CharredBone };
                yield return LookSteps.Sheet($"handles_{bow}_bones", bones.Select((bone, i) => {
                    WeaponBuild build = With(bow, Families.Metals[i], "Charms", bone, 3).With(1, new PartChoice(WeaponCatalog.Of(bow).Components[1].Find("Scaled"), PartMaterial.SerpentScale, Families.Metals[i]));
                    return LookSteps.Ours(bow == WeaponType.Shortbow ? build : build.With(0, new PartChoice(build.Component(0).Find(boned), Families.Metals[i], bone)), 1);
                }).Concat(bow != WeaponType.Longbow ? new GameObject[0] : new[] { PartMaterial.Chitin, PartMaterial.Carapace }.Select(shell =>
                    LookSteps.Ours(longbow.With(0, new PartChoice(longbow.Component(0).Find("Carapace"), PartMaterial.Iron, shell)), 1))), 0.4f);
            }
        }
    }
}
