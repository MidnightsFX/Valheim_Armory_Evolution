using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Gems {

    // Weakens every attack of the target: swings, projectiles and area attacks alike.
    internal class DarkMist : GemMark {
        private static DarkMistStats Stats => WeaponSettings.Stats(Gem.AncientBlack).DarkMist;

        protected override float Duration => Stats.Duration;

        public override void ModifyAttack(Skills.SkillType skill, ref HitData hitData) {
            hitData.m_damage.Modify(1f - Stats.Weakens * (m_character.IsBoss() ? Stats.OnBosses : 1f));
        }

        public override string GetTooltipString() {
            return Localization.instance.Localize("$vae_darkmist_tooltip", Percent(Stats.Weakens), $"{Stats.Duration:0.#}");
        }
    }
}
