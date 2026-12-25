using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using Object = UnityEngine.Object;

namespace ValheimArmoryEvolution.modules.Combat {

    // Can hold what has it still, but no boss or player. Runs in the game of whoever owns the creature.
    internal abstract class SE_Held : StatusEffect {
        // Of its speed, once it can move.
        protected abstract float Slowed { get; }
        protected abstract bool Holds { get; }
        internal bool IsStill => Holds && m_character != null && m_character.IsBoss() == false && m_character.IsPlayer() == false;

        public override void UpdateStatusEffect(float dt) {
            bool was = IsStill;
            base.UpdateStatusEffect(dt);
            if (was && IsStill == false) { m_character.m_animator.speed = 1f; }
        }

        public override void ModifySpeed(float baseSpeed, ref float speed, Character character, Vector3 dir) => speed *= IsStill ? 0f : Slowed;

        public override void Stop() {
            if (m_character != null && m_character.m_animator != null && m_character.m_animator.speed < 0.05f) { m_character.m_animator.speed = 1f; }
            base.Stop();
        }

        internal static bool Hold(Character one) {
            if (one == null || one.GetSEMan() == null) { return false; }
            foreach (StatusEffect effect in one.GetSEMan().GetStatusEffects()) { if (effect is SE_Held { IsStill: true }) { return true; } }
            return false;
        }
    }

    // Held still for a while and slowed after that.
    internal sealed class SE_Frostbound : SE_Held {
        internal const float Still = 2f, Whole = 6f;
        protected override float Slowed => 0.5f;
        protected override bool Holds => m_time < Still;
    }

    // What one focus does and takes, before its holder's skill.
    internal sealed class FocusPower {
        internal FocusHead Head;
        // Infusion: the part of each hit that is added in its element. Power: what the shares below are of.
        internal float Infusion, InfusionPerLevel, Power, PowerPerLevel, Eitr, Cooldown;

        internal Element Element => Foci.ElementOf(Head);
        internal float InfusionAt(int quality) => Infusion + InfusionPerLevel * (quality - 1);
        internal float PowerAt(int quality) => Power + PowerPerLevel * (quality - 1);
    }

    // The powers of the elemental foci. How strong each is comes from the build of the one that is held.
    internal static class Foci {
        internal const float RingRadius = 3f, RingLasts = 6f, StormLasts = 8f, WispsLast = 12f, WispSight = 12f, CloudRadius = 3.5f, CloudLasts = 6f, PlagueLasts = 8f, PlagueReach = 4f, NovaRadius = 5f, WallLasts = 8f, CleanseRadius = 8f;
        private const float BoltRange = 20f, BreathRange = 7f, ThrowRange = 12f;
        // Of the infusion, while plague lasts.
        private const float PlagueDose = 3f;

        // By the order of the heads, two for each.
        private static readonly Element[] elements = { Element.Fire, Element.Lightning, Element.Spirit, Element.Poison, Element.Frost };

        private static readonly int frostbound = "VAE_Frostbound".GetStableHashCode();
        private static readonly Dictionary<string, GameObject> shown = new Dictionary<string, GameObject>();

        internal static Element ElementOf(FocusHead head) => elements[(int)head / 2];
        // Whether the arm thrusts it out, rather than lifts it.
        private static bool Thrusts(FocusHead head) => head is FocusHead.Drake or FocusHead.Fist or FocusHead.Toadstools or FocusHead.Entombed;

        internal static void Create() {
            SE_Frostbound frost = ScriptableObject.CreateInstance<SE_Frostbound>();
            (frost.name, frost.m_name, frost.m_ttl) = ("VAE_Frostbound", "", SE_Frostbound.Whole);
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(frost, fixReference: false));

            shown["ring"] = Wands.Shown<FocusRing>("VAE_focus_ring", Element.Fire, RingLasts);
            shown["storm"] = Wands.Shown<StormSkin>("VAE_focus_storm", Element.Lightning, StormLasts);
            shown["wisps"] = Wands.Shown<WispCircle>("VAE_focus_wisps", Element.Spirit, WispsLast);
            shown["plague"] = Wands.Shown<PlagueAir>("VAE_focus_plague", Element.Poison, PlagueLasts);
            shown["spread"] = Wands.Shown<PlagueLeap>("VAE_focus_spread", Element.Poison, 0.7f);
            shown["cleanse"] = Wands.Shown<CleansingWave>("VAE_focus_cleanse", Element.Spirit, 1.9f);
            shown["bolt"] = Wands.Shown<ForkBolt>("VAE_focus_bolt", Element.Lightning, 0.7f, bolt => (bolt.Thick, bolt.Branches) = (3.4f, 7));
            shown["jump"] = Wands.Shown<ForkBolt>("VAE_focus_jump", Element.Lightning, 0.5f);
            shown["cloud"] = Wands.Shown<MiasmaCloud>("VAE_focus_cloud", Element.Poison, CloudLasts);
            shown["flash"] = Wands.Shown<ForkBolt>("VAE_focus_flash", Element.Lightning, 0.35f, bolt => (bolt.Thick, bolt.Branches) = (0.8f, 3));
            shown["shock"] = Wands.Shown<ForkBolt>("VAE_focus_shock", Element.Lightning, 0.35f, bolt => bolt.Thick = 0.3f);
            shown["spikes"] = Wands.Shown<IceBurst>("VAE_focus_spikes", Element.Frost, 1.5f);
            shown["tongues"] = Wands.Shown<Tongues>("VAE_focus_tongues", Element.Fire, 1.1f);
            shown["soul"] = Soul();
            shown["thunder"] = Seen("VAE_focus_thunder", "fx_lightningweapon_hit", Element.Lightning, 1.5f);
            shown["nova"] = Seen("VAE_focus_nova", "fx_fenring_icenova", Element.Frost, 1f);
            // The game's waits for the creature that makes it to land.
            foreach (ParticleSystem particles in shown["nova"].GetComponentsInChildren<ParticleSystem>(true)) {
                ParticleSystem.MainModule main = particles.main;
                main.startDelay = 0f;
            }
            shown["wall"] = Ice("VAE_focus_wall", solid: true, WallLasts);
            shown["case"] = Ice("VAE_focus_case", solid: false, SE_Frostbound.Still);
            shown["glob"] = Glob();
            shown["breath"] = Gout();

            PowerRest.Create(typeof(FocusHead));
        }

        // One of the game's own effects, for every player near.
        private static GameObject Seen(string name, string like, Element element, float size) {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, Spells.Of(like, element));
            if (prefab.TryGetComponent(out ZNetView view) == false) { view = prefab.AddComponent<ZNetView>(); }
            view.m_persistent = false;
            if (prefab.TryGetComponent(out TimedDestruction end) == false) { end = prefab.AddComponent<TimedDestruction>(); }
            (end.m_timeout, end.m_triggerOnAwake) = (4f, true);
            if (size != 1f) { Wands.Grow(prefab, size); }
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        internal static Material IceStuff { get; private set; }

        private static GameObject Ice(string name, bool solid, float seconds) {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, "IceBlocker");
            foreach (MonoBehaviour script in prefab.GetComponentsInChildren<MonoBehaviour>(true)) { if (script is ZNetView == false) { Object.DestroyImmediate(script); } }
            ZNetView view = prefab.GetComponent<ZNetView>();
            (view.m_persistent, view.m_syncInitialScale) = (false, true);
            foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true)) {
                Material clear = new Material(renderer.sharedMaterial) { name = "VAE_focus_ice" };
                clear.SetColor("_Color", new Color(0.32f, 0.62f, 0.85f));
                clear.SetColor("_EmissionColor", new Color(0.05f, 0.16f, 0.26f));
                renderer.sharedMaterial = IceStuff = clear;
            }
            foreach (Collider collider in prefab.GetComponentsInChildren<Collider>(true)) {
                if (solid) { collider.gameObject.layer = LayerMask.NameToLayer("static_solid"); } else { Object.DestroyImmediate(collider); }
            }
            foreach (Light light in prefab.GetComponentsInChildren<Light>(true)) { (light.range, light.intensity, light.shadows) = (3f, 0.6f, LightShadows.None); }
            IceGrowth growth = prefab.AddComponent<IceGrowth>();
            (growth.Seconds, growth.Wall) = (seconds, solid);
            TimedDestruction end = prefab.AddComponent<TimedDestruction>();
            (end.m_timeout, end.m_triggerOnAwake) = (seconds + 0.4f, true);
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        private static GameObject Soul() {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab("VAE_focus_soul", Wands.Spark(Element.Spirit));
            prefab.GetComponent<MissileShape>().Kind = Missile.Soul;
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        private static GameObject Glob() {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab("VAE_focus_glob", Spells.Of("oozebomb_projectile", Element.Poison));
            Wands.Shape(prefab, Element.Poison, Missile.Glob, 1.5f);
            Projectile projectile = prefab.GetComponent<Projectile>();
            (projectile.m_spawnOnHit, projectile.m_spawnOnHitChance, projectile.m_ttl, projectile.m_aoe) = (shown["cloud"], 1f, 6f, 0f);
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        private static GameObject Gout() {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab("VAE_focus_breath", PrefabManager.Instance.GetPrefab("VAE_wand_breath_large_Fire"));
            foreach (ParticleSystem particles in prefab.GetComponentsInChildren<ParticleSystem>(true)) {
                particles.Stop();
                ParticleSystem.MainModule main = particles.main;
                main.duration = 0.9f;
                main.startSizeMultiplier *= 1.5f;
                ParticleSystem.EmissionModule emission = particles.emission;
                emission.rateOverTime = 170f;
            }
            foreach (LightFlicker light in prefab.GetComponentsInChildren<LightFlicker>(true)) { light.m_ttl = 1f; }
            prefab.GetComponent<TimedDestruction>().m_timeout = 2.2f;
            PrefabManager.Instance.AddPrefab(prefab);
            return prefab;
        }

        private static GameObject Show(string what, Vector3 at, Quaternion? turned = null, Vector3? to = null, Character on = null) {
            GameObject made = Object.Instantiate(shown[what], at, turned ?? Quaternion.identity);
            if (to != null) { made.GetComponent<ZNetView>().GetZDO().Set(ForkBolt.End, to.Value); }
            if (on != null) { made.GetComponent<ZNetView>().GetZDO().Set(FocusAura.On, on.GetZDOID()); }
            return made;
        }

        // Null for anything but a focus.
        internal static FocusPower Of(ItemDrop.ItemData item) =>
            item != null && WeaponItems.TryGetBuild(item, out WeaponBuild build) && build.Definition is FocusWeapon ? WeaponCompiler.Get(build).Focus : null;
        internal static FocusHead? Held(Humanoid who) => who == null ? null : Of(who.m_leftItem)?.Head;

        // Into what the weapon does, so that whatever leaves the hand, thrown or cast, takes it along.
        [HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetDamage), typeof(int), typeof(float))]
        private static class ItemData_GetDamage {
            private static void Postfix(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result) {
                Player player = Player.m_localPlayer;
                if (player == null || Of(player.m_leftItem) is not FocusPower focus) { return; }
                if (__instance != (player.m_rightItem ?? player.m_unarmedWeapon?.m_itemData)) { return; }
                float share = focus.InfusionAt(player.m_leftItem.m_quality) * (focus.Head == FocusHead.Crow && Time.time < plagueEnds ? PlagueDose : 1f);
                Spells.Add(ref __result, focus.Element, (__result.GetTotalDamage() - __result.m_chop - __result.m_pickaxe) * share);
            }
        }

        // Of the focus last used, for what goes on after it.
        private static float power;

        // blow: whether half of it is one, as a spell's is.
        private static HitData Blow(Player player, Element element, float share, bool blow) {
            float damage = power * player.GetRandomSkillFactor(Skills.SkillType.ElementalMagic) * share;
            HitData hit = new HitData { m_dodgeable = false, m_blockable = false, m_ranged = true, m_skill = Skills.SkillType.ElementalMagic, m_hitType = HitData.HitType.PlayerHit };
            if (blow) { hit.m_damage.m_blunt = damage / 2f; }
            Spells.Add(ref hit.m_damage, element, blow ? damage / 2f : damage);
            hit.SetAttacker(player);
            return hit;
        }

        private static void Strike(Player player, Character target, Element element, float share, bool blow, Vector3 from, float push = 0f, float stagger = 1f, int status = 0) {
            HitData hit = Blow(player, element, share, blow);
            Vector3 way = target.GetCenterPoint() - from;
            (hit.m_point, hit.m_dir, hit.m_pushForce, hit.m_staggerMultiplier, hit.m_statusEffectHash) = (target.GetCenterPoint(), way.normalized, push, stagger, status);
            target.Damage(hit);
        }

        private static IEnumerable<Character> Enemies(Player player, Vector3 at, float range) => Targeting.Foes(player)
            .Where(one => Utils.DistanceXZ(one.transform.position, at) - one.GetRadius() <= range && Mathf.Abs(one.transform.position.y - at.y) < 6f);

        internal static bool Use(Player player) {
            ItemDrop.ItemData item = player.m_leftItem;
            if (Of(item) is not FocusPower focus) { return false; }
            FocusHead head = focus.Head;
            if (Relics.IsBusy(player)) { return false; }
            if (PowerRest.IsOn(player, head)) { return Relics.Refuse(player, "$vae_relic_resting"); }
            float eitr = focus.Eitr * (1f - PowerRest.SkillSaves * player.GetSkillFactor(Skills.SkillType.ElementalMagic));
            if (player.HaveEitr(eitr) == false) {
                if (player.GetMaxEitr() <= 0f) { return Relics.Refuse(player, "$hud_eitrrequired"); }
                Hud.instance.EitrBarEmptyFlash();
                return false;
            }
            power = focus.PowerAt(item.m_quality);
            bool done = head switch {
                FocusHead.Brazier => Raised(player, Ring),
                FocusHead.Drake => Breathe(player),
                FocusHead.Fist => Thunder(player),
                FocusHead.Cage => Raised(player, Storm),
                FocusHead.Hands => Raised(player, Cleanse),
                FocusHead.Lantern => Raised(player, Wisps),
                FocusHead.Toadstools => Throw(player),
                FocusHead.Crow => Raised(player, Plague),
                FocusHead.Star => Raised(player, Nova),
                _ => Wall(player),
            };
            if (done == false) { return false; }
            player.m_nview.InvokeRPC(ZNetView.Everybody, FocusHand.Message, Thrusts(head));
            player.UseEitr(eitr);
            player.RaiseSkill(Skills.SkillType.ElementalMagic);
            PowerRest.Begin(player, head, focus.Cooldown, item);
            Relics.Wear(item);
            return true;
        }

        // Every so often for so long, in the game of the one who used it.
        private static void Repeat(Player player, float seconds, float every, Action then) {
            player.StartCoroutine(Run());
            IEnumerator Run() {
                for (float stop = Time.time + seconds; Time.time < stop && player.IsDead() == false;) {
                    then();
                    yield return new WaitForSeconds(every);
                }
            }
        }

        private static bool Ring(Player player) {
            Vector3 middle = player.transform.position;
            Show("ring", middle);
            Dictionary<Character, float> burnt = new Dictionary<Character, float>();
            Repeat(player, RingLasts, 0.1f, () => {
                foreach (Character one in Enemies(player, middle, RingRadius + 0.5f).ToList()) {
                    if (Utils.DistanceXZ(one.transform.position, middle) + one.GetRadius() < RingRadius - 0.5f || (burnt.TryGetValue(one, out float last) && Time.time - last < 1f)) { continue; }
                    burnt[one] = Time.time;
                    Strike(player, one, Element.Fire, 0.2f, blow: false, middle);
                }
            });
            return true;
        }

        // Once the arm is out.
        private static void Then(Player player, Action then) => RelicEffects.Later(FocusHand.Lead, () => { if (player != null && player.IsDead() == false) { then(); } });
        private static bool Raised(Player player, Func<Player, bool> power) {
            Then(player, () => power(player));
            return true;
        }
        private static Vector3 Heart(Player player) => FocusHand.Of(player).Heart;

        private static bool Breathe(Player player) {
            player.FaceLookDirection();
            Then(player, () => {
                Vector3 from = Heart(player), way = player.GetAimDir(from);
                Show("breath", from + way * 0.15f, Quaternion.LookRotation(way));
                Show("tongues", from, Quaternion.LookRotation(way));
                Repeat(player, 0.7f, 0.25f, () => {
                    foreach (Character one in Wands.Targets(player, from, BreathRange).ToList()) {
                        Vector3 to = one.GetCenterPoint() - from;
                        if (Vector3.Angle(way, to) <= 24f + Mathf.Atan2(one.GetRadius(), to.magnitude) * Mathf.Rad2Deg) { Strike(player, one, Element.Fire, 0.4f, blow: true, from, push: 15f); }
                    }
                });
            });
            return true;
        }

        private static bool Thunder(Player player) {
            Character target = Relics.Aimed(player, BoltRange, one => Targeting.IsFoe(player, one));
            if (target == null) { return Relics.Refuse(player, "$vae_relic_notenemy"); }
            Then(player, () => {
                if (target == null) { return; }
                Vector3 at = target.GetCenterPoint();
                Show("flash", Heart(player), to: Heart(player) + Vector3.up * 9f + player.transform.forward * 2f);
                Show("bolt", at + new Vector3(1.5f, 14f, 1f), to: target.transform.position);
                Show("thunder", target.transform.position);
                Strike(player, target, Element.Lightning, 1.2f, blow: true, at + Vector3.up, stagger: target.IsBoss() ? 1f : 100f);
                List<Character> struck = new List<Character> { target };
                for (int i = 0; i < 3; i++) {
                    Character next = Wands.Targets(player, at, 6f).Where(one => struck.Contains(one) == false).OrderBy(one => Vector3.Distance(one.GetCenterPoint(), at)).FirstOrDefault();
                    if (next == null) { break; }
                    Show("jump", at, to: next.GetCenterPoint());
                    Strike(player, next, Element.Lightning, 0.6f, blow: true, at);
                    struck.Add(next);
                }
            });
            return true;
        }

        private static float stormEnds, plagueEnds;
        private static readonly Dictionary<Character, float> shocked = new Dictionary<Character, float>();

        private static bool Storm(Player player) {
            Show("storm", player.transform.position, on: player);
            stormEnds = Time.time + StormLasts;
            shocked.Clear();
            return true;
        }

        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class Character_RPC_Damage {
            private static void Prefix(Character __instance, HitData hit) {
                if (Time.time >= stormEnds || __instance != Player.m_localPlayer || hit.m_ranged || (hit.m_dodgeable && __instance.IsDodgeInvincible())) { return; }
                Character by = hit.GetAttacker();
                if (by == null || by == __instance || Targeting.IsFoe(__instance, by) == false || Vector3.Distance(by.transform.position, __instance.transform.position) - by.GetRadius() > 6f) { return; }
                if (shocked.TryGetValue(by, out float last) && Time.time - last < 0.5f) { return; }
                shocked[by] = Time.time;
                Show("shock", __instance.GetCenterPoint(), to: by.GetCenterPoint());
                Strike((Player)__instance, by, Element.Lightning, 0.3f, blow: false, __instance.GetCenterPoint());
            }
        }

        private static readonly int[] ills = { SEMan.s_statusEffectPoison, SEMan.s_statusEffectBurning, SEMan.s_statusEffectFrost };

        private static bool Cleanse(Player player) {
            Vector3 middle = player.transform.position;
            Show("cleanse", middle);
            foreach (Character one in Character.GetAllCharacters().Where(one => one != null && one.IsDead() == false && Vector3.Distance(one.transform.position, middle) <= CleanseRadius).ToList()) {
                bool foe = Targeting.IsFoe(player, one);
                if (foe == false && (one.IsPlayer() || one.IsTamed())) { one.m_nview.InvokeRPC("VAE_Cleanse"); }
                if (foe == false || one.GetDamageModifier(HitData.DamageType.Spirit) is HitData.DamageModifier.Immune or HitData.DamageModifier.Ignore) { continue; }
                Strike(player, one, Element.Spirit, 1f, blow: false, middle);
            }
            return true;
        }

        private static GameObject circle;
        private static Character lastSought;
        private static int wisps;
        private static float nextWisp;

        private static bool Wisps(Player player) {
            circle = Show("wisps", player.transform.position, on: player);
            (wisps, nextWisp) = (3, Time.time + 0.8f);
            circle.GetComponent<ZNetView>().GetZDO().Set(WispCircle.Left, wisps);
            return true;
        }

        private static void SendWisps(Player player) {
            if (wisps <= 0 || Time.time < nextWisp) { return; }
            if (circle == null) { wisps = 0; return; }
            Vector3 from = circle.GetComponent<WispCircle>().At(wisps - 1);
            Character target = Wands.Targets(player, from, WispSight).OrderBy(one => one == lastSought).ThenBy(one => Vector3.Distance(one.GetCenterPoint(), from)).FirstOrDefault();
            if (target == null) {
                nextWisp = Time.time + 0.2f;
                return;
            }
            lastSought = target;
            nextWisp = Time.time + 0.6f;
            circle.GetComponent<ZNetView>().GetZDO().Set(WispCircle.Left, --wisps);
            Projectile wisp = Object.Instantiate(shown["soul"], from, Quaternion.identity).GetComponent<Projectile>();
            wisp.GetComponent<Homing>().Target = target;
            wisp.Setup(player, (target.GetCenterPoint() - from).normalized * 11f + Vector3.up * 2f, 10f, Blow(player, Element.Spirit, 0.5f, blow: true), null, null);
        }

        private static bool Throw(Player player) {
            player.FaceLookDirection();
            Then(player, () => {
                Vector3 eye = player.GetEyePoint(), way = player.GetLookDir(), from = Heart(player) + way * 0.2f;
                int ground = Targeting.Solid | LayerMask.GetMask("character", "character_net");
                Vector3 at = Physics.Raycast(eye + way * 0.8f, way, out RaycastHit hit, ThrowRange, ground) ? hit.point : eye + way * ThrowRange;
                at = Targeting.Floor(at, 0.2f, 20f);
                Projectile glob = Object.Instantiate(shown["glob"], from, Quaternion.identity).GetComponent<Projectile>();
                Vector3 to = at - from;
                // High enough to pass over one who stands in between.
                float flight = 0.5f + new Vector2(to.x, to.z).magnitude / 16f;
                Vector3 speed = to / flight + Vector3.up * 0.5f * glob.m_gravity * flight;
                glob.Setup(player, speed, 10f, new HitData { m_dodgeable = false }, null, null);
            });
            return true;
        }

        // Where a thrown one came down. The cloud's own game is that of whoever threw it.
        internal static void Poison(Vector3 middle) {
            Player player = Player.m_localPlayer;
            if (player == null) { return; }
            Repeat(player, CloudLasts, 1f, () => { foreach (Character one in Enemies(player, middle, CloudRadius).ToList()) { Strike(player, one, Element.Poison, 0.3f, blow: false, middle); } });
        }

        private static readonly HashSet<ZDOID> infected = new HashSet<ZDOID>();

        private static bool Plague(Player player) {
            Show("plague", player.transform.position, on: player);
            plagueEnds = Time.time + PlagueLasts;
            infected.Clear();
            // Only the game that owns a creature knows whether it is poisoned.
            Repeat(player, PlagueLasts, 0.5f, () => { foreach (Character one in Enemies(player, player.transform.position, 25f).ToList()) { one.m_nview.InvokeRPC("VAE_Sick", player.GetZDOID()); } });
            return true;
        }

        private static void TellSick(Character one, ZDOID who) {
            if (one.m_nview.IsOwner() == false || one.GetSEMan().GetStatusEffect(SEMan.s_statusEffectPoison) is not SE_Poison { m_damageLeft: > 0.5f } poison) { return; }
            ZNetScene.instance.FindInstance(who)?.GetComponent<ZNetView>().InvokeRPC("VAE_Sickness", one.GetZDOID(), poison.m_damageLeft);
        }

        private static void Spread(ZDOID from, float left) {
            Player player = Player.m_localPlayer;
            Character sick = ZNetScene.instance.FindInstance(from)?.GetComponent<Character>();
            if (player == null || sick == null || Time.time >= plagueEnds) { return; }
            infected.Add(from);
            foreach (Character near in Enemies(player, sick.transform.position, PlagueReach + sick.GetRadius()).Where(one => infected.Contains(one.GetZDOID()) == false).ToList()) {
                infected.Add(near.GetZDOID());
                HitData hit = Blow(player, Element.Poison, 0f, blow: false);
                hit.m_damage.m_poison = left;
                hit.m_point = near.GetCenterPoint();
                near.Damage(hit);
                Show("spread", sick.GetCenterPoint(), to: near.GetCenterPoint());
            }
        }

        private static bool Nova(Player player) {
            Vector3 middle = player.transform.position;
            Show("nova", middle + Vector3.up * 0.3f);
            Show("spikes", middle);
            foreach (Character one in Enemies(player, middle, NovaRadius).ToList()) {
                Strike(player, one, Element.Frost, 0.6f, blow: true, middle, status: frostbound);
                if (one.IsBoss()) { continue; }
                GameObject ice = Show("case", one.transform.position, Quaternion.Euler(0f, UnityEngine.Random.value * 360f, 0f));
                ice.GetComponent<ZNetView>().SetLocalScale(Vector3.one * Mathf.Clamp(one.GetRadius() * 1.1f, 0.4f, 2.5f));
            }
            return true;
        }

        private static bool Wall(Player player) {
            player.FaceLookDirection();
            Vector3 ahead = player.GetLookDir();
            ahead.y = 0f;
            // All before the first stands, which would else be ground to the next.
            List<Vector3> places = new List<Vector3>();
            for (int i = -4; i <= 4; i++) {
                Vector3 way = Quaternion.Euler(0f, i * 15f, 0f) * ahead.normalized, at = player.transform.position + way * 3.6f;
                if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 8f, LayerMask.GetMask("Default", "static_solid", "piece", "terrain"))) { at = ground.point; }
                places.Add(at);
            }
            for (int i = -4; i <= 4; i++) {
                Show("wall", places[i + 4], Quaternion.Euler(0f, player.transform.eulerAngles.y + i * 82f, 0f)).GetComponent<ZNetView>().SetLocalScale(new Vector3(0.62f, 1.25f - Mathf.Abs(i) * 0.07f, 0.62f));
            }
            return true;
        }

        [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.CustomFixedUpdate))]
        private static class CharacterAnimEvent_CustomFixedUpdate {
            // The game sets the speed of one that does nothing back at every step, and takes less than 0.01 for a pause of its own.
            private static void Postfix(CharacterAnimEvent __instance) { if (SE_Held.Hold(__instance.m_character)) { __instance.m_animator.speed = 0.02f; } }
        }

        [HarmonyPatch(typeof(BaseAI), nameof(BaseAI.UpdateAI))]
        private static class BaseAI_UpdateAI {
            private static void Postfix(BaseAI __instance, ref bool __result) {
                if (__result == false || SE_Held.Hold(__instance.m_character) == false) { return; }
                __instance.StopMoving();
                __result = false;
            }
        }

        [HarmonyPatch(typeof(Character), nameof(Character.Awake))]
        private static class Character_Awake {
            private static void Postfix(Character __instance) {
                if (__instance.m_nview == null || __instance.m_nview.GetZDO() == null) { return; }
                __instance.m_nview.Register<ZDOID>("VAE_Sick", (_, who) => TellSick(__instance, who));
                __instance.m_nview.Register("VAE_Cleanse", _ => { if (__instance.m_nview.IsOwner()) { foreach (int ill in ills) { __instance.GetSEMan().RemoveStatusEffect(ill); } } });
                if (__instance is Player) { __instance.m_nview.Register<ZDOID, float>("VAE_Sickness", (_, from, left) => Spread(from, left)); }
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.Update))]
        private static class Player_Update {
            private static void Postfix(Player __instance) { if (__instance == Player.m_localPlayer) { SendWisps(__instance); } }
        }
    }
}
