using System;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Forging {

    // An add-on of a station: a piece of its own that raises the station's level by one while it stands near it.
    internal sealed class StationAddon : StationPiece {
        // How near its station the game's own forge add-ons have to stand, in metres.
        private const float Reach = 5f;

        internal StationAddon(string key, string name, string gamePiece, string cost, Action<StationModel> effects = null) : base(key, name, gamePiece, cost, effects) { }

        internal void Bind(string section, string station) => BindCost(section, $"{name} Cost", $"a {name} near a {station}");

        internal void Create(CraftingStation station) {
            StationModel looks = Model();
            StationExtension extension = looks.Prefab.GetComponent<StationExtension>();
            extension.m_craftingStation = station;
            extension.m_maxStationDistance = Reach;
            extension.m_connectionOffset = looks.Mark("connection");
            Add(looks, station.name);
        }
    }
}
