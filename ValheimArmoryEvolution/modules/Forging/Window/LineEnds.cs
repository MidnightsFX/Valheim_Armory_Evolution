using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // Where on a part its line ends, as shares of the part from the left and from the bottom as seen from the front, for the
    // types whose parts share a middle.
    internal static class LineEnds {
        internal static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        internal static Vector2 Of(WeaponType type, int part) {
            Vector2[] own = type switch {
                WeaponType.Buckler or WeaponType.RoundShield or WeaponType.KiteShield or WeaponType.TowerShield => new[] { new Vector2(0.28f, 0.7f), new Vector2(0.62f, 0.5f), new Vector2(0.03f, 0.42f), new Vector2(0.83f, 0.7f), new Vector2(0.4f, 0.2f) },
                WeaponType.Fist => new[] { new Vector2(0.1f, 0.65f), new Vector2(0.15f, 0.45f), new Vector2(0.9f, 0.7f), new Vector2(0.85f, 0.3f) },
                WeaponType.Shortbow or WeaponType.Longbow or WeaponType.Greatbow => new[] { new Vector2(0.6f, 0.75f), new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.97f), new Vector2(0.5f, 0.05f) },
                _ => null,
            };
            return own != null && part < own.Length ? own[part] : Middle;
        }

        // The gem's place while there is none.
        internal static Vector2 EmptyGem(WeaponType type) => type == WeaponType.Fist ? new Vector2(0.7f, 0.6f) : new Vector2(0.5f, 0.6f);

        internal static bool Left(WeaponType type, int part) => type == WeaponType.Fist ? part < 2 : part % 2 == 0 && part != ForgeStage.Extra;
    }
}
