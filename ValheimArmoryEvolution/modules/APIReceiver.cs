using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules {

    // Where other mods' copies of API/API.cs call in, by name: a method here never changes its name or what it takes. What a call
    // needs besides goes into the dictionaries, as another field of the classes in that file, and raises its ApiVersion.
    // Reflection finds them by name alone, so none may have an overload, and the fields of those classes keep their names and
    // what they are unless set.
    public static class APIReceiver {
        // 0 until the mod has started: BepInEx may load this file for whoever asks for it although the mod itself could not start.
        public static int GetApiVersion() => PartRegistry.IsStarted ? API.ApiVersion : 0;

        public static bool IsOpen() => PartRegistry.IsOpen;

        public static bool AddMaterial(string sourceId, Dictionary<string, object> material) =>
            PartRegistry.AddMaterial(sourceId, ApiData.Read<API.NewMaterial>(sourceId, material));

        public static bool AddStats(string sourceId, string material, string weapon, string part, Dictionary<string, object> stats, string[] shapes) =>
            ApiData.TryWeapon(sourceId, weapon, out WeaponType type) && PartRegistry.AddStats(sourceId, material, type, part, ApiData.Read<API.PartStats>(sourceId, stats), shapes);

        public static bool AddShape(string sourceId, Dictionary<string, object> shape) =>
            PartRegistry.AddShape(sourceId, ApiData.Read<API.NewShape>(sourceId, shape));

        public static bool AddModel(string sourceId, GameObject model, string weapon, string part, string shape, string material, string leadShape, List<object> looks, GameObject glow) =>
            ApiData.TryWeapon(sourceId, weapon, out WeaponType type) && PartRegistry.AddModel(sourceId, model, type, part, shape, material, leadShape, ApiData.Read<API.Look[]>(sourceId, looks), glow);

        public static bool AddLook(string sourceId, Dictionary<string, object> look, string material, string weapon, string part, string shape) {
            WeaponType? of = null;
            if (weapon != null) {
                if (ApiData.TryWeapon(sourceId, weapon, out WeaponType type) == false) { return false; }
                of = type;
            }
            return PartRegistry.AddLook(sourceId, ApiData.Read<API.Look>(sourceId, look), material, of, part, shape);
        }

        public static bool AddConversion(string sourceId, Dictionary<string, object> conversion) =>
            PartRegistry.AddConversion(sourceId, ApiData.Read<API.NewConversion>(sourceId, conversion));

        public static List<string> GetMaterials(string weapon, string part) =>
            ApiData.TryWeapon(null, weapon, out WeaponType type) ? PartRegistry.GetMaterials(type, part) : null;

        public static List<string> GetShapes(string weapon, string part) =>
            ApiData.TryWeapon(null, weapon, out WeaponType type) ? PartRegistry.GetShapes(type, part) : null;

        public static Dictionary<string, object> GetStats(string material, string weapon, string part) =>
            ApiData.TryWeapon(null, weapon, out WeaponType type) ? (Dictionary<string, object>)API.Pack(PartRegistry.GetStats(material, type, part)) : null;

        public static Dictionary<string, object> GetStyle(string weapon, string part, string shape) =>
            ApiData.TryWeapon(null, weapon, out WeaponType type) ? (Dictionary<string, object>)API.Pack(PartRegistry.GetStyle(type, part, shape)) : null;

        public static Dictionary<string, object> GetMoves(string weapon, string shape, bool pair) =>
            ApiData.TryWeapon(null, weapon, out WeaponType type) ? (Dictionary<string, object>)API.Pack(PartRegistry.GetMoves(type, shape, pair)) : null;
    }
}
