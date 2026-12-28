using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // One piece of work at a station: what it makes, takes and gives back, what stands in its way, and doing it.
    // New weapons, changed parts and upgrades all go through here, so they follow the same rules.
    internal class ForgeWork {
        internal readonly ItemDrop.ItemData Item;
        internal readonly WeaponBuild Build;
        internal readonly int Quality;
        internal readonly Piece.Requirement[] Price;
        internal readonly Dictionary<ItemDrop, int> Returned = new Dictionary<ItemDrop, int>();
        // That the station needs for all that is new in it.
        private readonly int[] levels;

        private ForgeWork(ItemDrop.ItemData item, WeaponBuild build, int quality, Dictionary<string, int> balance, IEnumerable<int> parts) {
            Item = item;
            Build = build;
            Quality = quality;
            levels = parts.SelectMany(part => build[part].Materials.Select(LevelFor).Append(LevelFor(WeaponSettings.Style(build, part)))).ToArray();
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
            AddGem(balance, build.Gem, 1);
            return new ForgeWork(null, build, 1, balance, build.Parts);
        }

        // New parts cost everything the weapon has been upgraded with so far; part of that comes back for the old ones.
        internal static ForgeWork Change(ItemDrop.ItemData item, WeaponBuild from, WeaponBuild to) {
            Dictionary<string, int> balance = new Dictionary<string, int>();
            List<int> changed = to.Parts.Where(part => from[part] != to[part]).ToList();
            foreach (int part in changed) {
                Add(balance, to, part, item.m_quality, 1f);
                Add(balance, from, part, item.m_quality, -ValConfig.PartRefund.Value);
            }
            if (from.Gem != to.Gem) {
                AddGem(balance, to.Gem, 1);
                AddGem(balance, from.Gem, -1);
            }
            return new ForgeWork(item, to, item.m_quality, balance, changed);
        }

        internal static ForgeWork Upgrade(ItemDrop.ItemData item, WeaponBuild build) {
            Dictionary<string, int> balance = new Dictionary<string, int>();
            foreach (int part in build.Parts) {
                foreach ((string material, _, int perLevel) in WeaponSettings.Costs(build, part)) { Add(balance, material, UpgradeCost(perLevel, item.m_quality + 1)); }
            }
            return new ForgeWork(item, build, item.m_quality + 1, balance, build.Parts);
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

        // Why the work cannot be done now, ready to show, or null when it can.
        internal string Problem(Player player, CraftingStation station) {
            if (station.CheckUsable(player, showMessage: false) == false) { return "$vae_forge_unusable"; }
            if (Item != null && player.GetInventory().ContainsItem(Item) == false) { return "$vae_forge_gone"; }
            if (WeaponItems.IsUnreadable(Item)) { return "$vae_forge_unreadable"; }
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
            bool teaches = Item == null || Item.m_quality != Quality || (WeaponItems.TryGetBuild(Item, out WeaponBuild was) && Build.Parts.Any(part => was[part] != Build[part]));
            ItemDrop.ItemData item = Item;
            if (item == null) {
                item = WeaponItems.Make(Build, Quality, player.GetPlayerID(), player.GetPlayerName());
                if (player.GetInventory().AddItem(item) == false) { return null; }
            } else {
                float worn = item.m_durability / item.GetMaxDurability();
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
    }
}
