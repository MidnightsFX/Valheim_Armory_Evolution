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

            shared.m_itemType = build.Dual ? ItemDrop.ItemData.ItemType.TwoHandedWeapon : weapon.ItemType ?? vanilla.m_itemType;
            shared.m_animationState = combo.m_animationState;
            shared.m_toolTier = lead.ToolTier;
            draft.SetDamage(lead.Damage, lead.DamagePerLevel, weapon.End.StatsOf(build));
            draft.SetBlock(guard.Block, guard.BlockPerLevel, guard.Deflection, guard.DeflectionPerLevel, guard.Parry);
            draft.SetDurability(grip.Durability, grip.DurabilityPerLevel);
            shared.m_perfectBlockStaminaRegen = draft.Style.ParryStamina;
            shared.m_blockAdrenaline = WeaponDraft.Tenths(vanilla.m_blockAdrenaline * draft.Style.Adrenaline);
            shared.m_perfectBlockAdrenaline = WeaponDraft.Tenths(vanilla.m_perfectBlockAdrenaline * draft.Style.Adrenaline);

            float staminaFactor = grip.StaminaFactor * draft.StaminaFactor;
            shared.m_attack = Attack(draft, combo.m_attack, lead.Stamina * staminaFactor);
            // The game's pickaxes have no secondary and its spears are thrown, so ours have the same attack with another swing.
            bool swings = vanilla.m_secondaryAttack.m_attackAnimation != "" && vanilla.m_secondaryAttack.m_attackProjectile == null;
            Attack secondary = weapon.Throwing != null ? Thrower(draft).m_secondaryAttack : weapon.Game.Combo != null ? WeaponMoves.Slam(vanilla) : swings ? vanilla.m_secondaryAttack : vanilla.m_attack;
            shared.m_secondaryAttack = draft.Weapon.Secondary = Attack(draft, secondary, lead.SecondaryStamina * staminaFactor);
            EffectList hits = vanilla.m_hitEffect;
            if (weapon.Game.Combo != null) {
                // The weapon's own effects would play with both attacks, so each carries those of the weapon it comes from, as
                // Valheim Armory's sledges do.
                Carry(shared.m_attack, combo);
                Carry(shared.m_secondaryAttack, vanilla);
                shared.m_startEffect = shared.m_triggerEffect = shared.m_trailStartEffect = shared.m_hitTerrainEffect = hits = new EffectList();
            }
            if (weapon.Punches.Contains(build.Lead.Style)) {
                Punch(shared.m_attack, vanilla);
                Punch(shared.m_secondaryAttack, vanilla);
            }
            shared.m_hitEffect = WeaponDraft.With(hits, draft.WithGem?.m_hitEffect, draft.Plain.m_hitEffect);
            draft.AddGemEffects();
            if (weapon.Throwing != null) { SetThrow(draft); }
            if (weapon.Lunges) {
                shared.m_secondaryAttack.m_damageMultiplier *= draft.Style.Lunge;
                shared.m_secondaryAttack.m_staggerMultiplier *= draft.Style.LungeStagger;
            }
            if (vanilla.m_spawnOnHitTerrain != null) { shared.m_spawnOnHitTerrain = Digging.Hole(vanilla.m_spawnOnHitTerrain, draft.Style.Dig); }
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

        // The game's fist weapons all have claws: on top of the sounds of a punch, which are the weapon's own, their attacks add
        // those of a sword.
        private static void Punch(Attack attack, ItemDrop.ItemData.SharedData fist) {
            attack.m_trailStartEffect = fist.m_startEffect;
            attack.m_hitEffect = new EffectList { m_effectPrefabs = attack.m_hitEffect.m_effectPrefabs.Where(effect => effect.m_prefab.name != "sfx_sword_hit").ToArray() };
        }

        private static void SetThrow(WeaponDraft draft) {
            Attack throwing = draft.Shared.m_secondaryAttack;
            throwing.m_damageMultiplier *= draft.Style.Throw * ((MeleeWeapon)draft.Build.Definition).ThrowDamage;
            throwing.m_projectileVel *= draft.Style.ThrowSpeed;
            throwing.m_attackProjectile = ThrownWeapon.Prefab(draft.Build);
            // The game leaves an attack's own effects out of a throw; ThrownWeapon hands these to what flies.
            throwing.m_hitEffect = WeaponDraft.With(Landing(Thrower(draft)), draft.WithGem == null ? draft.Mark?.HitEffect : Landing(GemThrower(draft)), Landing(WeaponItems.SharedOf(Throwing(draft).WithoutGem)));
        }

        private static GameWeapons Throwing(WeaponDraft draft) => ((MeleeWeapon)draft.Build.Definition).Throwing;
        private static ItemDrop.ItemData.SharedData Thrower(WeaponDraft draft) => WeaponItems.SharedOf(Throwing(draft).Tier(draft.Build.Lead.Material));
        private static ItemDrop.ItemData.SharedData GemThrower(WeaponDraft draft) =>
            WeaponItems.SharedOf(Throwing(draft).WithGems[draft.Build.Gem == Gem.Earthspirit ? Gem.Jade : draft.Build.Gem]);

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
