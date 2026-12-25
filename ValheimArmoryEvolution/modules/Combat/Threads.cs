using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Combat {

    // Held still by the first thread of a web that touches it, and slowed for as long as it stands on one.
    internal sealed class SE_Webbed : SE_Held {
        internal const float Still = 1.5f, NotAgainFor = 8f;
        // A web touches all that is on it once a second.
        private const float OnIt = 1.3f;
        private float sinceHeld;

        protected override float Slowed => m_time < OnIt ? 0.5f : 1f;
        protected override bool Holds => sinceHeld < Still;

        public override void UpdateStatusEffect(float dt) {
            sinceHeld += dt;
            base.UpdateStatusEffect(dt);
        }

        public override void ResetTime() {
            base.ResetTime();
            if (sinceHeld >= NotAgainFor) { sinceHeld = 0f; }
        }

        // Stays on after the web is gone, as it knows how long ago it held.
        public override bool IsDone() => m_time > OnIt && sinceHeld > NotAgainFor;
    }

    // On what a charged wand is tied to.
    internal sealed class SE_Threaded : StatusEffect {
        public override void ModifySpeed(float baseSpeed, ref float speed, Character character, Vector3 dir) { if (character.IsBoss() == false) { speed *= 0.7f; } }
    }

    // What the Brooding staff and the Thread wand cast.
    internal static class Threads {
        internal const float WebRadius = 3f, WebLasts = 6f, TieLasts = 5f, Snaps = 20f;
        // A web's every second, of the burst.
        private const float WebShare = 0.4f, TieReach = 8f;
        private const string Webbed = "VAE_Webbed";
        internal static readonly int Threaded = "VAE_Threaded".GetStableHashCode();

        private static readonly Dictionary<Element, GameObject> ties = new Dictionary<Element, GameObject>();

        internal static void Create() {
            SE_Webbed webbed = ScriptableObject.CreateInstance<SE_Webbed>();
            (webbed.name, webbed.m_name) = (Webbed, "");
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(webbed, fixReference: false));
            SE_Threaded threaded = ScriptableObject.CreateInstance<SE_Threaded>();
            (threaded.name, threaded.m_name, threaded.m_ttl) = ("VAE_Threaded", "", 1.2f);
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(threaded, fixReference: false));
            foreach (Element element in System.Enum.GetValues(typeof(Element))) { ties[element] = Wands.Shown<Tether>("VAE_wand_thread", element, TieLasts + 1f); }
        }

        internal static GameObject Ball(Element element) {
            GameObject web = PrefabManager.Instance.CreateClonedPrefab($"VAE_staff_web_{element}", Spells.Of("blob_aoe", element));
            Aoe area = web.GetComponentInChildren<Aoe>(true);
            (area.m_ttl, area.m_hitInterval, area.m_radius) = (WebLasts, 1f, WebRadius);
            area.m_hitOwner = area.m_hitFriendly = false;
            SpellPiece piece = area.GetComponent<SpellPiece>();
            (piece.Share, piece.Lies, piece.Leaves) = (WebShare, true, Webbed);
            web.AddComponent<Pool>().Spell = "web";
            WebShape shape = web.AddComponent<WebShape>();
            (shape.Element, shape.Radius, shape.Seconds) = (element, WebRadius, WebLasts);
            foreach (ParticleSystem particles in web.GetComponentsInChildren<ParticleSystem>(true)) { Object.DestroyImmediate(particles); }
            foreach (Renderer renderer in web.GetComponentsInChildren<Renderer>(true)) { renderer.enabled = false; }
            PrefabManager.Instance.AddPrefab(web);

            GameObject ball = PrefabManager.Instance.CreateClonedPrefab($"VAE_staff_ball_{element}", Spells.Of("staff_fireball_projectile", element));
            Wands.Shape(ball, element, Missile.Thread, 1f);
            Projectile projectile = ball.GetComponent<Projectile>();
            (projectile.m_aoe, projectile.m_spawnOnHit, projectile.m_spawnOnHitChance) = (WebRadius, web, 1f);
            projectile.m_hitEffects = Wands.With(new EffectList(), Wands.Shown<ThreadBurst>("VAE_staff_threads", element, 0.5f, burst => burst.Radius = WebRadius));
            PrefabManager.Instance.AddPrefab(ball);
            return ball;
        }

        internal static void Tie(Attack attack, Element element, bool charged) {
            Humanoid caster = attack.m_character;
            Character first = Wands.Aimed(caster, out Vector3 end);
            if (first == null) {
                Tie(element, caster).To(end);
                return;
            }
            Tether.CutAll();
            List<Character> targets = new List<Character> { first };
            if (charged) {
                targets.AddRange(Wands.Targets(caster, first.GetCenterPoint(), TieReach).Where(one => one != first && Vector3.Distance(one.GetCenterPoint(), caster.GetCenterPoint()) < Snaps)
                    .OrderBy(one => Vector3.Distance(one.GetCenterPoint(), first.GetCenterPoint())).Take(2).ToArray());
            }
            foreach (Character target in targets) { Tie(element, caster).To(target, attack, slows: charged); }
            caster.RaiseSkill(attack.m_weapon.m_shared.m_skillType, attack.m_raiseSkillAmount);
        }

        // The place of its caster is how other games know whose it is.
        private static Tether Tie(Element element, Character caster) => Object.Instantiate(ties[element], caster.transform.position, Quaternion.identity).GetComponent<Tether>();
    }
}
