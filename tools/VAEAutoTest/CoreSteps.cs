using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // A weapon's build, stats and look through everything that can happen to an item.
    internal static class CoreSteps {
        private static Player Me => Player.m_localPlayer;

        internal static readonly WeaponBuild Mixed = new WeaponBuild(WeaponType.Sword, new PartChoice(3, PartMaterial.Gold), new PartChoice(6, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.Bronze), new PartChoice(9, PartMaterial.Flametal), Gem.Ruby);
        internal static readonly WeaponBuild MixedAxe = new WeaponBuild(WeaponType.Axe, new PartChoice(3, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.Corewood), new PartChoice(5, PartMaterial.Flametal), Gem.Ruby);
        internal static readonly WeaponBuild MixedMace = new WeaponBuild(WeaponType.Mace, new PartChoice(3, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.BearHide), new PartChoice(5, PartMaterial.Flametal), Gem.Ruby);

        internal static readonly WeaponBuild MixedKnife = new WeaponBuild(WeaponType.Knife, new PartChoice(3, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.Corewood), new PartChoice(5, PartMaterial.Flametal), Gem.Ruby);

        internal static readonly WeaponBuild MixedFist = new WeaponBuild(WeaponType.Fist, new PartChoice(3, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.BearHide), new PartChoice(5, PartMaterial.Flametal), Gem.Ruby);

        internal static readonly WeaponBuild MixedSpear = new WeaponBuild(WeaponType.Spear, new PartChoice(3, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.BearHide), new PartChoice(5, PartMaterial.Flametal), Gem.Ruby);

        internal static readonly WeaponBuild MixedAtgeir = new WeaponBuild(WeaponType.Atgeir, new PartChoice(3, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.BearHide), new PartChoice(5, PartMaterial.Flametal), Gem.Ruby);

        internal static readonly WeaponBuild MixedGreatsword = new WeaponBuild(WeaponType.Greatsword, new PartChoice(3, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.Bronze), new PartChoice(5, PartMaterial.Flametal), Gem.Ruby);

        internal static readonly WeaponBuild MixedBattleaxe = new WeaponBuild(WeaponType.Battleaxe, new PartChoice(3, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.BearHide), new PartChoice(5, PartMaterial.Flametal), Gem.Ruby);

        internal static readonly WeaponBuild MixedSledge = new WeaponBuild(WeaponType.Sledge, new PartChoice(3, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(1, PartMaterial.BearHide), new PartChoice(5, PartMaterial.Flametal), Gem.Ruby);

        // One of each shield shape, of mixed metals and painted.
        internal static readonly WeaponBuild[] MixedShields = Families.Shields.Select((type, i) => new WeaponBuild(type, new PartChoice(3 - i, PartMaterial.Gold), new PartChoice(4, PartMaterial.Silver),
            new PartChoice(i, PartMaterial.Bronze), new PartChoice(3 - i, PartMaterial.Flametal), Gem.None).Painted(3 + 4 * i)).ToArray();

        // One of each bow size, of mixed metals, two with gems.
        internal static readonly WeaponBuild[] MixedBows = Families.Bows.Select((type, i) => Families.Sound(new WeaponBuild(type, new PartChoice(3 - i, PartMaterial.Gold), new PartChoice(i + 1, PartMaterial.Silver),
            new PartChoice(4 + i % 2, PartMaterial.Bronze), new PartChoice(5 - i, PartMaterial.Flametal), i == 0 ? Gem.Ruby : i == 2 ? Gem.AncientGreen : Gem.None))).ToArray();

        // One of each crossbow kind, of mixed metals, two with gems.
        internal static readonly WeaponBuild[] MixedCrossbows = Families.Crossbows.Select((type, i) => new WeaponBuild(type, new PartChoice(3 - i, PartMaterial.Gold), new PartChoice(i + 1, PartMaterial.Silver),
            new PartChoice(4 + i % 2, PartMaterial.Bronze), new PartChoice(5 - i, PartMaterial.Flametal), i == 0 ? Gem.Jade : i == 2 ? Gem.AncientOrange : Gem.None)).Select(Families.Sound).ToArray();

        internal static ItemDrop.ItemData Give(WeaponBuild build, int quality = 3) {
            ItemDrop.ItemData item = WeaponItems.Make(build, quality, 42L, "Smith");
            Me.GetInventory().AddItem(item);
            return item;
        }

        private static void Check(string stage, ItemDrop.ItemData item, WeaponBuild want) {
            string problem = null;
            if (item == null) { problem = "no item"; }
            else if (WeaponItems.TryGetBuild(item, out WeaponBuild build) == false || build != want) { problem = $"build is {build}"; }
            else if (item.m_shared != WeaponCompiler.Get(want).Shared) { problem = $"stats are those of {item.m_shared.m_name}"; }
            else if (item.m_dropPrefab != WeaponItems.Prefab(want)) { problem = $"prefab is {item.m_dropPrefab?.name}"; }
            else if (item.m_quality != 3 || item.m_crafterName != "Smith") { problem = $"quality {item.m_quality}, crafter '{item.m_crafterName}'"; }
            AutoTest.Log($"core {stage}: {(problem == null ? "ok" : "FAILED, " + problem)}");
            if (problem != null) { AutoTest.Fail($"{stage}: {problem}"); }
        }

        private static void CheckLook(string stage, Component owner, WeaponBuild want) {
            WeaponAssembler weapon = owner == null ? null : owner.GetComponentInChildren<WeaponAssembler>();
            bool ok = weapon != null && weapon.Shown == want;
            AutoTest.Log($"core look {stage}: {(ok ? "ok" : "FAILED")}");
            if (ok == false) { AutoTest.Fail($"{stage}: shows {(weapon == null ? "no weapon" : weapon.Shown?.ToText())}, not {want.ToText()}"); }
        }

        private static ItemDrop.ItemData Mine() => Me.GetInventory().GetAllItems().FirstOrDefault(item => WeaponItems.TryGetBuild(item, out _));

        private static ItemDrop OnGround() => ItemDrop.s_instances.FirstOrDefault(drop => WeaponItems.TryGetBuild(drop.m_itemData, out _));

        internal static IEnumerator Carry() {
            foreach (WeaponBuild mixed in new[] { Mixed, MixedAxe, MixedMace, MixedKnife, MixedFist, MixedSpear, MixedAtgeir, MixedGreatsword, MixedBattleaxe, MixedSledge }.Concat(MixedShields).Concat(MixedBows).Concat(MixedCrossbows)) { yield return Carry(mixed); }
            // A plain shield's numbers are ShieldSteps.Numbers'.
            foreach (WeaponType type in Families.Melee) {
                foreach (PartMaterial material in Families.Metals) { ComparePlain(type, material); }
            }
            HitData.DamageTypes spiked = WeaponCompiler.Get(WeaponBuild.Default(WeaponType.Mace, PartMaterial.BlackMetal).With(0, new PartChoice(2, PartMaterial.BlackMetal))).Shared.m_damages, game = WeaponItems.SharedOf("MaceNeedle").m_damages;
            AutoTest.Log($"core spiked black material mace: {spiked.m_blunt} blunt {spiked.m_pierce} pierce, the game's {game.m_blunt} and {game.m_pierce}");
            if (spiked.m_blunt != game.m_blunt || spiked.m_pierce != game.m_pierce) { AutoTest.Fail("a spiked black metal mace is not the game's"); }
        }

        private static IEnumerator Carry(WeaponBuild mixed) {
            Me.SetGodMode(true);
            Player.m_enableAutoPickup = false;
            Me.GetInventory().RemoveAll();
            ItemDrop.ItemData item = Give(mixed);
            Check("made", item, mixed);
            string stats = $"{Localization.instance.Localize(item.m_shared.m_name)}: {item.m_shared.m_damages.m_slash} slash {item.m_shared.m_damages.m_blunt} blunt {item.m_shared.m_damages.m_pierce} pierce {item.m_shared.m_damages.m_chop} chop {item.m_shared.m_damages.m_fire} fire, block {item.m_shared.m_blockPower}, " +
                $"stamina {item.m_shared.m_attack.m_attackStamina}/{item.m_shared.m_secondaryAttack.m_attackStamina}, durability {item.GetMaxDurability()}, range {item.m_shared.m_attack.m_attackRange}, weight {item.m_shared.m_weight}";
            AutoTest.Log("core stats " + stats);
            Recipe recipe = ObjectDB.instance.GetRecipe(item);
            AutoTest.Log("core recipe " + (recipe == null ? "none" : $"{recipe.m_craftingStation?.name} {recipe.m_minStationLevel}: " + string.Join(", ", recipe.m_resources.Select(r => $"{r.m_resItem.name} {r.GetAmount(1)}/{r.m_amountPerLevel}"))));
            if (recipe == null) { AutoTest.Fail("no recipe"); }
            AutoTest.Log("core tooltip " + Localization.instance.Localize(item.GetTooltip()).Replace("\n", " | "));

            ZPackage saved = new ZPackage();
            Me.GetInventory().Save(saved);
            saved.SetPos(0);
            Me.GetInventory().Load(saved);
            Check("saved and loaded", Mine(), mixed);

            Me.EquipItem(Mine());
            yield return new WaitForSeconds(1.5f);
            bool shield = mixed.Definition is ShieldWeapon, bow = mixed.Definition is BowWeapon || mixed.Definition is CrossbowWeapon;
            CheckLook("in hand", shield || bow ? Me.m_visEquipment.m_leftHand : Me.m_visEquipment.m_rightHand, mixed);
            Me.HideHandItems();
            yield return new WaitForSeconds(1.5f);
            if (mixed.Type == WeaponType.Fist) {
                bool gone = Me.GetComponentInChildren<WeaponAssembler>() == null;
                AutoTest.Log($"core look put away: {(gone ? "not shown" : "FAILED, still shown")}");
                if (gone == false) { AutoTest.Fail("a fist weapon that is put away still shows"); }
            } else {
                // The game's crossbows are hung on the back where shields go.
                CheckLook("put away", mixed.Type switch {
                    WeaponType.Knife => Me.m_visEquipment.m_backTool, WeaponType.Atgeir => Me.m_visEquipment.m_backAtgeir,
                    WeaponType.Spear or WeaponType.Greatsword or WeaponType.Battleaxe or WeaponType.Sledge => Me.m_visEquipment.m_backTwohandedMelee,
                    _ when shield || mixed.Definition is CrossbowWeapon => Me.m_visEquipment.m_backShield, _ when bow => Me.m_visEquipment.m_backBow, _ => Me.m_visEquipment.m_backMelee,
                }, mixed);
            }

            Me.DropItem(Me.GetInventory(), Mine(), 1);
            yield return new WaitForSeconds(1.5f);
            Check("on the ground", OnGround()?.m_itemData, mixed);
            CheckLook("on the ground", OnGround(), mixed);
            Me.Pickup(OnGround().gameObject, false, false);
            yield return new WaitForSeconds(0.5f);
            Check("picked up", Mine(), mixed);

            Vector3 at = Me.transform.position + Me.transform.forward * 2f;
            GameObject Place(string prefab, Vector3 where) => Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), where, Quaternion.identity);
            Container chest = Place("piece_chest_wood", at).GetComponent<Container>();
            yield return new WaitForSeconds(0.3f);
            chest.GetInventory().MoveItemToThis(Me.GetInventory(), Mine());
            chest.Save();
            chest.m_lastRevision = 0;
            chest.Load();
            Check("in a chest", chest.GetInventory().GetAllItems().FirstOrDefault(), mixed);
            Me.GetInventory().MoveAll(chest.GetInventory());
            Check("out of the chest", Mine(), mixed);

            ItemStand stand = Place("itemstandh", at + Vector3.up).GetComponent<ItemStand>();
            yield return new WaitForSeconds(0.3f);
            stand.UseItem(Me, Mine());
            yield return new WaitForSeconds(5f);
            CheckLook("on an item stand", stand, mixed);
            stand.m_nview.InvokeRPC("RPC_DropItem");
            yield return new WaitForSeconds(1f);
            Check("off the item stand", OnGround()?.m_itemData, mixed);
            Me.Pickup(OnGround().gameObject, false, false);
            yield return new WaitForSeconds(0.5f);

            ArmorStand armor = Place("ArmorStand", at + Vector3.right * 2f).GetComponent<ArmorStand>();
            yield return new WaitForSeconds(0.3f);
            int slot = armor.m_slots.FindIndex(s => armor.CanAttach(s, Mine()));
            // The game does not let its own fist weapons onto one either.
            if (slot >= 0 == (mixed.Type == WeaponType.Fist)) { AutoTest.Fail($"an armor stand has slot {slot} for a {mixed.Type}"); }
            if (slot >= 0) {
                armor.UseItem(armor.m_slots[slot].m_switch, Me, Mine());
                yield return new WaitForSeconds(5f);
                CheckLook("on an armor stand", armor, mixed);
                armor.m_nview.InvokeRPC("RPC_DropItem", slot);
                yield return new WaitForSeconds(1f);
                Check("off the armor stand", OnGround()?.m_itemData, mixed);
                Me.Pickup(OnGround().gameObject, false, false);
                yield return new WaitForSeconds(0.5f);
            }

            Me.EquipItem(Mine());
            Me.CreateTombStone();
            yield return new WaitForSeconds(0.5f);
            TombStone grave = Object.FindObjectsByType<TombStone>(FindObjectsSortMode.None).OrderBy(t => Vector3.Distance(t.transform.position, Me.transform.position)).First();
            grave.m_container.m_lastRevision = 0;
            grave.m_container.Load();
            Check("in a tombstone", grave.m_container.GetInventory().GetAllItems().FirstOrDefault(i => WeaponItems.TryGetBuild(i, out _)), mixed);
            Me.GetInventory().MoveAll(grave.m_container.GetInventory());
            Check("out of the tombstone", Mine(), mixed);

            foreach (string broken in new[] { null, "", "2:zz", "2:ffffffffffffffff", "1:123" }) {
                ItemDrop.ItemData weapon = Mine();
                if (broken == null) { weapon.m_customData.Remove(WeaponBuild.DataKey); } else { weapon.m_customData[WeaponBuild.DataKey] = broken; }
                saved = new ZPackage();
                Me.GetInventory().Save(saved);
                saved.SetPos(0);
                Me.GetInventory().Load(saved);
                Check($"data '{broken ?? "gone"}' falls back", Mine(), WeaponBuild.Default(mixed.Type, PartMaterial.Gold));
            }
            Me.GetInventory().RemoveAll();
        }

        // A weapon of one metal throughout has the numbers of the game's own of that tier, or of Armory's where the game has none.
        private static void ComparePlain(WeaponType type, PartMaterial material) {
            string model = type == WeaponType.Axe && material == PartMaterial.Silver ? "VAcrystal_axe"
                : type == WeaponType.Axe && material is PartMaterial.Flametal or PartMaterial.Embersteel ? "VAFlametal_Axe"
                : type == WeaponType.Mace && material == PartMaterial.Mistlands ? "VAmistland_mace"
                : type == WeaponType.Knife && material == PartMaterial.Iron ? "VAdagger_iron"
                : type == WeaponType.Knife && material == PartMaterial.Mistlands ? "VAdagger_blackmetal_mistlands"
                : type == WeaponType.Knife && material is PartMaterial.Flametal or PartMaterial.Embersteel ? "VAdagger_meteor"
                : type == WeaponType.Fist && material == PartMaterial.Iron ? "VAFist_Iron"
                : type == WeaponType.Spear && material == PartMaterial.BlackMetal ? "VASpearBlackmetal"
                : type == WeaponType.Atgeir && material == PartMaterial.Silver ? "VASilverAtgeir"
                : type == WeaponType.Atgeir && material is PartMaterial.Flametal or PartMaterial.Embersteel ? "VAMeteorAtgeir"
                : type == WeaponType.Greatsword && material == PartMaterial.Bronze ? "VAbronze_greatsword"
                : type == WeaponType.Greatsword && material == PartMaterial.Iron ? "VAiron_greatsword"
                : type == WeaponType.Greatsword && material == PartMaterial.Silver ? "VAsilver_greatsword"
                : type == WeaponType.Greatsword && material == PartMaterial.Mistlands ? "VAQueen_greatsword"
                : type == WeaponType.Battleaxe && material == PartMaterial.Bronze ? "VAbronze_battleaxe"
                : type == WeaponType.Battleaxe && material is PartMaterial.Flametal or PartMaterial.Embersteel ? "VAFlametalAxe_2h"
                : type == WeaponType.Sledge && material == PartMaterial.Bronze ? "VABronzeSledge"
                : type == WeaponType.Sledge && material == PartMaterial.Silver ? "VASilverSledge"
                : type == WeaponType.Sledge && material == PartMaterial.BlackMetal ? "VAblackmetal_sledge"
                : type == WeaponType.Sledge && material is PartMaterial.Flametal or PartMaterial.Embersteel ? "VAflametal_sledge"
                : WeaponCatalog.Of(type).Game.Tiers[material];
            ItemDrop.ItemData.SharedData ours = WeaponCompiler.Get(WeaponBuild.Default(type, material)).Shared, game = WeaponItems.SharedOf(model);
            // Not held to the game's: a look at how far the two prices are apart.
            string Price(Recipe recipe) => recipe == null ? "none" : string.Join(" ", recipe.m_resources.Where(r => r.m_resItem != null).Select(r => $"{r.m_resItem.name}:{r.m_amount}/{r.m_amountPerLevel}"))
                + $" = {recipe.m_resources.Sum(r => r.m_amount)}/{recipe.m_resources.Sum(r => r.m_amountPerLevel)}";
            AutoTest.Log($"core price {material} {type}: {Price(WeaponCompiler.Get(WeaponBuild.Default(type, material)).Recipe)} | {model}: {Price(ObjectDB.instance.m_recipes.FirstOrDefault(r => r.m_item != null && r.m_item.name == model))}");
            string difference = string.Join(", ", new (string, float, float)[] {
                ("slash", ours.m_damages.m_slash, game.m_damages.m_slash), ("pierce", ours.m_damages.m_pierce, game.m_damages.m_pierce), ("chop", ours.m_damages.m_chop, game.m_damages.m_chop), ("frost", ours.m_damages.m_frost, game.m_damages.m_frost), ("spirit", ours.m_damages.m_spirit, game.m_damages.m_spirit),
                ("total", ours.m_damages.GetTotalDamage(), game.m_damages.GetTotalDamage()), ("per level", ours.m_damagesPerLevel.GetTotalDamage(), game.m_damagesPerLevel.GetTotalDamage()),
                ("chop per level", ours.m_damagesPerLevel.m_chop, game.m_damagesPerLevel.m_chop), ("block", ours.m_blockPower, game.m_blockPower),
                ("stamina", ours.m_attack.m_attackStamina, game.m_attack.m_attackStamina), ("secondary", ours.m_secondaryAttack.m_attackStamina, game.m_secondaryAttack.m_attackStamina),
                ("durability", ours.m_maxDurability, game.m_maxDurability), ("tier", ours.m_toolTier, game.m_toolTier), ("range", ours.m_attack.m_attackRange, game.m_attack.m_attackRange),
                ("parry", ours.m_timedBlockBonus, game.m_timedBlockBonus), ("deflection", ours.m_deflectionForce, game.m_deflectionForce),
                ("knockback", ours.m_attackForce, game.m_attackForce), ("backstab", ours.m_backstabBonus, game.m_backstabBonus),
                ("weight", ours.m_weight, game.m_weight), ("speed", ours.m_movementModifier * 100f, game.m_movementModifier * 100f),
                ("throw", type == WeaponType.Spear ? ours.m_secondaryAttack.m_damageMultiplier : 0f, type == WeaponType.Spear ? game.m_secondaryAttack.m_damageMultiplier : 0f),
                ("throw speed", type == WeaponType.Spear ? ours.m_secondaryAttack.m_projectileVel : 0f, type == WeaponType.Spear ? game.m_secondaryAttack.m_projectileVel : 0f),
            }.Where(stat => Mathf.Abs(stat.Item2 - stat.Item3) > 0.11f).Select(stat => $"{stat.Item1} {stat.Item2:0.##} not {stat.Item3:0.##}"));
            AutoTest.Log($"core plain {material} {type} against {model}: {(difference == "" ? "same" : difference)}");
            // Better sword and knife parts knock back and deflect harder here, where the game's are all the same, and its spiked
            // mace is another head. A fist weapon is half of the game's, for one hand, and its claws only cut. The game has none
            // for a fist of the Mistlands or the Ashlands. Armory's weapons are only the source of the numbers the game has none of.
            // A sledge swings a combo here, where the game's slams on every click, so it costs stamina and knocks back as Armory's
            // do. The game's gold battleaxe and sledge are slower to walk with than its others, and here that goes with the shape.
            // No wood is found beside silver, so a silver head's plain haft is of fine wood, which tires more.
            string[] ownTo = type switch {
                WeaponType.Sword => new[] { "knockback", "weight" }, WeaponType.Knife => new[] { "knockback", "deflection" }, WeaponType.Mace => material == PartMaterial.Silver ? new[] { "pierce", "stamina", "secondary" } : new[] { "pierce" }, WeaponType.Fist => new[] { "slash", "pierce", "weight" },
                WeaponType.Sledge => material == PartMaterial.Gold ? new[] { "stamina", "secondary", "knockback", "speed" } : new[] { "stamina", "secondary", "knockback" }, WeaponType.Battleaxe when material == PartMaterial.Gold => new[] { "speed" }, WeaponType.Battleaxe or WeaponType.Axe when material == PartMaterial.Silver => new[] { "stamina", "secondary" }, _ => new string[0],
            };
            if (model.StartsWith("VA") == false && (type == WeaponType.Fist && material is PartMaterial.Mistlands or PartMaterial.Flametal or PartMaterial.Embersteel) == false && difference.Split(',').Any(one => one != "" && ownTo.Contains(one.Trim().Split(' ')[0]) == false)) { AutoTest.Fail($"plain {material} {type}: {difference}"); }
            Recipe cost = WeaponCompiler.Get(WeaponBuild.Default(type, material)).Recipe;
            AutoTest.Log($"core plain {material} {type} costs " + string.Join(", ", cost.m_resources.Select(r => $"{r.m_resItem.name} {r.GetAmount(1)}/{r.m_amountPerLevel}")) + $" at {cost.m_craftingStation?.name} {cost.m_minStationLevel}");
            Recipe source = ObjectDB.instance.GetRecipe(ObjectDB.instance.GetItemPrefab(model).GetComponent<ItemDrop>().m_itemData);
            AutoTest.Log($"core plain {material} {type} source {model} costs " + (source == null ? "none" : string.Join(", ", source.m_resources.Select(r => $"{r.m_resItem.name} {r.GetAmount(1)}/{r.m_amountPerLevel}")) + $" at {source.m_craftingStation?.name} {source.m_minStationLevel}"));
            string Amounts(IEnumerable<Piece.Requirement> needs) => string.Join(" ", needs.Where(need => need.m_amount > 0).Select(need => $"{need.m_resItem.name}:{need.m_amount}").OrderBy(text => text, System.StringComparer.Ordinal));
            string recipe = Amounts(cost.m_resources), price = Amounts(ForgeWork.New(WeaponBuild.Default(type, material)).Price);
            if (recipe != price) { AutoTest.Fail($"recipe of a plain {material} weapon is {recipe}, the forge's price {price}"); }
        }

        // Every combination of shapes has to close up: each part touches the next one along the weapon.
        internal static IEnumerator Fit() {
            foreach (WeaponType type in Families.Melee) {
                Fit(type);
                yield return null;
            }
            foreach (WeaponType type in Families.Shields) {
                FitShield(type);
                yield return null;
            }
            foreach (WeaponType type in Families.Bows) { yield return FitBow(type); }
            foreach (WeaponType type in Families.Crossbows) { yield return FitCrossbow(type); }
        }

        private static readonly MethodInfo bendTo = AccessTools.Method(typeof(BowDraw), "Bend", new[] { typeof(float) });

        // A bow's limbs cut into slices a centimeter long, each with how far it reaches back and to the sides, to tell whether
        // another part's points rest on them.
        private sealed class Limbs {
            private const float Slice = 0.01f;
            private readonly Vector3 up, back, side;
            private readonly float from, middle;
            private readonly Vector4[] slices;

            internal Limbs(Vector3[] limb, Vector3 top, Vector3 bottom) {
                up = (top - bottom).normalized;
                Vector3 centre = (top + bottom) / 2f;
                back = (centre - up * Vector3.Dot(centre, up)).normalized;
                side = Vector3.Cross(up, back);
                from = limb.Min(v => Vector3.Dot(v, up));
                float to = limb.Max(v => Vector3.Dot(v, up));
                middle = (from + to) / 2f;
                slices = Enumerable.Repeat(new Vector4(float.MaxValue, float.MinValue, float.MaxValue, float.MinValue), Mathf.CeilToInt((to - from) / Slice) + 1).ToArray();
                foreach (Vector3 v in limb) {
                    int i = Mathf.FloorToInt((Vector3.Dot(v, up) - from) / Slice);
                    float b = Vector3.Dot(v, back), s = Vector3.Dot(v, side);
                    Vector4 box = slices[i];
                    slices[i] = new Vector4(Mathf.Min(box.x, b), Mathf.Max(box.y, b), Mathf.Min(box.z, s), Mathf.Max(box.w, s));
                }
            }

            // How many of the points lie on the limbs, above the middle and below it.
            internal (int above, int below) Touching(Vector3[] points, float within) {
                int above = 0, below = 0;
                foreach (Vector3 v in points) {
                    float t = Vector3.Dot(v, up), b = Vector3.Dot(v, back), s = Vector3.Dot(v, side);
                    int at = Mathf.FloorToInt((t - from) / Slice);
                    for (int i = Mathf.Max(at - 1, 0); i <= Mathf.Min(at + 1, slices.Length - 1); i++) {
                        Vector4 box = slices[i];
                        if (b >= box.x - within && b <= box.y + within && s >= box.z - within && s <= box.w + within) {
                            if (t > middle) { above++; } else { below++; }
                            break;
                        }
                    }
                }
                return (above, below);
            }
        }

        private static Vector3[] Points(Renderer part) {
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            Vector3 at = part.transform.localPosition;
            return mesh.vertices.Select(v => v + at).ToArray();
        }

        // Where a bow's tips and wraps rest on its limbs, braced or drawn: the grip on them, the tips and wraps on both, and
        // each nock, where the string is tied, on its tip.
        private static string BowFit(WeaponAssembler bow, PartModel tips, string drawn) {
            Vector3[] limb = Points(bow.Part(0)), tip = Points(bow.Part(2));
            Limbs limbs = new Limbs(limb, tips.Mark("nock_top"), tips.Mark("nock_bottom"));
            (int above, int below) grip = limbs.Touching(Points(bow.Part(1)), 0.015f), tipping = limbs.Touching(tip, 0.015f), wraps = limbs.Touching(Points(bow.Part(3)), 0.015f);
            if (grip.above + grip.below == 0) { return $"grip off the limbs{drawn}"; }
            if (tipping.above == 0 || tipping.below == 0) { return $"tips off the limbs{drawn}: {tipping.above} points on the upper one, {tipping.below} on the lower"; }
            if (wraps.above == 0 || wraps.below == 0) { return $"wraps off the limbs{drawn}: {wraps.above} points on the upper one, {wraps.below} on the lower"; }
            foreach (string end in new[] { "top", "bottom" }) {
                Vector3 nock = tips.Mark($"nock_{end}{drawn}");
                float off = tip.Min(v => (v - nock).sqrMagnitude);
                if (off > 0.03f * 0.03f) { return $"{end} nock{drawn} {Mathf.Sqrt(off):F3} m from its tip"; }
            }
            return null;
        }

        // Every combination of a size shows, each part with a mesh and a material for each of its pieces, braced and fully drawn,
        // and the gem's glow along each limb bends with it.
        private static IEnumerator FitBow(WeaponType type) {
            GameObject attach = Object.Instantiate(WeaponItems.Prefab(type, PartMaterial.Iron).transform.Find("attach").gameObject);
            WeaponAssembler bow = attach.GetComponent<WeaponAssembler>();
            BowDraw draw = attach.GetComponent<BowDraw>();
            WeaponBuild plain = WeaponBuild.Default(type, PartMaterial.Iron).With(Gem.Ruby);
            int[] styles = WeaponBuild.Parts.Select(part => plain.Component(part).Shapes.Count).ToArray();
            int combinations = styles.Aggregate((a, b) => a * b), faults = 0;
            for (int n = 0; n < combinations; n++) {
                int left = n;
                WeaponBuild build = plain;
                foreach (int part in WeaponBuild.Parts) {
                    build = build.With(part, build.Component(part).Beside(left % styles[part], PartMaterial.Iron));
                    left /= styles[part];
                }
                bow.Show(build);
                Mesh[] meshes = WeaponBuild.Parts.Select(part => bow.Part(part).GetComponent<MeshFilter>().sharedMesh).ToArray();
                string fault = WeaponBuild.Parts.Where(part => meshes[part] == null || meshes[part].isReadable == false || bow.Part(part).sharedMaterials.Length != meshes[part].subMeshCount
                    || bow.Part(part).sharedMaterials.Any(material => material == null)).Select(part => $"part {part} unshown").FirstOrDefault();
                PartModel tips = PartModels.Get(build, 2);
                fault ??= BowFit(bow, tips, "");
                if (fault == null) {
                    bendTo.Invoke(draw, new object[] { 1f });
                    fault = BowFit(bow, tips, "_drawn");
                    bendTo.Invoke(draw, new object[] { 0f });
                }
                if (fault != null && faults++ < 10) { AutoTest.Log($"fit {build}: {fault}"); }
                // What the drawn ones leave goes at the end of a frame.
                if (n % 16 == 15) { yield return null; }
            }
            AutoTest.Log($"fit checked {combinations} {type} combinations, braced and drawn, {faults} faults");
            if (faults > 0) { AutoTest.Fail($"{faults} {type} combinations don't fit"); }

            int glows = 0;
            for (int style = 0; style < styles[0]; style++) {
                WeaponBuild build = plain.With(Gem.Iolite).With(0, new PartChoice(style, PartMaterial.Iron));
                bow.Show(build);
                // The last limb's glow is only destroyed at the end of the frame.
                yield return null;
                MeshFilter[] shells = attach.GetComponentsInChildren<Transform>().First(t => t.name == "aura").GetComponentsInChildren<MeshFilter>().Where(f => f.name is "upper" or "lower").ToArray();
                Mesh[] straight = shells.Select(f => f.sharedMesh).ToArray();
                Bounds limb = bow.Part(0).bounds;
                bendTo.Invoke(draw, new object[] { 1f });
                string fault = shells.Length != 2 ? $"{shells.Length} glows"
                    : shells.Any(f => f.sharedMesh == null || f.sharedMesh.vertexCount == 0) ? "a glow with no shape"
                    : shells.Any(f => f.GetComponent<Renderer>().bounds.Intersects(limb) == false) ? "a glow off the limbs"
                    : shells.Where((f, i) => f.sharedMesh == straight[i]).Any() ? "a glow that does not bend" : null;
                bendTo.Invoke(draw, new object[] { 0f });
                if (fault != null) {
                    glows++;
                    AutoTest.Log($"fit glow {build}: {fault}");
                }
                yield return null;
            }
            AutoTest.Log($"fit checked the glow of {styles[0]} {type} limbs, {glows} faults");
            if (glows > 0) { AutoTest.Fail($"{glows} {type} limbs' glows don't fit"); }
            Object.Destroy(attach);
        }

        private static readonly MethodInfo pullTo = AccessTools.Method(typeof(CrossbowLoad), "Pull");

        // Where a crossbow's parts rest on each other, empty or fully drawn: the stirrup on the prod or the stock, the prod and
        // spanner on the stock, and each nock, where the string is tied, on the prod.
        private static string CrossbowFit(WeaponAssembler crossbow, PartModel prod, string drawn) {
            Bounds Box(int part, float grow) {
                Bounds box = crossbow.Part(part).bounds;
                box.Expand(grow * 2f);
                return box;
            }
            if (Box(2, 0.01f).Intersects(Box(0, 0f)) == false && Box(2, 0.01f).Intersects(Box(1, 0f)) == false) { return $"stirrup off the prod and stock{drawn}"; }
            if (Box(0, 0.01f).Intersects(Box(1, 0f)) == false) { return $"prod off the stock{drawn}"; }
            if (Box(3, 0.01f).Intersects(Box(1, 0f)) == false) { return $"spanner off the stock{drawn}"; }
            Vector3[] limbs = Points(crossbow.Part(0));
            for (int i = 0; prod.HasMark($"nock_{i}"); i++) {
                Vector3 nock = prod.Mark($"nock_{i}{drawn}");
                float off = limbs.Min(v => (v - nock).sqrMagnitude);
                if (off > 0.03f * 0.03f) { return $"nock {i}{drawn} {Mathf.Sqrt(off):F3} m from the prod"; }
            }
            return null;
        }

        // Every combination of a kind shows, each part with a mesh and a material for each of its pieces, empty and fully
        // drawn with the string on the nut, and the gem's glow over each prod bends with it. Only the prod bends, so only
        // its mesh is readable.
        private static IEnumerator FitCrossbow(WeaponType type) {
            GameObject attach = Object.Instantiate(WeaponItems.Prefab(type, PartMaterial.Iron).transform.Find("attach").gameObject);
            WeaponAssembler crossbow = attach.GetComponent<WeaponAssembler>();
            CrossbowLoad load = attach.GetComponent<CrossbowLoad>();
            WeaponBuild plain = WeaponBuild.Default(type, PartMaterial.Iron).With(Gem.Ruby);
            int[] styles = WeaponBuild.Parts.Select(part => plain.Component(part).Shapes.Count).ToArray();
            int combinations = styles.Aggregate((a, b) => a * b), faults = 0;
            for (int n = 0; n < combinations; n++) {
                int left = n;
                WeaponBuild build = plain;
                foreach (int part in WeaponBuild.Parts) {
                    build = build.With(part, build.Component(part).Beside(left % styles[part], PartMaterial.Iron));
                    left /= styles[part];
                }
                crossbow.Show(build);
                Mesh[] meshes = WeaponBuild.Parts.Select(part => crossbow.Part(part).GetComponent<MeshFilter>().sharedMesh).ToArray();
                string fault = WeaponBuild.Parts.Where(part => meshes[part] == null || (part == 0 && meshes[part].isReadable == false) || crossbow.Part(part).sharedMaterials.Length != meshes[part].subMeshCount
                    || crossbow.Part(part).sharedMaterials.Any(material => material == null)).Select(part => $"part {part} unshown").FirstOrDefault();
                PartModel prod = PartModels.Get(build, 0);
                fault ??= CrossbowFit(crossbow, prod, "");
                if (fault == null) {
                    pullTo.Invoke(load, new object[] { 1f });
                    fault = CrossbowFit(crossbow, prod, "_drawn");
                    float off = CrossbowSteps.FromNut(attach);
                    if (fault == null && off > 0.01f) { fault = $"string {off:F3} m from the nut drawn"; }
                    if (fault == null && crossbow.Part(0).GetComponent<MeshFilter>().sharedMesh == meshes[0]) { fault = "prod does not bend"; }
                    pullTo.Invoke(load, new object[] { 0f });
                }
                if (fault != null && faults++ < 10) { AutoTest.Log($"fit {build}: {fault}"); }
                if (n % 16 == 15) { yield return null; }
            }
            AutoTest.Log($"fit checked {combinations} {type} combinations, empty and drawn, {faults} faults");
            if (faults > 0) { AutoTest.Fail($"{faults} {type} combinations don't fit"); }

            int glows = 0;
            for (int style = 0; style < styles[0]; style++) {
                WeaponBuild build = plain.With(Gem.Iolite).With(0, new PartChoice(style, PartMaterial.Iron));
                crossbow.Show(build);
                // The last prod's glow is only destroyed at the end of the frame.
                yield return null;
                MeshFilter shell = attach.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name == "aura");
                Mesh straight = shell == null ? null : shell.sharedMesh;
                pullTo.Invoke(load, new object[] { 1f });
                string fault = shell == null ? "no glow" : straight == null || straight.vertexCount == 0 ? "a glow with no shape"
                    : shell.GetComponent<Renderer>().bounds.Intersects(crossbow.Part(0).bounds) == false ? "a glow off the prod"
                    : shell.sharedMesh == straight ? "a glow that does not bend" : null;
                pullTo.Invoke(load, new object[] { 0f });
                if (fault != null) {
                    glows++;
                    AutoTest.Log($"fit glow {build}: {fault}");
                }
                yield return null;
            }
            AutoTest.Log($"fit checked the glow of {styles[0]} {type} prods, {glows} faults");
            if (glows > 0) { AutoTest.Fail($"{glows} {type} prods' glows don't fit"); }
            Object.Destroy(attach);
        }

        // The game can't read a part's points, so how a shield's parts rest on its face is measured on their drawings. Here
        // every combination shows, each part with a mesh and a material for each of its pieces, and its rim round the whole face.
        private static void FitShield(WeaponType type) {
            GameObject attach = Object.Instantiate(WeaponItems.Prefab(type, PartMaterial.Iron).transform.Find("attach").gameObject);
            WeaponAssembler shield = attach.GetComponent<WeaponAssembler>();
            WeaponBuild plain = WeaponBuild.Default(type, PartMaterial.Iron);
            int[] styles = WeaponBuild.Parts.Select(part => plain.Component(part).Shapes.Count).ToArray();
            int combinations = styles.Aggregate((a, b) => a * b), faults = 0;
            for (int n = 0; n < combinations; n++) {
                int left = n;
                WeaponBuild build = plain.Painted(n % 16);
                foreach (int part in WeaponBuild.Parts) {
                    build = build.With(part, build.Component(part).Beside(left % styles[part], PartMaterial.Iron));
                    left /= styles[part];
                }
                shield.Show(build);
                Mesh[] meshes = WeaponBuild.Parts.Select(part => shield.Part(part).GetComponent<MeshFilter>().sharedMesh).ToArray();
                string fault = WeaponBuild.Parts.Where(part => meshes[part] == null || shield.Part(part).sharedMaterials.Length != meshes[part].subMeshCount
                    || shield.Part(part).sharedMaterials.Any(material => material == null)).Select(part => $"part {part} unshown").FirstOrDefault();
                // Face and rim are drawn in one place, so the rim's bounds hold the face's across and up. A rim of bones may
                // leave the very point of a kite's foot bare.
                if (fault == null) {
                    const float Bare = 0.01f;
                    Bounds face = meshes[0].bounds, rim = meshes[2].bounds;
                    if (rim.min.x > face.min.x + Bare || rim.max.x < face.max.x - Bare || rim.min.z > face.min.z + Bare || rim.max.z < face.max.z - Bare) { fault = $"rim {rim.min:F3}..{rim.max:F3} inside face {face.min:F3}..{face.max:F3}"; }
                }
                if (fault != null && faults++ < 10) { AutoTest.Log($"fit {build}: {fault}"); }
            }
            AutoTest.Log($"fit checked {combinations} {type} combinations, {faults} faults");
            if (faults > 0) { AutoTest.Fail($"{faults} {type} combinations don't fit"); }
            Object.Destroy(attach);
        }

        private static void Fit(WeaponType type) {
            GameObject attach = Object.Instantiate(WeaponItems.Prefab(type, PartMaterial.Iron).transform.Find("attach").gameObject);
            WeaponAssembler weapon = attach.GetComponent<WeaponAssembler>();
            WeaponBuild plain = WeaponBuild.Default(type, PartMaterial.Iron).With(Gem.Ruby);
            string[] names = WeaponBuild.Parts.Select(part => plain.Component(part).Key.ToLowerInvariant()).ToArray();
            int[] styles = WeaponBuild.Parts.Select(part => plain.Component(part).Shapes.Count).ToArray();
            int combinations = styles.Aggregate((a, b) => a * b), gaps = 0;
            for (int n = 0; n < combinations; n++) {
                int left = n;
                WeaponBuild build = plain;
                foreach (int part in WeaponBuild.Parts) {
                    build = build.With(part, build.Component(part).Beside(left % styles[part], PartMaterial.Iron));
                    left /= styles[part];
                }
                weapon.Show(build);
                // From the end of the grip upwards, or from the wrist forward.
                List<(float from, float to)> spans = new[] { 3, 2, 1, 0 }.Select(part => {
                    MeshFilter shape = attach.transform.Find(names[part]).GetComponent<MeshFilter>();
                    if (type == WeaponType.Fist) { return (shape.sharedMesh.bounds.min.x, shape.sharedMesh.bounds.max.x); }
                    float z = shape.transform.localPosition.z;
                    return (z + shape.sharedMesh.bounds.min.z, z + shape.sharedMesh.bounds.max.z);
                }).ToList();
                for (int i = 1; i < spans.Count; i++) {
                    float gap = spans[i].from - spans[i - 1].to;
                    if (gap > 0.0005f || spans[i].to < spans[i - 1].to) {
                        gaps++;
                        if (gaps < 10) { AutoTest.Log($"fit gap {gap:0.0000} at joint {i} of {build}"); }
                    }
                }
            }
            AutoTest.Log($"fit checked {combinations} {type} combinations, {gaps} open joints");
            if (gaps > 0) { AutoTest.Fail($"{gaps} open {type} joints"); }
            foreach (MeshFilter part in attach.GetComponentsInChildren<MeshFilter>().Where(part => part.sharedMesh != null)) {
                AutoTest.Log($"fit {type} {part.name} at {part.transform.localPosition:F3} bounds {part.sharedMesh.bounds.center:F3} +- {part.sharedMesh.bounds.extents:F3} submeshes {part.sharedMesh.subMeshCount}");
            }
            Object.Destroy(attach);
        }
    }
}
