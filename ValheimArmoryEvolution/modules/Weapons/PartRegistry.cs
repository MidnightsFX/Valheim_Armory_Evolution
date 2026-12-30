using HarmonyLib;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What the calls of API/API.cs do, which says what each is for.
    internal static class PartRegistry {
        private const string NameRule = "a name is letters, digits and single underscores, and starts with a letter";
        private static readonly Regex plainName = new Regex("^[A-Za-z][A-Za-z0-9]*(_[A-Za-z0-9]+)*$");

        internal static bool IsStarted { get; private set; }
        internal static bool IsOpen { get; private set; }

        internal static void Register() {
            IsStarted = IsOpen = true;
            PrefabManager.OnVanillaPrefabsAvailable += Close;
        }

        // Before anything reads a setting or makes a weapon, and once: the event comes again with every return to the menu.
        private static void Close() {
            PrefabManager.OnVanillaPrefabsAvailable -= Close;
            IsOpen = false;
            WeaponSettings.Register();
            MovesetSettings.Register();
        }

        internal static bool AddMaterial(string sourceId, API.NewMaterial material) => Add(sourceId, Listed("material", material?.Name), () => {
            if (material == null) { return "there is none"; }
            if (IsName(material.Name) == false) { return NameRule; }
            if (PartMaterial.Find(material.Name) != null || WeaponCatalog.Kinds.Any(kind => kind.ToString().Equals(material.Name, StringComparison.OrdinalIgnoreCase))) { return "there is one of that name"; }
            if (material.Kind != 0 && WeaponCatalog.Kinds.Contains(material.Kind) == false) { return "it is of more than one kind"; }
            if (TryMaterial(material.Like, out PartMaterial like, out string problem) == false) { return $"{problem}, for it to be like"; }
            if (IsLevel(material.ForgeLevel, out problem) == false) { return problem; }

            PartMaterial added = new PartMaterial(like.Like, material.Name, material.Kind, material.Item, material.Text ?? material.Name);
            WeaponSettings.Add(added, material.ForgeLevel);
            WeaponCatalog.Add(added);
            return null;
        });

        internal static bool AddStats(string sourceId, string material, WeaponType weapon, string part, API.PartStats stats, string[] shapes) => Add(sourceId, Listed(material, weapon, part), () => {
            if (stats == null) { return "it has no numbers"; }
            if (TryMaterial(material, out PartMaterial of, out string problem) == false || TryPart(weapon, part, out WeaponComponent component, out problem) == false) { return problem; }
            if (WeaponSettings.HasStats(of, component)) { return "it has numbers already, which Materials.yaml can change"; }
            int[] numbers = new int[shapes?.Length ?? 0];
            for (int i = 0; i < numbers.Length; i++) {
                if (TryShape(component, shapes[i], out numbers[i], out problem) == false) { return problem; }
            }
            // The material it is like where that has numbers for the part, else what a plain weapon of that has there.
            PartStats like = WeaponSettings.BuiltInStats(of.Like, component) ?? WeaponSettings.BuiltInStats(component.SlotsOf(component.Plain)[0].Beside(of.Like), component);
            PartStats made = (PartStats)Activator.CreateInstance(component.StatsType);
            ApiData.Set(made, ApiData.Numbers(like));
            List<string> unknown = ApiData.Set(made, stats.Values ?? new Dictionary<string, float>());
            if (unknown.Count > 0) { Logger.LogWarning($"{ApiData.ModName(sourceId)}: {ApiData.Lacks("number", string.Join(", ", unknown), ApiData.Numbers(made).Keys)}. It is left out."); }
            made.Cost = stats.Cost == null ? like.Cost : ApiData.Cost(stats.Cost);
            made.SlotCost = stats.Cost == null && stats.SlotCost == null ? like.SlotCost : stats.SlotCost?.ToDictionary(slot => slot.Key, slot => ApiData.Cost(slot.Value));

            WeaponSettings.Add(of, component, made);
            foreach (int shape in numbers) { component.AlsoOf(shape, of); }
            component.Settle();
            return null;
        });

        internal static bool AddShape(string sourceId, API.NewShape shape) => Add(sourceId, Listed("shape", shape?.Weapon, shape?.Part, shape?.Name), () => {
            if (shape == null) { return "there is none"; }
            if (IsName(shape.Name) == false) { return NameRule; }
            if (shape.Weapon == null) { return "it names no weapon"; }
            WeaponDefinition weapon = WeaponCatalog.Of(shape.Weapon.Value);
            if (TryPart(weapon.Type, shape.Part, out WeaponComponent component, out string problem) == false) { return problem; }
            if (component.Find(shape.Name) >= 0) { return "there is one of that name"; }
            if (shape.Fits != null && component.Part > 0) { return $"Fits is for the {weapon.Components[0].Name} alone"; }
            if (shape.Fits != null && TryShape(component, shape.Fits, out _, out problem) == false) { return $"{problem}, for it to fit like"; }
            bool swung = component.Part == 0 && weapon is MeleeWeapon;
            if (shape.Moves != null && swung == false) { return "Moves are for the part that leads a weapon swung by hand"; }
            if (shape.PairMoves != null && (swung == false || weapon.Type != WeaponType.Fist)) { return "PairMoves are for the part that leads a fist weapon"; }
            if (ApiData.TryMoves(shape.Moves, out Moveset moves, out problem) == false || ApiData.TryMoves(shape.PairMoves, out Moveset pairMoves, out problem) == false) { return problem; }
            if (IsLevel(shape.ForgeLevel, out problem) == false) { return problem; }
            if (TrySlots(shape.Slots, component, out MaterialSlot[] slots, out PartMaterial[][] named, out problem) == false) { return problem; }
            if (TryModel(shape.Model, shape.Looks, shape.Glow, component, slots, out PartModel model, out problem) == false) { return problem; }

            WeaponSettings.Add(component, shape.Name, ApiData.Style(shape.Style), shape.Fits, shape.ForgeLevel);
            if (swung) { MovesetSettings.Add(component, shape.Name, moves, pairMoves); }
            foreach (Moveset own in new[] { moves, pairMoves }.Where(own => own != null)) { unplayed.Add((ApiData.ModName(sourceId), $"{weapon.Type} {shape.Name}", own)); }
            PartModels.Add($"{component.Key}_{shape.Name}", model);
            component.Add(shape.Name, shape.Text ?? shape.Name, slots, named, shape.Fits);
            return null;
        });

        internal static bool AddModel(string sourceId, GameObject model, WeaponType weapon, string part, string shape, string material, string leadShape, API.Look[] looks, GameObject glow) =>
            Add(sourceId, Listed("model for", weapon, part, shape, material, leadShape), () => {
                if (TryPart(weapon, part, out WeaponComponent component, out string problem) == false || TryShape(component, shape, out int number, out problem) == false) { return problem; }
                PartMaterial of = null;
                if (material != null && TryMaterial(material, out of, out problem) == false) { return problem; }
                if (of != null && component.Takes(number, of) == false) { return $"that shape does not come in {of}"; }
                WeaponComponent lead = WeaponCatalog.Of(component.Weapon).Components[0];
                int leading = -1;
                if (leadShape != null && component == lead) { return $"the {lead.Name} leads the weapon, and is not fitted to itself"; }
                if (leadShape != null && TryShape(lead, leadShape, out leading, out problem) == false) { return $"{problem}, to fit it to"; }
                if (TryModel(model, looks, glow, component, component.SlotsOf(number), out PartModel made, out problem) == false) { return problem; }

                PartModels.Add(PartModels.NameOf(component, number) + (leading < 0 ? "" : "_" + lead.Shapes[leading]) + (of == null ? "" : "__" + of), made);
                return null;
            });

        internal static bool AddLook(string sourceId, API.Look look, string material, WeaponType? weapon, string part, string shape) =>
            Add(sourceId, Listed("look of", material, weapon, part, shape), () => {
                if (look == null) { return "there is none"; }
                if ((part != null && weapon == null) || (shape != null && part == null)) { return "a shape needs its part, and a part its weapon"; }
                string name = weapon?.ToString() ?? "";
                PartMaterial of = null;
                if (material != null && TryMaterial(material, out of, out string problem) == false) { return problem; }
                if (part != null) {
                    if (TryPart(weapon.Value, part, out WeaponComponent component, out problem) == false) { return problem; }
                    name = component.Key;
                    if (shape != null) {
                        if (TryShape(component, shape, out int number, out problem) == false) { return problem; }
                        name = PartModels.NameOf(component, number);
                    }
                }
                PartModels.Add(of == null ? name : $"{name}__{of}", look);
                return null;
            });

        internal static bool AddConversion(string sourceId, API.NewConversion conversion) => Add(sourceId, Listed("conversion of", conversion?.Weapon), () => {
            if (string.IsNullOrEmpty(conversion?.Weapon)) { return "it names no weapon"; }
            if (Conversions.Has(conversion.Weapon)) { return "it has a design already, which Conversions.yaml can change"; }
            if (conversion.Build == null == (conversion.Like == null)) { return "it needs either a Build or the weapon it is Like"; }
            if (conversion.Build != null && WeaponBuild.TryParse(conversion.Build, out _) == false) { return $"no weapon can be made like '{conversion.Build}'"; }
            if (conversion.Like != null && Conversions.Of(conversion.Like)?.Build == null) { return $"{conversion.Like} has no build for it to be like"; }
            if (conversion.Gem != null && Enum.GetNames(typeof(Gem)).Contains(conversion.Gem) == false) { return ApiData.Lacks("gem", conversion.Gem, Enum.GetNames(typeof(Gem))); }
            Conversions.Add(conversion.Weapon, new Conversion { Build = conversion.Build, Like = conversion.Like, Gem = conversion.Gem, Paints = conversion.Paints, Counts = conversion.Counts });
            return null;
        });

        internal static List<string> GetMaterials(WeaponType weapon, string part) {
            TryPart(weapon, part, out WeaponComponent component, out string problem);
            return Read(problem, () => WeaponCatalog.Materials.Where(material => WeaponSettings.HasStats(material, component)).Select(material => material.Name).ToList());
        }

        internal static List<string> GetShapes(WeaponType weapon, string part) {
            TryPart(weapon, part, out WeaponComponent component, out string problem);
            return Read(problem, () => component.Shapes.ToList());
        }

        internal static API.PartStats GetStats(string material, WeaponType weapon, string part) {
            PartStats stats = null;
            if (TryMaterial(material, out PartMaterial of, out string problem) && TryPart(weapon, part, out WeaponComponent component, out problem)) {
                stats = WeaponSettings.BuiltInStats(of, component);
                if (stats == null) { problem = $"{of} has no numbers for {component.Weapon} {component.Name}, only {string.Join(", ", GetMaterials(weapon, part))} have"; }
            }
            return Read(problem, () => new API.PartStats {
                Values = ApiData.Numbers(stats), Cost = ApiData.Cost(stats.Cost), SlotCost = stats.SlotCost?.ToDictionary(slot => slot.Key, slot => ApiData.Cost(slot.Value)),
            });
        }

        internal static Dictionary<API.StyleStat, float> GetStyle(WeaponType weapon, string part, string shape) {
            int number = 0;
            if (TryPart(weapon, part, out WeaponComponent component, out string problem)) { TryShape(component, shape, out number, out problem); }
            return Read(problem, () => ApiData.Style(WeaponSettings.BuiltInStyle(component, number)));
        }

        internal static API.Moves GetMoves(WeaponType weapon, string shape, bool pair) {
            WeaponDefinition definition = WeaponCatalog.Of(weapon);
            if (TryShape(definition.Components[0], shape, out int number, out string problem) && (definition is MeleeWeapon == false || (pair && weapon != WeaponType.Fist))) {
                problem = $"a {weapon} is not swung{(pair ? " as a pair" : "")}";
            }
            return Read(problem, () => ApiData.Moves(MovesetSettings.BuiltIn(definition.Components[0], number, pair)));
        }

        private static string Listed(params object[] words) => string.Join(" ", words.Where(word => word != null));

        private static bool IsName(string name) => name != null && plainName.IsMatch(name);

        // 0 is left out.
        private static bool IsLevel(int level, out string problem) {
            problem = level >= 0 && level <= Station.LastLevel ? null : $"its forge level is {level}, and there are 1 to {Station.LastLevel}";
            return problem == null;
        }

        // add returns what is wrong, and null once it is done.
        private static bool Add(string sourceId, string what, Func<string> add) {
            string problem;
            try {
                problem = IsOpen ? add() : "it came too late, after the weapons were made";
            } catch (Exception error) {
                // Whatever a mod hands over, it must not take the other weapons down with it.
                problem = error.ToString();
            }
            if (problem == null) { Logger.LogDebug($"{ApiData.ModName(sourceId)} added {what}."); }
            else { Logger.LogError($"{ApiData.ModName(sourceId)} could not add {what}: {problem}."); }
            return problem == null;
        }

        private static T Read<T>(string problem, Func<T> read) where T : class {
            if (problem == null) { return read(); }
            Logger.LogWarning($"Another mod asked for what there is none of: {problem}.");
            return null;
        }

        private static bool TryMaterial(string name, out PartMaterial material, out string problem) {
            material = PartMaterial.Find(name);
            problem = material != null ? null : ApiData.Lacks("material", name, WeaponCatalog.Materials.Select(one => one.Name));
            return material != null;
        }

        private static bool TryPart(WeaponType weapon, string part, out WeaponComponent component, out string problem) {
            IReadOnlyList<WeaponComponent> parts = WeaponCatalog.Of(weapon).Components;
            component = parts.FirstOrDefault(one => one.Name.Equals(part, StringComparison.OrdinalIgnoreCase));
            problem = component != null ? null : ApiData.Lacks($"{weapon} part", part, parts.Select(one => one.Name));
            return component != null;
        }

        private static bool TryShape(WeaponComponent component, string name, out int shape, out string problem) {
            shape = component.Find(name);
            problem = shape >= 0 ? null : ApiData.Lacks($"{component.Weapon} {component.Name} shape", name, component.Shapes);
            return shape >= 0;
        }

        // named: the materials each slot takes whatever their kind.
        private static bool TrySlots(API.Slot[] from, WeaponComponent component, out MaterialSlot[] slots, out PartMaterial[][] named, out string problem) {
            problem = null;
            if (from == null) {
                slots = component.SlotsOf(component.Plain).ToArray();
                named = slots.Select(slot => new PartMaterial[0]).ToArray();
                return true;
            }
            slots = new MaterialSlot[from.Length];
            named = new PartMaterial[from.Length][];
            if (from.Length is 0 or > PartChoice.Slots) { problem = $"it has to have one to {PartChoice.Slots} slots"; }
            for (int i = 0; i < from.Length && problem == null; i++) {
                API.Slot slot = from[i];
                if (IsName(slot?.Name) == false) { problem = $"a slot needs a name: {NameRule}"; break; }
                if (slots.Take(i).Any(other => other.Name.Equals(slot.Name, StringComparison.OrdinalIgnoreCase))) { problem = $"it has two slots called {slot.Name}"; break; }
                List<PartMaterial> materials = new List<PartMaterial>();
                foreach (string name in slot.Materials ?? new string[0]) {
                    if (TryMaterial(name, out PartMaterial material, out problem) == false) { return false; }
                    materials.Add(material);
                }
                if (WeaponCatalog.Materials.Any(material => ((slot.Kinds & material.Kind) != 0 || materials.Contains(material)) && WeaponSettings.HasStats(material, component)) == false) {
                    problem = $"nothing its slot {slot.Name} takes has numbers for {component.Weapon} {component.Name}, which have to be added first";
                }
                bool isCalled = slot.Text != null || ValheimArmoryEvolution.Localization.Contains("English", new MaterialSlot(slot.Name, 0).NameToken.TrimStart('$'));
                slots[i] = new MaterialSlot(slot.Name, slot.Kinds, isCalled ? slot.Text : slot.Name);
                named[i] = materials.ToArray();
            }
            return problem == null;
        }

        private static bool TryModel(GameObject from, API.Look[] looks, GameObject glow, WeaponComponent component, IReadOnlyList<MaterialSlot> slots, out PartModel model, out string problem) {
            if (TryMesh(from, looks ?? new API.Look[0], out model, out problem) == false) { return false; }
            if (glow != null && TryMesh(glow, null, out model.Glow, out problem) == false) {
                problem = $"its glow: {problem}";
                return false;
            }
            string[] lacking = PartModels.Lacking(model, component).ToArray();
            int drawn = PartModels.DrawnSlots(model, slots).Length;
            if (model.Mesh.subMeshCount < drawn) { problem = $"its mesh has {model.Mesh.subMeshCount} material(s) for {drawn} slots"; }
            else if (lacking.Length > 0) { problem = $"its model lacks the marks {string.Join(", ", lacking)}"; }
            // A glow is made from the mesh, and a bow's and a crossbow's parts are bent as they are drawn.
            else if (model.Mesh.isReadable == false && (model.Mesh.blendShapeCount > 0 || (glow == null && component.Part == 0 && WeaponCatalog.Of(component.Weapon).TakesGem))) { problem = "its mesh has Read/Write turned off in Unity"; }
            return problem == null;
        }

        private static bool TryMesh(GameObject from, API.Look[] looks, out PartModel model, out string problem) {
            (model, problem) = (null, "it has no model");
            if (from == null) { return false; }
            PartModel made = model = new PartModel(from, looks);
            problem = made.Mesh == null ? "its model has no mesh"
                : from.GetComponentsInChildren<Renderer>(true).Any(mesh => IsPlaced(mesh.transform, from.transform)) ? "its mesh is moved, turned or scaled within the model, which has to be applied to the mesh"
                : null;
            return problem == null;
        }

        private static bool IsPlaced(Transform mesh, Transform model) {
            Matrix4x4 place = model.worldToLocalMatrix * mesh.localToWorldMatrix;
            return Enumerable.Range(0, 16).Any(i => Mathf.Abs(place[i] - Matrix4x4.identity[i]) > 0.001f);
        }

        // The combos mods added, until there is a character to look their animations up on.
        private static readonly List<(string Mod, string Weapon, Moveset Moves)> unplayed = new List<(string, string, Moveset)>();

        [HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
        private static class Player_OnSpawned {
            private static void Postfix(Player __instance) {
                foreach ((string mod, string weapon, Moveset moves) in unplayed) {
                    IEnumerable<string> names = (moves.Combo ?? new List<Swing>()).Append(moves.Secondary).Where(swing => swing != null).Select(swing => swing.Animation).Distinct();
                    foreach (string name in names.Where(name => OwnMoves.Has(name) == false && __instance.m_zanim.HasParameter(name, AnimatorControllerParameterType.Trigger) == false)) {
                        Logger.LogWarning($"{mod} swings its {weapon} with the animation '{name}', which the game does not have, so that swing does nothing.");
                    }
                }
                unplayed.Clear();
            }
        }
    }
}
