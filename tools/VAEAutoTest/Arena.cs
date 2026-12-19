using HarmonyLib;
using Jotunn.Managers;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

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

        private static readonly Dictionary<string, WeaponType> leading = new Dictionary<string, WeaponType> {
            { "blade", WeaponType.Sword }, { "head", WeaponType.Axe }, { "macehead", WeaponType.Mace }, { "knifeblade", WeaponType.Knife },
            { "fisthead", WeaponType.Fist }, { "spearhead", WeaponType.Spear }, { "atgeirhead", WeaponType.Atgeir },
        };

        // A prefab, or a weapon type in lower case or one of the names above, and the number of its blade or head: "sledge1" is of
        // iron, "sledge1@Gold" of gold.
        internal static ItemDrop.ItemData Give(string what) {
            PartMaterial material = PartMaterial.Iron;
            if (what.Contains("@")) {
                material = (PartMaterial)System.Enum.Parse(typeof(PartMaterial), what.Substring(what.IndexOf('@') + 1));
                what = what.Substring(0, what.IndexOf('@'));
            }
            Match ours = Regex.Match(what, @"^([a-z]+)(\d+)$");
            if (ours.Success == false) { return Me.GetInventory().AddItem(what, 1, 1, 0, 0L, "", false); }
            if (leading.TryGetValue(ours.Groups[1].Value, out WeaponType type) == false) { type = (WeaponType)System.Enum.Parse(typeof(WeaponType), ours.Groups[1].Value, ignoreCase: true); }
            return CoreSteps.Give(WeaponBuild.Default(type, material).With(0, new PartChoice(int.Parse(ours.Groups[2].Value), material)), 1);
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
