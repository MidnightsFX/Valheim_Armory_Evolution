using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Parts;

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

    // The meshes and materials in the mod's asset bundle. ArtSource/build_parts.py documents how the parts join.
    internal static class PartModels {
        private static readonly Dictionary<PartKind, PartModel[]> parts = new Dictionary<PartKind, PartModel[]>();
        // Bow tips and wraps made again to sit on limbs with a curve of their own: by kind, style and that limb's style.
        private static readonly Dictionary<(PartKind, int, string), PartModel> fitted = new Dictionary<(PartKind, int, string), PartModel>();
        // A weapon type's parts share a layout of their own, so each has its set of metals and what it is held by.
        private static readonly Dictionary<WeaponType, (string Metal, string Grip)> paints = new Dictionary<WeaponType, (string, string)> {
            { WeaponType.Sword, ("Metal", "Grip") }, { WeaponType.Axe, ("AxeMetal", "Haft") }, { WeaponType.Mace, ("MaceMetal", "MaceHaft") },
            { WeaponType.Knife, ("KnifeMetal", "KnifeGrip") }, { WeaponType.Fist, ("FistMetal", "FistGrip") }, { WeaponType.Spear, ("SpearMetal", "SpearShaft") },
            { WeaponType.Atgeir, ("AtgeirMetal", "AtgeirShaft") }, { WeaponType.Greatsword, ("GreatswordMetal", "GreatswordGrip") },
            { WeaponType.Battleaxe, ("BattleaxeMetal", "BattleaxeHaft") }, { WeaponType.Sledge, ("SledgeMetal", "SledgeHaft") },
            { WeaponType.Buckler, ("BucklerMetal", "BucklerWood") }, { WeaponType.RoundShield, ("RoundShieldMetal", "RoundShieldWood") },
            { WeaponType.KiteShield, ("KiteShieldMetal", "KiteShieldWood") }, { WeaponType.TowerShield, ("TowerShieldMetal", "TowerShieldWood") },
            { WeaponType.Shortbow, ("ShortbowMetal", "BowGrip") }, { WeaponType.Longbow, ("LongbowMetal", "BowGrip") }, { WeaponType.Greatbow, ("GreatbowMetal", "BowGrip") },
            { WeaponType.LightCrossbow, ("LightCrossbowMetal", "CrossbowGrip") }, { WeaponType.Crossbow, ("CrossbowMetal", "CrossbowGrip") },
            { WeaponType.HeavyCrossbow, ("HeavyCrossbowMetal", "CrossbowGrip") },
        };
        // Parts big enough to have a layout of their own.
        private static readonly Dictionary<PartKind, string> ownPaints = new Dictionary<PartKind, string> {
            { PartKind.SledgeHead, "SledgeHeadMetal" }, { PartKind.CrossbowProd, "CrossbowProdMetal" }, { PartKind.HeavyCrossbowProd, "HeavyCrossbowProdMetal" },
            { PartKind.HeavyCrossbowStock, "HeavyCrossbowStockMetal" },
        };
        private static readonly Dictionary<(string, Metal), Material> metals = new Dictionary<(string, Metal), Material>();
        private static readonly Dictionary<WeaponType, Material> grips = new Dictionary<WeaponType, Material>();
        private static readonly Dictionary<Gem, Material> gems = new Dictionary<Gem, Material>();
        private static readonly Dictionary<WeaponType, PartModel[]> auras = new Dictionary<WeaponType, PartModel[]>();

        // The bar of embersteel, the one metal the game does not have.
        internal static Material Embersteel { get; private set; }
        internal static PartModel GemMount { get; private set; }
        internal static PartModel GemStone { get; private set; }
        // What a gem's mount sits on where none of the parts has a place for it.
        internal static PartModel GemBand { get; private set; }

        internal static PartModel Get(WeaponBuild build, int part) {
            PartKind kind = build.Kind(part);
            int style = build[part].Style;
            if (part >= 2 && PartCatalog.IsBow(build.Type) && fitted.TryGetValue((kind, style, PartCatalog.Styles(build.Kind(0))[build[0].Style]), out PartModel model)) {
                return model;
            }
            return parts[kind][style];
        }

        // The shell the glow of a gem is drawn on, round its blade or head.
        internal static PartModel Aura(WeaponBuild build) => auras[build.Type][build.Lead.Style];

        internal static bool Load() {
            AssetBundle bundle = ValheimArmoryEvolution.EmbeddedResourceBundle;
            if (bundle == null) {
                Logger.LogError("This build has no asset bundle, so there are no weapons. Build it in VAEUnity, then rebuild the mod.");
                return false;
            }
            // The bundle's materials carry a stand-in for the shader of the game's own weapons.
            Shader shader = PrefabManager.Instance.GetPrefab("SwordIron").transform.Find("attach").GetComponentInChildren<MeshRenderer>(true).sharedMaterial.shader;
            Material LoadMaterial(string name) {
                Material material = bundle.LoadAsset<Material>(name);
                if (material != null) { material.shader = shader; }
                return material;
            }

            foreach (PartKind kind in PartCatalog.Kinds) {
                IReadOnlyList<string> styles = PartCatalog.Styles(kind);
                parts[kind] = new PartModel[styles.Count];
                for (int i = 0; i < styles.Count; i++) { parts[kind][i] = new PartModel(bundle.LoadAsset<GameObject>($"{kind}_{styles[i]}")); }
            }
            foreach (WeaponType type in PartCatalog.Bows) {
                IReadOnlyList<string> limbs = PartCatalog.Styles(WeaponBuild.Kind(type, 0));
                for (int part = 2; part < 4; part++) {
                    PartKind kind = WeaponBuild.Kind(type, part);
                    IReadOnlyList<string> styles = PartCatalog.Styles(kind);
                    for (int i = 0; i < styles.Count; i++) {
                        foreach (string limb in limbs) {
                            GameObject model = bundle.LoadAsset<GameObject>($"{kind}_{styles[i]}_{limb}");
                            if (model != null) { fitted[(kind, i, limb)] = new PartModel(model); }
                        }
                    }
                }
            }
            foreach (WeaponType type in PartCatalog.Weapons) {
                auras[type] = PartCatalog.Styles(WeaponBuild.Kind(type, 0)).Select(style => new PartModel(bundle.LoadAsset<GameObject>($"Aura_{style}"))).ToArray();
            }
            foreach (WeaponType type in PartCatalog.Bows.Concat(PartCatalog.Crossbows)) {
                auras[type] = PartCatalog.Styles(WeaponBuild.Kind(type, 0)).Select(style => new PartModel(bundle.LoadAsset<GameObject>($"{type}Aura_{style}"))).ToArray();
            }
            foreach (WeaponType type in PartCatalog.Types) { grips[type] = LoadMaterial(paints[type].Grip); }
            foreach (string paint in paints.Values.Select(paint => paint.Metal).Concat(ownPaints.Values)) {
                foreach (Metal metal in PartCatalog.Metals) { metals[(paint, metal)] = LoadMaterial($"{paint}_{metal}"); }
            }
            foreach (Gem gem in PartCatalog.Gems) {
                if (gem != Gem.None) { gems[gem] = LoadMaterial($"Gem_{gem}"); }
            }
            Embersteel = LoadMaterial("Ingot_Embersteel");
            GemMount = new PartModel(bundle.LoadAsset<GameObject>("GemMount"));
            GemStone = new PartModel(bundle.LoadAsset<GameObject>("GemStone"));
            GemBand = new PartModel(bundle.LoadAsset<GameObject>("MaceGem_Band"));
            ShieldPaints.Load(bundle);
            return true;
        }

        // The gem mount is drawn on the swords' layout, whatever it sits on.
        internal static Material Mount(Metal metal) => metals[("Metal", metal)];
        internal static Material Band(Metal metal) => metals[("MaceMetal", metal)];
        internal static Material Of(Gem gem) => gems[gem];
        internal static Material Grip(WeaponType type) => grips[type];

        // What is not metal has a second material: grips, unless they are wound with wire, hafts, the end of one in a head, and
        // the boards and leather of shields. The wraps of fist weapons have only that one.
        internal static Material[] Materials(WeaponBuild build, int part) {
            PartModel model = Get(build, part);
            string paint = ownPaints.TryGetValue(build.Kind(part), out string own) ? own : paints[build.Type].Metal;
            Material metal = ShieldPaints.On(metals[(paint, build[part].Metal)], paint, build.Paint), grip = ShieldPaints.On(grips[build.Type], paints[build.Type].Grip, build.Paint);
            List<Material> used = new List<Material>();
            if (model.HasMetal) { used.Add(metal); }
            if (model.HasMetal == false || model.Mesh.subMeshCount > 1) { used.Add(grip); }
            if (model.HasBare) { used.Add(grips[build.Type]); }
            return used.ToArray();
        }
    }
}
