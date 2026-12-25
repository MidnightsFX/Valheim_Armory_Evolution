using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // The holes pickaxes dig. The game sends a hole to the others, and to the server, as the name of an object they all have,
    // so its width comes in steps that every game makes as it starts.
    // The ground only has a point every metre, and the game centres a hole on the nearest: up to 1.3 times as wide it is only
    // steeper at its edge, from 1.4 on it reaches the next points out.
    internal static class Digging {
        private const int Narrowest = 7, Usual = 10, Widest = 15;

        private static readonly Dictionary<int, GameObject> holes = new Dictionary<int, GameObject>();

        internal static void Register() {
            PrefabManager.OnVanillaPrefabsAvailable += Create;
        }

        private static void Create() {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            GameObject usual = WeaponItems.SharedOf(Pickaxe.Definition.Game.Base).m_spawnOnHitTerrain;
            for (int tenths = Narrowest; tenths <= Widest; tenths++) {
                if (tenths == Usual) { continue; }
                GameObject hole = holes[tenths] = PrefabManager.Instance.CreateClonedPrefab($"VAE_Hole{tenths}", usual);
                TerrainOp.Settings settings = hole.GetComponent<TerrainOp>().m_settings;
                float times = tenths / (float)Usual;
                settings.m_levelRadius *= times;
                settings.m_raiseRadius *= times;
                settings.m_smoothRadius *= times;
                settings.m_paintRadius *= times;
            }
            AddTo(ObjectDB.instance);
        }

        // usual: the hole of the game's pickaxes.
        internal static GameObject Hole(GameObject usual, float width) {
            int tenths = Mathf.Clamp(Mathf.RoundToInt(width * Usual), Narrowest, Widest);
            return holes.TryGetValue(tenths, out GameObject hole) ? hole : usual;
        }

        private static void AddTo(ObjectDB db) {
            // Path of Valheiman's perks widen a hole by tenths, up to two and a half times. It has the wider ones ready only for holes that an
            // item in the database digs, not for those of other heads, and a player without one loses the hole when someone else digs it.
            MethodInfo widen = Chainloader.PluginInfos.ContainsKey(DualWield.PathOfValheiman) ? AccessTools.Method("PassiveTree.PickaxeDigArea:Variant") : null;
            foreach (GameObject hole in holes.Values) {
                TerrainOp op = hole.GetComponent<TerrainOp>();
                if (db.m_terrainOps.Contains(op) == false) { db.m_terrainOps.Add(op); }
                db.m_terrainOpsByHash[db.GetPrefabHash(hole)] = op;
                for (int percent = 10; widen != null && percent <= 150; percent += 10) { widen.Invoke(null, new object[] { db, hole, percent }); }
            }
        }

        [HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.UpdateRegisters))]
        private static class ObjectDB_UpdateRegisters {
            private static void Postfix(ObjectDB __instance) => AddTo(__instance);
        }

        // The secondary of our pickaxes strikes the ground like any weapon, so that no rock can be hit through it, but leaves no hole. A
        // swing that strikes twice leaves one.
        [HarmonyPatch(typeof(Attack), nameof(Attack.SpawnOnHitTerrain))]
        private static class Attack_SpawnOnHitTerrain {
            private static bool Prefix(Character character, ItemDrop.ItemData weapon) {
                return (WeaponMoves.IsAgain == false && character is not Humanoid { m_currentAttackIsSecondary: true }) || WeaponItems.TryGetBuild(weapon, out WeaponBuild build) == false || build.Type != WeaponType.Pickaxe;
            }
        }
    }
}
