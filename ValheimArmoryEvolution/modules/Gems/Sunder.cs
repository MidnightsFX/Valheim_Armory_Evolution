using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Gems {

    // Creatures have no armor to take away, so the target takes more damage instead. A hit's burning, poison and spirit
    // are raised with the rest of it, but their later ticks are not raised again.
    internal class Sunder : GemMark {
        private static SunderStats Stats => WeaponSettings.Stats(Gem.AncientOrange).Sunder;

        private int stacks;

        protected override float Duration => Stats.Duration;

        public override void SetLevel(int itemLevel, float skillLevel) {
            if (m_character == null || stacks >= Stats.MostStacks) { return; }
            stacks++;
            Look.Strengthen(Mathf.Lerp(0.25f, 1f, (stacks - 1f) / Mathf.Max(1f, Stats.MostStacks - 1f)));
            if (stacks == Stats.MostStacks) { MarkLooks.Shatter(m_character.GetCenterPoint()); }
        }

        public override void OnDamaged(HitData hit, Character attacker) => hit.ApplyModifier(1f + stacks * Stats.PerStack);

        public override string GetIconText() => stacks.ToString();

        public override string GetTooltipString() {
            return Localization.instance.Localize("$vae_sunder_tooltip", Percent(Stats.PerStack), Stats.MostStacks.ToString(), $"{Stats.Duration:0.#}");
        }
    }
}
