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
        // What hangs from a bow's wrap or an atgeir's collar and swings, each about its mark "hang_" and its number.
        internal readonly Mesh[] Hangs;
        private readonly Dictionary<string, Vector3> marks = new Dictionary<string, Vector3>();

        internal PartModel(GameObject model) {
            SortedDictionary<int, Mesh> hangs = new SortedDictionary<int, Mesh>();
            foreach (Transform child in model.GetComponentsInChildren<Transform>(true)) {
                if (child.name.StartsWith("hung_")) { hangs[int.Parse(child.name.Substring(5))] = child.GetComponent<MeshFilter>().sharedMesh; }
                else if (child.GetComponent<MeshFilter>() is MeshFilter filter && filter != null) { Mesh = filter.sharedMesh; }
                // A part with a drawn shape comes in skinned.
                else if (child.GetComponent<SkinnedMeshRenderer>() is SkinnedMeshRenderer skin && skin != null) { Mesh = skin.sharedMesh; }
                else if (child != model.transform) { marks[child.name] = model.transform.InverseTransformPoint(child.position); }
            }
            Hangs = hangs.Values.ToArray();
        }

        internal Vector3 Mark(string name) => marks[name];
        internal bool HasMark(string name) => marks.ContainsKey(name);
        internal bool HasMetal => marks.ContainsKey("no_metal") == false;
        // A shield board's back: its own slot of wood, last, that takes no paint.
        internal bool HasBare => marks.ContainsKey("bare");
        // A haft's winding where its wood is a material of its own, or the bone threaded on one: a slot after those.
        internal bool HasLeather => marks.ContainsKey("leather");
    }

    // The meshes and materials in the mod's asset bundle, each loaded when a weapon first needs it. ArtSource/README.md lists
    // how they are named. A shape may have a model, a material and a glow of its own for one material, with "__BlackMetal"
    // after the name, and a model for a kind of them, with "__Wood" or "__Scale"; a shape without them uses the same ones throughout.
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
            foreach (string name in Stray()) { Logger.LogWarning($"{name} in the asset bundle is for no shape in a material, or lacks its model or its material."); }
            return missing.Count == 0;
        }

        // What a new weapon type or shape still lacks.
        private static IEnumerable<string> Missing() {
            foreach (WeaponDefinition weapon in WeaponCatalog.All) {
                foreach (WeaponComponent component in weapon.Components) {
                    foreach (string shape in component.Shapes.Where(shape => Has($"{component.Key}_{shape}.fbx") == false)) { yield return $"model {component.Key}_{shape}"; }
                }
                foreach (string shape in weapon.Components[0].Shapes.Where(shape => weapon.TakesGem && Has($"{weapon.Type}Aura_{shape}.fbx") == false)) { yield return $"model {weapon.Type}Aura_{shape}"; }
                foreach (WeaponComponent component in weapon.Components) {
                    // A kind drawn on a layout of its own has models of its own to go with it.
                    foreach (MaterialKind kind in component.KindSheets.Keys) {
                        foreach (string shape in component.Shapes.Where(shape => Has($"{component.Key}_{shape}__{kind}.fbx") == false)) { yield return $"model {component.Key}_{shape}__{kind}"; }
                    }
                }
                foreach (string material in weapon.Components.SelectMany(component => WeaponCatalog.Materials.Where(component.Takes).Select(material => $"{SheetOf(component, material)}_{material}")).Distinct()) {
                    if (Has(material + ".mat") == false) { yield return $"material {material}"; }
                }
                if (Has(weapon.GripSheet + ".mat") == false) { yield return $"material {weapon.GripSheet}"; }
            }
        }

        // Files made for one material or kind that no weapon will ever show as they were meant.
        private static IEnumerable<string> Stray() {
            foreach (string name in names.Where(name => name.Contains("__"))) {
                string own = Path.GetFileNameWithoutExtension(name), shape = own.Substring(0, own.IndexOf("__")), material = own.Substring(shape.Length + 2);
                bool kind = WeaponCatalog.Kinds.Any(one => one.ToString().ToLowerInvariant() == material);
                // One made again to fit a leading part wears the material of the one it was made from.
                string plain = shape.Contains("_") ? shape.Substring(0, shape.LastIndexOf('_')) : shape;
                bool paired = name.EndsWith(".fbx") == false || kind || own.Contains("aura_") || Has(own + ".mat") || Has($"{plain}__{material}.mat");
                if (Has(shape + ".fbx") == false || (kind || WeaponCatalog.Materials.Any(one => one.ToString().ToLowerInvariant() == material)) == false || paired == false) { yield return name; }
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

        private static PartModel InMaterial(string name, PartMaterial material) => Model($"{name}__{material}") ?? Model($"{name}__{WeaponCatalog.KindOf(material)}") ?? Model(name);

        // What is not metal in a component that mixes materials is on the grip layout, painted in each of them, and so is any leather.
        private static string SheetOf(WeaponComponent component, PartMaterial material) {
            WeaponDefinition weapon = WeaponCatalog.Of(component.Weapon);
            MaterialKind kind = WeaponCatalog.KindOf(material);
            return (component.Mixes && kind != MaterialKind.Metal) || kind == MaterialKind.Leather || (weapon.GripKinds & kind) != 0 ? weapon.GripSheet : component.SheetIn(kind) ?? weapon.MetalSheet;
        }

        internal static PartModel Get(WeaponBuild build, int part) {
            string name = NameOf(build, part);
            // A part may be made again to fit a leading part of one shape: a bow's tips and wraps for limbs with a curve of their
            // own, a buckler's rim for a face that is not round.
            return part > 0 && InMaterial($"{name}_{build.Component(0).Shapes[build.Lead.Style]}", build[part].Material) is PartModel fitted ? fitted : InMaterial(name, build[part].Material);
        }

        // The shell the glow of a gem is drawn on, round its blade or head.
        internal static PartModel Aura(WeaponBuild build) => InMaterial($"{build.Type}Aura_{build.Component(0).Shapes[build.Lead.Style]}", build.Lead.Material);

        internal static PartModel GemMount => Model("GemMount");
        internal static PartModel GemStone => Model("GemStone");
        // What a gem's mount sits on where none of the parts has a place for it.
        internal static PartModel GemBand => Model("MaceGem_Band");
        // The gem mount is drawn on the swords' layout, whatever it sits on.
        internal static Material Mount(PartMaterial material) => Material($"{Sword.Definition.MetalSheet}_{material}");
        internal static Material Band(PartMaterial material) => Material($"{Mace.Definition.MetalSheet}_{material}");
        internal static Material Of(Gem gem) => Material($"Gem_{gem}");
        internal static Material Embersteel => Material("Ingot_Embersteel");
        internal static Material Grip(WeaponDefinition weapon) => Material(weapon.GripSheet);

        // What lies across a shield's face of wood or scale, in the material of its rim. Null for a face with nothing across it.
        internal static PartModel Bands(WeaponBuild build) {
            return WeaponCatalog.KindOf(build.Lead.Material) != MaterialKind.Metal ? Model($"{build.Type}Bands_{build.Component(0).Shapes[build.Lead.Style]}") : null;
        }

        internal static Material Plain(WeaponBuild build, PartMaterial material) => Material($"{build.Definition.MetalSheet}_{material}");

        // What is not metal has a second material: grips, unless they are wound with wire, hafts, the end of one in a head, and
        // the boards and leather of shields. The wraps of fist weapons have only that one.
        internal static Material[] Materials(WeaponBuild build, int part) {
            PartModel model = Get(build, part);
            WeaponDefinition weapon = build.Definition;
            PartMaterial material = build[part].Material;
            WeaponComponent component = weapon.Components[part];
            string sheet = SheetOf(component, material);
            List<Material> used = new List<Material>();
            IReadOnlyList<MaterialSlot> slots = component.SlotsOf(build[part].Style);
            if (slots.Count > 1) {
                PartMaterial metal = default, leather = default, other = default, second = default;
                for (int slot = 0; slot < slots.Count; slot++) {
                    if (slots[slot].Kinds == MaterialKind.Metal) { metal = build[part][slot]; }
                    else if (slots[slot].Kinds == MaterialKind.Leather) { leather = build[part][slot]; }
                    // A stock of wood set with bone is painted as its wood: the bone on it is the same on every wood.
                    else if (other == default) { other = build[part][slot]; }
                    else { second = build[part][slot]; }
                }
                if (model.HasMetal) { used.Add(Material($"{SheetOf(component, metal)}_{metal}")); }
                // A winding with no wood of its own beside it is the model's grip.
                if (model.HasMetal == false || model.Mesh.subMeshCount > 1) { used.Add(Material($"{weapon.GripSheet}_{(other != default ? other : leather)}")); }
                if (model.HasLeather) { used.Add(Material($"{weapon.GripSheet}_{(leather != default ? leather : second)}")); }
                return used.ToArray();
            }
            if (model.HasMetal) { used.Add(ShieldPaints.On(Material($"{NameOf(build, part)}__{material}") ?? Material($"{sheet}_{material}"), sheet, build.Paint)); }
            // A wrap of one leather, or of one bone on a bow, is the grip layout painted in it.
            MaterialKind kind = WeaponCatalog.KindOf(material);
            Material grip = kind == MaterialKind.Leather || (weapon.GripKinds & kind) != 0 ? Material($"{weapon.GripSheet}_{material}") ?? Grip(weapon) : Grip(weapon);
            if (model.HasMetal == false || model.Mesh.subMeshCount > 1) { used.Add(ShieldPaints.On(grip, weapon.GripSheet, build.Paint)); }
            if (model.HasBare) { used.Add(Grip(weapon)); }
            return used.ToArray();
        }
    }
}
