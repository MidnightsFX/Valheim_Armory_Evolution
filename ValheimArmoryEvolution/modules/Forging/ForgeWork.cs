using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // One piece of work at a station: what it makes, takes and gives back, what stands in its way, and doing it.
    // New weapons, changed parts, upgrades and conversions all go through here, so they follow the same rules.
    internal class ForgeWork {
        internal readonly ItemDrop.ItemData Item;
        internal readonly WeaponBuild Build;
        internal readonly int Quality;
        internal readonly Piece.Requirement[] Price;
        internal readonly Dictionary<ItemDrop, int> Returned = new Dictionary<ItemDrop, int>();
        // That the station needs for all that is new in it.
        private readonly int[] levels;
        // Whether it makes a forged weapon of one of the game's.
        private bool converts;

        private ForgeWork(ItemDrop.ItemData item, WeaponBuild build, int quality, Dictionary<string, int> balance, IEnumerable<int> levels) {
            Item = item;
            Build = build;
            Quality = quality;
            this.levels = levels.ToArray();
            List<Piece.Requirement> price = new List<Piece.Requirement>();
            foreach (KeyValuePair<string, int> entry in balance.Where(entry => entry.Value != 0)) {
                ItemDrop material = PrefabManager.Instance.GetPrefab(entry.Key)?.GetComponent<ItemDrop>();
                if (material == null) { continue; }
                if (entry.Value > 0) { price.Add(new Piece.Requirement { m_resItem = material, m_amount = entry.Value }); }
                else { Returned[material] = -entry.Value; }
            }
            Price = price.ToArray();
        }

        internal static ForgeWork New(WeaponBuild build) {
            Dictionary<string, int> balance = new Dictionary<string, int>();
            foreach (int part in build.Parts) { Add(balance, build, part, 1, 1f); }
            AddGem(balance, build.Gem, build.Count);
            return new ForgeWork(null, build, 1, balance, LevelsFor(build, build.Parts));
        }

        // What the game's Refinement Forge raises a weapon by past its best quality takes nothing its parts are made of.
        private static int PaidQuality(ItemDrop.ItemData item) => Mathf.Min(item.m_quality, item.m_shared.m_maxQuality);

        // New parts cost everything the weapon has been upgraded with so far; part of that comes back for the old ones.
        internal static ForgeWork Change(ItemDrop.ItemData item, WeaponBuild from, WeaponBuild to) {
            Dictionary<string, int> balance = new Dictionary<string, int>();
            List<int> changed = to.Parts.Where(part => from[part] != to[part]).ToList();
            foreach (int part in changed) {
                Add(balance, to, part, PaidQuality(item), 1f);
                Add(balance, from, part, PaidQuality(item), -ValConfig.PartRefund.Value);
            }
            if (from.Gem != to.Gem) {
                AddGem(balance, to.Gem, to.Count);
                AddGem(balance, from.Gem, -from.Count);
            }
            return new ForgeWork(item, to, item.m_quality, balance, LevelsFor(to, changed));
        }

        internal static ForgeWork Upgrade(ItemDrop.ItemData item, WeaponBuild build) {
            Dictionary<string, int> balance = new Dictionary<string, int>();
            foreach (int part in build.Parts) {
                foreach ((string material, _, int perLevel) in WeaponSettings.Costs(build, part)) { Add(balance, material, UpgradeCost(perLevel, item.m_quality + 1)); }
            }
            return new ForgeWork(item, build, item.m_quality + 1, balance, LevelsFor(build, build.Parts));
        }

        // Costs what the build has taken by the weapon's quality, less what the weapon itself has. Takes the add-on of the last
        // biome its parts come from, and no other.
        internal static ForgeWork Convert(ItemDrop.ItemData item, WeaponBuild build) {
            Dictionary<string, int> balance = new Dictionary<string, int>(), paid = new Dictionary<string, int>();
            foreach (int part in build.Parts) { Add(balance, build, part, PaidQuality(item), 1f); }
            AddGem(balance, build.Gem, build.Count);
            Uncast(balance);
            AddPaid(paid, item, PaidQuality(item));
            foreach (KeyValuePair<string, int> had in paid) {
                if (balance.TryGetValue(had.Key, out int asked)) { balance[had.Key] = Mathf.Max(0, asked - had.Value); }
            }
            return new ForgeWork(item, build, item.m_quality, balance, new[] { LevelsFor(build, build.Parts).Max() }) { converts = true };
        }

        // The game's Nord weapons took a mould and bars where ours take a cast part, so that counts as what it is cast from.
        private static void Uncast(Dictionary<string, int> balance) {
            foreach (GoldCast cast in WeaponCatalog.Casts) {
                if (balance.TryGetValue(cast.Item, out int casts) == false) { continue; }
                balance.Remove(cast.Item);
                foreach (Piece.Requirement cost in ItemCosts.Read(cast.Cost.Value)) { Add(balance, cost.m_resItem.name, Mathf.CeilToInt((float)casts * cost.m_amount / cast.Made)); }
            }
        }

        // The game raises a weapon with a gem with other things than the plain one, so it counts as having taken what either has.
        private static void AddPaid(Dictionary<string, int> paid, ItemDrop.ItemData item, int quality) {
            Conversion design = Conversions.Of(item.m_dropPrefab.name);
            Dictionary<string, string> counted = design?.Counts;
            AddRecipe(paid, item, quality);
            if (design?.Like != null && PrefabManager.Instance.GetPrefab(design.Like)?.GetComponent<ItemDrop>() is ItemDrop like && like != null) {
                Dictionary<string, int> plain = new Dictionary<string, int>();
                AddRecipe(plain, like.m_itemData, quality);
                foreach (KeyValuePair<string, int> had in plain) { paid[had.Key] = Mathf.Max(had.Value, paid.TryGetValue(had.Key, out int own) ? own : 0); }
                counted ??= Conversions.Of(design.Like)?.Counts;
            }
            foreach (KeyValuePair<string, string> counts in counted ?? new Dictionary<string, string>()) {
                if (paid.TryGetValue(counts.Key, out int had)) { Add(paid, counts.Value, had); }
            }
        }

        // What one of the game's weapons has taken by a quality, with what the weapon it was itself made from has.
        private static void AddRecipe(Dictionary<string, int> balance, ItemDrop.ItemData item, int quality) {
            foreach (Piece.Requirement cost in ObjectDB.instance.GetRecipe(item)?.m_resources ?? new Piece.Requirement[0]) {
                // Those are for the Refinement Forge.
                if (cost.m_resItem == null || cost.m_upgraderResource) { continue; }
                Add(balance, cost.m_resItem.name, Enumerable.Range(1, quality).Sum(cost.GetAmount));
                if (Conversions.Has(cost.m_resItem.name)) { AddRecipe(balance, cost.m_resItem.m_itemData, 1); }
            }
        }

        // What the game asks to reach a quality above 1 from the one before it.
        private static int UpgradeCost(int perLevel, int quality) => new Piece.Requirement { m_amountPerLevel = perLevel }.GetAmount(quality);

        // Everything a part has taken by the time its weapon has a quality.
        private static void Add(Dictionary<string, int> balance, WeaponBuild build, int part, int quality, float factor) {
            foreach ((string material, int amount, int perLevel) in WeaponSettings.Costs(build, part)) {
                int full = amount + Enumerable.Range(2, quality - 1).Sum(reached => UpgradeCost(perLevel, reached));
                Add(balance, material, factor >= 0f ? full : -Mathf.FloorToInt(full * -factor));
            }
        }

        private static void AddGem(Dictionary<string, int> balance, Gem gem, int amount) {
            if (WeaponSettings.Stats(gem) is GemStats stats) { Add(balance, stats.Item, amount); }
        }

        private static void Add(Dictionary<string, int> balance, string item, int amount) {
            balance.TryGetValue(item, out int sum);
            balance[item] = sum + amount;
        }

        internal static bool IsFree(Player player) => player.NoCostCheat() || ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost);

        // Whether a player has found everything a part or gem is made of, as the game asks before it shows a recipe.
        internal static bool Knows(Player player, WeaponComponent component, MaterialSlot slot, PartMaterial material) {
            return player.NoCostCheat() || WeaponSettings.Cost(component, slot, material).All(cost => cost.Value.Amount <= 0 || Knows(player, cost.Key));
        }

        // The same for what a shape itself takes.
        internal static bool Knows(Player player, PartStyle shape) => shape.Items == null || player.NoCostCheat() || shape.Items.Keys.All(item => Knows(player, item));

        internal static bool Knows(Player player, Gem gem) => gem == Gem.None || player.NoCostCheat() || Knows(player, WeaponSettings.Stats(gem).Item);

        private static bool Knows(Player player, string prefab) {
            ItemDrop item = PrefabManager.Instance.GetPrefab(prefab)?.GetComponent<ItemDrop>();
            return item == null || player.IsKnownMaterial(item.m_itemData.m_shared.m_name);
        }

        // Whatever the settings files say, one that a station can have.
        internal static int LevelFor(PartMaterial material) => Mathf.Clamp(WeaponSettings.Tier(material).ForgeLevel, 1, Station.LastLevel);
        internal static int LevelFor(PartStyle shape) => Mathf.Clamp(shape.ForgeLevel, 1, Station.LastLevel);

        private static IEnumerable<int> LevelsFor(WeaponBuild build, IEnumerable<int> parts) =>
            parts.SelectMany(part => build[part].Materials.Select(LevelFor).Append(LevelFor(WeaponSettings.Style(build, part))));

        // Why the work cannot be done now, ready to show, or null when it can.
        internal string Problem(Player player, CraftingStation station) {
            if (station.CheckUsable(player, showMessage: false) == false) { return "$vae_forge_unusable"; }
            if (Item != null && player.GetInventory().ContainsItem(Item) == false) { return "$vae_forge_gone"; }
            if (WeaponItems.IsUnreadable(Item)) { return "$vae_forge_unreadable"; }
            if ((Item == null || converts) && Build.Dual && ValConfig.DualWielding.Value == false) { return "$vae_forge_nodual"; }
            if (IsFree(player) == false) {
                // Which add-on opens a part is for the player to find out.
                if (levels.All(Station.LevelsOf(station).Contains) == false) { return "$vae_forge_locked"; }
                if (Has(player, station, Price) == false) { return "$msg_missingrequirement"; }
            }
            if (Item == null && player.GetInventory().HaveEmptySlot() == false) { return "$inventory_full"; }
            return null;
        }

        // Mods that let players craft from chests hook the game's own check of what a recipe needs.
        internal static bool Has(Player player, CraftingStation station, params Piece.Requirement[] price) {
            if (priceRecipe == null) { priceRecipe = ScriptableObject.CreateInstance<Recipe>(); }
            priceRecipe.m_resources = LinkedChests.Rest(player, station, price);
            return player.HaveRequirementItems(priceRecipe, discover: false, 1);
        }

        private static Recipe priceRecipe;

        // Whether nothing of the price is still on its way from another player's chest.
        internal bool Ready(Player player, CraftingStation station) => IsFree(player) || LinkedChests.Ready(player, station, Price);

        // The item is changed before anything is paid. It keeps its quality, maker and whatever other mods keep in it.
        internal ItemDrop.ItemData Do(Player player, CraftingStation station) {
            if (Problem(player, station) != null || Ready(player, station) == false) { return null; }
            bool free = IsFree(player);
            bool cheated = (player.NoCostCheat() || player.GetInventory().ItemCheated(Price)) && PlayerProfile.s_bypassCheatChecks == false;
            // Paint and gems teach nothing: a gem comes back whole, so it could be set and taken out for ever.
            bool teaches = Item == null || converts || Item.m_quality != Quality || (WeaponItems.TryGetBuild(Item, out WeaponBuild was) && Build.Parts.Any(part => was[part] != Build[part]));
            ItemDrop.ItemData item = Item;
            if (item == null) {
                item = WeaponItems.Make(Build, Quality, player.GetPlayerID(), player.GetPlayerName());
                if (player.GetInventory().AddItem(item) == false) { return null; }
            } else {
                float worn = item.m_durability / item.GetMaxDurability();
                // It may be held in another way than before.
                if (converts && WeaponCompiler.Get(Build).Shared.m_itemType != item.m_shared.m_itemType) { player.UnequipItem(item, triggerEquipEffects: false); }
                item = Rebuilt(player, item, Build);
                bool upgraded = item.m_quality != Quality;
                item.m_quality = Quality;
                item.m_durability = upgraded ? item.GetMaxDurability() : worn * item.GetMaxDurability();
                player.SetupEquipment();
            }
            item.m_cheated |= cheated;

            if (free == false) {
                player.ConsumeResources(LinkedChests.Take(player, station, Price), 1);
                foreach (KeyValuePair<ItemDrop, int> back in Returned) { GiveBack(player, back.Key, back.Value, item.m_cheated); }
            }
            player.GetInventory().Changed();

            if (teaches) {
                player.RaiseSkill(Skills.SkillType.Crafting);
                PlayerProfile profile = Game.instance.GetPlayerProfile();
                profile.IncrementStat(PlayerStatType.CraftsOrUpgrades, 1f, cheated);
                profile.IncrementStat(Item == null ? PlayerStatType.Crafts : PlayerStatType.Upgrades, 1f, cheated);
            }
            station.m_craftItemDoneEffects.Create(player.transform.position, Quaternion.identity);
            return item;
        }

        // The game too makes a new item of one it upgrades. Epic Loot keeps the stats an indestructible one had when it first
        // asked for them, so the new one gets its build before anything asks.
        private static ItemDrop.ItemData Rebuilt(Player player, ItemDrop.ItemData old, WeaponBuild build) {
            ItemDrop.ItemData item = old.Clone();
            WeaponItems.SetBuild(item, build);
            // The pattern of a game's shield, whose icons ours does not have.
            item.m_variant = 0;
            List<ItemDrop.ItemData> bag = player.GetInventory().m_inventory;
            bag[bag.IndexOf(old)] = item;
            if (player.m_rightItem == old) { player.m_rightItem = item; }
            if (player.m_leftItem == old) { player.m_leftItem = item; }
            if (player.m_hiddenRightItem == old) { player.m_hiddenRightItem = item; }
            if (player.m_hiddenLeftItem == old) { player.m_hiddenLeftItem = item; }
            return item;
        }

        // Asked to add what does not fit, the game drops one and loses the rest, so what is left over is dropped here.
        private static void GiveBack(Player player, ItemDrop material, int amount, bool cheated) {
            while (amount > 0) {
                ItemDrop.ItemData stack = material.m_itemData.Clone();
                stack.m_dropPrefab = material.gameObject;
                stack.m_stack = Mathf.Min(amount, stack.m_shared.m_maxStackSize);
                stack.m_worldLevel = (byte)Game.m_worldLevel;
                stack.m_cheated = cheated;
                amount -= stack.m_stack;
                if (player.GetInventory().AddItem(stack) == false) { ItemDrop.DropItem(stack, stack.m_stack, player.transform.position + Vector3.up, Quaternion.identity); }
            }
        }

        internal static bool CanRepair(ItemDrop.ItemData item) => item != null && item.m_durability < item.GetMaxDurability();

        internal static void Repair(Player player, CraftingStation station, ItemDrop.ItemData item) {
            player.RaiseSkill(Skills.SkillType.Crafting, 1f - item.m_durability / item.GetMaxDurability());
            item.m_durability = item.GetMaxDurability();
            player.GetInventory().Changed();
            station.m_repairItemDoneEffects.Create(station.transform.position, Quaternion.identity);
        }

        // Everything carried that is made at this kind of station and that this one has the add-ons for. The window's button
        // needs none, so a weapon can always be repaired by hand.
        internal static void RepairAll(Player player, CraftingStation station) {
            Station at = Station.Of(station);
            HashSet<int> open = Station.LevelsOf(station);
            List<ItemDrop.ItemData> worn = new List<ItemDrop.ItemData>();
            player.GetInventory().GetWornItems(worn);
            foreach (ItemDrop.ItemData item in worn) {
                if (WeaponItems.TryGetBuild(item, out WeaponBuild build) == false || build.Definition.Station != at) { continue; }
                if (IsFree(player) == false && LevelsFor(build, build.Parts).All(open.Contains) == false) { continue; }
                Repair(player, station, item);
                player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$msg_repaired", item.m_shared.m_name), 0, item.GetIcon());
            }
        }
    }
}
