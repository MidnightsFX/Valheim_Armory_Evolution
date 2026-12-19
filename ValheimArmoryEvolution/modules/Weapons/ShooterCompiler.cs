using UnityEngine;
using static ValheimArmoryEvolution.modules.Weapons.WeaponDraft;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal static class ShooterCompiler {
        internal static void Fill(WeaponDraft draft, BowWeapon bow) {
            WeaponBuild build = draft.Build;
            LimbStats limb = bow.Limb.StatsOf(build);
            BowGripStats grip = bow.Grip.StatsOf(build);
            Attack attack = Shot(draft, limb.Damage, limb.DamagePerLevel, bow.Tip.StatsOf(build), bow.Wrap.StatsOf(build));
            attack.m_drawDurationMin = Hundredths(limb.DrawTime * draft.Style.DrawTime);
            attack.m_drawStaminaDrain = Tenths(limb.DrawStamina * grip.StaminaFactor * draft.Style.Stamina * (draft.Gem?.Stamina ?? 1f));
            attack.m_projectileVel = Mathf.Round(limb.ArrowSpeed * draft.Style.ArrowSpeed);
            attack.m_projectileAccuracy = Mathf.Max(0f, Tenths(grip.Spread + draft.Style.Spread));
            draft.Weapon.DrawnWalk = limb.DrawnWalk;
            draft.Weapon.DrawnRun = limb.DrawnRun;
            draft.Weapon.SkilledDraw = limb.SkilledDraw;
        }

        // The game's crossbows never get steadier with skill, so the spread is the same at every skill.
        internal static void Fill(WeaponDraft draft, CrossbowWeapon crossbow) {
            WeaponBuild build = draft.Build;
            ProdStats prod = crossbow.Prod.StatsOf(build);
            Attack attack = Shot(draft, prod.Damage, prod.DamagePerLevel, crossbow.Stirrup.StatsOf(build), crossbow.Stock.StatsOf(build));
            attack.m_reloadTime = Hundredths(prod.ReloadTime * draft.Style.ReloadTime);
            attack.m_reloadStaminaDrain = Tenths(prod.ReloadStamina * draft.Style.Stamina * (draft.Gem?.Stamina ?? 1f));
            attack.m_projectileVel = Mathf.Round(prod.BoltSpeed * draft.Style.BoltSpeed);
            attack.m_projectileAccuracy = Mathf.Max(0f, Tenths(prod.Spread + draft.Style.Spread));
            draft.Weapon.ReloadWalk = prod.ReloadWalk;
            draft.Weapon.ReloadRun = prod.ReloadRun;
            draft.Weapon.SkilledReload = prod.SkilledReload;
        }

        // The game adds a bow's or crossbow's damage to that of the arrow or bolt it shoots, so what the gem adds rides on every shot.
        private static Attack Shot(WeaponDraft draft, Damages damage, Damages damagePerLevel, EndStats end, RimStats body) {
            draft.SetDamage(damage, damagePerLevel, end);
            draft.SetDurability(body.Durability, body.DurabilityPerLevel);
            Attack attack = draft.Shared.m_attack = draft.Vanilla.m_attack.Clone();
            draft.AddGemTo(attack);
            draft.AddGemEffects();
            return attack;
        }
    }
}
