using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // What is the same for a wand's core whatever it is made of: the kind of blow half its damage is, the moves of its two casts,
    // and what the charged one does and takes beside the plain one.
    internal sealed class WandRule {
        internal HitData.DamageType Blow = HitData.DamageType.Blunt;
        internal string Move, Charged;
        internal int Combo;
        // Of the charged cast's move.
        internal float Pace = 1f;
        internal float ChargedDamage = 2.5f, ChargedCost = 3f;
    }

    internal static class Wands {
        internal static readonly Dictionary<WandCore, WandRule> All = new Dictionary<WandCore, WandRule> {
            { WandCore.Fang, new WandRule { Blow = HitData.DamageType.Pierce, Move = "knife_stab", Combo = 3, Charged = "sword_secondary" } },
            { WandCore.Whip, new WandRule { Blow = HitData.DamageType.Slash, Move = "swing_longsword", Combo = 2, Charged = "swing_longsword1", Pace = 0.4f, ChargedDamage = 1.5f } },
            { WandCore.Maw, new WandRule { Move = "wand_grasp", Charged = "sword_secondary", ChargedDamage = 5f, ChargedCost = 10f } },
            { WandCore.Toad, new WandRule { Move = "throw_bomb", Charged = "mace_secondary", ChargedDamage = 1.8f } },
            { WandCore.Swarm, new WandRule { Move = "swing_longsword", Combo = 2, Charged = "staff_thunder", ChargedDamage = 1f } },
            { WandCore.Fork, new WandRule { Move = "wand_flick", Charged = "sword_secondary" } },
            { WandCore.Thread, new WandRule { Blow = HitData.DamageType.Pierce, Move = "wand_winding", Charged = "sword_secondary", ChargedDamage = 1.5f } },
        };
        // A pool's every second, of the glob's hit. What a fork does to each it jumps to, of the one before.
        private const float PoolShare = 0.3f, JumpShare = 0.65f;
        private const float BreathEvery = 0.25f, AimRange = 16f, JumpRange = 6f;
        internal const float SwarmRange = 24f;

        private static readonly Dictionary<Element, GameObject> small = new Dictionary<Element, GameObject>(), large = new Dictionary<Element, GameObject>(), gathers = new Dictionary<Element, GameObject>(), bolts = new Dictionary<Element, GameObject>();

        private static readonly Dictionary<(WandCore, Element, bool), Attack> attacks = new Dictionary<(WandCore, Element, bool), Attack>();

        internal static Attack AttackOf(WandCore core, Element element, bool charged) => attacks[(core, element, charged)].Clone();

        // Once for each spell, as a weapon is compiled anew with every change of a setting.
        internal static void Create() {
            foreach (Element element in Enum.GetValues(typeof(Element))) {
                small[element] = Tooth(element, large: false);
                large[element] = Tooth(element, large: true);
                gathers[element] = Shown<Gathering>("VAE_wand_gather", element, 0.45f);
                bolts[element] = Shown<ForkBolt>("VAE_wand_bolt", element, 0.5f, bolt => (bolt.Thick, bolt.Pincers, bolt.Branches) = (1.2f, 0.45f, 3));
                foreach (WandCore core in All.Keys) {
                    Attack attack = attacks[(core, element, false)] = Plain(core, element);
                    Shape(attack, core, element, charged: false);
                    Attack strong = attacks[(core, element, true)] = Plain(core, element);
                    (strong.m_attackAnimation, strong.m_attackChainLevels, strong.m_damageMultiplier) = (All[core].Charged, 0, All[core].ChargedDamage);
                    Shape(strong, core, element, charged: true);
                    strong.m_startEffect = With(strong.m_startEffect, gathers[element]);
                }
            }
        }

        private static Attack Plain(WandCore core, Element element) {
            Attack attack = WeaponItems.SharedOf("StaffFireball").m_attack.Clone();
            attack.m_attackAnimation = All[core].Move;
            attack.m_attackChainLevels = All[core].Combo;
            attack.m_attackRandomAnimations = 0;
            attack.m_speedFactor = 0.5f;
            attack.m_speedFactorRotation = 1f;
            attack.m_attackRange = 0.8f;
            attack.m_attackHeight = 1.4f;
            attack.m_startEffect = Spells.Of(attack.m_startEffect, element);
            attack.m_triggerEffect = Spells.Of(attack.m_triggerEffect, element);
            attack.m_burstEffect = Spells.Of(attack.m_burstEffect, element);
            return attack;
        }

        private static void Shape(Attack attack, WandCore core, Element element, bool charged) {
            switch (core) {
                case WandCore.Fang:
                    attack.m_attackProjectile = charged ? large[element] : small[element];
                    (attack.m_projectileVel, attack.m_projectileAccuracy) = (charged ? 45f : 34f, 0f);
                    break;
                case WandCore.Whip:
                    attack.m_attackType = Attack.AttackType.Horizontal;
                    (attack.m_attackRange, attack.m_attackAngle, attack.m_attackHeight, attack.m_attackRayWidth) = (charged ? 6.5f : 5f, charged ? 200f : 120f, 1f, 0.35f);
                    attack.m_maxYAngle = 30f;
                    attack.m_lowerDamagePerHit = charged == false;
                    attack.m_hitTerrain = false;
                    attack.m_triggerEffect = With(attack.m_triggerEffect, Shown<Lash>(charged ? "VAE_wand_lash_large" : "VAE_wand_lash", element, 0.8f, lash => (lash.Range, lash.Angle) = (attack.m_attackRange, attack.m_attackAngle)));
                    break;
                case WandCore.Maw:
                    // Each burst is a breath, which FireProjectileBurst below makes a swing of.
                    (attack.m_attackRange, attack.m_attackAngle, attack.m_attackHeight, attack.m_attackRayWidth) = (charged ? 7f : 4.5f, charged ? 50f : 36f, 1.2f, 0.4f);
                    attack.m_maxYAngle = 60f;
                    attack.m_hitTerrain = false;
                    attack.m_startEffect = new EffectList();
                    attack.m_burstEffect = With(With(new EffectList(), Breath(element, charged)), Shown<Tongues>(charged ? "VAE_wand_tongues_large" : "VAE_wand_tongues", element, charged ? 0.8f : 0.4f, tongues => (tongues.Range, tongues.Count) = charged ? (7f, 14) : (4.5f, 4)));
                    if (charged) {
                        (attack.m_perBurstResourceUsage, attack.m_projectileBursts) = (false, 1);
                        break;
                    }
                    attack.m_perBurstResourceUsage = true;
                    (attack.m_projectileBursts, attack.m_burstInterval) = (999, BreathEvery);
                    break;
                case WandCore.Toad:
                    attack.m_attackProjectile = Glob(element, charged);
                    (attack.m_projectileVel, attack.m_projectileAccuracy, attack.m_launchAngle) = (17f, 0f, -14f);
                    break;
                case WandCore.Swarm:
                    attack.m_attackProjectile = Spark(element);
                    (attack.m_projectiles, attack.m_projectileVel, attack.m_projectileAccuracy) = (charged ? 8 : 3, 10f, charged ? 40f : 22f);
                    break;
                case WandCore.Fork:
                case WandCore.Thread:
                    attack.m_attackProjectile = null;
                    break;
            }
        }

        internal static EffectList With(EffectList effects, GameObject prefab) =>
            new EffectList { m_effectPrefabs = effects.m_effectPrefabs.Append(new EffectList.EffectData { m_prefab = prefab, m_enabled = true, m_variant = -1 }).ToArray() };

        private static GameObject Bolt(Element element) {
            GameObject prefab = Spells.Of("DvergerStaffIce_projectile", element);
            Projectile projectile = prefab.GetComponent<Projectile>();
            (projectile.m_aoe, projectile.m_gravity) = (0f, 0f);
            return prefab;
        }

        // The third of a combo and the charged one are large.
        private static GameObject Tooth(Element element, bool large) {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab($"VAE_wand_fang_{(large ? "large" : "small")}_{element}", Bolt(element));
            Shape(prefab, element, Missile.Fang, large ? 2f : 1.4f);
            Projectile projectile = prefab.GetComponent<Projectile>();
            projectile.m_aoe = large ? 1.5f : 0f;
            projectile.m_hitEffects = With(new EffectList(), Shown<FangBite>(large ? "VAE_wand_bite_large" : "VAE_wand_bite", element, 0.42f, bite => bite.Radius = large ? 0.85f : 0.45f));
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        // Drawn by us in place of the game's, whose light and sound stay.
        internal static void Shape(GameObject missile, Element element, Missile kind, float size) {
            foreach (Renderer renderer in missile.GetComponentsInChildren<Renderer>(true)) { renderer.enabled = false; }
            MissileShape shape = missile.TryGetComponent(out MissileShape had) ? had : missile.AddComponent<MissileShape>();
            (shape.Element, shape.Kind, shape.Size) = (element, kind, size);
        }

        internal static void Grow(GameObject prefab, float by) {
            prefab.transform.localScale *= by;
            foreach (ParticleSystem particles in prefab.GetComponentsInChildren<ParticleSystem>(true)) {
                ParticleSystem.MainModule main = particles.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            if (prefab.TryGetComponent(out ZNetView view)) { view.m_syncInitialScale = true; }
        }

        private static GameObject Glob(Element element, bool charged) {
            string suffix = charged ? "large" : "small";
            GameObject pool = PrefabManager.Instance.CreateClonedPrefab($"VAE_wand_pool_{suffix}_{element}", Spells.Of("blob_aoe", element));
            Aoe area = pool.GetComponentInChildren<Aoe>(true);
            (area.m_ttl, area.m_hitInterval, area.m_radius) = (4f, 1f, charged ? 3.2f : 2f);
            // Else a friend who walks through it is hurt, and so is who threw it.
            area.m_hitOwner = area.m_hitFriendly = false;
            (area.GetComponent<SpellPiece>().Share, area.GetComponent<SpellPiece>().Lies) = (PoolShare, true);
            pool.AddComponent<Pool>().Spell = "glob";
            LiquidPool liquid = pool.AddComponent<LiquidPool>();
            (liquid.Element, liquid.Radius, liquid.Seconds) = (element, area.m_radius, 4f);
            foreach (ParticleSystem particles in pool.GetComponentsInChildren<ParticleSystem>(true)) {
                particles.Stop();
                ParticleSystem.MainModule main = particles.main;
                if (main.loop) { (main.duration, main.loop) = (4f, false); }
            }
            foreach (Renderer renderer in pool.GetComponentsInChildren<Renderer>(true)) { renderer.enabled = false; }
            PrefabManager.Instance.AddPrefab(pool);

            GameObject glob = PrefabManager.Instance.CreateClonedPrefab($"VAE_wand_glob_{suffix}_{element}", Spells.Of("oozebomb_projectile", element));
            Shape(glob, element, Missile.Glob, charged ? 1.7f : 1f);
            Projectile projectile = glob.GetComponent<Projectile>();
            (projectile.m_spawnOnHit, projectile.m_spawnOnHitChance, projectile.m_ttl) = (pool, 1f, 8f);
            PrefabManager.Instance.AddPrefab(glob);
            return glob;
        }

        internal static GameObject Spark(Element element) {
            GameObject prefab = PrefabManager.Instance.GetPrefab($"VAE_wand_spark_{element}");
            if (prefab != null) { return prefab; }
            prefab = PrefabManager.Instance.CreateClonedPrefab($"VAE_wand_spark_{element}", Bolt(element));
            Shape(prefab, element, Missile.Hornet, 1f);
            Projectile projectile = prefab.GetComponent<Projectile>();
            (projectile.m_ttl, projectile.m_rayRadius) = (3.5f, 0.15f);
            // A bolt's flash, three at once, would hide what they hit.
            projectile.m_hitEffects = Spells.Of("charred_twitcher_projectile", element).GetComponent<Projectile>().m_hitEffects;
            prefab.AddComponent<Homing>();
            TrailRenderer trail = prefab.AddComponent<TrailRenderer>();
            trail.sharedMaterial = WandEffect.Bright;
            Color color = Spells.ColorOf(element);
            (trail.time, trail.startWidth, trail.endWidth, trail.startColor, trail.endColor) = (0.45f, 0.13f, 0f, new Color(color.r, color.g, color.b, 0.8f), new Color(color.r, color.g, color.b, 0f));
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        // The breath of the game's dragon, cut down to what a wand gives out.
        private static GameObject Breath(Element element, bool charged) {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab($"VAE_wand_breath_{(charged ? "large" : "small")}_{element}", Spells.Of("vfx_dragon_coldbreath", element));
            // Drawn as long as a dragon's, it would reach out behind the one who breathes it.
            foreach (ParticleSystemRenderer part in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true)) { if (part.renderMode == ParticleSystemRenderMode.Stretch) { (part.lengthScale, part.velocityScale) = (1f, 0f); } }
            float range = charged ? 7f : 4.5f;
            foreach (ParticleSystem particles in prefab.GetComponentsInChildren<ParticleSystem>(true)) {
                particles.transform.localPosition = Vector3.zero;
                ParticleSystem.MainModule main = particles.main;
                float size = main.startSize.constantMax;
                bool specks = size < 0.2f;
                // The dragon's is white, which dyeing leaves as it is.
                Color color = Spells.ColorOf(element);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(color.r, color.g, color.b, 0.2f), new Color(color.r * 0.8f, color.g * 0.7f, color.b * 0.8f, 0.3f));
                particles.Stop();
                main.duration = charged ? 0.5f : BreathEvery + 0.05f;
                main.startLifetime = specks ? new ParticleSystem.MinMaxCurve(0.4f, 0.8f) : new ParticleSystem.MinMaxCurve(0.35f, 0.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(range * 1.6f, range * 2.4f);
                main.startSize = specks ? new ParticleSystem.MinMaxCurve(0.03f, 0.06f) : new ParticleSystem.MinMaxCurve(range * 0.12f, range * 0.24f);
                ParticleSystem.ShapeModule shape = particles.shape;
                (shape.angle, shape.radius) = (charged ? 20f : 14f, 0.05f);
                ParticleSystem.EmissionModule emission = particles.emission;
                emission.rateOverTime = charged ? 120f : 70f;
            }
            foreach (LightFlicker light in prefab.GetComponentsInChildren<LightFlicker>(true)) {
                light.transform.localPosition = new Vector3(0f, 0f, range * 0.4f);
                (light.m_ttl, light.m_fadeDuration, light.m_fadeInDuration) = (0.4f, 0.2f, 0.05f);
                Light lamp = light.GetComponent<Light>();
                (lamp.range, lamp.shadows) = (range, LightShadows.None);
            }
            prefab.GetComponent<TimedDestruction>().m_timeout = 1.6f;
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        // An effect of our own that every player's game draws for itself.
        internal static GameObject Shown<T>(string name, Element element, float seconds, Action<T> set = null) where T : WandEffect {
            GameObject prefab = PrefabManager.Instance.CreateEmptyPrefab($"{name}_{element}");
            foreach (Component plain in prefab.GetComponents<Component>().Where(one => one is MeshFilter or Renderer or Collider)) { UnityEngine.Object.DestroyImmediate(plain); }
            prefab.GetComponent<ZNetView>().m_persistent = false;
            T effect = prefab.AddComponent<T>();
            effect.Element = element;
            effect.Color = Spells.ColorOf(element);
            effect.Seconds = seconds;
            set?.Invoke(effect);
            TimedDestruction end = prefab.AddComponent<TimedDestruction>();
            (end.m_timeout, end.m_triggerOnAwake) = (seconds + 0.2f, true);
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        // Null for anything but a wand.
        private static WeaponBuild? Of(ItemDrop.ItemData item) => item != null && WeaponItems.TryGetBuild(item, out WeaponBuild build) && build.Definition is WandWeapon ? build : (WeaponBuild?)null;
        private static WandCore CoreOf(WeaponBuild build) => ((WandWeapon)build.Definition).CoreOf(build);
        private static bool IsCharged(Attack attack, WandCore core) => attack.m_attackAnimation == All[core].Charged;
        private static bool breathing;

        [HarmonyPatch(typeof(Attack), nameof(Attack.Start))]
        private static class Attack_Start {
            private static void Postfix(Attack __instance, bool __result) {
                if (__result && __instance.m_attackType == Attack.AttackType.Horizontal && __instance.m_currentAttackCainLevel == __instance.m_attackChainLevels - 1 && Of(__instance.m_weapon) != null) { WeaponMoves.Even(__instance); }
            }
        }

        [HarmonyPatch(typeof(Attack), nameof(Attack.FireProjectileBurst))]
        private static class Attack_FireProjectileBurst {
            private static bool Prefix(Attack __instance) {
                if (Of(__instance.m_weapon) is not WeaponBuild build) { return true; }
                WandCore core = CoreOf(build);
                Element element = StaffWeapon.ElementOf(build);
                bool charged = IsCharged(__instance, core);
                switch (core) {
                    case WandCore.Fang when charged == false && __instance.m_currentAttackCainLevel == 2:
                        __instance.m_attackProjectile = large[element];
                        __instance.m_damageMultiplier = 1.5f;
                        return true;
                    case WandCore.Maw: Breathe(__instance); return false;
                    case WandCore.Fork: Strike(__instance, element, charged ? 4 : 2); return false;
                    case WandCore.Thread: Threads.Tie(__instance, element, charged); return false;
                    default: return true;
                }
            }
        }

        // Stands still with the wand held out for as long as the button is held, then the rest of the move plays.
        private static Attack held;

        private static void Release() {
            if (held == null) { return; }
            held.m_projectileBurstsFired = held.m_projectileBursts;
            held.m_animEvent.Speed(1f);
            held = null;
        }

        [HarmonyPatch(typeof(Attack), nameof(Attack.Update))]
        private static class Attack_Update {
            private static void Prefix(Attack __instance, out bool __state) => __state = __instance.m_wasInAttack;
            private static void Postfix(Attack __instance, bool __state) {
                if (held == __instance && __instance.m_character.m_attackHold == false) { Release(); }
                if (__state == false && __instance.m_wasInAttack && Pace(__instance) < 1f) { __instance.m_animEvent.Speed(1f); }
            }
        }

        [HarmonyPatch(typeof(Attack), nameof(Attack.Stop))]
        private static class Attack_Stop {
            private static void Prefix(Attack __instance) { if (held == __instance) { Release(); } }
        }

        // Moves change their own speed along the way.
        [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Speed))]
        private static class CharacterAnimEvent_Speed {
            private static void Prefix(CharacterAnimEvent __instance, ref float speedScale) {
                Attack attack = Player.m_localPlayer?.m_currentAttack;
                if (attack != null && attack.m_attackDone == false && attack.m_animEvent == __instance) { speedScale *= Pace(attack); }
            }
        }

        private static float Pace(Attack attack) => Of(attack.m_weapon) is WeaponBuild build && IsCharged(attack, CoreOf(build)) ? All[CoreOf(build)].Pace : 1f;

        // The game takes the eitr of the first attack for the second too.
        [HarmonyPatch(typeof(Attack), nameof(Attack.GetAttackEitr), new Type[0])]
        private static class Attack_GetAttackEitr {
            private static void Postfix(Attack __instance, ref float __result) {
                if (__result > 0f && Of(__instance.m_weapon) is WeaponBuild build && IsCharged(__instance, CoreOf(build))) { __result *= All[CoreOf(build)].ChargedCost; }
            }
        }

        private static void Breathe(Attack attack) {
            if (attack.m_perBurstResourceUsage) {
                if (held != attack) {
                    held = attack;
                    // The game sets anything slower than 0.01 back to full speed.
                    attack.m_animEvent.Speed(0.012f);
                }
                attack.m_character.m_lastCombatTimer = 0f;
                float stamina = attack.GetAttackStamina(), eitr = attack.GetAttackEitr();
                if (attack.m_character.HaveStamina(stamina) == false || attack.m_character.HaveEitr(eitr) == false) { attack.Stop(); return; }
                attack.m_character.UseStamina(stamina);
                attack.m_character.UseEitr(eitr);
            }
            Vector3 from = WandAssembler.TipOf(attack.m_character);
            Vector3 way = attack.m_character.GetAimDir(from);
            attack.m_burstEffect.Create(from + way * 0.1f, Quaternion.LookRotation(way));
            breathing = true;
            try { attack.DoMeleeAttack(); } finally { breathing = false; }
        }

        // The game stops for a moment at every blow.
        [HarmonyPatch(typeof(Character), nameof(Character.FreezeFrame))]
        private static class Character_FreezeFrame {
            private static bool Prefix() => breathing == false;
        }

        private static void Strike(Attack attack, Element element, int jumps) {
            Humanoid caster = attack.m_character;
            Vector3 from = WandAssembler.TipOf(caster);
            Character target = Aimed(caster, out Vector3 end);
            if (target == null) {
                Draw(element, from, end);
                return;
            }
            float share = 1f;
            List<Character> struck = new List<Character>();
            for (int i = 0; i <= jumps && target != null; i++) {
                Draw(element, from, target.GetCenterPoint());
                Hit(attack, target, from, share);
                struck.Add(target);
                from = target.GetCenterPoint();
                share *= JumpShare;
                target = Targets(caster, from, JumpRange).Where(one => struck.Contains(one) == false).OrderBy(one => Vector3.Distance(one.GetCenterPoint(), from)).FirstOrDefault();
            }
            caster.RaiseSkill(attack.m_weapon.m_shared.m_skillType, attack.m_raiseSkillAmount);
        }

        // Whom a wand is held at, or null and where what it casts ends.
        internal static Character Aimed(Humanoid caster, out Vector3 end) {
            Vector3 eye = caster.GetEyePoint(), way = caster.GetAimDir(eye);
            Character target = Targets(caster, eye, AimRange).Where(one => Off(one, eye, way) <= 7f + Mathf.Atan2(one.GetRadius(), Vector3.Distance(eye, one.GetCenterPoint())) * Mathf.Rad2Deg)
                .OrderBy(one => Off(one, eye, way)).FirstOrDefault();
            end = target != null ? target.GetCenterPoint() : Physics.Raycast(eye, way, out RaycastHit hit, AimRange * 0.7f, Targeting.Solid) ? hit.point : eye + way * AimRange * 0.7f;
            return target;
        }

        private static float Off(Character one, Vector3 from, Vector3 way) => Vector3.Angle(way, one.GetCenterPoint() - from);

        internal static IEnumerable<Character> Targets(Character caster, Vector3 from, float range) => Targeting.Foes(caster)
            .Where(one => Vector3.Distance(one.GetCenterPoint(), from) - one.GetRadius() <= range && Targeting.Clear(from, one.GetCenterPoint()));

        private static void Draw(Element element, Vector3 from, Vector3 to) {
            GameObject bolt = UnityEngine.Object.Instantiate(bolts[element], from, Quaternion.identity);
            bolt.GetComponent<ZNetView>().GetZDO().Set(ForkBolt.End, to);
        }

        internal static void Hit(Attack attack, Character target, Vector3 from, float share) {
            ItemDrop.ItemData weapon = attack.m_weapon;
            HitData hit = new HitData {
                m_point = target.GetCenterPoint(), m_dir = (target.GetCenterPoint() - from).normalized, m_pushForce = weapon.m_shared.m_attackForce * attack.m_forceMultiplier, m_ranged = true,
                m_backstabBonus = weapon.m_shared.m_backstabBonus, m_staggerMultiplier = attack.m_staggerMultiplier, m_skill = weapon.m_shared.m_skillType, m_hitType = HitData.HitType.PlayerHit,
                m_skillLevel = attack.m_character.GetSkillLevel(weapon.m_shared.m_skillType), m_itemLevel = (short)weapon.m_quality, m_itemWorldLevel = (byte)weapon.m_worldLevel, m_dodgeable = false, m_blockable = weapon.m_shared.m_blockable,
            };
            hit.m_damage.Add(weapon.GetDamage());
            hit.SetAttacker(attack.m_character);
            attack.ModifyDamage(hit, attack.m_character.GetRandomSkillFactor(weapon.m_shared.m_skillType) * share);
            StatusEffect left = weapon.m_shared.m_attackStatusEffect;
            if (left != null && UnityEngine.Random.value < weapon.m_shared.m_attackStatusEffectChance) { hit.m_statusEffectHash = left.NameHash(); }
            attack.m_character.GetSEMan().ModifyAttack(weapon.m_shared.m_skillType, ref hit);
            SpellPiece.Imbue(weapon, attack.m_character, share, hit.m_dir, target, hit);
            target.Damage(hit);
        }
    }

    // Falls to the ground below where what it was in broke, and takes the place of its thrower's last one of the spell.
    internal sealed class Pool : MonoBehaviour {
        private static readonly Dictionary<string, GameObject> lasts = new Dictionary<string, GameObject>();
        [SerializeField] internal string Spell;

        private void Start() {
            ZNetView view = GetComponent<ZNetView>();
            if (view.IsValid() == false || view.IsOwner() == false) { return; }
            transform.position = Targeting.Floor(transform.position, 0.3f, 12f);
            if (lasts.TryGetValue(Spell, out GameObject last) && last != null) { ZNetScene.instance.Destroy(last); }
            lasts[Spell] = gameObject;
        }
    }

    // Bends a slow projectile toward the enemy that is nearest to where it was aimed.
    internal sealed class Homing : MonoBehaviour {
        private const float Turn = 200f, After = 0.15f, Sight = 40f, LooksEvery = 0.1f;
        private Projectile projectile;
        internal Character Target;
        private float age, nextLook;

        private void Awake() => projectile = GetComponent<Projectile>();

        private void FixedUpdate() {
            if (projectile.m_nview.IsValid() == false || projectile.m_nview.IsOwner() == false || projectile.m_didHit || projectile.m_owner == null) { return; }
            age += Time.fixedDeltaTime;
            if (age < After) { return; }
            if (Target == null || Target.IsDead()) {
                if (age < nextLook) { return; }
                nextLook = age + LooksEvery;
                Vector3 aimed = age < 0.5f ? projectile.m_owner.GetLookDir() : projectile.m_vel;
                Target = Wands.Targets(projectile.m_owner, transform.position, Wands.SwarmRange).Where(one => Vector3.Angle(aimed, one.GetCenterPoint() - transform.position) <= Sight)
                    .OrderBy(one => Vector3.Angle(aimed, one.GetCenterPoint() - transform.position)).FirstOrDefault();
                if (Target == null) { return; }
            }
            projectile.m_vel = Vector3.RotateTowards(projectile.m_vel, (Target.GetCenterPoint() - transform.position).normalized * projectile.m_vel.magnitude, Turn * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f);
        }
    }
}
