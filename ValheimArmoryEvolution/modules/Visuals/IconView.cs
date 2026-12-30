using System;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // How an icon shows its item: turned so that the camera, which looks along -Z, sees the right side of it, and how much of it.
    internal sealed class IconView {
        private static readonly Quaternion flat = Quaternion.Euler(-90f, 0f, 0f), edgeRight = Quaternion.Euler(0f, 0f, 180f);

        // The whole weapon, pointing to the top right with its flat side to the viewer, like the game's swords.
        internal static readonly IconView Whole = new IconView(Quaternion.Euler(0f, 0f, 45f) * flat);
        // All spears and atgeirs at one scale, so a long head also looks long.
        internal static readonly IconView Point = new IconView(Whole.Pose, PointOf);
        // The game comes close to the head of an axe, its edge to the right, and lets the haft run out of the picture.
        internal static readonly IconView AxeHead = new IconView(Quaternion.Euler(0f, 0f, 37f) * flat * edgeRight, (weapon, lens) => HeadOf(weapon, lens, 0.9f));
        // The same for a mace, at the game's steeper slant.
        internal static readonly IconView BluntHead = new IconView(Whole.Pose * edgeRight, (weapon, lens) => HeadOf(weapon, lens, 0.9f));
        // Spikes do not reach the corners of their box, so the box may be larger than the picture.
        internal static readonly IconView SpikedHead = new IconView(BluntHead.Pose, (weapon, lens) => HeadOf(weapon, lens, 1.35f));
        // The core of a staff with what holds it, at the slant of the game's own.
        internal static readonly IconView StaffHead = new IconView(Whole.Pose, (weapon, lens) => HeadOf(weapon, lens, 1.05f, parts: 2));
        // The back of the hand, knuckles up, and turned a little to show how far it stands off.
        internal static readonly IconView Fist = new IconView(Quaternion.Euler(0f, 0f, 45f) * Quaternion.LookRotation(Vector3.right, Vector3.forward) * Quaternion.Euler(35f, 0f, 0f));
        // Two crossed, their edges outwards.
        internal static readonly IconView Crossed = new IconView(flat * edgeRight * MeleeAssembler.Upright);
        internal static readonly IconView Fists = new IconView(Quaternion.LookRotation(Vector3.right, Vector3.forward) * Quaternion.Euler(35f, 0f, 0f));
        // Corner to corner like the game's bows, the upper tip to the top right and the string above, turned a little to show the
        // limbs' faces as well as their curve.
        internal static readonly IconView Bow = new IconView(Quaternion.AngleAxis(35f, new Vector3(-1f, 1f, 0f)) * Quaternion.LookRotation(new Vector3(-1f, 1f, 0f), new Vector3(-1f, -1f, 0f)) * Quaternion.Inverse(BowWeapon.Frame));
        // Seen from above, as the game draws its crossbows: the nose to the top right, turned a little to show the side of the stock.
        internal static readonly IconView Crossbow = new IconView(Quaternion.AngleAxis(30f, new Vector3(-1f, 1f, 0f)) * Quaternion.LookRotation(new Vector3(-1f, 1f, 0f), Vector3.forward));
        // Long side to the viewer and seen a little from above, like the game's bars.
        internal static readonly IconView Bar = new IconView(Quaternion.Euler(22f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f));

        // Into the bowl from the front and a little from its side, like the game's foods.
        internal static readonly IconView Food = new IconView(Quaternion.Euler(32f, 0f, 0f) * Quaternion.Euler(0f, 22f, 0f));

        // A building piece from its front, seen from above and a little from its side, like those in the game's build menu, which
        // are lit more brightly than its items.
        internal static readonly IconView Piece = new IconView(Quaternion.Euler(22f, 0f, 0f) * Quaternion.Euler(0f, 28f, 0f)) { Exposure = 2.5f };

        internal readonly Quaternion Pose;
        // The middle of the picture and how far it reaches across, for an item in its pose and the camera.
        internal readonly Func<GameObject, Transform, (Vector3 Middle, float Across)> Frame;
        internal float Exposure { get; private set; } = 1f;

        internal IconView(Quaternion pose, Func<GameObject, Transform, (Vector3, float)> frame = null) {
            Pose = pose;
            Frame = frame ?? AllOf;
        }

        private static (Vector3, float) AllOf(GameObject item, Transform lens) {
            Bounds bounds = default;
            // One with a shape it moves to is skinned.
            foreach (Renderer part in item.GetComponentsInChildren<Renderer>().Where(part => part is MeshRenderer or SkinnedMeshRenderer)) {
                if (bounds.size == Vector3.zero) { bounds = part.bounds; } else { bounds.Encapsulate(part.bounds); }
            }
            return (bounds.center, Mathf.Max(bounds.size.x, bounds.size.y) * 0.92f + 0.09f);
        }

        // The head a little up and to the right of the middle.
        private static (Vector3, float) HeadOf(GameObject weapon, Transform lens, float share, int parts = 1) {
            WeaponAssembler assembler = weapon.GetComponent<WeaponAssembler>();
            Bounds bounds = assembler.Part(0).bounds;
            for (int part = 1; part < parts; part++) { bounds.Encapsulate(assembler.Part(part).bounds); }
            float across = Mathf.Max(bounds.size.x, bounds.size.y) / share;
            return (bounds.center - lens.TransformDirection(new Vector3(0.03f, 0.04f, 0f)) * across, across);
        }

        private static (Vector3, float) PointOf(GameObject weapon, Transform lens) {
            const float across = 0.75f;
            Vector3 tip = weapon.transform.TransformPoint(Vector3.forward * weapon.GetComponent<MeleeAssembler>().Tip);
            return (tip - lens.TransformDirection(new Vector3(0.42f, 0.42f, 0f)) * across, across);
        }
    }
}
