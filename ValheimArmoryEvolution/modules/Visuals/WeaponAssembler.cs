using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Parts;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Sits on the "attach" object of the weapon prefabs, which the game copies into hands, onto backs and onto stands, and
    // shows the parts of one build there.
    internal class WeaponAssembler : MonoBehaviour {
        // How a type's parts join, by the marks on them: where the leading part stands on the guard, which part carries the
        // gem, and between which points of the leading part the trail of a swing runs. Headed: what a blade has along all of
        // it, a head has round itself. Round: it is as deep as it is wide, where the others are flat. GemBand: the gem sits on
        // a band of its own at the end of that part. GemSize: against the gem of a sword. Worn: drawn in its place on the right
        // hand, so the left one's is its mirror image, and only its outer side has a gem. Neck: where behind the head what
        // surrounds it begins, if not at the hand.
        private sealed class Joints {
            internal string Lead, From, To;
            internal int GemPart;
            internal bool Headed, Round, GemBand, Worn;
            internal float GemSize = 1f;
            internal float? Neck;
        }

        private static readonly Dictionary<WeaponType, Joints> joints = new Dictionary<WeaponType, Joints> {
            { WeaponType.Sword, new Joints { Lead = "blade", From = null, To = "tip", GemPart = 1 } },
            { WeaponType.Axe, new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 0, Headed = true } },
            { WeaponType.Mace, new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 3, Headed = true, Round = true, GemBand = true, GemSize = 1.2f } },
            { WeaponType.Knife, new Joints { Lead = "blade", From = null, To = "tip", GemPart = 1, GemSize = 0.75f } },
            { WeaponType.Fist, new Joints { Lead = "head", From = "base", To = "tip", GemPart = 1, Headed = true, Round = true, GemSize = 0.85f, Worn = true, Neck = -0.15f } },
            { WeaponType.Spear, new Joints { Lead = "head", From = null, To = "tip", GemPart = 1, Headed = true, Neck = -0.22f } },
            { WeaponType.Atgeir, new Joints { Lead = "head", From = null, To = "tip", GemPart = 1, Headed = true, GemSize = 1.2f, Neck = -0.25f } },
            { WeaponType.Greatsword, new Joints { Lead = "blade", From = null, To = "tip", GemPart = 1, GemSize = 1.2f } },
            { WeaponType.Battleaxe, new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 0, Headed = true, GemSize = 1.2f, Neck = -0.2f } },
            { WeaponType.Sledge, new Joints { Lead = "head", From = "edge_low", To = "edge_high", GemPart = 1, Headed = true, Round = true, GemSize = 1.5f, Neck = -0.2f } },
        };

        // How the game's shields of each shape sit on the hand, measured in game: which way the face looks and the top points,
        // and where on the back of ours the hand holds it. Our tower is turned 15 degrees further out about its length than
        // the game's: its sides curve back, and the inner one cut into the upper arm at rest. A shield's parts are drawn with
        // the back of the face at Y = 0, the face to +Y and the top to +Z; its boss and emblem sit on the face's marks, and its
        // rim where it is drawn.
        private static readonly Dictionary<WeaponType, (Vector3 Out, Vector3 Up, Vector3 Hand)> straps = new Dictionary<WeaponType, (Vector3, Vector3, Vector3)> {
            { WeaponType.Buckler, (new Vector3(0.49f, -0.87f, -0.06f), new Vector3(-0.16f, -0.157f, 0.974f), new Vector3(0f, -0.095f, 0f)) },
            { WeaponType.RoundShield, (new Vector3(0.298f, -0.954f, -0.02f), new Vector3(-0.185f, -0.078f, 0.98f), new Vector3(0f, -0.095f, 0f)) },
            { WeaponType.KiteShield, (new Vector3(0.37f, -0.929f, 0f), new Vector3(0f, 0f, 1f), new Vector3(-0.07f, -0.095f, 0.34f)) },
            { WeaponType.TowerShield, (new Vector3(0.47f, -0.882f, -0.012f), new Vector3(-0.161f, -0.099f, 0.982f), new Vector3(-0.098f, -0.08f, 0.081f)) },
        };

        // How the game's bows sit in the left hand, measured in game: their upper limb and which way they shoot. A bow's parts
        // are drawn in place round its grip, Z up the bow and Y towards what it shoots at.
        internal static readonly Quaternion BowFrame = Quaternion.LookRotation(new Vector3(-0.216f, -0.173f, 0.961f), new Vector3(0.971f, 0.061f, 0.229f));
        private static readonly Vector3 bowGrip = new Vector3(0.02f, 0f, 0f);

        // Along the hand, as the shells of fist weapons are drawn.
        private static readonly Quaternion forward = Quaternion.LookRotation(Vector3.right, Vector3.up);

        // Where a haft comes out of the hand that holds it.
        private const float HandTop = 0.08f;

        // In the order of PartKind.
        [SerializeField] private MeshFilter[] parts;
        [SerializeField] private MeshFilter band;
        [SerializeField] private MeshFilter[] mounts;
        [SerializeField] private MeshFilter[] stones;
        [SerializeField] private Transform trailBase;
        [SerializeField] private Transform trailTip;
        [SerializeField] private BoxCollider box;
        [SerializeField] private ParticleSystem upgradeGlow;

        private GameObject aura;

        internal ulong Shown { get; private set; }
        internal WeaponType Type { get; private set; }
        internal float Tip => trailTip.localPosition.z;
        internal Renderer Part(int part) => parts[part].GetComponent<MeshRenderer>();
        // A part with the gem mounts on it.
        internal MeshRenderer[] Meshes(int part) => parts[part].GetComponentsInChildren<MeshRenderer>();
        internal static int GemPart(WeaponType type) => Shoots(type) ? BowGem : joints[type].GemPart;
        // A bow's grip, or a crossbow's stock.
        private const int BowGem = 1;
        private static bool Shoots(WeaponType type) => PartCatalog.IsBow(type) || PartCatalog.IsCrossbow(type);
        // Turns a shield's drawing, face to +Z and top to +Y, into its place on the hand.
        internal static Quaternion Facing(WeaponType type) => Quaternion.LookRotation(straps[type].Out, straps[type].Up);

        internal static void AddTo(Transform attach, WeaponBuild build) {
            WeaponAssembler assembler = attach.gameObject.AddComponent<WeaponAssembler>();
            if (Shoots(build.Type)) {
                AddBow(assembler, attach, build);
                return;
            }
            assembler.parts = WeaponBuild.Parts.Select(part => Socket(attach, build.Kind(part).ToString().ToLowerInvariant())).ToArray();
            // A shield's own collider is on the item, not on what it holds, and it takes no gem, swings no trail and has no upgrade glow.
            if (PartCatalog.IsShield(build.Type)) {
                assembler.Show(build);
                return;
            }
            Transform bearer = assembler.parts[joints[build.Type].GemPart].transform;
            assembler.band = Socket(bearer, "gem_band");
            assembler.mounts = new[] { Socket(bearer, "mount"), Socket(bearer, "mount_back") };
            assembler.stones = new[] { Socket(assembler.mounts[0].transform, "gem"), Socket(assembler.mounts[1].transform, "gem") };
            Transform trail = attach.Find("equiped/trail");
            if (trail == null) {
                // The game only stabs with spears, which leaves no trail.
                GameObject equipped = Instantiate(PrefabManager.Instance.GetPrefab("SwordIron").transform.Find("attach/equiped").gameObject, attach);
                equipped.name = "equiped";
                trail = equipped.transform.Find("trail");
            }
            // The game's atgeirs hold theirs out along the shaft. Ours is measured from the hand.
            trail.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            assembler.trailBase = trail.Find("base");
            assembler.trailTip = trail.Find("tip");
            assembler.box = attach.GetComponentInChildren<BoxCollider>(true);
            if (assembler.box == null) {
                // Some of the game's weapons keep their collider on a mesh, which went with it.
                foreach (Collider other in attach.GetComponentsInChildren<Collider>(true)) { DestroyImmediate(other); }
                GameObject holder = new GameObject("collider", typeof(BoxCollider)) { layer = attach.gameObject.layer };
                holder.transform.SetParent(attach, false);
                assembler.box = holder.GetComponent<BoxCollider>();
            }
            // What the game shows on a weapon improved past its usual limit.
            assembler.upgradeGlow = attach.Find("UpgraderGlow/Particle System").GetComponent<ParticleSystem>();
            assembler.Show(build);
        }

        // A bow's or a crossbow's parts sit on a frame of their own. It has no trail, and its collider and upgrade glow cover
        // all of it. A crossbow's is the game's crossbows' attach: X across, Y up and Z forward from the hand on the stock.
        private static void AddBow(WeaponAssembler assembler, Transform attach, WeaponBuild build) {
            bool crossbow = PartCatalog.IsCrossbow(build.Type);
            Transform frame = new GameObject(crossbow ? "crossbow" : "bow") { layer = attach.gameObject.layer }.transform;
            frame.SetParent(attach, false);
            if (crossbow == false) { frame.SetLocalPositionAndRotation(bowGrip, BowFrame); }
            assembler.parts = WeaponBuild.Parts.Select(part => Socket(frame, build.Kind(part).ToString().ToLowerInvariant())).ToArray();
            Transform bearer = assembler.parts[BowGem].transform;
            assembler.band = Socket(bearer, "gem_band");
            assembler.mounts = new[] { Socket(bearer, "mount"), Socket(bearer, "mount_back") };
            assembler.stones = new[] { Socket(assembler.mounts[0].transform, "gem"), Socket(assembler.mounts[1].transform, "gem") };
            foreach (Collider other in attach.GetComponentsInChildren<Collider>(true)) { DestroyImmediate(other); }
            GameObject holder = new GameObject("collider", typeof(BoxCollider)) { layer = attach.gameObject.layer };
            holder.transform.SetParent(frame, false);
            assembler.box = holder.GetComponent<BoxCollider>();
            assembler.upgradeGlow = attach.Find("UpgraderGlow/Particle System").GetComponent<ParticleSystem>();
            if (crossbow) { attach.gameObject.AddComponent<CrossbowLoad>().Set(assembler.parts); }
            else { attach.gameObject.AddComponent<BowDraw>().Set(assembler.parts); }
            assembler.Show(build);
        }

        private static MeshFilter Socket(Transform parent, string name) {
            GameObject socket = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            socket.layer = parent.gameObject.layer;
            socket.transform.SetParent(parent, false);
            return socket.GetComponent<MeshFilter>();
        }

        // A weapon on the ground shows its own item's build. In hands, on backs and on stands the owner calls Show.
        private void Start() {
            if (GetComponentInParent<ItemDrop>() is ItemDrop drop && drop != null && WeaponItems.TryGetBuild(drop.m_itemData, out WeaponBuild build)) {
                Show(build);
            }
        }

        // Only a weapon someone carries clears mist: one on a wall would otherwise be a wisp torch that needs no fuel.
        // A bare one is shown without what its gem puts round it.
        internal void Show(WeaponBuild build, bool carried = false, bool bare = false, bool leftHand = false) {
            if (build.Code == Shown) { return; }
            Shown = build.Code;
            Type = build.Type;

            PartModel[] models = WeaponBuild.Parts.Select(part => PartModels.Get(build, part)).ToArray();
            foreach (int part in WeaponBuild.Parts) {
                parts[part].sharedMesh = models[part].Mesh;
                parts[part].GetComponent<MeshRenderer>().sharedMaterials = PartModels.Materials(build, part);
            }
            if (PartCatalog.IsShield(Type)) {
                Strap(models);
                return;
            }
            if (Shoots(Type)) {
                ShowBow(build, models, carried, bare);
                return;
            }
            Transform lead = parts[0].transform, guard = parts[1].transform, end = parts[3].transform;
            guard.localPosition = models[2].Mark("top");
            end.localPosition = models[2].Mark("bottom");
            Joints joint = joints[build.Type];
            lead.localPosition = guard.localPosition + models[1].Mark(joint.Lead);

            Vector3 gemAt = (joint.GemBand ? PartModels.GemBand : models[joint.GemPart]).Mark("gem");
            Metal bearing = build[joint.GemPart].Metal;
            Fit(band, PartModels.GemBand, joint.GemBand && build.Gem != Gem.None ? PartModels.Band(bearing) : null);
            mounts[1].gameObject.SetActive(joint.Worn == false);
            for (int side = 0; side < 2; side++) {
                mounts[side].transform.localPosition = side == 0 ? gemAt : new Vector3(gemAt.x, -gemAt.y, gemAt.z);
                mounts[side].transform.localScale = Vector3.one * joint.GemSize;
                mounts[side].transform.localRotation = side == 0 ? Quaternion.identity : Quaternion.Euler(0f, 0f, 180f);
                Fit(mounts[side], PartModels.GemMount, build.Gem == Gem.None ? null : PartModels.Mount(bearing));
                Fit(stones[side], PartModels.GemStone, build.Gem == Gem.None ? null : PartModels.Of(build.Gem));
            }

            Vector3 hand = new Vector3(1f, joint.Worn && leftHand ? -1f : 1f, 1f);
            foreach (MeshFilter part in parts) { part.transform.localScale = hand; }

            trailBase.localPosition = lead.localPosition + (joint.From == null ? Vector3.zero : Vector3.Scale(models[0].Mark(joint.From), hand));
            trailTip.localPosition = lead.localPosition + Vector3.Scale(models[0].Mark(joint.To), hand);
            Bounds leading = models[0].Mesh.bounds;
            if (joint.Round == false) { leading.size = new Vector3(leading.size.x, 0f, leading.size.z); }
            if (aura != null) { Destroy(aura); }
            if (bare == false && build.Gem == Gem.Wisp) {
                aura = WispGlow.AddTo(parts[joint.GemPart].transform, joint.Worn ? gemAt : new Vector3(gemAt.x, 0f, gemAt.z), clearsMist: carried);
            } else if (bare == false) {
                Mesh shell = PartModels.Aura(build).Mesh;
                float from = joint.Neck ?? (joint.Headed ? HandTop - lead.localPosition.z : 0f);
                aura = joint.Worn
                    ? GemAura.AddTo(lead, build.Gem, shell, from, shell.bounds.max.z, shell.bounds)
                    : GemAura.AddTo(lead, build.Gem, shell, from, leading.max.z, joint.Headed ? leading : null);
                if (aura != null && joint.Worn) { aura.transform.SetLocalPositionAndRotation(models[0].Mark("base"), forward); }
            }

            leading.center += lead.localPosition;
            if (joint.Worn) {
                Bounds whole = leading;
                foreach (PartModel model in models) { whole.Encapsulate(model.Mesh.bounds); }
                box.transform.localPosition = whole.center;
                box.size = whole.size;
            } else {
                float bottom = end.localPosition.z;
                box.transform.localPosition = new Vector3(leading.center.x, 0f, (leading.max.z + bottom) / 2f);
                box.size = new Vector3(joint.Headed ? leading.size.x : 0.2f, Mathf.Max(0.03f, leading.size.y), leading.max.z - bottom);
            }
            box.transform.localScale = Vector3.one;

            // The game lets it out of the weapon's mesh, which here is in parts.
            Transform glow = upgradeGlow.transform;
            ParticleSystem.ShapeModule shape = upgradeGlow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            Bounds glowing = joint.Headed ? leading : new Bounds(box.transform.localPosition, new Vector3(0.1f, 0f, box.size.z));
            glow.SetPositionAndRotation(transform.TransformPoint(Vector3.Scale(glowing.center, hand)), transform.rotation);
            shape.scale = new Vector3(glowing.size.x / glow.localScale.x, Mathf.Max(0.02f, glowing.size.y) / glow.localScale.y, glowing.size.z / glow.localScale.z);
        }

        // A crossbow's gem is sized to its stock, as GEM_SIZE in ArtSource/crossbow_parts.py has it; a bow's fits its grip.
        private static readonly Dictionary<WeaponType, float> gemSizes = new Dictionary<WeaponType, float> {
            { WeaponType.LightCrossbow, 0.8f }, { WeaponType.Crossbow, 1.4f }, { WeaponType.HeavyCrossbow, 1.9f },
        };

        private void ShowBow(WeaponBuild build, PartModel[] models, bool carried, bool bare) {
            Vector3 gemAt = models[BowGem].Mark("gem");
            Metal bearing = build[BowGem].Metal;
            Fit(band, PartModels.GemBand, null);
            for (int side = 0; side < 2; side++) {
                // Set into either side of the grip, where it shows, as a weapon's are set into its flats.
                mounts[side].transform.SetLocalPositionAndRotation(side == 0 ? gemAt : new Vector3(-gemAt.x, gemAt.y, gemAt.z), Quaternion.Euler(0f, 0f, side == 0 ? -90f : 90f));
                mounts[side].transform.localScale = Vector3.one * (gemSizes.TryGetValue(Type, out float size) ? size : 0.8f);
                Fit(mounts[side], PartModels.GemMount, build.Gem == Gem.None ? null : PartModels.Mount(bearing));
                Fit(stones[side], PartModels.GemStone, build.Gem == Gem.None ? null : PartModels.Of(build.Gem));
            }
            Bounds whole = models[0].Mesh.bounds;
            foreach (PartModel model in models) { whole.Encapsulate(model.Mesh.bounds); }
            box.transform.localPosition = whole.center;
            box.size = whole.size;
            Transform glow = upgradeGlow.transform;
            ParticleSystem.ShapeModule shape = upgradeGlow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            glow.SetPositionAndRotation(box.transform.position, box.transform.rotation);
            shape.scale = new Vector3(whole.size.x / glow.localScale.x, whole.size.y / glow.localScale.y, whole.size.z / glow.localScale.z);
            if (aura != null) { Destroy(aura); }
            MeshFilter[] shells = null;
            if (bare == false && build.Gem == Gem.Wisp) {
                aura = WispGlow.AddTo(parts[BowGem].transform, new Vector3(0f, gemAt.y, gemAt.z), clearsMist: carried);
            } else if (bare == false && build.Gem >= Gem.Bloodstone && PartCatalog.IsBow(Type)) {
                PartModel shell = PartModels.Aura(build);
                aura = GemAura.AddToBow(parts[0].transform.parent, build.Gem, shell.Mesh, shell.Mark("root").magnitude, models[2].Mark("nock_top"), out shells);
            } else if (bare == false && build.Gem >= Gem.Bloodstone) {
                aura = GemAura.AddToCrossbow(parts[0].transform.parent, build.Gem, PartModels.Aura(build), out shells);
            }
            if (PartCatalog.IsCrossbow(Type)) { GetComponent<CrossbowLoad>().Show(Type, models[0], models[1], models[3], PartModels.Grip(Type), shells); }
            else { GetComponent<BowDraw>().Show(Type, models[2], PartModels.Grip(Type), shells); }
        }

        private void Strap(PartModel[] models) {
            (Vector3 face, Vector3 top, Vector3 hand) = straps[Type];
            Quaternion turn = Quaternion.LookRotation(top, face);
            Vector3 origin = -(turn * hand);
            foreach (int part in WeaponBuild.Parts) {
                Vector3 at = part == 1 ? models[0].Mark("boss") : part == 3 ? models[0].Mark("emblem") : Vector3.zero;
                parts[part].transform.SetLocalPositionAndRotation(origin + turn * at, turn);
                parts[part].transform.localScale = Vector3.one;
            }
        }

        // Hidden by its renderer, not by switching the object off: the character's LOD group only picks up active objects.
        private static void Fit(MeshFilter socket, PartModel model, Material material) {
            socket.sharedMesh = model.Mesh;
            MeshRenderer renderer = socket.GetComponent<MeshRenderer>();
            renderer.enabled = material != null;
            if (material != null) { renderer.sharedMaterial = material; }
        }
    }
}
