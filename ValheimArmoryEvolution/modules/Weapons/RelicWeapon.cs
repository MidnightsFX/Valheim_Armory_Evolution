using System;
using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What one relic does and takes, before its holder's skill.
    internal sealed class RelicPower {
        internal RelicHead Head;
        // Meters, a chance, a share, damage or blood held, as the relic has it.
        internal float Power, PerLevel;
        // cost and drain: of its holder's health, the drain a second.
        internal float Reach, Cost, Drain, Cooldown, Learning;

        internal RelicRule Rule => Relics.All[Head];
        internal float At(int quality) => Power + PerLevel * (quality - 1);
        internal float ReachAt(int quality) => Rule.PowerIsReach ? At(quality) : Reach;
    }

    // Held in the off hand and paid for in blood. Its head is its power, its setting makes that ready again sooner, and its grip
    // sets how long it lasts.
    internal sealed class RelicWeapon : WeaponDefinition {
        internal readonly WeaponComponent<RelicStats> Head;
        internal readonly WeaponComponent<SettingStats> Setting;
        internal readonly WeaponComponent<RimStats> Grip;

        internal RelicWeapon(WeaponType type, WeaponComponent<RelicStats> head, WeaponComponent<SettingStats> setting, WeaponComponent<RimStats> grip) : base(type, head, setting, grip) {
            (Head, Setting, Grip) = (head, setting, grip);
            GripSheet = "StaffStock";
            Game = new GameWeapons { Base = "ShieldIronBuckler" };
        }

        internal RelicHead HeadOf(int shape) => Head.Like(shape, RelicHead.Briar);

        internal override Station Station => Station.SeidrAltar;
        internal override bool TakesGem => false;
        internal override string RunesOf(WeaponBuild build) => "Blood";
        internal override IEnumerable<string> LightSheets => new[] { "Blood" };
        internal override string VanillaOf(WeaponBuild build) => Game.Base;

        // What one relic takes beside another is no fault of its head's shape.
        internal override PartStyle PlainStyle(WeaponBuild build) {
            PartStyle head = WeaponSettings.Style(build, 0);
            return new PartStyle { HealthCost = head.HealthCost, HealthDrain = head.HealthDrain, Rest = head.Rest, Range = head.Range, MoveSpeed = head.MoveSpeed };
        }
        internal override string EffectOf(WeaponBuild build, int part) => part > 0 ? base.EffectOf(build, part) : $"$vae_relic_{HeadOf(build.Lead.Style)}".ToLowerInvariant();

        internal override void Compile(WeaponDraft draft) {
            RelicStats head = Head.StatsOf(draft.Build);
            RimStats grip = Grip.StatsOf(draft.Build);
            PartStyle style = draft.Style;
            float haste = (1f - Setting.StatsOf(draft.Build).Haste) * style.Cooldown;
            RelicHead shape = HeadOf(draft.Build.Lead.Style);
            RelicPower relic = draft.Weapon.Relic = new RelicPower {
                Head = shape, Power = head.Power?.Of(shape) ?? 0f, PerLevel = head.PowerPerLevel?.Of(shape) ?? 0f,
                Reach = style.Range + (shape is RelicHead.Mantis or RelicHead.Moth ? head.EyeReach : 0f),
                Cost = style.HealthCost * style.HealthUse, Drain = style.HealthDrain * style.HealthUse * haste, Cooldown = style.Rest * haste, Learning = style.BloodMagic,
            };
            ItemDrop.ItemData.SharedData shared = draft.Shared;
            bool ward = relic.Rule.Ward;
            draft.SetBlock(ward ? relic.Power : 0f, ward ? relic.PerLevel : 0f, relic.Rule.BlockForce, 0f, relic.Rule.Parry);
            draft.SetDurability(grip.Durability, grip.DurabilityPerLevel);
            // At the side, as a sword is.
            shared.m_animationState = ItemDrop.ItemData.AnimationState.OneHanded;
            // A ward is paid for with blood alone, and looks and sounds like it.
            if (ward) { shared.m_blockStaminaModifier = -1f; }
            shared.m_blockEffect = ward ? new EffectList() : draft.Vanilla.m_blockEffect;
        }

        internal override WeaponAssembler AddAssembler(GameObject attach) => attach.AddComponent<RelicAssembler>();
        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Relic(weapon, quality);
    }
}
