using BepInEx.Configuration;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Forging {

    // An add-on of the Weapon Forge: a piece of its own that raises the forge's level by one while it stands near it.
    internal sealed class ForgeAddon {
        // In the order of their biomes, so the forge's level goes by how many there are. The game counts any of them.
        internal static readonly ForgeAddon[] All = {
            new ForgeAddon("Trough", "Bog Quench Trough", "forge_ext5", "ElderBark:10, Iron:8, Guck:4", StationEffects.Trough),
            new ForgeAddon("Whetstone", "Obsidian Whetstone", "forge_ext3", "FineWood:10, Obsidian:8, Silver:5, WolfPelt:2"),
            new ForgeAddon("Bellows", "Lox Bellows", "forge_ext1", "FineWood:10, BlackMetal:6, LoxPelt:4, Tar:4", StationEffects.Bellows),
            new ForgeAddon("Etcher", "Rune Etcher", "blackforge_ext1", "BlackMarble:10, Copper:6, Eitr:5, Bronze:2", StationEffects.Etcher),
            new ForgeAddon("Crucible", "Ember Crucible", "blackforge_ext3_metalcutter", "Grausten:10, FlametalNew:5, Blackwood:5, CharredBone:4", StationEffects.Crucible),
            new ForgeAddon("MouldTable", "Frost Mould Table", "forge_ext5", "Frostwood:10, Gold:5, Ice:5, FrozenFuel:4", StationEffects.MouldTable),
        };
        // How near the forge the game's own forge add-ons have to stand, in metres.
        private const float Reach = 5f;

        internal readonly string PrefabName, NameToken;
        private readonly string key, name, gamePiece, builtInCost;
        private readonly Action<StationModel> addEffects;
        private ConfigEntry<string> cost;

        private ForgeAddon(string key, string name, string gamePiece, string cost, Action<StationModel> effects = null) {
            this.key = key;
            this.name = name;
            this.gamePiece = gamePiece;
            builtInCost = cost;
            addEffects = effects;
            PrefabName = "VAE_Forge" + key;
            NameToken = "$" + PrefabName.ToLowerInvariant();
        }

        internal void Bind() {
            cost = ValConfig.BindServerConfig("Weapon Forge", $"{name} Cost", builtInCost, $"What building a {name} near a Weapon Forge takes, as Item:amount, separated by commas.");
        }

        internal void Create(CraftingStation forge) {
            StationModel looks = new StationModel(PrefabManager.Instance.CreateClonedPrefab(PrefabName, gamePiece), "Forge" + key);
            StationExtension extension = looks.Prefab.GetComponent<StationExtension>();
            extension.m_craftingStation = forge;
            extension.m_maxStationDistance = Reach;
            extension.m_connectionOffset = looks.Mark("connection");
            addEffects?.Invoke(looks);
            WeaponForge.AddPiece(looks, NameToken, WeaponForge.PrefabName, cost);
        }

        internal static int LevelOf(CraftingStation forge) => Near(forge).Count + 1;

        // The first add-on a forge still lacks for a level above its own.
        internal static ForgeAddon Missing(CraftingStation forge) {
            HashSet<string> near = new HashSet<string>(Near(forge).Select(extension => extension.GetComponent<Piece>().m_name));
            return All.First(addon => near.Contains(addon.NameToken) == false);
        }

        // The forge's own count is up to two seconds old.
        private static List<StationExtension> Near(CraftingStation forge) {
            List<StationExtension> near = new List<StationExtension>();
            StationExtension.FindExtensions(forge, forge.transform.position, near);
            return near;
        }
    }
}
