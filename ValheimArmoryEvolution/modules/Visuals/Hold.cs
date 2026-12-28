using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // How a weapon turns in the hand: round an axis through it by so many degrees at rest, by others on the back, and by
    // others again for some animations, at Speed degrees a second.
    internal sealed class Hold {
        // The game's atgeirs lean in the hands and its battleaxes and greatswords do not, so a weapon that borrows the swings of
        // the other kind turns for them.
        private static readonly Vector3 slant = new Vector3(0.35f, -0.14f, 0.926f);
        private static readonly float lean = Vector3.Angle(Vector3.forward, slant);
        private static readonly Vector3 leanAxis = Vector3.Cross(Vector3.forward, slant).normalized;

        internal static readonly Hold Leaning = new Hold(leanAxis, rest: lean, back: lean, speed: 250f, InSwings(0f,
            "battleaxe_attack 0", "battleaxe_attack 1", "battleaxe_attack 2", "battleaxe_powerattack", "swing_greatsword 0", "swing_greatsword 1", "swing_greatsword 2", "greatsword_secondary", "atgeir_reap", "atgeir_wheel", "atgeir_leap", "atgeir_scythe", "atgeir_smash"));
        internal static readonly Hold Straight = new Hold(leanAxis, rest: 0f, back: 0f, speed: 250f, InSwings(lean,
            "atgeir_attack 0", "atgeir_attack 1", "atgeir_attack 2", "atgeir_secondary", "greatsword_half"));
        // The game holds its spears point down and has made these two for that, and its long thrust ends with the sword it was
        // made for pointing up. A spear has to be round before a stab lands.
        internal static readonly Hold PointForward = new Hold(Vector3.up, rest: 0f, back: 180f, speed: 1500f, new Dictionary<int, float> {
            { Animator.StringToHash("spear_poke"), 180f }, { Animator.StringToHash("spear_throw"), 180f }, { Animator.StringToHash("spear_overhand"), 180f }, { Animator.StringToHash("sword_secondary"), 28f },
        });

        private readonly Vector3 axis;
        private readonly float back;
        private readonly Dictionary<int, float> turns;
        internal readonly float Rest, Speed;

        private Hold(Vector3 axis, float rest, float back, float speed, Dictionary<int, float> turns) {
            (this.axis, Rest, this.back, Speed, this.turns) = (axis, rest, back, speed, turns);
        }

        private static Dictionary<int, float> InSwings(float degrees, params string[] swings) => swings.ToDictionary(Animator.StringToHash, _ => degrees);

        internal Quaternion AtRest => Turned(Rest);
        internal Quaternion OnBack => Turned(back);
        internal Quaternion Turned(float degrees) => Quaternion.AngleAxis(degrees, axis);
        internal float For(int animation) => turns.TryGetValue(animation, out float turn) ? turn : Rest;
    }
}
