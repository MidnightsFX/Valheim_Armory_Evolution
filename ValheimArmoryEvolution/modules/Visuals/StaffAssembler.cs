using Jotunn.Managers;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Stands on its stock as our other hafted weapons do. Its core shines in the color of its element.
    internal class StaffAssembler : GemmedAssembler {
        private const float GemSize = 1f;

        [SerializeField] private Light shine;

        // Of its core, where that shines.
        internal Transform Middle => shine.transform;

        protected override void Build(WeaponDefinition weapon) {
            AddParts(weapon, transform);
            AddGems(parts[weapon.GemPart].transform);
            AddBox(transform);
            FindUpgradeGlow();
            // The flames of the game's Staff of Embers, whose light it takes from the original, as that went with the mesh.
            DestroyImmediate(transform.Find("equiped").gameObject);
            Transform light = PrefabManager.Instance.GetPrefab("StaffFireball").transform.Find("attach/default (1)/effects/Point light");
            shine = Instantiate(light.gameObject, parts[0].transform).GetComponent<Light>();
            gameObject.AddComponent<Hangings>().Set(parts[1].transform);
        }

        protected override void Join(WeaponBuild build, PartModel[] models, bool carried, bool bare, bool leftHand) {
            Transform core = parts[0].transform, binding = parts[1].transform;
            binding.localPosition = models[2].Mark("top");
            core.localPosition = binding.localPosition + models[1].Mark("core");
            GetComponent<Hangings>().Show(models[1], PartModels.Hanging(build, 1, other: 0));

            shine.transform.localPosition = models[0].Mark("middle");
            shine.color = ((MagicWeapon)build.Definition).LightOf(build);
            shine.gameObject.SetActive(bare == false);

            Vector3 gemAt = models[1].Mark("gem");
            PlaceGem(0, gemAt, Quaternion.identity, GemSize, build);
            PlaceGem(1, new Vector3(gemAt.x, -gemAt.y, gemAt.z), Quaternion.Euler(0f, 0f, 180f), GemSize, build);

            Bounds head = models[0].Mesh.bounds;
            if (aura != null) { Destroy(aura); }
            aura = bare ? null
                : build.Gem == Gem.Wisp ? WispGlow.AddTo(binding, new Vector3(gemAt.x, 0f, gemAt.z), clearsMist: carried)
                : GemAura.AddTo(core, build.Gem, GemAura.Shell(PartModels.Aura(build), build.Gem), head.min.z, head.max.z, head);

            head.center += core.localPosition;
            float bottom = models[2].Mark("bottom").z;
            box.transform.localPosition = new Vector3(0f, 0f, (head.max.z + bottom) / 2f);
            box.size = new Vector3(head.size.x, head.size.y, head.max.z - bottom);
            ShapeUpgradeGlow(transform.TransformPoint(head.center), transform.rotation, head.size);
        }
    }
}
