using System.Linq;
using ValheimArmoryEvolution.modules.Combat;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal static class MeleeCompiler {
        internal static void Fill(WeaponDraft draft, MeleeWeapon weapon) {
            WeaponBuild build = draft.Build;
            LeadStats lead = weapon.Lead.StatsOf(build);
            GuardStats guard = weapon.Guard.StatsOf(build);
            GripStats grip = weapon.Grip.StatsOf(build);
            ItemDrop.ItemData.SharedData shared = draft.Shared, vanilla = draft.Vanilla;
            ItemDrop.ItemData.SharedData combo = weapon.Game.Combo == null ? vanilla : WeaponItems.SharedOf(weapon.Game.Combo);

            shared.m_itemType = weapon.ItemType ?? vanilla.m_itemType;
            shared.m_animationState = combo.m_animationState;
            shared.m_toolTier = lead.ToolTier;
            draft.SetDamage(lead.Damage, lead.DamagePerLevel, weapon.End.StatsOf(build));
            draft.SetBlock(guard.Block, guard.BlockPerLevel, guard.Deflection, guard.DeflectionPerLevel, guard.Parry);
            draft.SetDurability(grip.Durability, grip.DurabilityPerLevel);
            shared.m_perfectBlockStaminaRegen = draft.Style.ParryStamina;
            shared.m_blockAdrenaline = WeaponDraft.Tenths(vanilla.m_blockAdrenaline * draft.Style.Adrenaline);
            shared.m_perfectBlockAdrenaline = WeaponDraft.Tenths(vanilla.m_perfectBlockAdrenaline * draft.Style.Adrenaline);

            float staminaFactor = grip.StaminaFactor * draft.Style.Stamina * (draft.Gem?.Stamina ?? 1f);
            shared.m_attack = Attack(draft, combo.m_attack, lead.Stamina * staminaFactor);
            shared.m_secondaryAttack = draft.Weapon.Secondary = Attack(draft, weapon.Game.Combo == null ? vanilla.m_secondaryAttack : WeaponMoves.Slam(vanilla), lead.SecondaryStamina * staminaFactor);
            EffectList hits = vanilla.m_hitEffect;
            if (weapon.Game.Combo != null) {
                // The weapon's own effects would play with both attacks, so each carries those of the weapon it comes from, as
                // Valheim Armory's sledges do.
                Carry(shared.m_attack, combo);
                Carry(shared.m_secondaryAttack, vanilla);
                shared.m_startEffect = shared.m_triggerEffect = shared.m_trailStartEffect = shared.m_hitTerrainEffect = hits = new EffectList();
            }
            shared.m_hitEffect = WeaponDraft.With(hits, draft.WithGem?.m_hitEffect, draft.Plain.m_hitEffect);
            draft.AddGemEffects();
            if (weapon.Thrown) { SetThrow(draft); }
        }

        private static Attack Attack(WeaponDraft draft, Attack vanilla, float stamina) {
            Attack attack = vanilla.Clone();
            attack.m_attackStamina = WeaponDraft.Tenths(stamina);
            // For a throw this is how far in front of the hand it starts.
            if (attack.m_attackProjectile == null) { attack.m_attackRange += draft.Style.Range; }
            attack.m_staggerMultiplier *= draft.Style.Stagger;
            attack.m_speedFactor *= draft.Style.SwingMove;
            attack.m_attackAdrenaline *= draft.Style.Adrenaline;
            attack.m_staminaReturnPerMissingHP += draft.Style.HurtStamina;
            draft.AddGemTo(attack);
            return attack;
        }

        private static void SetThrow(WeaponDraft draft) {
            Attack throwing = draft.Shared.m_secondaryAttack;
            throwing.m_damageMultiplier *= draft.Style.Throw;
            throwing.m_projectileVel *= draft.Style.ThrowSpeed;
            throwing.m_attackProjectile = ThrownSpear.Prefab(draft.Build.Lead.Material);
            // The game leaves an attack's own effects out of a throw; ThrownSpear hands these to what flies.
            throwing.m_hitEffect = WeaponDraft.With(Landing(draft.Vanilla), draft.WithGem == null ? draft.Mark?.HitEffect : Landing(draft.WithGem), Landing(draft.Plain));
        }

        private static EffectList Landing(ItemDrop.ItemData.SharedData spear) => spear.m_secondaryAttack.m_attackProjectile.GetComponent<Projectile>().m_hitEffects;

        private static void Carry(Attack attack, ItemDrop.ItemData.SharedData weapon) {
            attack.m_startEffect = weapon.m_startEffect.Then(attack.m_startEffect);
            attack.m_triggerEffect = weapon.m_triggerEffect.Then(attack.m_triggerEffect);
            attack.m_trailStartEffect = weapon.m_trailStartEffect.Then(attack.m_trailStartEffect);
            attack.m_hitEffect = weapon.m_hitEffect.Then(attack.m_hitEffect);
            attack.m_hitTerrainEffect = weapon.m_hitTerrainEffect.Then(attack.m_hitTerrainEffect);
        }

        private static EffectList Then(this EffectList first, EffectList second) => new EffectList { m_effectPrefabs = first.m_effectPrefabs.Concat(second.m_effectPrefabs).ToArray() };
    }
}
