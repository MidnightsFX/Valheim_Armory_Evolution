using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Combat {

    // Whom and what the powers of wands, foci, relics and staffs reach.
    internal static class Targeting {
        private static int solid;
        // Layers have no numbers yet when classes are set up.
        internal static int Solid => solid != 0 ? solid : solid = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");

        // The game counts no player as another's enemy, and leaves it to each attack to ask for PvP.
        internal static bool IsFoe(Character one, Character other) =>
            BaseAI.IsEnemy(one, other) || (one != other && one.IsPlayer() && other.IsPlayer() && one.IsPVPEnabled() && other.IsPVPEnabled());

        internal static IEnumerable<Character> Foes(Character of) => Character.GetAllCharacters().Where(one => one != null && one != of && one.IsDead() == false && IsFoe(of, one));

        internal static bool Clear(Vector3 from, Vector3 to) => Physics.Linecast(from, to, Solid) == false;

        // The ground at most so far below, or the place itself.
        internal static Vector3 Floor(Vector3 at, float over, float down) => Physics.Raycast(at + Vector3.up * over, Vector3.down, out RaycastHit ground, down, Solid) ? ground.point : at;
    }
}
