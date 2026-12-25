using System;
using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // Its idol sets which creature answers and how strong it is.
    internal sealed class SummonWeapon : MagicWeapon {
        internal readonly WeaponComponent<IdolStats> Idol;

        internal SummonWeapon(WeaponType type, WeaponComponent<IdolStats> idol, WeaponComponent<HolderStats> binding, WeaponComponent<StaffStats> stock) : base(type, idol, binding, stock) => Idol = idol;

        internal SummonIdol HeadOf(int shape) => Idol.Like(shape, SummonIdol.Helmed);
        internal Summon CallOf(WeaponBuild build) => Summons.CallOf(HeadOf(build.Lead.Style));

        internal override Color LightOf(WeaponBuild build) => Summons.All[CallOf(build)].Light;
        internal override string RunesOf(WeaponBuild build) => CallOf(build).ToString();

        internal override IEnumerable<string> LightSheets => Enum.GetNames(typeof(Summon));

        internal override string VanillaOf(WeaponBuild build) => "StaffSkeleton";
        // How strong one creature is beside another is no fault of its idol's shape.
        internal override PartStyle PlainStyle(WeaponBuild build) {
            PartStyle idol = WeaponSettings.Style(build, 0);
            return new PartStyle { Health = idol.Health, Damage = idol.Damage, HealthCost = idol.HealthCost, GemShare = idol.GemShare, MoveSpeed = idol.MoveSpeed };
        }
        internal override string EffectOf(WeaponBuild build, int part) {
            if (part > 0) { return base.EffectOf(build, part); }
            return $"{Summons.NameOf(CallOf(build))}: $vae_summon_{(Summons.IsTough(HeadOf(build.Lead.Style)) ? "tough" : "fierce")}";
        }

        internal override void Compile(WeaponDraft draft) {
            WeaponBuild build = draft.Build;
            IdolStats idol = Idol.StatsOf(build);
            CompiledWeapon weapon = draft.Weapon;
            HoldBy(draft);
            draft.Shared.m_skillType = Skills.SkillType.BloodMagic;
            // The staff itself strikes nothing. What it does is in its summons.
            draft.Shared.m_damages = draft.Shared.m_damagesPerLevel = default;
            weapon.Head = HeadOf(build.Lead.Style);
            weapon.SummonHealth = idol.Health * draft.Style.Health;
            weapon.SummonDamage = idol.Damage * draft.Style.Damage;
            weapon.SummonGem = draft.Gem?.Damage?.ToGame(draft.Style.GemShare) ?? default;
            weapon.SummonGemPerLevel = draft.Gem?.DamagePerLevel?.ToGame(draft.Style.GemShare) ?? default;

            Attack attack = draft.Shared.m_attack = draft.Vanilla.m_attack.Clone();
            attack.m_attackProjectile = Summons.Call;
            attack.m_attackHealthPercentage = WeaponDraft.Tenths(draft.Style.HealthCost * 100f * draft.StaminaFactor);
            SetCost(draft, attack, idol.Stamina, idol.Eitr);
            SetGem(draft, attack);
            attack.m_damageMultiplierPerMissingHP *= draft.Style.GemShare;
        }

        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Summoning(weapon, quality);
    }
}
