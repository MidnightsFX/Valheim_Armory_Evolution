using HarmonyLib;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Shows the right parts on weapons that are held, worn on the back or put on an armor stand.
    //
    // The game only syncs which item a character holds, so the build of each is synced next to it. A player on the
    // character select screen has no synced data, and an armor stand's holds whole items instead; both use the codes
    // kept here.
    internal class EquippedBuilds : MonoBehaviour {
        private enum Slot { Right, Left, RightBack, LeftBack }

        private static readonly int[] keys = {
            "VAE_right".GetStableHashCode(), "VAE_left".GetStableHashCode(), "VAE_rightBack".GetStableHashCode(), "VAE_leftBack".GetStableHashCode(),
        };

        private readonly ulong[] codes = new ulong[4];
        private readonly GameObject[] instances = new GameObject[4];
        private readonly WeaponAssembler[] weapons = new WeaponAssembler[4];

        private Animator animator;
        private Hold turning;
        private float turned;

        private static EquippedBuilds Of(VisEquipment equipment) {
            return equipment.TryGetComponent(out EquippedBuilds builds) ? builds : equipment.gameObject.AddComponent<EquippedBuilds>();
        }

        private static ulong CodeOf(ItemDrop.ItemData item) => WeaponItems.TryGetBuild(item, out WeaponBuild build) ? build.Code : 0ul;

        private void Set(VisEquipment equipment, Slot slot, ItemDrop.ItemData item) {
            ulong code = CodeOf(item);
            codes[(int)slot] = code;
            ZDO zdo = equipment.m_nview.GetZDO();
            if (zdo != null && equipment.m_nview.IsOwner() && zdo.GetLong(keys[(int)slot], 0L) != (long)code) {
                zdo.Set(keys[(int)slot], (long)code);
            }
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
            ulong code = zdo != null ? (ulong)zdo.GetLong(keys[i], 0L) : codes[i];
            if (code != weapons[i].Shown && WeaponBuild.TryFromCode(code, out WeaponBuild build)) { weapons[i].Show(build, carried: zdo != null, leftHand: slot == Slot.Left); }
        }

        // The game puts what is held straight into the hand. Everyone sees the animation, so each game can turn the weapons of
        // others by itself.
        private void Turn(VisEquipment equipment) {
            if (HoldOf(Slot.RightBack) is Hold back) { weapons[(int)Slot.RightBack].transform.localRotation = back.OnBack; }
            Hold hold = HoldOf(Slot.Right);
            if (hold != turning) {
                turning = hold;
                turned = hold?.Rest ?? 0f;
            }
            if (hold == null) { return; }
            float goal = hold.Rest;
            if (equipment.m_isArmorStand == false) {
                if (animator == null) { animator = equipment.m_visual.GetComponentInChildren<Animator>(); }
                AnimatorStateInfo playing = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
                goal = hold.For(playing.shortNameHash);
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
                builds.Set(visEq, Slot.Left, __instance.m_leftItem);
                builds.Set(visEq, Slot.RightBack, __instance.m_hiddenRightItem);
                builds.Set(visEq, Slot.LeftBack, __instance.m_hiddenLeftItem);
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
                EquippedBuilds builds = Of(__instance.m_visEquipment);
                builds.codes[(int)slot] = SavedCode(__instance.m_nview.GetZDO(), index, itemHash);
                builds.Refresh(__instance.m_visEquipment);
            }
        }

        [HarmonyPatch(typeof(ItemStand), nameof(ItemStand.SetVisualItem), typeof(int), typeof(int), typeof(int), typeof(int))]
        private static class ItemStand_SetVisualItem {
            private static void Postfix(ItemStand __instance, int itemHash) {
                if (__instance.m_visualItem == null || __instance.m_visualItem.TryGetComponent(out WeaponAssembler weapon) == false) { return; }
                if (WeaponBuild.TryFromCode(SavedCode(__instance.m_nview.GetZDO(), -1, itemHash), out WeaponBuild build)) { weapon.Show(build); }
            }
        }

        private static ulong SavedCode(ZDO zdo, int index, int itemHash) {
            if (zdo == null || itemHash == 0 || WeaponItems.IsOurs(ObjectDB.instance.GetItemPrefab(itemHash)) == false) { return 0ul; }
            ItemDrop.ItemData item = new ItemDrop.ItemData { m_dropPrefab = ObjectDB.instance.GetItemPrefab(itemHash) };
            ItemDrop.LoadFromZDO(item, zdo, index);
            return CodeOf(item);
        }
    }
}
