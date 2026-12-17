using HarmonyLib;
using Jotunn.Managers;
using System.Collections;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Parts;

namespace VAEAutoTest {

    // An empty platform in the air, so that measurements and pictures do not depend on what stands in the test world.
    internal static class Arena {
        private static Player Me => Player.m_localPlayer;
        private static GameObject floor;
        private static Vector3 ground;

        internal static Vector3 Floor => floor.transform.position;
        internal static float Height => floor.transform.position.y + 0.5f;

        // At a fixed place when several players share it: each game has a platform of its own.
        internal static IEnumerator Enter(Vector3? at = null) {
            if (floor == null) {
                ground = Me.transform.position;
                floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.position = at ?? ground + Vector3.up * 60f;
                floor.transform.localScale = new Vector3(60f, 1f, 60f);
                floor.layer = LayerMask.NameToLayer("static_solid");
                // What the game builds with turns white with snow up there; its creatures do not.
                Material stone = new Material(PrefabManager.Cache.GetPrefab<Shader>("Custom/Creature")) { color = new Color(0.20f, 0.21f, 0.19f) };
                stone.SetFloat("_Glossiness", 0.05f);
                floor.GetComponent<Renderer>().material = stone;
            }
            if (at == null) { Clear(); }
            Me.UnequipAllItems();
            Me.GetInventory().RemoveAll();
            Place(Me, new Vector3(0f, 0f, -8f), Vector3.forward);
            yield return new WaitForSeconds(1.5f);
            // The pieces only load once the player is there.
            ClearPieces();
        }

        internal static void Leave() {
            Clear();
            Me.transform.position = Me.m_body.position = ground;
            Me.m_body.linearVelocity = Vector3.zero;
            Object.Destroy(floor);
            floor = null;
        }

        internal static void Place(Character character, Vector3 offset, Vector3 facing) {
            Vector3 at = floor.transform.position + offset;
            at.y = Height + 0.05f;
            Quaternion rotation = Quaternion.LookRotation(facing);
            character.transform.SetPositionAndRotation(at, rotation);
            character.m_body.position = at;
            character.m_body.rotation = rotation;
            character.m_body.linearVelocity = Vector3.zero;
            if (character == Me) { Me.m_lookYaw = rotation; Me.m_lookDir = facing; }
        }

        internal static Character Spawn(string prefab, Vector3 offset, float health = 100000f, bool tame = false) {
            Character character = Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), floor.transform.position + Vector3.up, Quaternion.identity).GetComponent<Character>();
            Place(character, offset, Vector3.back);
            if (character.GetBaseAI() is BaseAI ai && ai != null) { ai.enabled = false; }
            if (tame) { character.SetTamed(true); }
            character.SetMaxHealth(health);
            character.SetHealth(health);
            return character;
        }

        // A prefab, or "blade", "head", "macehead", "knifeblade", "fisthead", "spearhead", "atgeir", "greatsword", "battleaxe" or "sledge" and a number for an
        // iron weapon with that blade or head, or of the metal after an @.
        internal static ItemDrop.ItemData Give(string what) {
            Metal metal = Metal.Iron;
            if (what.Contains("@")) {
                metal = (Metal)System.Enum.Parse(typeof(Metal), what.Substring(what.IndexOf('@') + 1));
                what = what.Substring(0, what.IndexOf('@'));
            }
            ItemDrop.ItemData Plain(WeaponType type, string style) => CoreSteps.Give(WeaponBuild.Default(type, metal).With(0, new PartChoice(int.Parse(style), metal)), 1);
            return what.StartsWith("blade") ? Plain(WeaponType.Sword, what.Substring(5))
                : what.StartsWith("head") ? Plain(WeaponType.Axe, what.Substring(4))
                : what.StartsWith("macehead") ? Plain(WeaponType.Mace, what.Substring(8))
                : what.StartsWith("knifeblade") ? Plain(WeaponType.Knife, what.Substring(10))
                : what.StartsWith("fisthead") ? Plain(WeaponType.Fist, what.Substring(8))
                : what.StartsWith("spearhead") ? Plain(WeaponType.Spear, what.Substring(9))
                : what.StartsWith("atgeirhead") ? Plain(WeaponType.Atgeir, what.Substring(10))
                : what.StartsWith("atgeir") ? Plain(WeaponType.Atgeir, what.Substring(6))
                : what.StartsWith("greatsword") ? Plain(WeaponType.Greatsword, what.Substring(10))
                : what.StartsWith("battleaxe") ? Plain(WeaponType.Battleaxe, what.Substring(9))
                : what.StartsWith("sledge") ? Plain(WeaponType.Sledge, what.Substring(6))
                : Me.GetInventory().AddItem(what, 1, 1, 0, 0L, "", false);
        }

        // The game varies every hit a little.
        internal static void PinDamage(Harmony harmony) {
            foreach (System.Type type in new[] { typeof(Character), typeof(Player) }) {
                harmony.Patch(AccessTools.Method(type, nameof(Character.GetRandomSkillFactor)), postfix: new HarmonyMethod(typeof(Arena), nameof(Pinned)));
            }
        }

        private static void Pinned(ref float __result) => __result = 0.5f;

        // A step that fails before it leaves the arena can build there, and every slot keeps its world, so later pictures would
        // show it.
        private static void ClearPieces() {
            Bounds area = new Bounds(floor.transform.position + Vector3.up * 10f, new Vector3(62f, 22f, 62f));
            foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None).Where(p => area.Contains(p.transform.position)).ToList()) {
                if (piece.m_nview == null || piece.m_nview.IsValid() == false) { continue; }
                piece.m_nview.ClaimOwnership();
                ZNetScene.instance.Destroy(piece.gameObject);
            }
        }

        internal static void Clear() {
            foreach (Character character in Character.GetAllCharacters().Where(c => c.IsPlayer() == false && c.m_nview != null && c.m_nview.IsValid()).ToList()) {
                character.m_nview.ClaimOwnership();
                ZNetScene.instance.Destroy(character.gameObject);
            }
        }
    }
}
