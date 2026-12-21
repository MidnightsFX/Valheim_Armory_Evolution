using Jotunn.Managers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // A part's mesh, and the points on it where the next part joins.
    internal class PartModel {
        internal readonly Mesh Mesh;
        // What hangs from a bow's wrap or a collar and swings, each about its mark "hang_" and its number.
        internal readonly Mesh[] Hangs;
        // Null for the mod's own models. Another mod's has one material of its mesh for each of its shape's slots, in their
        // order, and may come with looks for them.
        internal readonly API.Look[] Looks;
        // The shell the glow of another mod's is drawn on. The mod's own are in the bundle.
        internal PartModel Glow;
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

        // Another mod's.
        internal PartModel(GameObject model, API.Look[] looks) : this(model) => Looks = looks;

        // A shell for the glow of a leading part without one: its own mesh moved out, with the texture running once along it, or
        // for a bow or a crossbow from the middle out. A bow's covers its upper limb, which is turned round for the lower one, and
        // a fist weapon's is drawn from its base along the hand.
        internal PartModel(PartModel lead, WeaponDefinition weapon) {
            Mesh = Object.Instantiate(lead.Mesh);
            Hangs = new Mesh[0];
            bool shooter = weapon is ShooterWeapon, worn = weapon is MeleeWeapon melee && melee.Joints.Worn;
            Vector3 origin = worn ? lead.Mark("base") : Vector3.zero;
            Quaternion back = worn ? Quaternion.Inverse(MeleeAssembler.Forward) : Quaternion.identity;
            Vector3[] normals = Mesh.normals, vertices = Mesh.vertices.Select((vertex, i) => back * (vertex + normals[i] * ShellGap - origin)).ToArray();
            // All of it as one material, which is all a shell is drawn with.
            int[] corners = Mesh.triangles;
            if (weapon is BowWeapon) { corners = corners.Where((_, i) => vertices[corners[i - i % 3]].z > 0f).ToArray(); }
            Mesh.triangles = corners;
            Mesh.vertices = vertices;
            Mesh.normals = normals.Select(normal => back * normal).ToArray();
            Mesh.RecalculateBounds();
            Bounds bounds = Mesh.bounds;
            int along = shooter && weapon is BowWeapon == false ? 0 : 2, across = along == 0 ? 2 : 0;
            float from = shooter ? 0f : bounds.min[along], to = shooter ? Mathf.Max(bounds.max[along], -bounds.min[along]) : bounds.max[along];
            Mesh.uv = vertices.Select(vertex => new Vector2(Mathf.InverseLerp(bounds.min[across], bounds.max[across], vertex[across]), Mathf.InverseLerp(from, to, shooter ? Mathf.Abs(vertex[along]) : vertex[along]))).ToArray();
            marks["root"] = Vector3.zero;
        }

        // As far out as the bundle's shells are.
        private const float ShellGap = 0.01f;

        internal IEnumerable<string> Marks => marks.Keys;
        internal Vector3 Mark(string name) => marks[name];
        internal bool HasMark(string name) => marks.ContainsKey(name);
        internal bool HasMetal => marks.ContainsKey("no_metal") == false;
        // A shield board's back: its own slot of wood, last, that takes no paint.
        internal bool HasBare => marks.ContainsKey("bare");
        // A haft's winding where its wood is a material of its own, or the bone threaded on one: a slot after those.
        internal bool HasLeather => marks.ContainsKey("leather");
        // Works of a metal of their own: a slot after all the others.
        internal bool HasSecond => marks.ContainsKey("second");
        // Whether any of it is not metal.
        internal bool HasGrip => HasMetal == false || Mesh.subMeshCount > (HasSecond ? 2 : 1);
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
        // What other mods made, by what it is for: a shape in a material, a shape, a component, a type or anything in it.
        private static readonly Dictionary<string, API.Look> looks = new Dictionary<string, API.Look>();
        private static readonly Dictionary<(API.Look, Material), Material> worn = new Dictionary<(API.Look, Material), Material>();

        // Under the name it would have in the bundle.
        internal static void Add(string name, PartModel model) => models[name] = model;
        internal static void Add(string name, API.Look look) => looks[name] = look;

        // Those a model can do without: what it has besides, the belly a bow's string lies on, and how a heavy crossbow is strung.
        private static readonly Regex spareMark = new Regex("^(no_metal|bare|leather|second|belly_.*|nock_[23].*|yoke_.*|string_bar|reach)$");
        // What moves as a bow or a crossbow is drawn has a mark for either end of it.
        private static readonly Regex movedMark = new Regex("^(belly|nock|yoke)_.*(?<!_drawn)$");

        // The marks a weapon is put together by, which are those on every one of the mod's own models of a component.
        internal static IEnumerable<string> MarksOf(WeaponComponent component) {
            IEnumerable<PartModel> own = OwnShapes(component).Select(shape => Model($"{component.Key}_{shape}")).Where(model => model != null && model.Looks == null);
            return own.Select(model => model.Marks).Aggregate((common, more) => common.Intersect(more).ToList()).Where(mark => spareMark.IsMatch(mark) == false);
        }

        internal static IEnumerable<string> Lacking(PartModel model, WeaponComponent component) {
            IEnumerable<string> hung = model.Hangs.Length == 0 ? Enumerable.Empty<string>() : model.Hangs.Select((_, i) => $"hang_{i}").Append("hang_down");
            return MarksOf(component).Concat(hung).Concat(model.Marks.Where(mark => movedMark.IsMatch(mark)).Select(mark => mark + "_drawn")).Except(model.Marks);
        }

        internal static void Open(AssetBundle from) {
            bundle = from;
            names = new HashSet<string>(bundle == null ? Enumerable.Empty<string>() : bundle.GetAllAssetNames().Select(Path.GetFileName));
        }

        internal static bool Load() {
            if (bundle == null) {
                Logger.LogError("This build has no asset bundle, so there are no weapons. Build it in VAEUnity, then rebuild the mod.");
                return false;
            }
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
                    foreach (string shape in OwnShapes(component).Where(shape => Has($"{component.Key}_{shape}.fbx") == false)) { yield return $"model {component.Key}_{shape}"; }
                }
                foreach (string shape in OwnShapes(weapon.Components[0]).Where(shape => weapon.TakesGem && Has($"{weapon.Type}Aura_{shape}.fbx") == false)) { yield return $"model {weapon.Type}Aura_{shape}"; }
                foreach (WeaponComponent component in weapon.Components) {
                    // A kind drawn on a layout of its own has models of its own to go with it.
                    foreach (MaterialKind kind in component.KindSheets.Keys) {
                        foreach (string shape in OwnShapes(component).Where(shape => Has($"{component.Key}_{shape}__{kind}.fbx") == false)) { yield return $"model {component.Key}_{shape}__{kind}"; }
                    }
                }
                foreach (string material in weapon.Components.SelectMany(component => Enumerable.Range(0, OwnShapes(component).Count())
                    .SelectMany(shape => component.OwnMaterials.Select(material => $"{SheetOf(component, shape, material.Kind)}_{material}"))).Distinct()) {
                    if (Has(material + ".mat") == false) { yield return $"material {material}"; }
                }
                if (Has(weapon.GripSheet + ".mat") == false) { yield return $"material {weapon.GripSheet}"; }
            }
        }

        private static IEnumerable<string> OwnShapes(WeaponComponent component) => component.Shapes.Where((_, shape) => component.IsOwn(shape));

        // Files made for one material or kind that no weapon will ever show as they were meant.
        private static IEnumerable<string> Stray() {
            foreach (string name in names.Where(name => name.Contains("__"))) {
                // Without the ending of a texture's shine, bump or glow map.
                string own = Regex.Replace(Path.GetFileNameWithoutExtension(name), "_[mne]$", ""), shape = own.Substring(0, own.IndexOf("__")), material = own.Substring(shape.Length + 2);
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

        internal static string NameOf(WeaponComponent component, int shape) => $"{component.Key}_{component.Shapes[shape]}";
        private static string NameOf(WeaponBuild build, int part) => NameOf(build.Component(part), build[part].Style);

        private static PartModel InMaterial(string name, WeaponBuild build, int part) {
            PartChoice choice = build[part];
            return Model($"{name}__{choice.Material}") ?? Model($"{name}__{build.Component(part).SlotsOf(choice.Style)[0].KindOf(choice.Material)}") ?? Model(name);
        }

        // What is not metal in a component that mixes materials is on the grip layout, painted in each of them, and so is any leather.
        private static string SheetOf(WeaponComponent component, int shape, MaterialKind kind) {
            WeaponDefinition weapon = WeaponCatalog.Of(component.Weapon);
            bool mixes = component.Mixes || component.SlotsOf(shape).Count > 1;
            return (mixes && kind != MaterialKind.Metal) || kind == MaterialKind.Leather || (weapon.GripKinds & kind) != 0 ? weapon.GripSheet : component.SheetIn(kind, shape) ?? weapon.MetalSheet;
        }

        internal static PartModel Get(WeaponBuild build, int part) {
            string name = NameOf(build, part);
            if (part == 0) { return InMaterial(name, build, part); }
            // A part may be made again to fit a leading part of one shape: a bow's tips and wraps for limbs with a curve of their
            // own, a buckler's rim for a face that is not round.
            WeaponComponent lead = build.Component(0);
            return InMaterial($"{name}_{lead.Shapes[build.Lead.Style]}", build, part) ?? InMaterial($"{name}_{lead.OutlineOf(build.Lead.Style)}", build, part) ?? InMaterial(name, build, part);
        }

        // The shell the glow of a gem is drawn on, round its blade or head.
        internal static PartModel Aura(WeaponBuild build) {
            PartModel lead = Get(build, 0);
            if (lead.Looks == null) { return InMaterial($"{build.Type}Aura_{build.Component(0).Shapes[build.Lead.Style]}", build, 0); }
            return lead.Glow ??= new PartModel(lead, build.Definition);
        }

        internal static PartModel GemMount => Model("GemMount");
        internal static PartModel GemStone => Model("GemStone");
        // What a gem's mount sits on where none of the parts has a place for it.
        internal static PartModel GemBand => Model("MaceGem_Band");
        // The gem mount is drawn on the swords' layout, whatever it sits on.
        internal static Material Mount(PartMaterial material) => OnSheet(Sword.Definition.MetalSheet, material);
        internal static Material Band(PartMaterial material) => OnSheet(Mace.Definition.MetalSheet, material);
        internal static Material Of(Gem gem) => Material($"Gem_{gem}");
        internal static Material Embersteel => Material("Ingot_Embersteel");
        internal static Texture2D EarthspiritOrb => bundle.LoadAsset<Texture2D>("Orb_Earthspirit.png");
        internal static Material Grip(WeaponDefinition weapon) => Material(weapon.GripSheet);

        // What lies across a shield's face of wood or scale, in the material of its rim. Null for a face with nothing across it.
        internal static PartModel Bands(WeaponBuild build) {
            return build.Component(0).SlotsOf(build.Lead.Style)[0].KindOf(build.Lead.Material) != MaterialKind.Metal ? Model($"{build.Type}Bands_{build.Component(0).OutlineOf(build.Lead.Style)}") : null;
        }

        internal static Material Plain(WeaponBuild build, PartMaterial material) => OnSheet(build.Definition.MetalSheet, material);
        // A metal of another mod's looks like the one it is like where that mod gave it no look.
        private static Material OnSheet(string sheet, PartMaterial metal) => Material($"{sheet}_{metal}") ?? Material($"{sheet}_{metal.Like.Beside(MaterialKind.Metal)}");

        // What is not metal has a second material: grips, unless they are wound with wire, hafts, the end of one in a head, and
        // the boards and leather of shields. A glove without plates has only that one.
        internal static Material[] Materials(WeaponBuild build, int part) {
            PartModel model = Get(build, part);
            WeaponDefinition weapon = build.Definition;
            IReadOnlyList<MaterialSlot> slots = build.Component(part).SlotsOf(build[part].Style);
            if (model.Looks != null) {
                int[] drawn = DrawnSlots(model, slots);
                return Enumerable.Range(0, model.Mesh.subMeshCount).Select(sub => {
                    int slot = sub < drawn.Length ? drawn[sub] : slots.Count + sub - drawn.Length;
                    API.Look own = model.Looks.ElementAtOrDefault(slot);
                    return slot < slots.Count ? Look(build, part, slot, own) : own == null ? Grip(weapon) : Wearing(own, Grip(weapon), false);
                }).ToArray();
            }
            List<Material> used = new List<Material>();
            if (slots.Count > 1) {
                int metal = -1, works = -1, leather = -1, other = -1, second = -1;
                for (int slot = 0; slot < slots.Count; slot++) {
                    if (slots[slot].Kinds == MaterialKind.Metal) { (metal, works) = (metal < 0 ? slot : metal, slot); }
                    else if (slots[slot].Kinds == MaterialKind.Leather) { leather = slot; }
                    // A stock of wood set with bone is painted as its wood: the bone on it is the same on every wood.
                    else if (other < 0) { other = slot; }
                    else { second = slot; }
                }
                if (model.HasMetal) { used.Add(Look(build, part, metal)); }
                // A winding with no wood of its own beside it is the model's grip.
                if (model.HasGrip) { used.Add(Look(build, part, other >= 0 ? other : leather)); }
                if (model.HasLeather) { used.Add(Look(build, part, leather >= 0 ? leather : second)); }
                if (model.HasSecond) { used.Add(Look(build, part, works)); }
                return used.ToArray();
            }
            if (model.HasMetal) { used.Add(Look(build, part, 0)); }
            if (model.HasGrip) {
                // A wrap of one leather, a haft of one wood, or a bow's charms of one bone, is the grip layout painted in it.
                bool painted = SheetOf(build.Component(part), build[part].Style, slots[0].KindOf(build[part].Material)) == weapon.GripSheet;
                used.Add(painted ? Look(build, part, 0) : ShieldPaints.On(Grip(weapon), weapon.GripSheet, build.Paint));
            }
            if (model.HasBare) { used.Add(Grip(weapon)); }
            return used.ToArray();
        }

        // The slots another mod's model has materials for, in order. Unity leaves out a material nothing uses, so one marked
        // no_metal has none for its metal.
        internal static int[] DrawnSlots(PartModel model, IReadOnlyList<MaterialSlot> slots) =>
            Enumerable.Range(0, slots.Count).Where(slot => model.HasMetal || slots[slot].Kinds != MaterialKind.Metal).ToArray();

        // What one of a part's materials looks like. own: what another mod's model came with for it.
        private static Material Look(WeaponBuild build, int part, int slot, API.Look own = null) {
            WeaponComponent component = build.Component(part);
            PartChoice choice = build[part];
            PartMaterial material = choice[slot];
            MaterialSlot into = component.SlotsOf(choice.Style)[slot];
            MaterialKind kind = into.KindOf(material);
            string name = NameOf(build, part), sheet = SheetOf(component, choice.Style, kind);
            Material plain = ShieldPaints.On((into.Name == MaterialSlot.Whole ? Material($"{name}__{material}") : null) ?? Material($"{sheet}_{material}")
                ?? Material($"{sheet}_{material.Like.Beside(kind)}") ?? OnSheet(build.Definition.MetalSheet, material), sheet, build.Paint);
            if (looks.Count == 0 && own == null) { return plain; }
            API.Look look = Find($"{name}__{material}") ?? Find(name) ?? own
                ?? Find($"{component.Key}__{material}") ?? Find(component.Key) ?? Find($"{build.Type}__{material}") ?? Find(build.Type.ToString()) ?? Find($"__{material}") ?? Find("");
            return look == null ? plain : Wearing(look, plain, kind == MaterialKind.Metal);
        }

        private static API.Look Find(string name) => looks.TryGetValue(name, out API.Look look) ? look : null;

        private static Material Wearing(API.Look look, Material plain, bool metal) {
            if (worn.TryGetValue((look, plain), out Material material)) { return material; }
            material = new Material(look.Material == null ? plain : look.Material);
            if (look.Material != null && look.KeepShader == false) { material.shader = shader; }
            if (look.Albedo != null) {
                material.SetTexture("_MainTex", look.Albedo);
                // The maps of what it is painted over are drawn for that.
                material.SetTexture("_BumpMap", null);
                material.SetTexture("_EmissionMap", null);
                material.SetColor("_EmissionColor", Color.black);
                material.SetTexture("_MetallicGlossMap", null);
                material.SetFloat("_UseGlossmap", 0f);
                material.SetFloat("_Glossiness", metal ? 0.6f : 0.2f);
                material.SetFloat("_Metallic", metal ? 1f : 0f);
            }
            if (look.Normal != null) { material.SetTexture("_BumpMap", look.Normal); }
            if (look.MetallicGloss != null) {
                material.SetTexture("_MetallicGlossMap", look.MetallicGloss);
                material.SetFloat("_UseGlossmap", 1f);
                material.SetFloat("_Glossiness", 1f);
            }
            if (look.Emission != null) {
                material.SetTexture("_EmissionMap", look.Emission);
                material.SetColor("_EmissionColor", look.EmissionColor);
            }
            if (look.Tint is Color tint) { material.color = tint; }
            if (look.Metallic is float metallic) { material.SetFloat("_Metallic", metallic); }
            return worn[(look, plain)] = material;
        }
    }
}
