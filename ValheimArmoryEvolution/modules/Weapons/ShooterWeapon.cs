using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What a bow and a crossbow have in common: a gem set into what is held, and a string.
    internal abstract class ShooterWeapon : WeaponDefinition {
        // Against the gem of a sword.
        // As GEM_SIZE in ArtSource/crossbow_parts.py has it for a crossbow, by its stock.
        internal float GemSize = 0.8f;
        // A heavier weapon has a heavier string, though not as much heavier as the rest of it.
        internal float StringWidth;

        protected ShooterWeapon(WeaponType type, params WeaponComponent[] components) : base(type, components) { }

        internal override WeaponAssembler AddAssembler(GameObject attach) => attach.AddComponent<ShooterAssembler>();
    }
}
