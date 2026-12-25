using BepInEx.Configuration;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Forging {

    // What a station and its add-ons have in common: a piece cloned from one of the game's, with a build cost to set.
    internal abstract class StationPiece {
        internal readonly string PrefabName, NameToken;
        protected readonly string name, gamePiece;
        private readonly string key, builtInCost;
        private readonly Action<StationModel> addEffects;
        private ConfigEntry<string> cost;

        protected StationPiece(string key, string name, string gamePiece, string cost, Action<StationModel> effects) {
            this.key = key;
            this.name = name;
            this.gamePiece = gamePiece;
            builtInCost = cost;
            addEffects = effects;
            PrefabName = "VAE_" + key;
            NameToken = "$" + PrefabName.ToLowerInvariant();
        }

        protected void BindCost(string section, string setting, string what) =>
            cost = ValConfig.BindServerConfig(section, setting, builtInCost, $"What building {what} takes, as Item:amount, separated by commas.");

        protected StationModel Model() => new StationModel(PrefabManager.Instance.CreateClonedPrefab(PrefabName, gamePiece), key);

        // near: the station it is built at.
        protected void Add(StationModel looks, string near) {
            addEffects?.Invoke(looks);
            CustomPiece piece = new CustomPiece(looks.Prefab, fixReference: false, new PieceConfig {
                Name = NameToken,
                Description = NameToken + "_description",
                PieceTable = "Hammer",
                Category = PieceCategories.Crafting,
                CraftingStation = near,
            });
            PieceManager.Instance.AddPiece(piece);
            ItemCosts.Follow(cost, price => piece.Piece.m_resources = price);
            WeaponIcons.RequestPiece(looks.Prefab, looks.Looks);
        }
    }
}
