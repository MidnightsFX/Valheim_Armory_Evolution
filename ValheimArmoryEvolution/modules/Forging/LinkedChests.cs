using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Automation = DvergerAutomation.API;

namespace ValheimArmoryEvolution.modules.Forging {

    // The chests of every Dvergr Automation Autosorter whose range covers a station. Without that mod there are none.
    internal static class LinkedChests {
        private const float SwitchSize = 28f;

        // Kept for the frame, as the window asks for every tile it draws.
        private static (CraftingStation Station, int Frame, Dictionary<string, int> Items) stock;

        private static Dictionary<string, int> Stock(CraftingStation station) {
            if (stock.Station != station || stock.Frame != Time.frameCount) { stock = (station, Time.frameCount, Automation.GetResources(station.transform.position)); }
            return stock.Items;
        }

        internal static int Count(CraftingStation station, string item) => Stock(station).TryGetValue(item, out int amount) ? amount : 0;

        // Changes with what is in the chests and with which are linked.
        internal static int Stamp(CraftingStation station) => Stock(station).Aggregate(0, (stamp, one) => stamp ^ (one.Key, one.Value).GetHashCode());

        // What the player is left to pay of a price, once the chests have given what they can of all that is not in the bag.
        internal static Piece.Requirement[] Rest(Player player, CraftingStation station, Piece.Requirement[] price) => Less(price, Share(player, station, price));

        // Whether the chests' share can be taken at once. What is in a chest that another player's game runs is sent for, and is
        // here within moments.
        internal static bool Ready(Player player, CraftingStation station, Piece.Requirement[] price) {
            Dictionary<string, int> share = Share(player, station, price);
            return share.Count == 0 || Automation.Prepare(Automation.GetChests(station.transform.position), share) == Automation.Supply.Ready;
        }

        // Takes the chests' share, once that is ready, and returns the rest.
        internal static Piece.Requirement[] Take(Player player, CraftingStation station, Piece.Requirement[] price) {
            Dictionary<string, int> share = Share(player, station, price);
            if (share.Count == 0 || Automation.Take(Automation.GetChests(station.transform.position), share) == false) { return price; }
            stock = default;
            return Less(price, share);
        }

        private static Dictionary<string, int> Share(Player player, CraftingStation station, Piece.Requirement[] price) {
            Dictionary<string, int> share = new Dictionary<string, int>();
            foreach (Piece.Requirement cost in price) {
                string name = cost.m_resItem.m_itemData.m_shared.m_name;
                int amount = Mathf.Min(cost.m_amount - player.GetInventory().CountItems(name), Count(station, name));
                if (amount > 0) { share[name] = amount; }
            }
            return share;
        }

        private static Piece.Requirement[] Less(Piece.Requirement[] price, Dictionary<string, int> share) => price.Select(cost =>
            share.TryGetValue(cost.m_resItem.m_itemData.m_shared.m_name, out int amount) ? new Piece.Requirement { m_resItem = cost.m_resItem, m_amount = cost.m_amount - amount } : cost).ToArray();

        // Dvergr Automation's button that turns crafting from chests on and off, at the end of a line of text.
        internal static void AddSwitch(RectTransform line) {
            GameObject added = Automation.AddSwitch(line.parent);
            if (added == null) { return; }
            RectTransform button = (RectTransform)added.transform;
            button.anchorMin = button.anchorMax = line.anchorMin;
            button.pivot = Vector2.one;
            button.anchoredPosition = line.anchoredPosition + new Vector2((1f - line.pivot.x) * line.rect.width, (1f - line.pivot.y) * line.rect.height);
            button.localScale = Vector3.one * (SwitchSize / button.rect.height);
        }
    }
}
