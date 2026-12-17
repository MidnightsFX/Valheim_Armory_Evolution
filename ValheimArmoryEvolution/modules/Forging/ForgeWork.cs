using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // One piece of work at the forge: what it makes, takes and gives back, what stands in its way, and doing it.
    // New weapons, changed parts and upgrades all go through here, so they follow the same rules.
    internal class ForgeWork {
        internal readonly ItemDrop.ItemData Item;
        internal readonly WeaponBuild Build;
        internal readonly int Quality;
        internal readonly Piece.Requirement[] Price;
        internal readonly Dictionary<ItemDrop, int> Returned = new Dictionary<ItemDrop, int>();
        private readonly List<Metal> metals;

        private ForgeWork(ItemDrop.ItemData item, WeaponBuild build, int quality, Dictionary<string, int> balance, IEnumerable<Metal> metals) {
            Item = item;
            Build = build;
            Quality = quality;
            this.metals = metals.Distinct().ToList();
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
            foreach (int part in WeaponBuild.Parts) { Add(balance, WeaponSettings.Metal(build, part).Cost, 1, 1f); }
            AddGem(balance, build.Gem, 1);
            return new ForgeWork(null, build, 1, balance, WeaponBuild.Parts.Select(part => build[part].Metal));
        }

        // New parts cost everything the weapon has been upgraded with so far; part of that comes back for the old ones.
        internal static ForgeWork Change(ItemDrop.ItemData item, WeaponBuild from, WeaponBuild to) {
            Dictionary<string, int> balance = new Dictionary<string, int>();
            List<int> changed = WeaponBuild.Parts.Where(part => from[part].Style != to[part].Style || from[part].Metal != to[part].Metal).ToList();
            foreach (int part in changed) {
                Add(balance, WeaponSettings.Metal(to, part).Cost, item.m_quality, 1f);
                Add(balance, WeaponSettings.Metal(from, part).Cost, item.m_quality, -ValConfig.PartRefund.Value);
            }
            if (from.Gem != to.Gem) {
                AddGem(balance, to.Gem, 1);
                AddGem(balance, from.Gem, -1);
            }
            return new ForgeWork(item, to, item.m_quality, balance, changed.Select(part => to[part].Metal));
        }

        internal static ForgeWork Upgrade(ItemDrop.ItemData item, WeaponBuild build) {
            Dictionary<string, int> balance = new Dictionary<string, int>();
            foreach (int part in WeaponBuild.Parts) {
                foreach (KeyValuePair<string, PartCost> cost in WeaponSettings.Metal(build, part).Cost) { Add(balance, cost.Key, cost.Value.PerLevel * item.m_quality); }
            }
            return new ForgeWork(item, build, item.m_quality + 1, balance, WeaponBuild.Parts.Select(part => build[part].Metal));
        }

        // The game's price of a quality above 1 is its per-level amount times the quality before it, so reaching
        // quality q takes the per-level amount 1 + 2 + ... + (q - 1) times on top of the first price.
        private static void Add(Dictionary<string, int> balance, Dictionary<string, PartCost> costs, int quality, float factor) {
            foreach (KeyValuePair<string, PartCost> cost in costs) {
                int full = cost.Value.Amount + cost.Value.PerLevel * quality * (quality - 1) / 2;
                Add(balance, cost.Key, factor >= 0f ? full : -Mathf.FloorToInt(full * -factor));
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
        internal static bool Knows(Player player, WeaponComponent component, Metal metal) {
            return player.NoCostCheat() || WeaponSettings.Tier(metal).Of(component).Cost.All(cost => cost.Value.Amount <= 0 || Knows(player, cost.Key));
        }

        internal static bool Knows(Player player, Gem gem) => gem == Gem.None || player.NoCostCheat() || Knows(player, WeaponSettings.Stats(gem).Item);

        private static bool Knows(Player player, string prefab) {
            ItemDrop item = PrefabManager.Instance.GetPrefab(prefab)?.GetComponent<ItemDrop>();
            return item == null || player.IsKnownMaterial(item.m_itemData.m_shared.m_name);
        }

        // Why the work cannot be done now, ready to show, or null when it can.
        internal string Problem(Player player, CraftingStation forge) {
            if (forge.CheckUsable(player, showMessage: false) == false) { return "$vae_forge_unusable"; }
            if (Item != null && player.GetInventory().ContainsItem(Item) == false) { return "$vae_forge_gone"; }
            if (IsFree(player) == false) {
                foreach (Metal metal in metals) {
                    MetalTier tier = WeaponSettings.Tier(metal);
                    int level = tier.StationLevel + Quality - 1;
                    CraftingStation station = PrefabManager.Instance.GetPrefab(tier.Station)?.GetComponent<CraftingStation>();
                    if (station != null && WeaponForge.StationLevelNear(forge.transform.position, station.m_name) < level) {
                        return Localization.instance.Localize("$vae_forge_station", Localization.instance.Localize(station.m_name), level.ToString());
                    }
                }
                if (player.HaveRequirementItems(PriceRecipe(), discover: false, 1) == false) { return "$msg_missingrequirement"; }
            }
            if (Item == null && player.GetInventory().HaveEmptySlot() == false) { return "$inventory_full"; }
            return null;
        }

        // Mods that let players craft from chests hook the game's own check of what a recipe needs.
        private Recipe PriceRecipe() {
            if (priceRecipe == null) { priceRecipe = ScriptableObject.CreateInstance<Recipe>(); }
            priceRecipe.m_resources = Price;
            return priceRecipe;
        }

        private static Recipe priceRecipe;

        // The item is changed before anything is paid, and in place, so its quality, maker and whatever other mods keep
        // in it stay as they are.
        internal ItemDrop.ItemData Do(Player player, CraftingStation forge) {
            if (Problem(player, forge) != null) { return null; }
            bool free = IsFree(player);
            bool cheated = (player.NoCostCheat() || player.GetInventory().ItemCheated(Price)) && PlayerProfile.s_bypassCheatChecks == false;
            ItemDrop.ItemData item = Item;
            if (item == null) {
                item = WeaponItems.Make(Build, Quality, player.GetPlayerID(), player.GetPlayerName());
                if (player.GetInventory().AddItem(item) == false) { return null; }
            } else {
                float worn = item.m_durability / item.GetMaxDurability();
                WeaponItems.SetBuild(item, Build);
                bool upgraded = item.m_quality != Quality;
                item.m_quality = Quality;
                item.m_durability = upgraded ? item.GetMaxDurability() : worn * item.GetMaxDurability();
                player.SetupEquipment();
            }
            item.m_cheated |= cheated;

            if (free == false) {
                player.ConsumeResources(Price, 1);
                foreach (KeyValuePair<ItemDrop, int> back in Returned) { player.GetInventory().AddItem(back.Key.name, back.Value, 1, 0, 0L, "", cheated); }
            }
            player.GetInventory().Changed();

            player.RaiseSkill(Skills.SkillType.Crafting);
            PlayerProfile profile = Game.instance.GetPlayerProfile();
            profile.IncrementStat(PlayerStatType.CraftsOrUpgrades, 1f, cheated);
            profile.IncrementStat(Item == null ? PlayerStatType.Crafts : PlayerStatType.Upgrades, 1f, cheated);
            forge.m_craftItemDoneEffects.Create(player.transform.position, Quaternion.identity);
            return item;
        }

        internal static bool CanRepair(ItemDrop.ItemData item) => item != null && item.m_durability < item.GetMaxDurability();

        internal static void Repair(Player player, CraftingStation forge, ItemDrop.ItemData item) {
            player.RaiseSkill(Skills.SkillType.Crafting, 1f - item.m_durability / item.GetMaxDurability());
            item.m_durability = item.GetMaxDurability();
            player.GetInventory().Changed();
            forge.m_repairItemDoneEffects.Create(forge.transform.position, Quaternion.identity);
        }
    }
}
