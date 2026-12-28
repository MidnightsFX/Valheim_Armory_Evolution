using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Combat {

    // Plays the mod's own swings on the game's animator. An animator can't be given new states while the game runs, but the clips
    // of those it has can be replaced: the game's shovel, which no item uses, has two attack states to spare. The swings take
    // turns in them, so that one can blend into the next.
    internal sealed class OwnMoves : MonoBehaviour {
        private const string Folder = "/animations/";
        private static readonly (int State, string Clip)[] spare = {
            (Animator.StringToHash("Shovel 1"), "Attack Shovel 1"), (Animator.StringToHash("Shovel 2"), "Attack Shovel 2"),
        };
        // By name, which is what a moveset calls it: the clip, and the speed it sets for itself in its first moment.
        private static Dictionary<string, (AnimationClip Clip, float Pace)> clips;

        private AnimatorOverrideController controller;
        private int turn;
        // Which swing each of the states holds, as hashes of their names.
        private readonly int[] held = new int[spare.Length];

        private static Dictionary<string, (AnimationClip Clip, float Pace)> Clips => clips ??= Load();

        private static Dictionary<string, (AnimationClip, float)> Load() {
            AssetBundle bundle = ValheimArmoryEvolution.EmbeddedResourceBundle;
            return bundle.GetAllAssetNames().Where(path => path.Contains(Folder)).Select(bundle.LoadAsset<AnimationClip>)
                .ToDictionary(clip => clip.name, clip => (clip, clip.events.FirstOrDefault(e => e.functionName == nameof(CharacterAnimEvent.Speed) && e.time < 0.01f)?.floatParameter ?? 1f));
        }

        internal static bool Has(string name) => Clips.ContainsKey(name);

        internal static float Pace(string name) => Clips[name].Pace;

        // How far forward it carries the player, in metres. A clip holds it for a body of size one, and its end is blended away.
        internal static float Way(string name) => Clips[name].Clip.averageSpeed.z * Clips[name].Clip.length * (Player.m_localPlayer == null ? 1f : Player.m_localPlayer.m_animator.humanScale) - BlendedAway;
        // Measured in game.
        private const float BlendedAway = 0.4f;

        internal static int Hits(string name) => Clips[name].Clip.events.Count(e => e.functionName == nameof(CharacterAnimEvent.Hit));

        // The state that plays it, once its clip is in there.
        internal static bool TryPrepare(Animator animator, string name, out int state) {
            state = 0;
            if (animator.HasState(0, spare[0].State) == false) { return false; }
            if (animator.TryGetComponent(out OwnMoves moves) == false) { moves = animator.gameObject.AddComponent<OwnMoves>(); }
            moves.turn = 1 - moves.turn;
            moves.Hold(animator, spare[moves.turn].Clip, Clips[name].Clip);
            moves.held[moves.turn] = Animator.StringToHash(name);
            state = spare[moves.turn].State;
            return true;
        }

        // What a state plays: one of the mod's swings by its own name, anything else by the state's.
        internal static int Playing(Animator animator, int state) {
            for (int i = 0; i < spare.Length; i++) {
                if (spare[i].State == state && animator.TryGetComponent(out OwnMoves moves) && moves.held[i] != 0) { return moves.held[i]; }
            }
            return state;
        }

        // Whether it is on its way out of one of the mod's swings.
        internal static bool Leaving(Animator animator) {
            if (animator.IsInTransition(0) == false) { return false; }
            int state = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            return Playing(animator, state) != state;
        }

        private void Hold(Animator animator, string place, AnimationClip clip) {
            // Mods with animations of their own swap the whole controller: what they replaced stays replaced.
            if (controller == null || animator.runtimeAnimatorController != controller) {
                RuntimeAnimatorController before = animator.runtimeAnimatorController;
                controller = new AnimatorOverrideController(before is AnimatorOverrideController theirs ? theirs.runtimeAnimatorController : before);
                if (before is AnimatorOverrideController replaced) {
                    List<KeyValuePair<AnimationClip, AnimationClip>> pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                    replaced.GetOverrides(pairs);
                    controller.ApplyOverrides(pairs);
                }
                controller[place] = clip;
                animator.runtimeAnimatorController = controller;
            } else if (controller[place] != clip) { controller[place] = clip; } else { return; }
            // The state goes on where it was, but its pose is gone until it is worked out again, and a blend would start from none.
            animator.Update(0f);
        }
    }
}
