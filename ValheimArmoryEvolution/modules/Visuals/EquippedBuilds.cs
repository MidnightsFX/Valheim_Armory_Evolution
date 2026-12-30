using HarmonyLib;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Shows the right parts on weapons that are held, worn on the back or put on an armor stand.
    //
    // The game only syncs which item a character holds, so the build of each is synced next to it. A player on the
    // character select screen has no synced data, and an armor stand's holds whole items instead; both use the builds
    // kept here.
    internal class EquippedBuilds : MonoBehaviour {
        private enum Slot { Right, Left, RightBack, LeftBack }

        private static readonly int[] keys = {
            "VAE_right".GetStableHashCode(), "VAE_left".GetStableHashCode(), "VAE_rightBack".GetStableHashCode(), "VAE_leftBack".GetStableHashCode(),
        };

        private readonly WeaponBuild?[] builds = new WeaponBuild?[4];
        // The text last synced for each slot, and the build it reads as.
        private readonly string[] synced = new string[4];
        private readonly WeaponBuild?[] read = new WeaponBuild?[4];
        private readonly GameObject[] instances = new GameObject[4];
        private readonly WeaponAssembler[] weapons = new WeaponAssembler[4];

        private static readonly int attack = Animator.StringToHash("attack");
        private Animator animator;
        private Hold turning;
        private float turned;
        private float swung, swingGoal;

        private static EquippedBuilds Of(VisEquipment equipment) {
            return equipment.TryGetComponent(out EquippedBuilds builds) ? builds : equipment.gameObject.AddComponent<EquippedBuilds>();
        }

        private static WeaponBuild? BuildOf(ItemDrop.ItemData item) => WeaponItems.TryGetBuild(item, out WeaponBuild build) ? build : (WeaponBuild?)null;

        // What a player of any game holds in the left hand.
        internal static WeaponBuild? LeftOf(ZDO player) => WeaponBuild.TryParse(player.GetString(keys[(int)Slot.Left]), out WeaponBuild build) ? build : (WeaponBuild?)null;

        // Whether both hands, or both places on the back, show two weapons made as one item. The main hand's place says so.
        internal static bool HasPair(VisEquipment equipment, bool onBack) {
            if (equipment.TryGetComponent(out EquippedBuilds builds) == false) { return false; }
            int slot = (int)(onBack ? Slot.RightBack : Slot.Right);
            ZDO zdo = equipment.m_isArmorStand ? null : equipment.m_nview.GetZDO();
            return (zdo != null ? builds.Synced(zdo, slot) : builds.builds[slot])?.Dual == true;
        }

        private void Set(VisEquipment equipment, Slot slot, ItemDrop.ItemData item) {
            WeaponBuild? build = BuildOf(item);
            builds[(int)slot] = build;
            string text = build?.ToText() ?? "";
            ZDO zdo = equipment.m_nview.GetZDO();
            if (zdo != null && equipment.m_nview.IsOwner() && zdo.GetString(keys[(int)slot]) != text) { zdo.Set(keys[(int)slot], text); }
        }

        // Runs every frame for every character nearby, so it only looks further when a held object has changed.
        private void Refresh(VisEquipment equipment) {
            ZDO zdo = equipment.m_isArmorStand ? null : equipment.m_nview.GetZDO();
            Refresh(zdo, Slot.Right, equipment.m_rightItemInstance);
            Refresh(zdo, Slot.Left, equipment.m_leftItemInstance);
            Refresh(zdo, Slot.RightBack, equipment.m_rightBackItemInstance);
            Refresh(zdo, Slot.LeftBack, equipment.m_leftBackItemInstance);
            Turn(equipment);
        }

        private void Refresh(ZDO zdo, Slot slot, GameObject instance) {
            int i = (int)slot;
            if (ReferenceEquals(instances[i], instance) == false) {
                instances[i] = instance;
                weapons[i] = instance != null ? instance.GetComponent<WeaponAssembler>() : null;
            }
            if (weapons[i] == null) { return; }
            WeaponBuild? build = zdo != null ? Synced(zdo, i) : builds[i];
            if (build is not WeaponBuild worn) { return; }
            // Each of a pair has a slot of its own.
            WeaponBuild shown = worn.Paired(false);
            if (shown == weapons[i].Shown) { return; }
            weapons[i].Show(shown, carried: zdo != null, leftHand: slot == Slot.Left);
            // Path of Valheiman mirrors what is in the left hand, and a fist weapon already is.
            if (slot == Slot.Left && weapons[i].Definition is MeleeWeapon { Joints: { Worn: true } }) { instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); }
        }

        private WeaponBuild? Synced(ZDO zdo, int i) {
            string text = zdo.GetString(keys[i]);
            if (text != synced[i]) {
                synced[i] = text;
                read[i] = WeaponBuild.TryParse(text, out WeaponBuild build) ? build : (WeaponBuild?)null;
            }
            return read[i];
        }

        // The game puts what is held straight into the hand. Everyone sees the animation, so each game can turn the weapons of
        // others by itself.
        private void Turn(VisEquipment equipment) {
            WeaponAssembler onBack = weapons[(int)Slot.RightBack];
            if (onBack != null && onBack.Definition != null) { onBack.transform.localPosition = onBack.Definition.BackOffset; }
            if (HoldOf(Slot.RightBack) is Hold back) { onBack.transform.localRotation = back.OnBack; }
            Hold hold = HoldOf(Slot.Right);
            if (hold != turning) {
                (turning, swung) = (hold, 0f);
                turned = hold?.Rest ?? 0f;
            }
            if (hold == null) { return; }
            float goal = hold.Rest;
            if (equipment.m_isArmorStand == false) {
                if (animator == null) { animator = equipment.m_visual.GetComponentInChildren<Animator>(includeInactive: true); }
                // Epic Loot hides the player's own body while it shows another in its place.
                if (animator.isActiveAndEnabled == false) { return; }
                AnimatorStateInfo playing = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
                goal = hold.For(OwnMoves.Playing(animator, playing.shortNameHash));
                // One swing ends a moment before the next begins, and the weapon would flick towards its rest in between.
                if (playing.tagHash == attack) { (swung, swingGoal) = (Time.time, goal); } else if (Time.time - swung < 0.1f) { goal = swingGoal; }
            }
            turned = Mathf.MoveTowards(turned, goal, hold.Speed * Time.deltaTime);
            weapons[(int)Slot.Right].transform.localRotation = hold.Turned(turned);
        }

        private Hold HoldOf(Slot slot) => weapons[(int)slot] != null ? weapons[(int)slot].Definition?.Hold : null;

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.SetupVisEquipment))]
        private static class Humanoid_SetupVisEquipment {
            private static void Postfix(Humanoid __instance, VisEquipment visEq, bool isRagdoll) {
                if (isRagdoll || __instance.IsPlayer() == false) { return; }
                EquippedBuilds builds = Of(visEq);
                builds.Set(visEq, Slot.Right, __instance.m_rightItem);
                builds.Set(visEq, Slot.RightBack, __instance.m_hiddenRightItem);
                bool inHands = BuildOf(__instance.m_rightItem)?.Dual == true, onBack = BuildOf(__instance.m_hiddenRightItem)?.Dual == true;
                builds.Set(visEq, Slot.Left, inHands ? __instance.m_rightItem : __instance.m_leftItem);
                builds.Set(visEq, Slot.LeftBack, onBack ? __instance.m_hiddenRightItem : __instance.m_hiddenLeftItem);
                // The game shows such an item in the right hand only.
                if (inHands) { visEq.SetLeftItem(visEq.m_rightItem, 0, __instance.m_rightItem.m_quality); }
                if (onBack) { visEq.SetLeftBackItem(visEq.m_rightBackItem, 0, __instance.m_hiddenRightItem.m_quality); }
                KeptLoad.Sync(visEq, __instance.m_hiddenLeftItem);
            }
        }

        [HarmonyPatch(typeof(VisEquipment), nameof(VisEquipment.UpdateEquipmentVisuals))]
        private static class VisEquipment_UpdateEquipmentVisuals {
            private static void Postfix(VisEquipment __instance) {
                if (__instance.m_isPlayer) { Of(__instance).Refresh(__instance); }
            }
        }

        // These two repeat every few seconds, which is what brings in an item whose data arrived after its visual.
        [HarmonyPatch(typeof(ArmorStand), nameof(ArmorStand.SetVisualItem))]
        private static class ArmorStand_SetVisualItem {
            private static void Postfix(ArmorStand __instance, int index, int itemHash) {
                Slot? slot = __instance.m_slots[index].m_slot switch {
                    VisSlot.HandRight => Slot.Right,
                    VisSlot.HandLeft => Slot.Left,
                    VisSlot.BackRight => Slot.RightBack,
                    VisSlot.BackLeft => Slot.LeftBack,
                    _ => null,
                };
                if (slot == null) { return; }
                // Several of a stand's slots can be for one place, and those left empty have no say in it.
                if (itemHash == 0 && __instance.m_slots.Any(other => other.m_slot == __instance.m_slots[index].m_slot && other.m_visualHash != 0)) { return; }
                EquippedBuilds builds = Of(__instance.m_visEquipment);
                bool hadPair = builds.builds[(int)slot]?.Dual == true;
                WeaponBuild? build = builds.builds[(int)slot] = SavedBuild(__instance.m_nview.GetZDO(), index, itemHash);
                if (hadPair || build?.Dual == true) { ShowSecond(__instance, builds, slot.Value, itemHash, build); }
                builds.Refresh(__instance.m_visEquipment);
            }

            // Puts the second of a pair in the other hand's place, while nothing else is there.
            private static void ShowSecond(ArmorStand stand, EquippedBuilds builds, Slot slot, int itemHash, WeaponBuild? build) {
                (Slot place, VisSlot game) = slot switch {
                    Slot.Right => (Slot.Left, VisSlot.HandLeft),
                    Slot.RightBack => (Slot.LeftBack, VisSlot.BackLeft),
                    _ => (slot, VisSlot.HandRight),
                };
                if (place == slot || stand.m_slots.Any(other => other.m_slot == game && other.m_visualHash != 0)) { return; }
                bool pair = build?.Dual == true;
                builds.builds[(int)place] = pair ? build : null;
                stand.m_visEquipment.SetItem(game, pair ? itemHash : 0);
            }
        }

        [HarmonyPatch(typeof(ItemStand), nameof(ItemStand.SetVisualItem), typeof(int), typeof(int), typeof(int), typeof(int))]
        private static class ItemStand_SetVisualItem {
            private static void Postfix(ItemStand __instance, int itemHash) {
                if (__instance.m_visualItem == null || __instance.m_visualItem.TryGetComponent(out WeaponAssembler weapon) == false) { return; }
                if (SavedBuild(__instance.m_nview.GetZDO(), -1, itemHash) is WeaponBuild build) { weapon.Show(build); }
            }
        }

        private static WeaponBuild? SavedBuild(ZDO zdo, int index, int itemHash) {
            if (zdo == null || itemHash == 0 || WeaponItems.IsOurs(ObjectDB.instance.GetItemPrefab(itemHash)) == false) { return null; }
            ItemDrop.ItemData item = new ItemDrop.ItemData { m_dropPrefab = ObjectDB.instance.GetItemPrefab(itemHash) };
            ItemDrop.LoadFromZDO(item, zdo, index);
            return BuildOf(item);
        }
    }
}
