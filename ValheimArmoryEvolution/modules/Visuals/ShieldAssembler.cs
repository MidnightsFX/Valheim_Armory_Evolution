using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // A shield's parts are drawn with the back of the face at Y = 0, the face to +Y and the top to +Z. Its boss and emblem sit
    // on the face's marks, and its rim and what lies across a face of wood or scale where they are drawn. Its own collider is on the
    // item, not on what it holds, and it takes no gem, swings no trail and has no upgrade glow.
    internal class ShieldAssembler : WeaponAssembler {
        [SerializeField] private MeshFilter bands;

        protected override void Build(WeaponDefinition weapon) {
            AddParts(weapon, transform);
            bands = Socket(transform, "bands");
        }

        protected override void Join(WeaponBuild build, PartModel[] models, bool carried, bool bare, bool leftHand) {
            ShieldWeapon shield = (ShieldWeapon)build.Definition;
            Strap strap = shield.Strap;
            Quaternion turn = Quaternion.LookRotation(strap.Up, strap.Out);
            Vector3 origin = -(turn * strap.Hand);
            Vector3[] at = { Vector3.zero, models[0].Mark("boss"), Vector3.zero, models[0].Mark("emblem") };
            foreach (int part in WeaponBuild.Parts) { parts[part].transform.SetLocalPositionAndRotation(origin + turn * at[part], turn); }
            PartModel across = PartModels.Bands(build);
            bands.transform.SetLocalPositionAndRotation(origin, turn);
            Fit(bands, across, across == null ? null : PartModels.Plain(build, build[shield.Rim.Part].Material));
        }
    }
}
