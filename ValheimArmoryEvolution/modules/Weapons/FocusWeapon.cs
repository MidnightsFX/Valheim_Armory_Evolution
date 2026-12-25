using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // Held in the off hand, where it adds its element to every hit of the weapon beside it. Its head is its element and its
    // power, which always takes eitr.
    internal sealed class FocusWeapon : WeaponDefinition {
        internal readonly WeaponComponent<FocusStats> Head;
        internal readonly WeaponComponent<SettingStats> Setting;
        internal readonly WeaponComponent<RimStats> Grip;

        internal FocusWeapon(WeaponType type, WeaponComponent<FocusStats> head, WeaponComponent<SettingStats> setting, WeaponComponent<RimStats> grip) : base(type, head, setting, grip) {
            (Head, Setting, Grip) = (head, setting, grip);
            GripSheet = "StaffStock";
            Game = new GameWeapons { Base = "ShieldIronBuckler" };
            Cast = Staff.Definition.Cast;
        }

        internal FocusHead HeadOf(int shape) => Head.Like(shape, FocusHead.Brazier);

        // The eyes of a setting's beasts shine as the head does.
        internal override string RunesOf(WeaponBuild build) => Foci.ElementOf(HeadOf(build.Lead.Style)).ToString();

        internal override Station Station => Station.SeidrAltar;
        internal override bool TakesGem => false;
        internal override string VanillaOf(WeaponBuild build) => Game.Base;

        // What one power takes beside another is no fault of its head's shape.
        internal override PartStyle PlainStyle(WeaponBuild build) {
            PartStyle head = WeaponSettings.Style(build, 0);
            return new PartStyle { EitrCost = head.EitrCost, Rest = head.Rest };
        }
        internal override string EffectOf(WeaponBuild build, int part) => part > 0 ? base.EffectOf(build, part) : $"$vae_focus_{HeadOf(build.Lead.Style)}".ToLowerInvariant();

        internal override void Compile(WeaponDraft draft) {
            FocusStats head = Head.StatsOf(draft.Build);
            RimStats grip = Grip.StatsOf(draft.Build);
            PartStyle style = draft.Style;
            draft.Weapon.Focus = new FocusPower {
                Head = HeadOf(draft.Build.Lead.Style), Infusion = head.Infusion + style.Infusion, InfusionPerLevel = head.InfusionPerLevel,
                Power = head.Power * style.Damage, PowerPerLevel = head.PowerPerLevel * style.Damage,
                Eitr = style.EitrCost * style.Stamina, Cooldown = style.Rest * (1f - Setting.StatsOf(draft.Build).Haste) * style.Cooldown,
            };
            draft.SetBlock(0f, 0f, 0f, 0f, 0f);
            draft.SetDurability(grip.Durability, grip.DurabilityPerLevel);
            // At the side, as a sword is.
            draft.Shared.m_animationState = ItemDrop.ItemData.AnimationState.OneHanded;
        }

        internal override WeaponAssembler AddAssembler(UnityEngine.GameObject attach) => attach.AddComponent<FocusAssembler>();
        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Focus(weapon, quality);
    }
}
