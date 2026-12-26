using HarmonyLib;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Gems;
using ValheimArmoryEvolution.modules.Weapons;
using Object = UnityEngine.Object;

namespace ValheimArmoryEvolution.modules.Combat {

    internal enum SpellPattern { Orb, Shard, Cluster, Fan, Eye, Ring, Brooding }
    // Named as the essences are.
    internal enum Element { Fire, Spirit, Lightning, Poison, Frost }

    internal sealed class Spell {
        internal Element Element;
        // Its blow is a thrust.
        internal bool Pierces;
        internal EffectList StartEffect, TriggerEffect;
        internal Attack Attack;
    }

    // Every pattern in every element: the game's own spells, dyed, and made to do the damage of the staff that casts them.
    // Whatever a spell leaves behind it is dyed along with it, and each is a prefab, so other players see the same.
    internal static class Spells {
        private static readonly Dictionary<SpellPattern, (string Staff, string Swing, string Projectile)> patterns = new Dictionary<SpellPattern, (string, string, string)> {
            { SpellPattern.Orb, ("StaffFireball", "staff_fireball", "staff_fireball_projectile") },
            { SpellPattern.Shard, ("StaffIceShards", "staff_rapidfire", "staff_iceshard_projectile") },
            { SpellPattern.Cluster, ("StaffClusterbomb", "staff_hurl", "staff_clusterbombstaff_projectile") },
            { SpellPattern.Fan, ("StaffLightning", "staff_sweep", "staff_lightning_projectile") },
            { SpellPattern.Eye, ("StaffThunderBlood", "staff_thunder", "staff_thunderblood_projectile") },
            { SpellPattern.Ring, ("StaffOrbofAhri", "staff_thrust", "staff_OrbofAhri_projectile") },
            { SpellPattern.Brooding, ("StaffFireball", "staff_toss", "staff_fireball_projectile") },
        };
        private static readonly Dictionary<Element, Color> colors = new Dictionary<Element, Color> {
            { Element.Fire, new Color(1f, 0.42f, 0.08f) }, { Element.Spirit, new Color(0.4f, 1f, 0.78f) }, { Element.Lightning, new Color(0.55f, 0.5f, 1f) },
            { Element.Poison, new Color(0.55f, 1f, 0.12f) }, { Element.Frost, new Color(0.35f, 0.78f, 1f) },
        };
        // What the strike does to those it jumps to.
        private const float Jumped = 0.35f;

        private static readonly Dictionary<(string, Element), GameObject> made = new Dictionary<(string, Element), GameObject>();
        private static readonly Dictionary<(Material, Element), Material> dyed = new Dictionary<(Material, Element), Material>();

        private static readonly Dictionary<(SpellPattern, Element), Spell> spells = new Dictionary<(SpellPattern, Element), Spell>();

        internal static Color ColorOf(Element element) => colors[element];
        internal static string StaffOf(SpellPattern pattern) => patterns[pattern].Staff;
        internal static Spell Of(SpellPattern pattern, Element element) => spells[(pattern, element)];

        // All of them at once, so that every player's game and the server know the prefabs of a spell someone comes to cast.
        internal static void Create() {
            foreach (SpellPattern pattern in Enum.GetValues(typeof(SpellPattern))) {
                foreach (Element element in Enum.GetValues(typeof(Element))) { spells[(pattern, element)] = Made(pattern, element); }
            }
        }

        private static Spell Made(SpellPattern pattern, Element element) {
            ItemDrop.ItemData.SharedData staff = WeaponItems.SharedOf(patterns[pattern].Staff);
            Attack attack = staff.m_attack.Clone();
            attack.m_attackAnimation = patterns[pattern].Swing;
            // The game's ball is cast by two moves in turn, the mod's own by one.
            if (OwnMoves.Has(attack.m_attackAnimation)) { attack.m_attackChainLevels = 0; }
            attack.m_attackProjectile = pattern == SpellPattern.Brooding ? Threads.Ball(element) : Of(patterns[pattern].Projectile, element);
            attack.m_startEffect = Of(attack.m_startEffect, element);
            attack.m_triggerEffect = Of(attack.m_triggerEffect, element);
            attack.m_burstEffect = Of(attack.m_burstEffect, element);
            // Dundr's takes its eitr as it is loaded, and shoots slower the less it was drawn.
            attack.m_requiresReload = false;
            attack.m_reloadEitrDrain = 0f;
            if (pattern == SpellPattern.Fan) { attack.m_projectileVelMin = attack.m_projectileVel; }
            return new Spell {
                Element = element, Pierces = pattern is SpellPattern.Shard or SpellPattern.Fan, Attack = attack,
                StartEffect = Of(staff.m_startEffect, element), TriggerEffect = Of(staff.m_triggerEffect, element),
            };
        }

        internal static void Add(ref HitData.DamageTypes damage, Element element, float amount) {
            switch (element) {
                case Element.Fire: damage.m_fire += amount; break;
                case Element.Spirit: damage.m_spirit += amount; break;
                case Element.Lightning: damage.m_lightning += amount; break;
                case Element.Poison: damage.m_poison += amount; break;
                case Element.Frost: damage.m_frost += amount; break;
            }
        }

        internal static GameObject Of(string name, Element element) {
            if (made.TryGetValue((name, element), out GameObject prefab)) { return prefab; }
            prefab = PrefabManager.Instance.CreateClonedPrefab($"VAE_{name}_{element}", name);
            // Before what it leaves behind: a chain leaves another of itself.
            made[(name, element)] = prefab;
            Dye(prefab, colors[element], element);

            // Only the first of these takes the caster's, so the strike's rod would do its own damage, to friends too.
            Aoe[] areas = prefab.GetComponentsInChildren<Aoe>(true);
            if (areas.Length > 1) { foreach (Aoe rod in areas.Where(area => area.m_chainObj == null)) { Object.DestroyImmediate(rod); } }
            foreach (Aoe area in prefab.GetComponentsInChildren<Aoe>(true)) {
                area.m_useAttackSettings = true;
                area.m_damagePerLevel = default;
                area.m_statusEffect = area.m_statusEffectIfBoss = area.m_statusEffectIfPlayer = "";
                area.gameObject.AddComponent<SpellPiece>().Share = area.transform == prefab.transform ? Jumped : 1f;
                // A chain that leaves another of itself points at the copy already.
                if (area.m_chainObj != null && area.m_chainObj != prefab) { area.m_chainObj = Of(area.m_chainObj.name, element); }
                area.m_hitEffects = Of(area.m_hitEffects, element);
                area.m_initiateEffect = Of(area.m_initiateEffect, element);
                area.m_chainEffects = Of(area.m_chainEffects, element);
            }
            foreach (Projectile projectile in prefab.GetComponentsInChildren<Projectile>(true)) {
                if (projectile.GetComponent<SpellPiece>() == null) { projectile.gameObject.AddComponent<SpellPiece>(); }
                projectile.m_hitEffects = Of(projectile.m_hitEffects, element);
                projectile.m_hitWaterEffects = Of(projectile.m_hitWaterEffects, element);
                projectile.m_spawnOnHitEffects = Of(projectile.m_spawnOnHitEffects, element);
                projectile.m_projectilesInheritHitData = true;
                projectile.m_divideDamageBetweenProjectiles = false;
                if (projectile.m_spawnOnHit == null || projectile.m_spawnOnHit == prefab) { continue; }
                // A ring that has come back is done.
                projectile.m_spawnOnHit = name == "staff_OrbofAhri_projectile_return" ? null : Of(projectile.m_spawnOnHit.name, element);
                if (name == patterns[SpellPattern.Eye].Projectile) { projectile.m_onlySpawnedProjectilesDealDamage = true; }
            }
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        private static readonly System.Reflection.MethodInfo clone = AccessTools.Method(typeof(object), "MemberwiseClone");

        internal static EffectList Of(EffectList effects, Element element) {
            return new EffectList { m_effectPrefabs = effects.m_effectPrefabs.Select(effect => {
                EffectList.EffectData copy = (EffectList.EffectData)clone.Invoke(effect, null);
                if (copy.m_prefab != null && copy.m_prefab.name.StartsWith("VAE_") == false && (copy.m_prefab.GetComponentInChildren<Renderer>(true) != null || copy.m_prefab.GetComponentInChildren<Light>(true) != null)) { copy.m_prefab = Of(copy.m_prefab.name, element); }
                return copy;
            }).ToArray() };
        }

        private static void Dye(GameObject prefab, Color color, Element element) {
            foreach (Light light in prefab.GetComponentsInChildren<Light>(true)) { light.color = Dyed(light.color, color); }
            foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true)) { renderer.sharedMaterials = renderer.sharedMaterials.Select(material => Dyed(material, color, element)).ToArray(); }
            foreach (ParticleSystem particles in prefab.GetComponentsInChildren<ParticleSystem>(true)) {
                ParticleSystem.MainModule main = particles.main;
                main.startColor = Dyed(main.startColor, color);
                ParticleSystem.ColorOverLifetimeModule life = particles.colorOverLifetime;
                if (life.enabled) { life.color = Dyed(life.color, color); }
                ParticleSystem.TrailModule trails = particles.trails;
                // The game's flames take their colors from these.
                ParticleSystem.CustomDataModule custom = particles.customData;
                foreach (ParticleSystemCustomData stream in new[] { ParticleSystemCustomData.Custom1, ParticleSystemCustomData.Custom2 }) {
                    if (custom.enabled && custom.GetMode(stream) == ParticleSystemCustomDataMode.Color) { custom.SetColor(stream, Dyed(custom.GetColor(stream), color)); }
                }
                if (trails.enabled) {
                    trails.colorOverLifetime = Dyed(trails.colorOverLifetime, color);
                    trails.colorOverTrail = Dyed(trails.colorOverTrail, color);
                }
            }
        }

        private static Material Dyed(Material material, Color color, Element element) {
            if (material == null) { return null; }
            if (dyed.TryGetValue((material, element), out Material copy)) { return copy; }
            copy = new Material(material) { name = $"{material.name}_{element}" };
            foreach (string property in new[] { "_Color", "_EmissionColor", "_TintColor" }) {
                if (copy.HasProperty(property)) { copy.SetColor(property, Dyed(copy.GetColor(property), color)); }
            }
            return dyed[(material, element)] = copy;
        }

        // As bright and as strong a color as before, and grey stays grey.
        private static Color Dyed(Color old, Color color) {
            float bright = Mathf.Max(old.r, old.g, old.b), strong = bright <= 0f ? 0f : 1f - Mathf.Min(old.r, old.g, old.b) / bright;
            Color result = Color.Lerp(Color.white, color, Mathf.Clamp01(strong * 1.5f)) * bright;
            result.a = old.a;
            return result;
        }

        private static ParticleSystem.MinMaxGradient Dyed(ParticleSystem.MinMaxGradient old, Color color) {
            old.color = Dyed(old.color, color);
            old.colorMin = Dyed(old.colorMin, color);
            old.colorMax = Dyed(old.colorMax, color);
            old.gradient = Dyed(old.gradient, color);
            old.gradientMin = Dyed(old.gradientMin, color);
            old.gradientMax = Dyed(old.gradientMax, color);
            return old;
        }

        private static Gradient Dyed(Gradient old, Color color) {
            if (old == null) { return null; }
            Gradient gradient = new Gradient { mode = old.mode };
            gradient.SetKeys(old.colorKeys.Select(key => new GradientColorKey(Dyed(key.color, color), key.time)).ToArray(), old.alphaKeys);
            return gradient;
        }
    }

    // On every piece of a spell that hits something. The game leaves out of such hits what the staff's gem does to each, and
    // the staff's level, which a mark goes by.
    internal sealed class SpellPiece : MonoBehaviour {
        private const float SunderEvery = 1f;

        // Of the spell's damage.
        [SerializeField] internal float Share = 1f;
        // A pool: it neither pushes who stands in it nor can be blocked or dodged.
        [SerializeField] internal bool Lies;
        // The status effect it leaves on whom it hits, beside the gem's.
        [SerializeField] internal string Leaves;
        private ItemDrop.ItemData staff;
        private Character caster;

        // The one whose hit is being dealt.
        private static SpellPiece hitting;
        private static readonly Dictionary<Character, float> sundered = new Dictionary<Character, float>();

        private void Add(Character target, HitData hit) {
            Imbue(staff, caster, Share, transform.forward, target, hit);
            if (string.IsNullOrEmpty(Leaves) == false) { target.GetSEMan()?.AddStatusEffect(Leaves.GetStableHashCode(), resetTime: true); }
        }

        // What the gem and the level of a staff do to one hit.
        internal static void Imbue(ItemDrop.ItemData staff, Character caster, float share, Vector3 way, Character target, HitData hit) {
            if (staff == null || WeaponItems.TryGetBuild(staff, out WeaponBuild build) == false) { return; }
            hit.m_itemLevel = (short)staff.m_quality;
            // A stream would have every stack on its target within a second.
            if (build.Gem == Gem.AncientOrange && IsDue(target) == false) { hit.m_statusEffectHash = 0; }
            CompiledWeapon weapon = WeaponCompiler.Get(build);
            Strike(weapon, share, caster, way, target, staff);
        }

        // The gem's spark, which the game itself would put in place of what a projectile leaves behind.
        internal static void Strike(CompiledWeapon weapon, float share, Character by, Vector3 way, Character target, ItemDrop.ItemData item) {
            if (weapon.Spark == null || UnityEngine.Random.value >= weapon.SparkChance * share) { return; }
            Instantiate(weapon.Spark, target.transform.position, target.transform.rotation).GetComponentInChildren<IProjectile>()?.Setup(by, way, -1f, null, item, null);
        }

        internal static bool IsDue(Character target) {
            if (sundered.TryGetValue(target, out float last) && Time.time - last < SunderEvery) { return false; }
            if (sundered.Count > 50) { foreach (Character gone in sundered.Keys.Where(one => one == null).ToArray()) { sundered.Remove(gone); } }
            sundered[target] = Time.time;
            return true;
        }

        private static SpellPiece Of(Component piece, Character owner, ItemDrop.ItemData item) {
            if (piece.TryGetComponent(out SpellPiece spell)) { (spell.caster, spell.staff) = (owner, item); }
            return spell;
        }

        [HarmonyPatch(typeof(Projectile), nameof(Projectile.Setup))]
        private static class Projectile_Setup {
            private static void Postfix(Projectile __instance, Character owner, ItemDrop.ItemData item) => Of(__instance, owner, item);
        }

        // The damage an area is given already has the caster's skill and the staff's level in it, which the game would put in once more.
        [HarmonyPatch(typeof(Aoe), nameof(Aoe.Setup))]
        private static class Aoe_Setup {
            private static void Postfix(Aoe __instance, Character owner, ItemDrop.ItemData item) {
                SpellPiece spell = Of(__instance, owner, item);
                if (spell == null) { return; }
                __instance.m_damage.Modify(spell.Share);
                __instance.m_level = 1;
                __instance.m_skill = Skills.SkillType.All;
                if (spell.Lies) { (__instance.m_attackForce, __instance.m_blockable, __instance.m_dodgeable) = (0f, false, false); }
            }
        }

        [HarmonyPatch(typeof(Projectile), nameof(Projectile.OnHit))]
        private static class Projectile_OnHit {
            private static void Prefix(Projectile __instance, out SpellPiece __state) => Begin(__instance, out __state);
            private static void Finalizer(SpellPiece __state) => hitting = __state;
        }

        [HarmonyPatch(typeof(Aoe), nameof(Aoe.OnHit))]
        private static class Aoe_OnHit {
            private static void Prefix(Aoe __instance, out SpellPiece __state) => Begin(__instance, out __state);
            private static void Finalizer(SpellPiece __state) => hitting = __state;
        }

        private static void Begin(Component piece, out SpellPiece before) {
            before = hitting;
            piece.TryGetComponent(out hitting);
        }

        [HarmonyPatch(typeof(Character), nameof(Character.Damage))]
        private static class Character_Damage {
            private static void Prefix(Character __instance, HitData hit) {
                if (hitting != null) { hitting.Add(__instance, hit); }
            }
        }
    }
}
