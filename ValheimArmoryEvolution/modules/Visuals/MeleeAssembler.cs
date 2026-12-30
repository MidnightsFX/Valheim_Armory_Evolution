using Jotunn.Managers;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    internal class MeleeAssembler : GemmedAssembler {
        // Along the hand, as the shells of fist weapons are drawn.
        internal static readonly Quaternion Forward = Quaternion.LookRotation(Vector3.right, Vector3.up);
        // Where a haft comes out of the hand that holds it.
        private const float HandTop = 0.08f;

        // Two made as one item cross like an X with their edges outwards: how far each leans, where along the weapon they
        // cross, and how far apart they are there. Fist weapons are side by side.
        private const float Lean = 28f, CrossAt = 0.42f, Apart = 0.045f, Beside = 0.02f;
        // Stands the middle of such a cross upright.
        internal static readonly Quaternion Upright = Quaternion.AngleAxis(Lean, Vector3.up);

        [SerializeField] private MeshFilter band;
        [SerializeField] private Transform trailBase;
        [SerializeField] private Transform trailTip;

        internal float Tip => trailTip.localPosition.z;

        protected override void Build(WeaponDefinition weapon) {
            AddParts(weapon, transform);
            Transform bearer = parts[weapon.GemPart].transform;
            band = Socket(bearer, "gem_band");
            AddGems(bearer);
            Transform trail = transform.Find("equiped/trail");
            if (trail == null) {
                // The game only stabs with spears, which leaves no trail.
                GameObject equipped = Instantiate(PrefabManager.Instance.GetPrefab("SwordIron").transform.Find("attach/equiped").gameObject, transform);
                equipped.name = "equiped";
                trail = equipped.transform.Find("trail");
            }
            // The game's atgeirs hold theirs out along the shaft. Ours is measured from the hand.
            trail.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            trailBase = trail.Find("base");
            trailTip = trail.Find("tip");
            box = GetComponentInChildren<BoxCollider>(true);
            // Some of the game's weapons keep their collider on a mesh, which went with it.
            if (box == null) { AddBox(transform); }
            FindUpgradeGlow();
        }

        protected override void Join(WeaponBuild build, PartModel[] models, bool carried, bool bare, bool leftHand) {
            Joints joints = ((MeleeWeapon)build.Definition).Joints;
            Transform lead = parts[0].transform, guard = parts[1].transform, end = parts[3].transform;
            guard.localPosition = models[2].Mark("top");
            end.localPosition = models[2].Mark("bottom");
            lead.localPosition = guard.localPosition + models[1].Mark(joints.Lead);

            if (GetComponent<LeftArm>() == null) {
                bool twoHanded = build.Type is WeaponType.Atgeir or WeaponType.Greatsword or WeaponType.Battleaxe or WeaponType.Sledge or WeaponType.Pickaxe;
                gameObject.AddComponent(twoHanded ? typeof(ShaftGrip) : typeof(ShieldLunge));
            }
            Hangings hangings = GetComponent<Hangings>();
            if (hangings == null && models[1].Hangs.Length > 0) { (hangings = gameObject.AddComponent<Hangings>()).Set(guard); }
            if (hangings != null) { hangings.Show(models[1], PartModels.Hanging(build, 1, other: 1)); }

            int bearer = build.Definition.GemPartOf(build);
            bool banded = joints.GemBand && bearer == joints.GemPart;
            Vector3 gemAt = (banded ? PartModels.GemBand : models[bearer]).Mark("gem");
            Fit(band, PartModels.GemBand, banded && build.Gem != Gem.None ? PartModels.Band(build[bearer].Material) : null);
            HideBackGem(joints.Worn);
            PlaceGem(0, gemAt, Quaternion.identity, joints.GemSize, build);
            PlaceGem(1, new Vector3(gemAt.x, -gemAt.y, gemAt.z), Quaternion.Euler(0f, 0f, 180f), joints.GemSize, build);

            Vector3 hand = new Vector3(1f, joints.Worn && leftHand ? -1f : 1f, 1f);
            foreach (MeshFilter part in parts) { part.transform.localScale = hand; }
            trailBase.localPosition = lead.localPosition + (joints.From == null ? Vector3.zero : Vector3.Scale(models[0].Mark(joints.From), hand));
            trailTip.localPosition = lead.localPosition + Vector3.Scale(models[0].Mark(joints.To), hand);

            Bounds leading = models[0].Mesh.bounds;
            if (joints.Round == false) { leading.size = new Vector3(leading.size.x, 0f, leading.size.z); }
            if (aura != null) { Destroy(aura); }
            if (bare == false && build.Gem == Gem.Wisp) {
                aura = WispGlow.AddTo(parts[bearer].transform, joints.Worn ? gemAt : new Vector3(gemAt.x, 0f, gemAt.z), clearsMist: carried);
            } else if (bare == false) {
                Mesh shell = GemAura.Shell(PartModels.Aura(build), build.Gem);
                float from = joints.Neck ?? (joints.Headed ? HandTop - lead.localPosition.z : 0f);
                aura = joints.Worn
                    ? GemAura.AddTo(lead, build.Gem, shell, from, shell.bounds.max.z, shell.bounds)
                    : GemAura.AddTo(lead, build.Gem, shell, from, leading.max.z, joints.Headed ? leading : null, joints.Across);
                if (aura != null && joints.Worn) { aura.transform.SetLocalPositionAndRotation(models[0].Mark("base"), Forward); }
            }

            leading.center += lead.localPosition;
            SetBox(joints, models, leading, bottom: end.localPosition.z);
            Bounds glowing = joints.Headed ? leading : new Bounds(box.transform.localPosition, new Vector3(0.1f, 0f, box.size.z));
            ShapeUpgradeGlow(transform.TransformPoint(Vector3.Scale(glowing.center, hand)), transform.rotation, new Vector3(glowing.size.x, Mathf.Max(0.02f, glowing.size.y), glowing.size.z));
        }

        protected override void PlaceSecond(Transform other, WeaponBuild build, PartModel[] models) {
            if (((MeleeWeapon)build.Definition).Joints.Worn) {
                // The left hand's is the mirror image of the right hand's and lies back up when turned over.
                other.SetLocalPositionAndRotation(Vector3.forward * (models.Max(model => model.Mesh.bounds.extents.z) * 2f + Beside), Quaternion.AngleAxis(180f, Vector3.right));
                return;
            }
            float bottom = parts[3].transform.localPosition.z, top = parts[0].transform.localPosition.z + models[0].Mesh.bounds.max.z;
            Vector3 crossing = Vector3.forward * Mathf.Lerp(bottom, top, CrossAt);
            Quaternion over = Quaternion.AngleAxis(180f, Quaternion.Inverse(Upright) * Vector3.forward);
            other.SetLocalPositionAndRotation(crossing - over * crossing + Vector3.up * Apart, over);
        }

        private void SetBox(Joints joints, PartModel[] models, Bounds leading, float bottom) {
            box.transform.localScale = Vector3.one;
            if (joints.Worn) {
                foreach (PartModel model in models) { leading.Encapsulate(model.Mesh.bounds); }
                box.transform.localPosition = leading.center;
                box.size = leading.size;
                return;
            }
            box.transform.localPosition = new Vector3(leading.center.x, 0f, (leading.max.z + bottom) / 2f);
            box.size = new Vector3(joints.Headed ? leading.size.x : 0.2f, Mathf.Max(0.03f, leading.size.y), leading.max.z - bottom);
        }
    }
}
