using BepInEx.Bootstrap;
using HarmonyLib;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // A one-handed weapon in each hand. Reworked from RustyMods' DualWielder.
    //
    // The second weapon sits in the game's left hand slot, as a shield does, so saving, sheathing and syncing it are the
    // game's own. A mark on the item says it belongs there, as the game puts every weapon in the right hand.
    internal static class DualWield {
        internal const string PathOfValheiman = "treextr.pathofvalheiman";
        private const string OffHandMark = "VAE_offhand";

        private static readonly string[] otherMods = { "org.bepinex.plugins.dualwield", "RustyMods.DualWielder" };
        private static bool? alone;

        internal static bool Enabled => ValConfig.DualWielding.Value && Alone;

        // Asked once a player is in a world, as mods that load after this one are not known before that.
        private static bool Alone {
            get {
                if (alone == null) {
                    string other = otherMods.FirstOrDefault(Chainloader.PluginInfos.ContainsKey);
                    alone = other == null;
                    if (other != null) { Logger.LogWarning($"{Chainloader.PluginInfos[other].Metadata.Name} is installed, so dual wielding is left to it."); }
                }
                return alone.Value;
            }
        }

        // Spears, torches and tankards are one-handed too, but are not held or swung like these.
        internal static bool Fits(ItemDrop.ItemData item) {
            if (item == null) { return false; }
            ItemDrop.ItemData.SharedData shared = item.m_shared;
            // What is thrown would lose its throw to the secondary of a pair.
            if (shared.m_secondaryAttack.m_attackProjectile != null) { return false; }
            return shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon
                && shared.m_skillType is Skills.SkillType.Swords or Skills.SkillType.Axes or Skills.SkillType.Clubs or Skills.SkillType.Knives or Skills.SkillType.Unarmed
                // The game's knives stand like bare hands.
                && shared.m_animationState is ItemDrop.ItemData.AnimationState.OneHanded or ItemDrop.ItemData.AnimationState.Knives or ItemDrop.ItemData.AnimationState.Unarmed
                // The butcher knife only cuts what is tamed.
                && shared.m_tamedOnly == false
                && IsMelee(shared.m_attack);
        }

        internal static bool IsMelee(Attack attack) => attack.m_attackType is Attack.AttackType.Horizontal or Attack.AttackType.Vertical;

        // Two weapons, not two made as one item, which stay usable whatever the setting and beside any other mod.
        private static bool HoldsTwo(Humanoid character) => Fits(character.m_leftItem) && Fits(character.m_rightItem) && Enabled;

        private static bool HoldsPair(Humanoid character) => WeaponItems.TryGetBuild(character.m_rightItem, out WeaponBuild build) && build.Dual;

        internal static bool Holds(Humanoid character) => HoldsPair(character) || HoldsTwo(character);

        // What the left hand swings: the second weapon, or the one item that is in both hands.
        internal static ItemDrop.ItemData OffHandOf(Humanoid character) => HoldsPair(character) ? character.m_rightItem : Fits(character.m_leftItem) ? character.m_leftItem : null;

        // One on each hand. The game's own are a pair in one item.
        internal static bool HoldsFists(Humanoid character) => Holds(character) && IsFist(OffHandOf(character)) && IsFist(character.m_rightItem);

        private static bool IsFist(ItemDrop.ItemData item) => item?.m_shared.m_skillType == Skills.SkillType.Unarmed;

        private static bool IsMarked(ItemDrop.ItemData item) => item.m_customData.ContainsKey(OffHandMark);

        private static void Mark(ItemDrop.ItemData item, bool offHand) {
            if (offHand) { item.m_customData[OffHandMark] = "1"; } else { item.m_customData.Remove(OffHandMark); }
        }

        private static bool KeyHeld {
            get {
                if (ZInput.GetKey(ValConfig.OffHandKey.Value, logWarning: false)) { return true; }
                string button = ValConfig.PadButtonName(ValConfig.OffHandButton.Value);
                return button != null && ZInput.GetButton(button);
            }
        }

        // Equipping takes a moment, so the hand is settled here, when the player asks for it, and not when it happens.
        [HarmonyPatch(typeof(Player), nameof(Player.ToggleEquipped))]
        private static class Player_ToggleEquipped {
            private static bool Prefix(Player __instance, ItemDrop.ItemData item, ref bool __result) {
                if (Fits(item) == false || Enabled == false || __instance.InAttack()) { return true; }
                if (__instance.IsItemEquiped(item)) {
                    if (item == __instance.m_leftItem || KeyHeld == false || HoldsTwo(__instance) == false) { return true; }
                    SwapHands(__instance);
                    __result = true;
                    return false;
                }
                Mark(item, offHand: Fits(__instance.m_rightItem) && KeyHeld != FillsFreeHand(__instance, item));
                return true;
            }
        }

        // Whether a weapon goes to the free hand without the key: by the setting, and always the second of two fist weapons.
        private static bool FillsFreeHand(Player player, ItemDrop.ItemData item) {
            return player.m_leftItem == null && (ValConfig.FillOffHand.Value || (IsFist(item) && IsFist(player.m_rightItem)));
        }

        internal enum KeyUse { None, OffHand, MainHand, Swap }

        // What using this weapon with the key held would do.
        internal static KeyUse UseWithKey(Player player, ItemDrop.ItemData weapon) {
            if (Enabled == false || Fits(player.m_rightItem) == false || Fits(weapon) == false || weapon == player.m_leftItem) { return KeyUse.None; }
            if (weapon == player.m_rightItem) { return Fits(player.m_leftItem) ? KeyUse.Swap : KeyUse.None; }
            return FillsFreeHand(player, weapon) ? KeyUse.MainHand : KeyUse.OffHand;
        }

        // How to hold two single weapons of a type, for whoever is about to make two as one item. Empty where nobody can.
        internal static string HowTo(WeaponType type) {
            if (Enabled == false) { return ""; }
            if (type == WeaponType.Fist || ValConfig.FillOffHand.Value) { return Localization.instance.Localize("$vae_dual_note_free"); }
            string button = ZInput.IsGamepadActive() ? ValConfig.PadButtonName(ValConfig.OffHandButton.Value) : null;
            return Localization.instance.Localize("$vae_dual_note", button == null ? ZInput.KeyCodeToDisplayName(ValConfig.OffHandKey.Value) : ZInput.instance.GetBoundKeyString(button));
        }

        private static void SwapHands(Player player) {
            (player.m_rightItem, player.m_leftItem) = (player.m_leftItem, player.m_rightItem);
            Mark(player.m_rightItem, offHand: false);
            Mark(player.m_leftItem, offHand: true);
            player.SetupEquipment();
            player.m_zanim.SetTrigger("equip_hip");
        }

        // The game does the equipping, and decides whether it can be done, with the weapon of the other hand put aside so
        // that it does not take that off.
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipItem))]
        private static class Humanoid_EquipItem {
            internal struct Aside {
                internal bool ToOffHand, Any;
                internal ItemDrop.ItemData Weapon;
            }

            // First, so that the marked weapon goes where the player asked for: with one of its perks, Path of Valheiman too
            // puts a weapon aside here to pair it.
            [HarmonyPriority(Priority.First)]
            private static void Prefix(Humanoid __instance, ItemDrop.ItemData item, out Aside __state) {
                __state = default;
                if (__instance.IsPlayer() == false || item == null || __instance.IsItemEquiped(item) || Enabled == false) { return; }
                // Marked while the right hand held a weapon that it has since put down for a bow or a shield. With both hands
                // empty a world is loading or hands are drawn, and the main weapon may be yet to come.
                if (__instance.m_rightItem == null && __instance.m_leftItem != null && IsMarked(item)) { Mark(item, offHand: false); }
                if (Fits(item) && IsMarked(item)) {
                    __state = new Aside { Any = true, ToOffHand = true, Weapon = __instance.m_rightItem };
                    __instance.m_rightItem = null;
                } else if (Fits(__instance.m_leftItem) && (Fits(item) || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch)) {
                    __state = new Aside { Any = true, Weapon = __instance.m_leftItem };
                    __instance.m_leftItem = null;
                }
            }

            private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, bool __result, Aside __state) {
                if (__state.Any == false) { return; }
                if (__state.ToOffHand) {
                    if (__result) {
                        __instance.UnequipItem(__instance.m_leftItem);
                        __instance.m_leftItem = item;
                    }
                    __instance.m_rightItem = __state.Weapon;
                    // Nothing else leaves a hand free for this one.
                    if (__result && Fits(__state.Weapon) == false) { __instance.UnequipItem(__state.Weapon); }
                } else if (__instance.m_leftItem == null) {
                    __instance.m_leftItem = __state.Weapon;
                } else {
                    // A torch took its place.
                    __state.Weapon.m_equipped = false;
                }
                if (__result) { __instance.SetupEquipment(); }
            }
        }

        // With the right hand's weapon gone, the other one becomes the main weapon. While the player eats, the right hand's
        // weapon is only put away.
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UpdateEquipment))]
        private static class Humanoid_UpdateEquipment {
            private static void Postfix(Humanoid __instance) {
                // Not while another mod does the dual wielding: a weapon it leaves alone in the left hand is its to move.
                if (__instance.m_rightItem != null || __instance.m_leftItem == null || __instance.IsPlayer() == false || __instance.m_hiddenRightItem != null || __instance.InAttack()
                    || Fits(__instance.m_leftItem) == false || Alone == false) { return; }
                Mark(__instance.m_leftItem, offHand: false);
                __instance.m_rightItem = __instance.m_leftItem;
                __instance.m_leftItem = null;
                __instance.SetupEquipment();
            }
        }

        // The game blocks with whatever the left hand holds.
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.GetCurrentBlocker))]
        private static class Humanoid_GetCurrentBlocker {
            private static ItemDrop.ItemData weighed;

            private static void Postfix(Humanoid __instance, ref ItemDrop.ItemData __result) {
                // Epic Loot asks for the blocker while it works out a weapon's block power, which would go round without end.
                if (weighed != null) {
                    if (weighed == __instance.m_rightItem) { __result = weighed; }
                    return;
                }
                if (HoldsTwo(__instance) == false) { return; }
                try {
                    if (BlockPower(__instance, __instance.m_rightItem) > BlockPower(__instance, __instance.m_leftItem)) { __result = __instance.m_rightItem; }
                } finally {
                    weighed = null;
                }
            }

            private static float BlockPower(Humanoid character, ItemDrop.ItemData weapon) {
                weighed = weapon;
                return weapon.GetBlockPower(character.GetSkillFactor(Skills.SkillType.Blocking));
            }
        }

        // Path of Valheiman takes the second weapon from anyone without its perk for two, on entering a world and whenever
        // such a perk changes.
        [HarmonyPatch]
        private static class Grips_Refresh {
            private static bool Prepare() => Chainloader.PluginInfos.ContainsKey(PathOfValheiman) && TargetMethod() != null;
            private static MethodBase TargetMethod() => AccessTools.Method("PassiveTree.Grips:Refresh");
            private static bool Prefix() => Player.m_localPlayer == null || HoldsTwo(Player.m_localPlayer) == false;
        }

        // Last, as Path of Valheiman holds fist weapons like axes, and knives as the game does.
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.SetupAnimationState))]
        private static class Humanoid_SetupAnimationState {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(Humanoid __instance) {
                if (Holds(__instance)) { __instance.SetAnimationState(HoldsFists(__instance) ? __instance.m_rightItem.m_shared.m_animationState : ItemDrop.ItemData.AnimationState.DualAxes); }
            }
        }

        private static bool Fits(int itemHash) {
            GameObject prefab = itemHash != 0 ? ObjectDB.instance.GetItemPrefab(itemHash) : null;
            return prefab != null && Fits(prefab.GetComponent<ItemDrop>().m_itemData);
        }

        // As Holds, for any player nearby, of whom only the looks are known.
        internal static bool Shows(VisEquipment equipment) => Fits(equipment.m_currentLeftItemHash) && (Alone || EquippedBuilds.HasPair(equipment, onBack: false));

        // Runs for every player nearby, from the animation's own events. The game only does the right hand's trail.
        [HarmonyPatch(typeof(VisEquipment), nameof(VisEquipment.SetWeaponTrails))]
        private static class VisEquipment_SetWeaponTrails {
            private static void Postfix(VisEquipment __instance, bool enabled) {
                if (__instance.m_isPlayer == false || __instance.m_useAllTrails || __instance.m_leftItemInstance == null || Shows(__instance) == false) { return; }
                foreach (MeleeWeaponTrail trail in __instance.m_leftItemInstance.GetComponentsInChildren<MeleeWeaponTrail>()) { trail.Emit = enabled; }
            }
        }

        // The game hangs every one-handed weapon in the same place, knives on the hip and the others on the back. The second
        // knife hangs on the other hip, and any other second weapon crosses the first.
        [HarmonyPatch(typeof(VisEquipment), nameof(VisEquipment.AttachBackItem))]
        private static class VisEquipment_AttachBackItem {
            private static void Postfix(VisEquipment __instance, GameObject __result, int hash, bool rightHand) {
                if (rightHand || __result == null || Fits(hash) == false || (Alone == false && EquippedBuilds.HasPair(__instance, onBack: true) == false)) { return; }
                Transform taken = __result.transform.parent;
                if (taken == __instance.m_backMelee) {
                    __result.transform.SetParent(Beside(taken, "VAE_backMeleeLeft", new Vector3(-0.00207f, 0.00451f, -0.00187f), Quaternion.Euler(123.57f, -82.526f, 86.67f)), false);
                } else if (taken == __instance.m_backTool) {
                    Vector3 at = taken.localPosition;
                    Quaternion turn = taken.localRotation;
                    Quaternion mirrored = new Quaternion(turn.x, -turn.y, -turn.z, turn.w) * Quaternion.Euler(0f, 0f, 180f);
                    __result.transform.SetParent(Beside(taken, "VAE_backToolLeft", new Vector3(-at.x, at.y, at.z), mirrored), false);
                }
            }

            private static Transform Beside(Transform taken, string name, Vector3 at, Quaternion turn) {
                Transform joint = taken.parent.Find(name);
                if (joint == null) {
                    joint = new GameObject(name).transform;
                    joint.SetParent(taken.parent, false);
                    joint.localPosition = at;
                    joint.localRotation = turn;
                    joint.localScale = taken.localScale;
                }
                return joint;
            }
        }
    }
}
