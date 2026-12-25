using UnityEngine;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // A bow's or a crossbow's parts sit on a frame of their own. It has no trail, and its collider and upgrade glow cover all of
    // it. A crossbow's frame is the game's crossbows' attach: X across, Y up and Z forward from the hand on the stock.
    internal class ShooterAssembler : GemmedAssembler {
        private static readonly Vector3 bowGrip = new Vector3(0.02f, 0f, 0f);

        protected override void Build(WeaponDefinition weapon) {
            bool bow = weapon is BowWeapon;
            Transform frame = new GameObject(bow ? "bow" : "crossbow") { layer = gameObject.layer }.transform;
            frame.SetParent(transform, false);
            if (bow) { frame.SetLocalPositionAndRotation(bowGrip, BowWeapon.Frame); }
            AddParts(weapon, frame);
            AddGems(parts[weapon.GemPart].transform);
            AddBox(frame);
            FindUpgradeGlow();
            if (bow) {
                gameObject.AddComponent<BowDraw>().Set(parts);
                gameObject.AddComponent<Hangings>().Set(parts[((BowWeapon)weapon).Wrap.Part].transform);
            }
            else { gameObject.AddComponent<CrossbowLoad>().Set(parts); }
        }

        protected override void Join(WeaponBuild build, PartModel[] models, bool carried, bool bare, bool leftHand) {
            ShooterWeapon weapon = (ShooterWeapon)build.Definition;
            Vector3 gemAt = models[weapon.GemPart].Mark("gem");
            // Set into either side of the grip, where it shows, as a weapon's are set into its flats.
            PlaceGem(0, gemAt, Quaternion.Euler(0f, 0f, -90f), weapon.GemSize, build);
            PlaceGem(1, new Vector3(-gemAt.x, gemAt.y, gemAt.z), Quaternion.Euler(0f, 0f, 90f), weapon.GemSize, build);

            Bounds whole = BoundsOf(models);
            box.transform.localPosition = whole.center;
            box.size = whole.size;
            ShapeUpgradeGlow(box.transform.position, box.transform.rotation, whole.size);

            if (aura != null) { Destroy(aura); }
            Transform frame = parts[0].transform.parent;
            MeshFilter[] shells = null;
            if (bare == false && build.Gem == Gem.Wisp) {
                aura = WispGlow.AddTo(parts[weapon.GemPart].transform, new Vector3(0f, gemAt.y, gemAt.z), clearsMist: carried);
            } else if (bare == false && GemAura.Has(build.Gem)) {
                PartModel shell = PartModels.Aura(build);
                aura = weapon is BowWeapon
                    ? GemAura.AddToBow(frame, build.Gem, shell.Mesh, shell.Mark("root").magnitude, models[2].Mark("nock_top"), out shells)
                    : GemAura.AddToCrossbow(frame, build.Gem, shell, out shells);
            }
            Material grip = PartModels.Grip(weapon);
            if (weapon is BowWeapon bow) {
                GetComponent<BowDraw>().Show(weapon.StringWidth, models[2], grip, shells);
                GetComponent<Hangings>().Show(models[bow.Wrap.Part], PartModels.Hanging(build, bow.Wrap.Part, other: 0));
            }
            else { GetComponent<CrossbowLoad>().Show(weapon.StringWidth, models[0], models[1], models[3], grip, shells); }
        }
    }
}
