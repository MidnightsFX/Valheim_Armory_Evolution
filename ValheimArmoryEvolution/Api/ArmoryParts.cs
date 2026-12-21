using BepInEx;
using Jotunn.Managers;
using Jotunn.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.Api {

    // How another mod adds to the parts weapons are made of; API.md has examples. Each call takes effect at once, so add a
    // material before what names it. Call them from your plugin's Awake, with this mod as a soft dependency so that yours loads
    // after it: once the main menu has the game's items, the weapons are made and nothing more can be added.
    //
    // What cannot be added is refused with an error in the log that names your mod and says why, and the call returns false.
    public static class ArmoryParts {
        private const string NameRule = "a name is letters, digits and single underscores, and starts with a letter";
        private static readonly Regex plainName = new Regex("^[A-Za-z][A-Za-z0-9]*(_[A-Za-z0-9]+)*$");

        // Whether there is still time.
        public static bool IsOpen { get; private set; } = true;

        internal static void Register() => PrefabManager.OnVanillaPrefabsAvailable += Close;

        // Before anything reads a setting or makes a weapon, and once: the event comes again with every return to the menu.
        private static void Close() {
            PrefabManager.OnVanillaPrefabsAvailable -= Close;
            IsOpen = false;
            WeaponSettings.Register();
            MovesetSettings.Register();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool AddMaterial(NewMaterial material) => Add(Assembly.GetCallingAssembly(), Listed("material", material?.Name), () => {
            if (material == null) { return "there is none"; }
            if (IsName(material.Name) == false) { return NameRule; }
            if (PartMaterial.Find(material.Name) != null || WeaponCatalog.Kinds.Any(kind => kind.ToString().Equals(material.Name, StringComparison.OrdinalIgnoreCase))) { return "there is one of that name"; }
            if (material.Kind != 0 && WeaponCatalog.Kinds.Contains(material.Kind) == false) { return "it can only be of one kind"; }
            PartMaterial like = PartMaterial.Find(material.Like)?.Like;
            if (like == null) { return $"there is no material {material.Like} for it to be like"; }

            PartMaterial added = new PartMaterial(like, material.Name, material.Kind, material.Item);
            WeaponSettings.Add(added, material.ForgeLevel);
            WeaponCatalog.Add(added);
            SetText(added.NameToken, material.Text ?? material.Name);
            return null;
        });

        // What a material gives a part: one of the classes in PartStats.cs, the same that StatsOf returns for another material.
        // With it the part comes in the material, in every shape with a slot for its kind. shapes: those that are made of
        // it although they take no material of that kind.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool AddStats(string material, WeaponType weapon, string part, PartStats stats, params string[] shapes) => Add(Assembly.GetCallingAssembly(), Listed(material, weapon, part), () => {
            PartMaterial of = PartMaterial.Find(material);
            if (of == null) { return $"there is no material {material}"; }
            if (TryFind(weapon, part, out WeaponComponent component, out string problem) == false) { return problem; }
            if (component.StatsType.IsInstanceOfType(stats) == false) { return $"its numbers have to be {component.StatsType.Name}"; }
            if (WeaponSettings.HasStats(of, component)) { return "it has numbers already, which Materials.yaml can change"; }
            string unknown = shapes?.FirstOrDefault(shape => component.Find(shape) < 0);
            if (unknown != null) { return $"there is no shape {unknown}"; }

            WeaponSettings.Add(of, component, stats);
            foreach (string shape in shapes ?? new string[0]) { component.AlsoOf(component.Find(shape), of); }
            component.Settle();
            return null;
        });

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool AddShape(NewShape shape) => Add(Assembly.GetCallingAssembly(), Listed("shape", shape?.Weapon, shape?.Part, shape?.Name), () => {
            if (shape == null) { return "there is none"; }
            if (IsName(shape.Name) == false) { return NameRule; }
            if (TryFind(shape.Weapon, shape.Part, out WeaponComponent component, out string problem) == false) { return problem; }
            if (component.Find(shape.Name) >= 0) { return "there is one of that name"; }
            if (shape.Fits != null && component.Part > 0) { return $"Fits is for the {WeaponCatalog.Of(shape.Weapon).Components[0].Name} alone"; }
            if (shape.Fits != null && component.Find(shape.Fits) < 0) { return $"there is no shape {shape.Fits} for it to fit like"; }
            if (TrySlots(shape.Slots, component, out MaterialSlot[] slots, out PartMaterial[][] named, out problem) == false) { return problem; }
            if (TryModel(shape.Model, shape.Looks, shape.Glow, component, slots, out PartModel model, out problem) == false) { return problem; }

            WeaponSettings.Add(component, shape.Name, shape.Style ?? new PartStyle());
            if (component.Part == 0 && WeaponCatalog.Of(shape.Weapon) is MeleeWeapon) { MovesetSettings.Add(component, shape.Name, shape.Moves, shape.PairMoves); }
            PartModels.Add($"{component.Key}_{shape.Name}", model);
            int number = component.Add(shape.Name, slots, named, shape.Fits);
            SetText(component.ShapeToken(number), shape.Text ?? shape.Name);
            foreach (ShapeSlot slot in (shape.Slots ?? new ShapeSlot[0]).Where(slot => slot.Text != null)) { SetText(new MaterialSlot(slot.Name, 0).NameToken, slot.Text); }
            return null;
        });

        // Another model for a shape there is: in one material, or fitted to one shape of the part that leads the weapon, or
        // throughout when neither is given. Its mesh has a material for each of the shape's slots, and looks and glow are for it, as
        // a new shape's are.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool AddModel(GameObject model, WeaponType weapon, string part, string shape, string material = null, string leadShape = null, PartLook[] looks = null, GameObject glow = null) =>
            Add(Assembly.GetCallingAssembly(), Listed("model for", weapon, part, shape, material, leadShape), () => {
                if (TryFind(weapon, part, out WeaponComponent component, out string problem) == false) { return problem; }
                int number = component.Find(shape);
                if (number < 0) { return $"there is no shape {shape}"; }
                PartMaterial of = PartMaterial.Find(material);
                if (material != null && (of == null || component.Takes(number, of) == false)) { return $"that shape does not come in {material}"; }
                WeaponComponent lead = WeaponCatalog.Of(weapon).Components[0];
                int leading = lead.Find(leadShape);
                if (leadShape != null && (component == lead || leading < 0)) { return $"there is no {lead.Name} {leadShape} to fit it to"; }
                if (TryModel(model, looks, glow, component, component.SlotsOf(number), out PartModel made, out problem) == false) { return problem; }

                PartModels.Add(PartModels.NameOf(component, number) + (leadShape == null ? "" : "_" + lead.Shapes[leading]) + (of == null ? "" : "__" + of), made);
                return null;
            });

        // How parts look: those of this material, weapon, part and shape, each left out for any. Where several fit, the one for a
        // shape comes before the one for a part, that before the one for a weapon, and each with a material before one without.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool AddLook(PartLook look, string material = null, WeaponType? weapon = null, string part = null, string shape = null) =>
            Add(Assembly.GetCallingAssembly(), Listed("look of", material, weapon, part, shape), () => {
                if (look == null) { return "there is none"; }
                PartMaterial of = PartMaterial.Find(material);
                if (material != null && of == null) { return $"there is no material {material}"; }
                if ((part != null && weapon == null) || (shape != null && part == null)) { return "a shape needs its part, and a part its weapon"; }
                string name = weapon?.ToString() ?? "";
                if (part != null) {
                    if (TryFind(weapon.Value, part, out WeaponComponent component, out string problem) == false) { return problem; }
                    int number = component.Find(shape);
                    if (shape != null && number < 0) { return $"there is no shape {shape}"; }
                    name = shape == null ? component.Key : PartModels.NameOf(component, number);
                }
                PartModels.Add(of == null ? name : $"{name}__{of}", look);
                return null;
            });

        // Copies of what the mod comes with, to start from; null where there is none. No settings file has been read yet.
        public static T StatsOf<T>(string material, WeaponType weapon, string part) where T : PartStats {
            return PartMaterial.Find(material) is PartMaterial of && TryFind(weapon, part, out WeaponComponent component, out _) ? Copy(WeaponSettings.BuiltInStats(of, component) as T) : null;
        }

        public static PartStyle StyleOf(WeaponType weapon, string part, string shape) {
            return TryFind(weapon, part, out WeaponComponent component, out _) && component.Find(shape) >= 0 ? Copy(WeaponSettings.BuiltInStyle(component, component.Find(shape))) : null;
        }

        public static Moveset MovesOf(WeaponType weapon, string shape) => Copy(MovesetSettings.BuiltIn(weapon, shape));

        private static T Copy<T>(T value) where T : class => value == null ? null : YamlFormat.Default.Deserializer.Deserialize<T>(YamlFormat.Default.Serializer.Serialize(value));

        private static string Listed(params object[] words) => string.Join(" ", words.Where(word => word != null));

        private static bool IsName(string name) => name != null && plainName.IsMatch(name);

        // add returns what is wrong, and null once it is done.
        private static bool Add(Assembly by, string what, Func<string> add) {
            string mod = BepInExUtils.GetPluginInfoFromAssembly(by)?.Metadata.Name ?? by.GetName().Name, problem;
            try {
                problem = IsOpen ? add() : "it came too late, after the weapons were made";
            } catch (Exception error) {
                // Whatever a mod hands over, it must not take the other weapons down with it.
                problem = error.ToString();
            }
            if (problem == null) { Logger.LogDebug($"{mod} added {what}."); }
            else { Logger.LogError($"{mod} could not add {what}: {problem}."); }
            return problem == null;
        }

        private static bool TryFind(WeaponType weapon, string part, out WeaponComponent component, out string problem) {
            (component, problem) = (null, $"there is no weapon {weapon}");
            if (WeaponCatalog.Has(weapon) == false) { return false; }
            IReadOnlyList<WeaponComponent> components = WeaponCatalog.Of(weapon).Components;
            component = components.FirstOrDefault(one => one.Name.Equals(part, StringComparison.OrdinalIgnoreCase));
            problem = component != null ? null : $"{weapon} has no {part}, only {string.Join(", ", components.Select(one => one.Name))}";
            return component != null;
        }

        // named: the materials each slot takes whatever their kind.
        private static bool TrySlots(ShapeSlot[] from, WeaponComponent component, out MaterialSlot[] slots, out PartMaterial[][] named, out string problem) {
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
                ShapeSlot slot = from[i];
                if (IsName(slot?.Name) == false) { problem = $"a slot needs a name: {NameRule}"; break; }
                if (slots.Take(i).Any(other => other.Name.Equals(slot.Name, StringComparison.OrdinalIgnoreCase))) { problem = $"it has two slots called {slot.Name}"; break; }
                string[] names = slot.Materials ?? new string[0];
                PartMaterial[] materials = names.Select(PartMaterial.Find).ToArray();
                int unknown = Array.IndexOf(materials, null);
                if (unknown >= 0) { problem = $"there is no material {names[unknown]}"; break; }
                if (WeaponCatalog.Materials.Any(material => ((slot.Kinds & material.Kind) != 0 || materials.Contains(material)) && WeaponSettings.HasStats(material, component)) == false) {
                    problem = $"nothing its slot {slot.Name} takes has numbers for {component.Weapon} {component.Name}, which have to be added first";
                }
                slots[i] = new MaterialSlot(slot.Name, slot.Kinds);
                named[i] = materials;
            }
            return problem == null;
        }

        private static bool TryModel(GameObject from, PartLook[] looks, GameObject glow, WeaponComponent component, IReadOnlyList<MaterialSlot> slots, out PartModel model, out string problem) {
            if (TryMesh(from, looks ?? new PartLook[0], out model, out problem) == false) { return false; }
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

        private static bool TryMesh(GameObject from, PartLook[] looks, out PartModel model, out string problem) {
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

        private static void SetText(string token, string text) {
            string word = token.TrimStart('$');
            ValheimArmoryEvolution.Localization.AddTranslation("English", word, text);
            // Jotunn gives the game its texts as the menu comes up, which is over for a mod that waited for the game's items.
            if (Localization.m_instance != null) { Localization.m_instance.AddWord(word, text); }
        }
    }
}
