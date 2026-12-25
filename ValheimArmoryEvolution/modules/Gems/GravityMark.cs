using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Gems {

    // Drags other creatures to the target and bursts when the target dies. Never touches players.
    internal class GravityMark : GemMark {
        private float untilPull;
        private int level = 1;

        private static GravityMarkStats Stats => WeaponSettings.Stats(Gem.AncientPurple).GravityMark;

        protected override float Duration => Stats.Duration;

        private float BlastDamage => Stats.BlastDamage + Stats.BlastDamagePerLevel * (level - 1);

        public override void Setup(Character character) {
            base.Setup(character);
            character.m_onDeath += Burst;
        }

        public override void Stop() {
            base.Stop();
            m_character.m_onDeath -= Burst;
        }

        public override void SetLevel(int itemLevel, float skillLevel) => level = Mathf.Max(1, itemLevel);

        public override void UpdateStatusEffect(float dt) {
            base.UpdateStatusEffect(dt);
            untilPull -= dt;
            if (untilPull > 0f) { return; }
            untilPull = Stats.Interval;
            Vector3 centre = m_character.transform.position;
            bool pulled = false;
            foreach (Character other in Near(Stats.PullRange).Where(other => Stats.PullsBosses || other.IsBoss() == false)
                .OrderBy(other => Vector3.Distance(other.transform.position, centre)).Take(Stats.MostPulled)) {
                pulled |= Pull(other, centre - other.transform.position);
            }
            if (pulled) { MarkLooks.Pull(m_character.GetCenterPoint(), Stats.PullRange); }
        }

        // A hit without damage, because only the machine that runs a creature can push it.
        private bool Pull(Character other, Vector3 toTarget) {
            // Any hit on a staggering creature looks and sounds like a critical one.
            if (other.IsStaggering()) { return false; }
            toTarget.y = 0f;
            float gap = toTarget.magnitude - m_character.GetRadius() - other.GetRadius();
            if (gap <= 0.2f) { return false; }
            // A push moves a creature at a fixed 20 m/s for a time that grows with force over mass, which comes to
            // force / (2 x mass) meters. No more than the gap, so that nothing is thrown past the target.
            float force = Mathf.Min(Stats.PullStrength, gap * 2f * other.GetMass());
            other.Damage(new HitData { m_point = other.GetCenterPoint(), m_dir = toTarget.normalized, m_pushForce = force, m_blockable = false });
            return true;
        }

        private void Burst() {
            Vector3 centre = m_character.GetCenterPoint();
            MarkLooks.Blast(centre, Stats.BlastRange);
            foreach (Character other in Near(Stats.BlastRange)) {
                HitData hit = new HitData(BlastDamage) {
                    m_point = other.GetCenterPoint(),
                    m_dir = (other.GetCenterPoint() - centre).normalized,
                    m_blockable = false,
                };
                hit.SetAttacker(Marker);
                other.Damage(hit);
            }
        }

        private List<Character> Near(float range) {
            List<Character> near = new List<Character>();
            Character.GetCharactersInRange(m_character.transform.position, range, near);
            near.RemoveAll(other => other == m_character || other.IsPlayer() || other.IsDead() || (other.IsTamed() && Stats.AffectsTamed == false) || IsPeaceful(other));
            return near;
        }

        // Dvergr, until someone angers them.
        private static bool IsPeaceful(Character other) => other.GetBaseAI() is BaseAI ai && ai != null && ai.IsAggravatable() && ai.IsAggravated() == false;

        public override string GetTooltipString() {
            return Localization.instance.Localize("$vae_gravitymark_tooltip", $"{Stats.PullRange:0.#}", $"{Stats.Interval:0.#}", $"{BlastDamage:0.#}", $"{Stats.Duration:0.#}");
        }
    }
}
