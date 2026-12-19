using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Writes icons out in a sheet, a row of the game's own above ours.
    internal static class IconSteps {
        private const int Size = 128, Columns = 8;

        internal static IEnumerator Run() {
            // At midnight, when the world would darken them most.
            AutoTest.RunCommand("tod 0");
            yield return new WaitForSeconds(3f);
            WeaponBuild Build(WeaponType type, int i, PartMaterial material) {
                int[] shapes = { i % 4, i % 6, i / 4 % 4, i % 6 };
                WeaponBuild build = WeaponBuild.Default(type, material);
                foreach (int part in WeaponBuild.Parts) {
                    int shape = shapes[part] % build.Component(part).Shapes.Count;
                    build = build.With(part, new PartChoice(shape, WeaponCatalog.Beside(material, build.Component(part).SlotsOf(shape)[0].Kinds)));
                }
                return build;
            }
            yield return Sheet("icons_axes", new[] { "AxeStone", "AxeFlint", "AxeBronze", "AxeIron", "AxeBlackMetal", "AxeJotunBane", "AxeGold", "Battleaxe" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Axe, i, Families.Metals[(i + i / 8) % 8])));
            yield return Sheet("icons_maces", new[] { "Club", "MaceBronze", "MaceIron", "MaceSilver", "MaceNeedle", "MaceEldner", "MaceGold", "SledgeIron" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Mace, i, Families.Metals[(i + i / 8) % 8])));
            yield return Sheet("icons_knives", new[] { "KnifeFlint", "KnifeCopper", "KnifeChitin", "KnifeSilver", "KnifeBlackMetal", "KnifeGold", "KnifeButcher", "KnifeSkollAndHati" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Knife, i, Families.Metals[(i + i / 8) % 8])));
            yield return Sheet("icons_fists", new[] { "FistBjornClaw", "FistFenrirClaw", "FistBjornUndeadClaw", "FistGold", "VAFist_Flint", "VAFist_Bronze", "VAFist_Iron", "VAFist_Yagluth" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Fist, i, Families.Metals[(i + i / 8) % 8])));
            yield return Sheet("icons_spears", new[] { "SpearFlint", "SpearBronze", "SpearElderbark", "SpearWolfFang", "VASpearBlackmetal", "SpearCarapace", "SpearSplitner", "SpearGold" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Spear, i, Families.Metals[(i + i / 8) % 8])));
            yield return Sheet("icons_atgeirs", new[] { "AtgeirBronze", "AtgeirIron", "VASilverAtgeir", "AtgeirBlackmetal", "AtgeirHimminAfl", "VAMeteorAtgeir", "AtgeirGold", "Battleaxe" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Atgeir, i, Families.Metals[(i + i / 8) % 8])));
            yield return Sheet("icons_greatswords", new[] { "VAbronze_greatsword", "VAiron_greatsword", "VAsilver_greatsword", "THSwordKrom", "VAQueen_greatsword", "THSwordSlayer", "THSwordGold", "THSwordWood" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Greatsword, i, Families.Metals[(i + i / 8) % 8])));
            yield return Sheet("icons_battleaxes", new[] { "VAbronze_battleaxe", "Battleaxe", "BattleaxeCrystal", "BattleaxeBlackmetal", "BattleaxeSkullSplittur", "VAFlametalAxe_2h", "BattleaxeGold", "AxeBerzerkr" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Battleaxe, i, Families.Metals[(i + i / 8) % 8])));
            yield return Sheet("icons_sledges", new[] { "VABronzeSledge", "SledgeIron", "VASilverSledge", "VAblackmetal_sledge", "SledgeDemolisher", "VAflametal_sledge", "SledgeGold", "SledgeStagbreaker" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Sledge, i, Families.Metals[(i + i / 8) % 8])));
            yield return Sheet("icons_swords", new[] { "SwordBronze", "SwordIron", "SwordSilver", "SwordBlackmetal", "SwordMistwalker", "SwordNiedhogg", "SwordGold", "VAE_Embersteel" },
                Enumerable.Range(0, 32).Select(i => Build(WeaponType.Sword, i, Families.Metals[(i + i / 8) % 8])));
            // Every other one painted.
            WeaponBuild Shield(WeaponType type, int i) => Build(type, i, Families.Metals[(i + i / 8) % 8]).Painted(i % 2 == 0 ? 0 : 1 + i / 2 % 15);
            yield return Sheet("icons_bucklers", new[] { "ShieldBronzeBuckler", "ShieldIronBuckler", "ShieldCarapaceBuckler", "ShieldGoldBuckler", "ShieldWood", "ShieldBanded", "ShieldSilver", "ShieldBlackmetal" },
                Enumerable.Range(0, 32).Select(i => Shield(WeaponType.Buckler, i)));
            // Every wood on every face, with rims of metal and of bone.
            PartMaterial[] woods = WeaponCatalog.Materials.Where(material => WeaponCatalog.KindOf(material) == MaterialKind.Wood).ToArray();
            string[] faces = Buckler.Definition.Face.Shapes.ToArray(), bosses = Buckler.Definition.Components[1].Shapes.ToArray(), emblems = Buckler.Definition.Components[3].Shapes.ToArray();
            string[] rims = { "Rolled", "Bones:Bone", "Spiked", "Vined", "Notched:Bone", "Chained", "Rolled:Bone" };
            yield return Sheet("icons_bucklers_wood", new[] { "ShieldBronzeBuckler", "ShieldIronBuckler", "ShieldCarapaceBuckler", "ShieldGoldBuckler", "ShieldWood", "ShieldBanded", "ShieldSilver", "ShieldBlackmetal" },
                Enumerable.Range(0, 32).Select(i => Families.Mixed(WeaponType.Buckler, Families.Metals[i % 8], $"{faces[i % 5]}:{woods[(i + i / 8) % 8]}", bosses[i % 7], rims[i % 7], emblems[i % 4])));
            yield return Sheet("icons_round_shields", new[] { "ShieldWood", "ShieldBanded", "ShieldSilver", "ShieldBlackmetal", "ShieldCarapace", "ShieldFlametal", "ShieldGold", "ShieldBronzeBuckler" },
                Enumerable.Range(0, 32).Select(i => Shield(WeaponType.RoundShield, i)));
            yield return Sheet("icons_kite_shields", new[] { "ShieldSerpentscale", "ShieldWoodTower", "ShieldBoneTower", "ShieldIronTower", "ShieldBlackmetalTower", "ShieldFlametalTower", "ShieldGoldTower", "ShieldSilver" },
                Enumerable.Range(0, 32).Select(i => Shield(WeaponType.KiteShield, i)));
            yield return Sheet("icons_tower_shields", new[] { "ShieldWoodTower", "ShieldBoneTower", "ShieldIronTower", "ShieldBlackmetalTower", "ShieldFlametalTower", "ShieldGoldTower", "ShieldSerpentscale", "ShieldBanded" },
                Enumerable.Range(0, 32).Select(i => Shield(WeaponType.TowerShield, i)));
            Gem[] stones = { Gem.Ruby, Gem.Iolite, Gem.Jade, Gem.AncientGreen };
            WeaponBuild Bow(WeaponType type, int i) {
                PartMaterial material = Families.Metals[(i + i / 8) % 8];
                WeaponBuild build = WeaponBuild.Default(type, material);
                int[] shapes = { i, i / 4, i, i + 3 };
                foreach (int part in WeaponBuild.Parts) {
                    WeaponComponent component = build.Component(part);
                    build = build.With(part, component.Beside(shapes[part] % component.Shapes.Count, material));
                }
                return i % 3 == 0 ? build.With(stones[i / 3 % 4]) : build;
            }
            string[] gameBows = { "BowFineWood", "BowHuntsman", "BowDraugrFang", "VABlackmetal_bow", "BowSpineSnap", "BowAshlands", "BowGold", "VAHeavy_Blood_Bone_Bow" };
            foreach (WeaponType size in Families.Bows) {
                yield return Sheet($"icons_{size.ToString().ToLowerInvariant()}s", gameBows, Enumerable.Range(0, 32).Select(i => Bow(size, i)));
            }
            string[] gameCrossbows = { "VACrossbowBronze", "VACrossbowIron", "VACrossbowSilver", "VACrossbowBlackmetal", "CrossbowArbalest", "CrossbowRipper", "CrossbowGold", "BowGold" };
            foreach (WeaponType kind in Families.Crossbows) {
                yield return Sheet($"icons_{kind.ToString().ToLowerInvariant()}s", gameCrossbows, Enumerable.Range(0, 32).Select(i => Bow(kind, i)));
            }
            AutoTest.RunCommand("tod 0.5");
        }

        private static Sprite Icon(string prefab) => ObjectDB.instance.GetItemPrefab(prefab).GetComponent<ItemDrop>().m_itemData.m_shared.m_icons[0];

        private static IEnumerator Sheet(string name, string[] vanilla, IEnumerable<WeaponBuild> builds) {
            List<CompiledWeapon> weapons = builds.Select(WeaponCompiler.Get).ToList();
            List<ItemDrop.ItemData.SharedData> ours = weapons.Select(weapon => weapon.Shared).ToList();
            List<Sprite> before = ours.Select(shared => shared.m_icons[0]).ToList();
            bool[] drawn = weapons.Select(weapon => weapon.HasIcon).ToArray();
            foreach (CompiledWeapon weapon in weapons) { WeaponIcons.Request(weapon); }
            // One is drawn a frame.
            for (int frame = 0; frame < 300; frame++) { yield return null; }
            int bare = ours.Where((shared, i) => drawn[i] == false && shared.m_icons[0] == before[i]).Count();
            if (bare > 0) { AutoTest.Fail($"{name}: {bare} weapons never got an icon"); }
            List<Sprite> icons = vanilla.Select(Icon).Concat(ours.Select(shared => shared.m_icons[0])).ToList();
            Write(name, icons);
        }

        private static void Write(string name, List<Sprite> icons) {
            int rows = (icons.Count + Columns - 1) / Columns;
            Texture2D sheet = new Texture2D(Size * Columns, Size * rows, TextureFormat.RGBA32, false);
            RenderTexture cell = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32);
            RenderTexture before = RenderTexture.active;
            for (int i = 0; i < icons.Count; i++) {
                Texture texture = icons[i].texture;
                Rect from = icons[i].textureRect;
                Graphics.Blit(texture, cell, new Vector2(from.width / texture.width, from.height / texture.height), new Vector2(from.x / texture.width, from.y / texture.height));
                RenderTexture.active = cell;
                sheet.ReadPixels(new Rect(0f, 0f, Size, Size), i % Columns * Size, (rows - 1 - i / Columns) * Size);
            }
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(cell);
            File.WriteAllBytes(Path.Combine(AutoTest.ShotDir, name + ".png"), sheet.EncodeToPNG());
            Object.Destroy(sheet);
            AutoTest.Log($"icons {name}: {icons.Count} written");
        }
    }
}
