using BepInEx.Configuration;
using Jotunn.Managers;
using System;
using System.Collections.Generic;

namespace ValheimArmoryEvolution.modules.Forging {

    // Costs as the settings hold them: "Item:amount, Item:amount".
    internal static class ItemCosts {
        internal static Piece.Requirement[] Read(string text) {
            List<Piece.Requirement> costs = new List<Piece.Requirement>();
            foreach (string entry in text.Split(',')) {
                string[] parts = entry.Split(':');
                if (parts.Length != 2 || int.TryParse(parts[1].Trim(), out int amount) == false || amount <= 0) {
                    Logger.LogWarning($"'{entry.Trim()}' is not a cost; write it as Item:amount, such as Iron:4.");
                    continue;
                }
                ItemDrop item = PrefabManager.Instance.GetPrefab(parts[0].Trim())?.GetComponent<ItemDrop>();
                if (item == null) { Logger.LogWarning($"There is no item '{parts[0].Trim()}', so '{text}' leaves it out."); }
                else { costs.Add(new Piece.Requirement { m_resItem = item, m_amount = amount }); }
            }
            return costs.ToArray();
        }

        // Read again once every item is there, as a cost may name one from another mod.
        internal static void Follow(ConfigEntry<string> cost, Action<Piece.Requirement[]> take) {
            ItemManager.OnItemsRegistered += () => take(Read(cost.Value));
            cost.SettingChanged += (_, _) => take(Read(cost.Value));
        }
    }
}
