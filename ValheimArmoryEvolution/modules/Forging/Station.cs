using HarmonyLib;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // Where weapons are put together. Each weapon type names the one it is made, changed, upgraded and repaired at, and each
    // station has an add-on for every biome after the Black Forest, which opens the materials and shapes of that biome.
    internal sealed class Station : StationPiece {
        internal static readonly Station WeaponForge = new Station("WeaponForge", "Weapon Forge", "forge", "Stone:6, Wood:10, Bronze:4", StationEffects.Forge,
            new StationAddon("ForgeTrough", "Bog Quench Trough", "forge_ext5", "ElderBark:10, Iron:8, Guck:4", StationEffects.Trough),
            new StationAddon("ForgeWhetstone", "Obsidian Whetstone", "forge_ext3", "FineWood:10, Obsidian:8, Silver:5, WolfPelt:2"),
            new StationAddon("ForgeBellows", "Lox Bellows", "forge_ext1", "FineWood:10, BlackMetal:6, LoxPelt:4, Tar:4", StationEffects.Bellows),
            new StationAddon("ForgeEtcher", "Rune Etcher", "blackforge_ext1", "BlackMarble:10, Copper:6, Eitr:5, Bronze:2", StationEffects.EitrLamp),
            new StationAddon("ForgeCrucible", "Ember Crucible", "blackforge_ext3_metalcutter", "Grausten:10, FlametalNew:5, Blackwood:5, CharredBone:4", StationEffects.Crucible),
            new StationAddon("ForgeMouldTable", "Frost Mould Table", "forge_ext5", "Frostwood:10, Gold:5, Ice:5, FrozenFuel:4", StationEffects.MouldTable));

        internal static readonly Station BowyerBench = new Station("BowyerBench", "Bowyer's Bench", "piece_workbench", "FineWood:10, RoundLog:6, Bronze:4", StationEffects.Bench,
            new StationAddon("BowSteamer", "Bark Steamer", "forge_ext5", "ElderBark:10, Iron:6, Chain:2", StationEffects.Steamer),
            new StationAddon("BowFletching", "Fletching Stand", "forge_ext3", "FineWood:10, Obsidian:8, Silver:5, Feathers:20"),
            new StationAddon("BowThrowing", "Throwing Axe Stand", "forge_ext3", "FineWood:10, BlackMetal:6, LinenThread:6, Tar:4"),
            new StationAddon("BowJig", "Dvergr Winding Jig", "blackforge_ext1", "BlackMarble:10, Copper:6, Eitr:5, Bronze:2", StationEffects.EitrLamp),
            new StationAddon("BowPress", "Bonemaw Press", "blackforge_ext3_metalcutter", "Blackwood:10, FlametalNew:5, BonemawSerpentTooth:4", StationEffects.Press),
            new StationAddon("BowFrame", "Frost Stringing Frame", "forge_ext5", "Frostwood:10, Gold:5, MooseSinew:4, FrozenFuel:4", StationEffects.StringingFrame));

        internal static readonly Station SeidrAltar = new Station("SeidrAltar", "Seidr Altar", "piece_workbench", "RoundLog:10, HardAntler:2, SurtlingCore:2, Ectoplasm:2", StationEffects.Altar,
            new StationAddon("SeidrBoneVat", "Bone Vat", "forge_ext5", "Stone:10, Guck:8, WitheredBone:8, ElderBark:4", StationEffects.BoneVat),
            new StationAddon("SeidrFont", "Frozen Font", "forge_ext3", "Obsidian:8, Silver:5, Crystal:4, FreezeGland:4", StationEffects.Font),
            new StationAddon("SeidrTotem", "Storm Totem", "forge_ext1", "FineWood:10, BlackMetal:6, LoxPelt:4, Tar:6", StationEffects.Totem),
            new StationAddon("SeidrEitrVat", "Eitr Vat", "blackforge_ext1", "BlackMarble:10, Eitr:10, Copper:6, Softtissue:4", StationEffects.EitrVat),
            new StationAddon("SeidrHand", "Charred Hand", "blackforge_ext3_metalcutter", "Grausten:10, CharredBone:8, FlametalNew:5, ProustitePowder:4", StationEffects.Crucible),
            new StationAddon("SeidrWeb", "Web of Fate", "forge_ext5", "Frostwood:10, NornThread:8, Gold:5", StationEffects.Web));

        internal static readonly Station[] All = { WeaponForge, BowyerBench, SeidrAltar };
        // Every station has as many add-ons.
        internal static int LastLevel => WeaponForge.Addons.Count + 1;

        // In meters, from the middle of the station.
        private const float UseDistance = 2.2f;

        // In the order of their biomes: the first opens level 2. What the game calls the station's level is only how many there are.
        internal readonly IReadOnlyList<StationAddon> Addons;

        private Station(string key, string name, string gamePiece, string cost, Action<StationModel> effects, params StationAddon[] addons) : base(key, name, gamePiece, cost, effects) => Addons = addons;

        // Null for a station that is not ours.
        internal static Station Of(CraftingStation station) => All.FirstOrDefault(one => one.NameToken == station.m_name);

        // The levels a station can work at: 1, and that of each add-on near it. The station's own list is up to two seconds old.
        internal static HashSet<int> LevelsOf(CraftingStation station) {
            List<StationExtension> near = new List<StationExtension>();
            StationExtension.FindExtensions(station, station.transform.position, near);
            HashSet<string> names = new HashSet<string>(near.Select(extension => extension.GetComponent<Piece>().m_name));
            IReadOnlyList<StationAddon> addons = Of(station).Addons;
            return new HashSet<int>(Enumerable.Range(1, LastLevel).Where(level => level == 1 || names.Contains(addons[level - 2].NameToken)));
        }

        // Which add-ons are still to build for these levels, ready to show, or null when there are none.
        internal string Lacking(HashSet<int> has, IEnumerable<int> needed) {
            string[] lacking = needed.Where(level => has.Contains(level) == false).Distinct().OrderBy(level => level)
                .Select(level => Localization.instance.Localize(Addons[level - 2].NameToken)).ToArray();
            return lacking.Length == 0 ? null : Localization.instance.Localize("$vae_forge_addon", Localization.instance.Localize(NameToken), string.Join(", ", lacking));
        }

        internal void Bind() {
            // BepInEx takes no apostrophe in the name of a section.
            string section = name.Replace("'", "");
            BindCost(section, "Build Cost", $"a {name}");
            foreach (StationAddon addon in Addons) { addon.Bind(section, name); }
        }

        internal static void Register() {
            PrefabManager.OnVanillaPrefabsAvailable += CreateAll;
        }

        private static void CreateAll() {
            PrefabManager.OnVanillaPrefabsAvailable -= CreateAll;
            if (WeaponItems.Ready == false) { return; }
            foreach (Station station in All) { station.Create(); }
            BlackForge.Create();
            EitrFoods.Create();
            WeaponCompiler.RefillRecipes();
        }

        private void Create() {
            StationModel looks = Model();
            CraftingStation station = looks.Prefab.GetComponent<CraftingStation>();
            station.m_name = NameToken;
            station.m_useDistance = UseDistance;
            station.m_connectionPoint.localPosition = looks.Mark("connection");
            Add(looks, gamePiece);
            foreach (StationAddon addon in Addons) { addon.Create(station); }
        }

        [HarmonyPatch(typeof(CraftingStation), nameof(CraftingStation.Interact))]
        private static class CraftingStation_Interact {
            private static bool Prefix(CraftingStation __instance, Humanoid user, bool repeat) {
                if (Of(__instance) == null) { return true; }
                if (repeat == false && user == Player.m_localPlayer && __instance.InUseDistance(user) && __instance.CheckUsable(Player.m_localPlayer, showMessage: true)) {
                    ForgeWindow.Open(__instance);
                }
                return false;
            }
        }
    }
}
