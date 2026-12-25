using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;
using static ValheimArmoryEvolution.modules.Weapons.WeaponDraft;

namespace ValheimArmoryEvolution.modules.Weapons {

    // Its core sets the spell and its strength, and an essence in that the element.
    internal abstract class SpellWeapon : MagicWeapon {
        internal readonly WeaponComponent<CoreStats> Core;

        protected SpellWeapon(WeaponType type, WeaponComponent<CoreStats> core, WeaponComponent<HolderStats> binding, WeaponComponent<StaffStats> stock) : base(type, core, binding, stock) => Core = core;

        internal static Element ElementOf(WeaponBuild build) {
            PartMaterial essence = build.Lead.Materials.FirstOrDefault(material => material.Kind == MaterialKind.Essence);
            return essence != null && Enum.TryParse(essence.Like.Name, out Element element) ? element : Element.Fire;
        }

        internal override Color LightOf(WeaponBuild build) => Spells.ColorOf(ElementOf(build));
        internal override string BodyOf(WeaponBuild build, int part) => base.BodyOf(build, part) is string body ? $"{body}_{ElementOf(build)}" : null;
        internal override IEnumerable<string> BodySheets(string body) => Enum.GetNames(typeof(Element)).Select(element => $"{body}_{element}");
    }

    internal sealed class StaffWeapon : SpellWeapon {
        internal StaffWeapon(WeaponType type, WeaponComponent<CoreStats> core, WeaponComponent<HolderStats> binding, WeaponComponent<StaffStats> stock) : base(type, core, binding, stock) { }

        internal SpellPattern PatternOf(WeaponBuild build) => Core.Like(build.Lead.Style, SpellPattern.Orb);
        internal override string RunesOf(WeaponBuild build) => ElementOf(build).ToString();

        internal override string VanillaOf(WeaponBuild build) => Spells.StaffOf(PatternOf(build));
        // One hit of a stream does a sixth of what a ball does, which is no fault of its shape.
        internal override PartStyle PlainStyle(WeaponBuild build) {
            PartStyle core = WeaponSettings.Style(build, 0);
            return new PartStyle { Damage = core.Damage, Stamina = core.Stamina, Knockback = core.Knockback, GemShare = core.GemShare, MoveSpeed = core.MoveSpeed };
        }
        internal override string EffectOf(WeaponBuild build, int part) => part == 0 ? $"$vae_spell_{PatternOf(build)}".ToLowerInvariant() : base.EffectOf(build, part);

        internal override void Compile(WeaponDraft draft) {
            PartStyle style = draft.Style;
            CoreStats core = Core.StatsOf(draft.Build);
            Spell spell = Spells.Of(PatternOf(draft.Build), ElementOf(draft.Build));
            HitData.DamageType blow = spell.Pierces ? HitData.DamageType.Pierce : HitData.DamageType.Blunt;
            HoldBy(draft);
            // The Orb of Ahri raises blood magic.
            draft.Shared.m_skillType = Skills.SkillType.ElementalMagic;
            draft.Shared.m_startEffect = spell.StartEffect;
            draft.Shared.m_triggerEffect = spell.TriggerEffect;
            draft.Shared.m_damages = Damage(spell.Element, blow, core.Damage * style.Damage, draft.Gem?.Damage, style.GemShare);
            draft.Shared.m_damagesPerLevel = Damage(spell.Element, blow, core.DamagePerLevel * style.Damage, draft.Gem?.DamagePerLevel, style.GemShare);
            draft.Shared.m_attack = spell.Attack.Clone();
            SetCost(draft, draft.Shared.m_attack, core.Stamina, core.Eitr);
            SetGem(draft, draft.Shared.m_attack);
        }

        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Staff(weapon, quality);
    }
}
