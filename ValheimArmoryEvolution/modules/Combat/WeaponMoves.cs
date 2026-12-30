using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // Fights with the moveset of what the player holds instead of the weapon's own attacks.
    //
    // Only the player's own game does this. The others see it through what the game already syncs: the animation trigger
    // and the speed it plays at. Every attack state can follow any other, so a combo may mix animations; SwingBlend smooths the joins.
    internal static class WeaponMoves {
        private const float LongestPause = 0.2f;
        // From a hit until the second swing of the same attack begins, in seconds at the game's own speed.
        private const float ThenAfter = 0.12f;
        // Between the strikes of a swing that has more than one: as long as the game stops for at a hit.
        private const float AgainAfter = 0.15f;

        private sealed class Strike {
            internal Moveset Moveset;
            internal Swing Swing;
            // Place in the combo, or -1 for the secondary.
            internal int At;
            // The same item twice for two made as one. No left one where that hand holds nothing to swing.
            internal ItemDrop.ItemData Right, Left;
            // The one of the two that the game attacks with: its damage, stamina, skill and wear.
            internal ItemDrop.ItemData Weapon;
            // The second weapon's own attack, where a swing also lands with that.
            internal Attack Attack, OffHand;
            internal Attack Own => At < 0 ? Weapon.m_shared.m_secondaryAttack : Weapon.m_shared.m_attack;
            internal bool Playing;
            internal bool Followed;
            internal int Hits;
            internal float HitAt;
            internal int Again;
            internal float StruckAt;
        }

        // The one being started, and the last one that did.
        private static Strike starting, current;
        // Whether what strikes is a swing's second strike, or one after that.
        internal static bool IsAgain { get; private set; }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
        private static class Humanoid_StartAttack {
            private static void Prefix(Humanoid __instance, bool secondaryAttack) {
                if (__instance != Player.m_localPlayer || MovesetSettings.Of(__instance) is not Moveset moveset) { return; }
                int at = secondaryAttack ? -1 : NextInCombo(__instance, moveset);
                Strike strike = new Strike {
                    Moveset = moveset, At = at, Swing = secondaryAttack ? moveset.Secondary : moveset.Combo[at],
                    Right = __instance.m_rightItem, Left = DualWield.OffHandOf(__instance),
                };
                strike.Weapon = strike.Swing.Hands == Hands.Off && strike.Left != null ? strike.Left : strike.Right;
                // One that throws, shoots or slams stays what it is, unless it is what the weapon was forged with: Path of
                // Valheiman gives weapons secondaries of its own.
                if (DualWield.IsMelee(strike.Own) == false && WeaponCompiler.IsForged(strike.Weapon, strike.Own) == false) { return; }
                starting = strike;
            }

            private static void Finalizer() => starting = null;
        }

        // A lunge carries as far as its animation does; what the spear's parts add to that is added here. Only the player's own game
        // moves the player, so the others see it.
        [HarmonyPatch(typeof(Character), nameof(Character.AddRootMotion))]
        private static class Character_AddRootMotion {
            private static void Prefix(Character __instance, ref Vector3 vel) {
                if (current == null || current.At >= 0 || __instance != Player.m_localPlayer || Player.m_localPlayer.m_currentAttack != current.Attack) { return; }
                if (WeaponItems.TryGetBuild(current.Weapon, out WeaponBuild build) && build.Definition is MeleeWeapon { Lunges: true }) {
                    float further = WeaponCompiler.Get(build).Style.LungeDistance;
                    vel = new Vector3(vel.x * further, vel.y, vel.z * further);
                }
            }
        }

        // On a slope a lunge ends above or below who it is meant for, past what the game's level sweeps reach.
        [HarmonyPatch(typeof(Attack), nameof(Attack.DoMeleeAttack))]
        private static class Attack_DoMeleeAttack {
            private const float Further = 1.5f, Lunge = 1f, Body = 2f;
            private static readonly int solid = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");

            private static void Prefix(Attack __instance) {
                if (current == null || current.At >= 0 || __instance != current.Attack || OwnMoves.Has(current.Swing.Animation) == false || OwnMoves.Way(current.Swing.Animation) < Lunge) { return; }
                Transform wielder = __instance.m_character.transform;
                float feet = wielder.position.y, from = __instance.GetAttackOrigin().position.y + __instance.m_attackHeight, ray = __instance.m_attackRayWidth;
                float lowest = from + Mathf.Min(0f, __instance.m_attackHeightChar1) - ray, highest = from + ray, nearest = float.MaxValue;
                foreach (Character enemy in Character.GetAllCharacters()) {
                    if (enemy == __instance.m_character || enemy.IsDead() || BaseAI.IsEnemy(__instance.m_character, enemy) == false) { continue; }
                    Bounds body = enemy.GetCollider().bounds;
                    bool below = body.max.y < lowest;
                    if (below ? body.max.y < feet - Further : body.min.y <= highest || body.min.y > feet + Body + Further) { continue; }
                    Vector3 way = enemy.transform.position - wielder.position;
                    way.y = 0f;
                    float distance = way.magnitude;
                    if (distance >= nearest || distance - body.extents.x > __instance.m_attackRange || Vector3.Dot(way, wielder.forward) <= 0f) { continue; }
                    // The part of it that is closest in height, but not its very edge.
                    float height = below ? body.max.y - ray / 2f : body.min.y + ray / 2f;
                    // The game looks for creatures at these heights without minding floors and walls.
                    if (Physics.Linecast(new Vector3(wielder.position.x, from, wielder.position.z), new Vector3(enemy.transform.position.x, height, enemy.transform.position.z), solid)) { continue; }
                    nearest = distance;
                    // The upper of the two sweeps for creatures only. Without a lower one the game makes neither.
                    if (__instance.m_attackHeightChar1 == 0f) { __instance.m_attackHeightChar1 = height - from; } else { __instance.m_attackHeightChar2 = height - from; }
                }
            }
        }

        private static int NextInCombo(Humanoid character, Moveset moveset) {
            bool follows = current != null && current.At >= 0 && current.Attack == (character.m_currentAttack ?? character.m_previousAttack)
                && current.Moveset == moveset && current.Right == character.m_rightItem && current.Left == DualWield.OffHandOf(character)
                && character.m_timeSinceLastAttack <= LongestPause;
            return follows ? current.Attack.m_nextAttackChainLevel % moveset.Combo.Count : 0;
        }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.GetCurrentWeapon))]
        private static class Humanoid_GetCurrentWeapon {
            private static void Postfix(Humanoid __instance, ref ItemDrop.ItemData __result) {
                if (starting != null && __result == starting.Right && __instance == Player.m_localPlayer) { __result = starting.Weapon; }
            }
        }

        [HarmonyPatch(typeof(Attack), nameof(Attack.Start))]
        private static class Attack_Start {
            // Last, as Path of Valheiman swings every pair like two axes.
            [HarmonyPriority(Priority.Last)]
            private static void Prefix(Attack __instance, Humanoid character, ItemDrop.ItemData weapon) {
                if (starting == null || character != Player.m_localPlayer || IsOwn(__instance, weapon) == false) { return; }
                starting.Attack = __instance;
                Apply(__instance, weapon, starting);
                // Without chain levels the game uses the trigger as it is, without a number behind it.
                __instance.m_attackChainLevels = 0;
            }

            // Epic Loot starts attacks of its own here: the spells of its Hexen form, and the throw of a weapon that has none.
            private static bool IsOwn(Attack attack, ItemDrop.ItemData weapon) {
                return weapon == starting.Weapon && attack.m_attackType == starting.Own.m_attackType && attack.m_attackProjectile == starting.Own.m_attackProjectile;
            }

            private static void Postfix(Attack __instance, bool __result) {
                if (__result == false || starting == null || starting.Attack != __instance) { return; }
                SetLevels(__instance, starting);
                if (starting.Swing.Hands is not (Hands.Main or Hands.Off) && starting.Left != null) { starting.OffHand = OffHandAttack(__instance, starting); }
                current = starting;
            }
        }

        private static void Apply(Attack attack, ItemDrop.ItemData weapon, Strike strike) {
            Swing swing = strike.Swing;
            float sweep = WeaponItems.TryGetBuild(weapon, out WeaponBuild build) ? WeaponCompiler.Get(build).Style.Sweep : 1f;
            attack.m_attackAnimation = swing.Animation;
            attack.m_damageMultiplier *= swing.Damage;
            attack.m_attackStamina *= swing.Stamina;
            attack.m_staggerMultiplier *= swing.Stagger;
            attack.m_forceMultiplier *= swing.Knockback;
            attack.m_attackRange += swing.Range;
            attack.m_attackAngle = Mathf.Min(360f, (swing.Angle > 0f ? swing.Angle : attack.m_attackAngle) * sweep);
            if (swing.Overhead != null) { attack.m_attackType = swing.Overhead.Value ? Attack.AttackType.Vertical : Attack.AttackType.Horizontal; }
            if (swing.Radius > 0f) { Smash(attack, swing.Radius * sweep, onRock: build.Type == WeaponType.Pickaxe); }
            attack.m_raiseSkillAmount /= Mathf.Max(1, swing.Strikes);
            attack.m_currentAttackCainLevel = Mathf.Max(0, strike.At);
        }

        // As the game's sledge does: everything within the radius of a spot on the ground ahead is hit, and the sledge's crash
        // is made there. Camera shakes don't add up, so the weapon's own doesn't matter.
        // onRock: stone chips in place of the sledge's flash, which is as wide as the sledge's own slam.
        private static void Smash(Attack attack, float radius, bool onRock) {
            attack.m_attackType = Attack.AttackType.Area;
            attack.m_attackRayWidth = radius;
            attack.m_attackHeight = attack.m_attackHeightChar1 = 0f;
            ItemDrop.ItemData.SharedData sledge = ObjectDB.instance.GetItemPrefab("SledgeIron").GetComponent<ItemDrop>().m_itemData.m_shared;
            IEnumerable<EffectList.EffectData> crash = sledge.m_triggerEffect.m_effectPrefabs.Concat(Slam(sledge).m_triggerEffect.m_effectPrefabs);
            if (onRock) { crash = crash.Where(effect => effect.m_prefab.name != "vfx_sledge_iron_hit").Append(new EffectList.EffectData { m_prefab = ZNetScene.instance.GetPrefab("vfx_RockDestroyed") }); }
            attack.m_triggerEffect = new EffectList { m_effectPrefabs = crash.ToArray() };
        }

        // Valheim Armory may already have made the game's sledge slam its secondary, and moved its crash from the weapon onto it.
        internal static Attack Slam(ItemDrop.ItemData.SharedData sledge) =>
            sledge.m_secondaryAttack.m_attackType == Attack.AttackType.Area ? sledge.m_secondaryAttack : sledge.m_attack;

        private static void SetLevels(Attack attack, Strike strike) {
            if (strike.At < 0) { return; }
            attack.m_attackChainLevels = strike.Moveset.Combo.Count;
            if (strike.At == strike.Moveset.Combo.Count - 1) { Even(attack); }
        }

        // The game multiplies the damage of a combo's last swing by itself: one that strikes along an arc always by two, whatever
        // its multiplier says, and only a slam by that.
        internal static void Even(Attack attack) {
            if (attack.m_attackChainLevels > 1) { attack.m_damageMultiplier /= attack.m_attackType == Attack.AttackType.Area ? Mathf.Max(1f, attack.m_lastChainDamageMultiplier) : 2f; }
        }

        private static Attack OffHandAttack(Attack main, Strike strike) {
            ItemDrop.ItemData.SharedData weapon = strike.Left.m_shared;
            Attack attack = (strike.At < 0 && strike.Left.HaveSecondaryAttack() && DualWield.IsMelee(weapon.m_secondaryAttack) ? weapon.m_secondaryAttack : weapon.m_attack).Clone();
            Apply(attack, strike.Left, strike);
            SetLevels(attack, strike);
            attack.m_character = main.m_character;
            attack.m_baseAI = main.m_baseAI;
            attack.m_body = main.m_body;
            attack.m_zanim = main.m_zanim;
            attack.m_animEvent = main.m_animEvent;
            attack.m_visEquipment = main.m_visEquipment;
            attack.m_weapon = strike.Left;
            return attack;
        }

        [HarmonyPatch(typeof(Attack), nameof(Attack.OnAttackTrigger))]
        private static class Attack_OnAttackTrigger {
            private static bool Prefix(Attack __instance) {
                if (current == null || __instance != current.Attack) { return true; }
                current.StruckAt = Time.time;
                if (IsAgain == false) {
                    (current.HitAt, current.Again) = (Time.time, current.Swing.Strikes - 1);
                    current.Hits++;
                }
                int hit = current.Hits - 1;
                if (current.OffHand == null) { return true; }
                bool both = current.Swing.Hands == Hands.Both;
                bool offHand = (hit % 2 == 1) == (current.Swing.Hands == Hands.MainThenOff);
                if (both || offHand) { current.OffHand.OnAttackTrigger(); }
                return both || offHand == false;
            }
        }

        [HarmonyPatch(typeof(Attack), nameof(Attack.Update))]
        private static class Attack_Update {
            private static void Postfix(Attack __instance) {
                if (current == null || __instance != current.Attack || __instance.m_attackDone) { return; }
                if (current.Playing == false && __instance.m_wasInAttack) {
                    current.Playing = true;
                    __instance.m_animEvent.m_animator.speed = current.Swing.Speed * SwingBlend.Pace(current.Swing.Animation);
                }
                if (current.Swing.Then != null && current.Followed == false && current.Hits > 0 && Time.time - current.HitAt >= ThenAfter / current.Swing.Speed) {
                    current.Followed = true;
                    __instance.m_zanim.SetTrigger(current.Swing.Then);
                    __instance.m_animEvent.m_animator.speed = current.Swing.Speed * SwingBlend.Pace(current.Swing.Then);
                }
                if (current.Again > 0 && Time.time - current.StruckAt >= AgainAfter) { StrikeAgain(__instance); }
                if (current.Swing.NextAfter > 0f && current.Hits > 0 && Time.time - current.HitAt >= current.Swing.NextAfter) { __instance.m_animEvent.Chain(); }
            }
        }

        // It wears the weapon no more than one strike does.
        private static void StrikeAgain(Attack attack) {
            current.Again--;
            float worn = attack.m_weapon.m_durability;
            IsAgain = true;
            try { attack.OnAttackTrigger(); } finally { IsAgain = false; }
            attack.m_weapon.m_durability = worn;
        }

        // With a radius, as a blast's hit has, the game damages every piece of a rock within it, and tells the others so itself.
        [HarmonyPatch(typeof(MineRock5), nameof(MineRock5.Damage))]
        private static class MineRock5_Damage {
            private static void Prefix(MineRock5 __instance, HitData hit) {
                if (current == null || current.Swing.Shatter <= 0f || current.Attack.m_attackDone || hit.m_radius > 0f || hit.GetAttacker() != Player.m_localPlayer) { return; }
                hit.m_radius = current.Swing.Shatter;
                int pieces = Physics.OverlapSphere(hit.m_point, hit.m_radius, MineRock5.m_rayMask).Count(piece => __instance.GetAreaIndex(piece) >= 0);
                // Shared out as the game shares a swing that hits several things.
                if (pieces > 1) { hit.m_damage.Modify(1f / (pieces * 0.75f)); }
            }
        }

        // Some animations let the next swing start sooner than the moveset does.
        [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Chain))]
        private static class CharacterAnimEvent_Chain {
            private static bool Prefix(CharacterAnimEvent __instance) {
                if (current == null || current.Attack.m_attackDone || current.Attack.m_animEvent != __instance || current.Swing.NextAfter <= 0f) { return true; }
                return current.Hits > 0 && Time.time - current.HitAt >= current.Swing.NextAfter;
            }
        }

        // Animations change their own speed along the way.
        [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Speed))]
        private static class CharacterAnimEvent_Speed {
            private static void Prefix(CharacterAnimEvent __instance, ref float speedScale) {
                if (current != null && current.Attack.m_attackDone == false && current.Attack.m_animEvent == __instance) { speedScale *= current.Swing.Speed; }
            }
        }
    }
}
