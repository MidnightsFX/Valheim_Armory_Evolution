using Jotunn.Managers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // A part's mesh, and the points on it where the next part joins.
    internal class PartModel {
        internal readonly Mesh Mesh;
        private readonly Dictionary<string, Vector3> marks = new Dictionary<string, Vector3>();

        internal PartModel(GameObject model) {
            foreach (Transform child in model.GetComponentsInChildren<Transform>(true)) {
                if (child.GetComponent<MeshFilter>() is MeshFilter filter && filter != null) { Mesh = filter.sharedMesh; }
                // A part with a drawn shape comes in skinned.
                else if (child.GetComponent<SkinnedMeshRenderer>() is SkinnedMeshRenderer skin && skin != null) { Mesh = skin.sharedMesh; }
                else if (child != model.transform) { marks[child.name] = model.transform.InverseTransformPoint(child.position); }
            }
        }

        internal Vector3 Mark(string name) => marks[name];
        internal bool HasMark(string name) => marks.ContainsKey(name);
        internal bool HasMetal => marks.ContainsKey("no_metal") == false;
        // A shield board's back: its own slot of wood, last, that takes no paint.
        internal bool HasBare => marks.ContainsKey("bare");
    }

    // The meshes and materials in the mod's asset bundle, each loaded when a weapon first needs it. ArtSource/README.md lists
    // how they are named. A shape may have a model, a material and a glow of its own for a metal, with "__BlackMetal" after
    // the name; a shape without them uses the same ones in every metal.
    internal static class PartModels {
        private static readonly Dictionary<string, PartModel> models = new Dictionary<string, PartModel>();
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        // The file names in the bundle, in lower case.
        private static HashSet<string> names;
        private static AssetBundle bundle;
        // The bundle's materials carry a stand-in for the shader of the game's own weapons.
        private static Shader shader;

        internal static bool Load() {
            bundle = ValheimArmoryEvolution.EmbeddedResourceBundle;
            if (bundle == null) {
                Logger.LogError("This build has no asset bundle, so there are no weapons. Build it in VAEUnity, then rebuild the mod.");
                return false;
            }
            names = new HashSet<string>(bundle.GetAllAssetNames().Select(Path.GetFileName));
            shader = PrefabManager.Instance.GetPrefab("SwordIron").transform.Find("attach").GetComponentInChildren<MeshRenderer>(true).sharedMaterial.shader;
            ShieldPaints.Load(bundle);
            List<string> missing = Missing().ToList();
            foreach (string name in missing) { Logger.LogError($"The asset bundle has no {name}."); }
            foreach (string name in Stray()) { Logger.LogWarning($"{name} in the asset bundle is for no shape in a metal, or lacks its model or its material."); }
            return missing.Count == 0;
        }

        // What a new weapon type or shape still lacks.
        private static IEnumerable<string> Missing() {
            foreach (WeaponDefinition weapon in WeaponCatalog.All) {
                foreach (WeaponComponent component in weapon.Components) {
                    foreach (string shape in component.Shapes.Where(shape => Has($"{component.Key}_{shape}.fbx") == false)) { yield return $"model {component.Key}_{shape}"; }
                }
                foreach (string shape in weapon.Components[0].Shapes.Where(shape => weapon.TakesGem && Has($"{weapon.Type}Aura_{shape}.fbx") == false)) { yield return $"model {weapon.Type}Aura_{shape}"; }
                foreach (string sheet in weapon.Components.Select(component => component.Sheet ?? weapon.MetalSheet).Distinct()) {
                    foreach (Metal metal in WeaponCatalog.Metals.Where(metal => Has($"{sheet}_{metal}.mat") == false)) { yield return $"material {sheet}_{metal}"; }
                }
                if (Has(weapon.GripSheet + ".mat") == false) { yield return $"material {weapon.GripSheet}"; }
            }
        }

        // Files made for one metal that no weapon will ever show as they were meant.
        private static IEnumerable<string> Stray() {
            foreach (string name in names.Where(name => name.Contains("__"))) {
                string own = Path.GetFileNameWithoutExtension(name), shape = own.Substring(0, own.IndexOf("__")), metal = own.Substring(shape.Length + 2);
                bool paired = name.EndsWith(".fbx") == false || own.Contains("aura_") || Has(own + ".mat");
                if (Has(shape + ".fbx") == false || WeaponCatalog.Metals.Any(one => one.ToString().ToLowerInvariant() == metal) == false || paired == false) { yield return name; }
            }
        }

        private static bool Has(string file) => names.Contains(file.ToLowerInvariant());

        // Null when the bundle has none of that name.
        private static PartModel Model(string name) {
            if (models.TryGetValue(name, out PartModel model) == false) {
                models[name] = model = Has(name + ".fbx") ? new PartModel(bundle.LoadAsset<GameObject>(name + ".fbx")) : null;
            }
            return model;
        }

        private static Material Material(string name) {
            if (materials.TryGetValue(name, out Material material) == false) {
                materials[name] = material = Has(name + ".mat") ? bundle.LoadAsset<Material>(name + ".mat") : null;
                if (material != null) { material.shader = shader; }
            }
            return material;
        }

        private static string NameOf(WeaponBuild build, int part) => $"{build.Component(part).Key}_{build.Component(part).Shapes[build[part].Style]}";

        private static PartModel InMetal(string name, Metal metal) => Model($"{name}__{metal}") ?? Model(name);

        internal static PartModel Get(WeaponBuild build, int part) {
            string name = NameOf(build, part);
            // Bow tips and wraps are made again to sit on limbs with a curve of their own.
            if (part >= 2 && build.Definition is BowWeapon && InMetal($"{name}_{build.Component(0).Shapes[build.Lead.Style]}", build[part].Metal) is PartModel fitted) { return fitted; }
            return InMetal(name, build[part].Metal);
        }

        // The shell the glow of a gem is drawn on, round its blade or head.
        internal static PartModel Aura(WeaponBuild build) => InMetal($"{build.Type}Aura_{build.Component(0).Shapes[build.Lead.Style]}", build.Lead.Metal);

        internal static PartModel GemMount => Model("GemMount");
        internal static PartModel GemStone => Model("GemStone");
        // What a gem's mount sits on where none of the parts has a place for it.
        internal static PartModel GemBand => Model("MaceGem_Band");
        // The gem mount is drawn on the swords' layout, whatever it sits on.
        internal static Material Mount(Metal metal) => Material($"{Sword.Definition.MetalSheet}_{metal}");
        internal static Material Band(Metal metal) => Material($"{Mace.Definition.MetalSheet}_{metal}");
        internal static Material Of(Gem gem) => Material($"Gem_{gem}");
        internal static Material Embersteel => Material("Ingot_Embersteel");
        internal static Material Grip(WeaponDefinition weapon) => Material(weapon.GripSheet);

        // What is not metal has a second material: grips, unless they are wound with wire, hafts, the end of one in a head, and
        // the boards and leather of shields. The wraps of fist weapons have only that one.
        internal static Material[] Materials(WeaponBuild build, int part) {
            PartModel model = Get(build, part);
            WeaponDefinition weapon = build.Definition;
            Metal metal = build[part].Metal;
            string sheet = weapon.Components[part].Sheet ?? weapon.MetalSheet;
            List<Material> used = new List<Material>();
            if (model.HasMetal) { used.Add(ShieldPaints.On(Material($"{NameOf(build, part)}__{metal}") ?? Material($"{sheet}_{metal}"), sheet, build.Paint)); }
            if (model.HasMetal == false || model.Mesh.subMeshCount > 1) { used.Add(ShieldPaints.On(Grip(weapon), weapon.GripSheet, build.Paint)); }
            if (model.HasBare) { used.Add(Grip(weapon)); }
            return used.ToArray();
        }
    }
}
