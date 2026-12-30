using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Sits on the "attach" object of the weapon prefabs, which the game copies into hands, onto backs and onto stands, and
    // shows the parts of one build there.
    internal abstract class WeaponAssembler : MonoBehaviour {
        // In the order of the weapon's components.
        [SerializeField] protected MeshFilter[] parts;

        // The other one of two made as one item, where both are shown in one place.
        private WeaponAssembler second;

        internal WeaponBuild? Shown { get; private set; }
        // Null until it shows something.
        internal WeaponDefinition Definition { get; private set; }
        internal Renderer Part(int part) => parts[part].GetComponent<MeshRenderer>();
        // A part with the gem mounts on it.
        internal MeshRenderer[] Meshes(int part) => parts[part].GetComponentsInChildren<MeshRenderer>();

        internal static void AddTo(Transform attach, WeaponBuild build) {
            WeaponAssembler assembler = build.Definition.AddAssembler(attach.gameObject);
            assembler.Build(build.Definition);
            assembler.Show(build);
        }

        // Adds the objects that Join fits out, once for the prefab. They are copied along with it.
        protected abstract void Build(WeaponDefinition weapon);

        // After the meshes and materials of the parts are set: puts them together, with everything that goes with them.
        protected abstract void Join(WeaponBuild build, PartModel[] models, bool carried, bool bare, bool leftHand);

        // A weapon on the ground shows its own item's build. In hands, on backs and on stands the owner calls Show.
        private void Start() {
            if (GetComponentInParent<ItemDrop>() is ItemDrop drop && drop != null && WeaponItems.TryGetBuild(drop.m_itemData, out WeaponBuild build)) {
                Show(build);
            }
        }

        // Only a weapon someone carries clears mist: one on a wall would otherwise be a wisp torch that needs no fuel.
        // A bare one is shown without what its gem puts round it.
        internal void Show(WeaponBuild build, bool carried = false, bool bare = false, bool leftHand = false) {
            if (build == Shown) { return; }
            Shown = build;
            Definition = build.Definition;

            PartModel[] models = build.Parts.Select(part => PartModels.Get(build, part)).ToArray();
            foreach (int part in build.Parts) {
                parts[part].sharedMesh = models[part].Mesh;
                parts[part].GetComponent<MeshRenderer>().sharedMaterials = PartModels.Materials(build, part);
            }
            Join(build, models, carried, bare, leftHand);
            if (build.Dual) { ShowSecond(build, models, bare); } else if (second != null) { second.gameObject.SetActive(false); }
        }

        // In hands and on backs each of two made as one item has a place of its own, and is shown as a single one there.
        private void ShowSecond(WeaponBuild build, PartModel[] models, bool bare) {
            if (second == null) {
                // From the prefab: a copy of this one would come with the glow of its gem.
                second = Instantiate(WeaponItems.Prefab(build).transform.Find("attach"), transform).GetComponent<WeaponAssembler>();
                // Or it would show the build of the item it lies on the ground with, and so a second of its own.
                second.enabled = false;
                foreach (Transform piece in second.GetComponentsInChildren<Transform>(true)) { piece.gameObject.layer = parts[0].gameObject.layer; }
            }
            second.gameObject.SetActive(true);
            second.transform.localScale = Vector3.one;
            PlaceSecond(second.transform, build, models);
            second.Show(build.Paired(false), bare: bare, leftHand: true);
        }

        protected virtual void PlaceSecond(Transform other, WeaponBuild build, PartModel[] models) { }

        protected void AddParts(WeaponDefinition weapon, Transform frame) {
            parts = weapon.Components.Select(component => Socket(frame, component.Key.ToLowerInvariant())).ToArray();
        }

        protected static MeshFilter Socket(Transform parent, string name) {
            GameObject socket = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            socket.layer = parent.gameObject.layer;
            socket.transform.SetParent(parent, false);
            return socket.GetComponent<MeshFilter>();
        }

        // Hidden by its renderer, not by switching the object off: the character's LOD group only picks up active objects.
        protected static void Fit(MeshFilter socket, PartModel model, Material material) {
            socket.sharedMesh = model?.Mesh;
            MeshRenderer renderer = socket.GetComponent<MeshRenderer>();
            renderer.enabled = material != null;
            if (material != null) { renderer.sharedMaterial = material; }
        }

        protected static Bounds BoundsOf(PartModel[] models) {
            Bounds whole = models[0].Mesh.bounds;
            foreach (PartModel model in models) { whole.Encapsulate(model.Mesh.bounds); }
            return whole;
        }
    }

    // A weapon with a gem on either side of one of its parts, what that puts round it, a collider and the game's glow of a
    // weapon improved past its usual limit.
    internal abstract class GemmedAssembler : WeaponAssembler {
        [SerializeField] private MeshFilter[] mounts;
        [SerializeField] private MeshFilter[] stones;
        [SerializeField] protected BoxCollider box;
        [SerializeField] private ParticleSystem upgradeGlow;

        protected GameObject aura;

        protected void AddGems(Transform bearer) {
            mounts = new[] { Socket(bearer, "mount"), Socket(bearer, "mount_back") };
            stones = mounts.Select(mount => Socket(mount.transform, "gem")).ToArray();
        }

        protected void AddBox(Transform frame) {
            foreach (Collider other in GetComponentsInChildren<Collider>(true)) { DestroyImmediate(other); }
            GameObject holder = new GameObject("collider", typeof(BoxCollider)) { layer = gameObject.layer };
            holder.transform.SetParent(frame, false);
            box = holder.GetComponent<BoxCollider>();
        }

        protected void FindUpgradeGlow() => upgradeGlow = transform.Find("UpgraderGlow/Particle System").GetComponent<ParticleSystem>();

        protected void PlaceGem(int side, Vector3 at, Quaternion turn, float size, WeaponBuild build) {
            Transform mount = mounts[side].transform;
            int bearer = build.Definition.GemPartOf(build);
            mount.SetParent(parts[bearer].transform, false);
            mount.SetLocalPositionAndRotation(at, turn);
            mount.localScale = Vector3.one * size;
            bool set = build.Gem != Gem.None;
            Fit(mounts[side], PartModels.GemMount, set ? PartModels.Mount(MountMetal(build[bearer])) : null);
            Fit(stones[side], PartModels.GemStone, set ? PartModels.Of(build.Gem) : null);
        }

        // A gem is set in metal: that of the part's fittings where the part itself is of leather, wood or scale.
        private static PartMaterial MountMetal(PartChoice bearer) {
            foreach (PartMaterial material in bearer.Materials) {
                if (material.Kind == MaterialKind.Metal) { return material; }
            }
            return bearer.Material.Beside(MaterialKind.Metal);
        }

        protected void HideBackGem(bool hidden) => mounts[1].gameObject.SetActive(hidden == false);

        // The game lets it out of the weapon's mesh, which here is in parts.
        protected void ShapeUpgradeGlow(Vector3 at, Quaternion rotation, Vector3 size) {
            Transform glow = upgradeGlow.transform;
            ParticleSystem.ShapeModule shape = upgradeGlow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            glow.SetPositionAndRotation(at, rotation);
            shape.scale = new Vector3(size.x / glow.localScale.x, size.y / glow.localScale.y, size.z / glow.localScale.z);
        }
    }
}
