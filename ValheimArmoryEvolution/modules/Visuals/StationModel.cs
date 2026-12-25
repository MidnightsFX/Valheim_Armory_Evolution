using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Puts the mod's own model in place of that of a crafting station or add-on cloned from the game's, which keeps its
    // sounds and its way of being built, worn down and destroyed. ArtSource/build_stations.py lists what is in a model file.
    internal sealed class StationModel {
        // The share of the screen's height below which the far model shows, and below which nothing does, as on the game's forge.
        private const float Far = 0.245f, Gone = 0.061f;

        internal readonly GameObject Prefab;
        // What is drawn of it up close while it is new.
        internal readonly GameObject Looks;
        private readonly string name;
        private readonly GameObject model;
        private readonly Dictionary<(char, bool), Material> materials = new Dictionary<(char, bool), Material>();

        internal StationModel(GameObject prefab, string name) {
            Prefab = prefab;
            this.name = name;
            model = ValheimArmoryEvolution.EmbeddedResourceBundle.LoadAsset<GameObject>(name + ".fbx");
            // Some of the game's add-ons are drawn larger than they were made.
            prefab.transform.localScale = Vector3.one;

            WearNTear wear = prefab.GetComponent<WearNTear>();
            IEnumerable<GameObject> old = new[] { wear.m_new, wear.m_worn, wear.m_broken }
                .Concat(wear.m_fragmentRoots ?? new GameObject[0])
                .Concat(new[] { wear.m_snow, wear.m_snowWorn, wear.m_snowBroken }.Where(snow => snow != null).Select(snow => snow.gameObject))
                .Concat(prefab.GetComponentsInChildren<Collider>(true).Where(collider => collider.isTrigger == false).Select(collider => collider.gameObject));
            foreach (GameObject one in old.Where(one => one != null && one != prefab).Distinct().ToList()) {
                if (one != null) { Object.DestroyImmediate(one); }
            }
            wear.m_snow = wear.m_snowWorn = wear.m_snowBroken = null;

            wear.m_new = Stage("New", "new", "low", worn: false);
            Looks = wear.m_new.transform.GetChild(0).gameObject;
            wear.m_worn = Stage("Worn", "new", "low", worn: true);
            wear.m_broken = Stage("Broken", "broken", null, worn: true);
            wear.m_worn.SetActive(false);
            wear.m_broken.SetActive(false);

            GameObject fragments = Child("Destruction");
            fragments.SetActive(false);
            foreach (Transform part in model.transform.Cast<Transform>().Where(part => part.name.StartsWith("fragment"))) { Draw(part, fragments.transform, worn: true); }
            wear.m_autoCreateFragments = true;
            wear.m_fragmentRoots = new[] { fragments };

            GameObject solid = Child("Collider");
            for (int box = 0; model.transform.Find($"box{box}_low") != null; box++) {
                Vector3 low = Mark($"box{box}_low"), high = Mark($"box{box}_high"), size = high - low;
                BoxCollider collider = solid.AddComponent<BoxCollider>();
                collider.center = (low + high) / 2f;
                collider.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            }
        }

        internal Vector3 Mark(string mark) => model.transform.InverseTransformPoint(model.transform.Find(mark).position);

        internal GameObject Child(string child) {
            GameObject made = new GameObject(child) { layer = Prefab.layer };
            made.transform.SetParent(Prefab.transform, false);
            return made;
        }

        private GameObject Stage(string stage, string near, string far, bool worn) {
            GameObject made = Child(stage);
            List<LOD> levels = new List<LOD> { new LOD(far == null ? Gone : Far, new[] { Draw(Part(near), made.transform, worn) }) };
            if (far != null) { levels.Add(new LOD(Gone, new[] { Draw(Part(far), made.transform, worn) })); }
            LODGroup group = made.AddComponent<LODGroup>();
            group.SetLODs(levels.ToArray());
            Bounds bounds = MeshOf(Part(near)).bounds;
            group.localReferencePoint = bounds.center;
            group.size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            return made;
        }

        // The last part of a mesh's name has a letter for each material it is drawn with.
        private Transform Part(string part) => model.transform.Cast<Transform>().First(child => child.name.StartsWith(part + "_"));

        private Renderer Draw(Transform part, Transform parent, bool worn) {
            GameObject made = Object.Instantiate(part.gameObject, parent, false);
            made.name = part.name;
            made.layer = parent.gameObject.layer;
            Mesh mesh = MeshOf(part);
            // Unity brings in one with a shape to move to as a plain mesh, which never moves.
            if (mesh.blendShapeCount > 0) {
                Object.DestroyImmediate(made.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(made.GetComponent<MeshFilter>());
                made.AddComponent<SkinnedMeshRenderer>().sharedMesh = mesh;
            }
            Renderer drawn = made.GetComponent<Renderer>();
            drawn.sharedMaterials = part.name.Substring(part.name.LastIndexOf('_') + 1).Select(look => Look(look, worn)).ToArray();
            return drawn;
        }

        private static Mesh MeshOf(Transform part) => part.GetComponent<MeshFilter>().sharedMesh;

        private Material Look(char look, bool worn) {
            switch (look) {
                case 'l': return GameMaterial("blackforge", "New/High", 1);
                case 'f': return GameMaterial("FrozenFuel", "attach/model");
            }
            worn &= look == 'b';
            if (materials.TryGetValue((look, worn), out Material material)) { return material; }
            if (look == 't') {
                // The game's own is a clear mirror, which can hardly be seen on something as small as a jar.
                material = new Material(GameMaterial("crystal_wall_1x1", "New/High")) { name = name + "_t", color = new Color(0.4f, 0.62f, 0.75f, 0.2f) };
                material.SetFloat("_Metallic", 0f);
                return materials[(look, worn)] = material;
            }
            if (look == 'k' || look == 'e') { return materials[(look, worn)] = Liquid(look == 'k'); }
            string texture = worn ? name + "_worn" : name;
            material = new Material(GameMaterial("forge", "New/High", look == 'g' ? 1 : 0)) { name = $"{texture}_{look}", color = Color.white, mainTexture = Texture(texture) };
            material.SetTexture("_BumpMap", Texture(name + "_n"));
            if (look == 'g') { material.SetTexture("_EmissionMap", Texture(name + "_e")); }
            else { material.SetTexture("_MetallicTex", Texture(name + "_m")); }
            return materials[(look, worn)] = material;
        }

        // The eitr that runs through the game's own Mistlands stations, deeper as there is so much more of it here, and guck, which
        // is that dyed and thicker.
        private Material Liquid(bool guck) {
            Material liquid = new Material(GameMaterial("piece_spinningwheel", "New/low", 1)) { name = name + (guck ? "_guck" : "_eitr") };
            liquid.color = guck ? new Color(0.20f, 0.32f, 0.03f) : new Color(0.02f, 0.17f, 0.16f);
            liquid.SetColor("_FoamColor", guck ? new Color(0.75f, 0.62f, 0.07f) : new Color(0.22f, 0.50f, 0.44f));
            liquid.SetColor("_EmissionColor", guck ? new Color(0.08f, 0.14f, 0.01f) : new Color(0.01f, 0.10f, 0.09f));
            if (guck) {
                liquid.SetTexture("_BumpMap", GameMaterial("piece_wisplure", "new/high", 1).GetTexture("_BumpMap"));
                liquid.SetFloat("_SpeedY", 0.35f);
                liquid.SetFloat("_FoamSpeed", 0.2f);
            }
            return liquid;
        }

        internal static Material GameMaterial(string prefab, string path, int index = 0) => PrefabManager.Instance.GetPrefab(prefab).transform.Find(path).GetComponent<MeshRenderer>().sharedMaterials[index];

        private static Texture2D Texture(string texture) => ValheimArmoryEvolution.EmbeddedResourceBundle.LoadAsset<Texture2D>(texture + ".png");
    }
}
