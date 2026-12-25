using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // A staff for one hand, whose second attack is its spell charged.
    internal sealed class WandWeapon : SpellWeapon {
        internal WandWeapon(WeaponType type, WeaponComponent<CoreStats> core, WeaponComponent<HolderStats> collar, WeaponComponent<StaffStats> handle) : base(type, core, collar, handle) => Cast = Staff.Definition.Cast;

        internal WandCore CoreOf(WeaponBuild build) => Core.Like(build.Lead.Style, WandCore.Fang);

        internal override string VanillaOf(WeaponBuild build) => Game.Base;

        // What one core does and takes beside another is no fault of its shape.
        internal override PartStyle PlainStyle(WeaponBuild build) {
            PartStyle core = WeaponSettings.Style(build, 0);
            return new PartStyle { Damage = core.Damage, Stamina = core.Stamina, Knockback = core.Knockback, GemShare = core.GemShare };
        }
        internal override string EffectOf(WeaponBuild build, int part) => part == 0 ? $"$vae_wandspell_{CoreOf(build)}".ToLowerInvariant() : base.EffectOf(build, part);

        internal override void Compile(WeaponDraft draft) {
            PartStyle style = draft.Style;
            CoreStats core = Core.StatsOf(draft.Build);
            WandCore shape = CoreOf(draft.Build);
            Element element = ElementOf(draft.Build);
            ItemDrop.ItemData.SharedData shared = draft.Shared;
            HoldBy(draft);
            shared.m_itemType = ItemDrop.ItemData.ItemType.OneHandedWeapon;
            shared.m_animationState = ItemDrop.ItemData.AnimationState.OneHanded;
            shared.m_skillType = Skills.SkillType.ElementalMagic;
            shared.m_startEffect = Spells.Of(draft.Vanilla.m_startEffect, element);
            shared.m_triggerEffect = Spells.Of(draft.Vanilla.m_triggerEffect, element);
            HitData.DamageType blow = Wands.All[shape].Blow;
            shared.m_damages = Damage(element, blow, core.Damage * style.Damage, draft.Gem?.Damage, style.GemShare);
            shared.m_damagesPerLevel = Damage(element, blow, core.DamagePerLevel * style.Damage, draft.Gem?.DamagePerLevel, style.GemShare);
            shared.m_attack = Wands.AttackOf(shape, element, charged: false);
            shared.m_secondaryAttack = Wands.AttackOf(shape, element, charged: true);
            SetCost(draft, shared.m_attack, core.Stamina, core.Eitr);
            SetCost(draft, shared.m_secondaryAttack, core.Stamina * Wands.All[shape].ChargedCost, core.Eitr * Wands.All[shape].ChargedCost);
            SetGem(draft, shared.m_secondaryAttack);
            SetGem(draft, shared.m_attack);
            if (shape is WandCore.Whip or WandCore.Maw) {
                // These strike as a blade does, so the game itself leaves the gem's spark.
                foreach (Attack attack in new[] { shared.m_attack, shared.m_secondaryAttack }) { (attack.m_spawnOnHit, attack.m_spawnOnHitChance) = (draft.Weapon.Spark, draft.Weapon.SparkChance); }
            }
        }

        internal override WeaponAssembler AddAssembler(GameObject attach) => attach.AddComponent<WandAssembler>();
        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Wand(weapon, quality);
    }
}
