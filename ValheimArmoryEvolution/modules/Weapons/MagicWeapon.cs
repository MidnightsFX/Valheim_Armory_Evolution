using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;
using static ValheimArmoryEvolution.modules.Weapons.WeaponDraft;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What is made at the Seidr Altar: what leads it sets what a cast does, its binding holds the gem and sets how fast eitr
    // comes back, and its stock how long it lasts and how it blocks.
    internal abstract class MagicWeapon : WeaponDefinition {
        internal readonly WeaponComponent<HolderStats> Binding;
        internal readonly WeaponComponent<StaffStats> Stock;

        protected MagicWeapon(WeaponType type, WeaponComponent lead, WeaponComponent<HolderStats> binding, WeaponComponent<StaffStats> stock) : base(type, lead, binding, stock) {
            (Binding, Stock) = (binding, stock);
            GripSheet = "StaffStock";
            // The game has no staffs with gems, so theirs sound like a crossbow's.
            Game = new GameWeapons {
                Base = "StaffFireball",
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "CrossbowRipperBlood" }, { Gem.Iolite, "CrossbowRipperLightning" }, { Gem.Jade, "CrossbowRipperNature" },
                },
                WithoutGem = "CrossbowRipper",
                Bloodlit = "CrossbowGold",
            };
            Icon = _ => IconView.StaffHead;
        }

        // Of the light it gives.
        internal abstract Color LightOf(WeaponBuild build);

        // stamina: what a cast takes without eitr foods, and nothing for one that always takes eitr.
        internal static bool TakesEitr(float stamina) => stamina <= 0f || ValConfig.EitrFoods.Value;

        internal override Station Station => Station.SeidrAltar;
        internal override WeaponAssembler AddAssembler(GameObject attach) => attach.AddComponent<StaffAssembler>();

        // All that does not come from what leads it.
        protected void HoldBy(WeaponDraft draft) {
            HolderStats holder = Binding.StatsOf(draft.Build);
            StaffStats stock = Stock.StatsOf(draft.Build);
            // Dundr is held as a crossbow is.
            draft.Shared.m_animationState = ItemDrop.ItemData.AnimationState.Staves;
            draft.Shared.m_attackForce = Mathf.Round(holder.Knockback * draft.Style.Knockback);
            draft.Shared.m_eitrRegenModifier = holder.EitrRegen + draft.Style.EitrRegen;
            draft.SetBlock(stock.Block, 0f, stock.Deflection, stock.DeflectionPerLevel, stock.Parry);
            draft.SetDurability(stock.Durability, stock.DurabilityPerLevel);
        }

        protected static void SetCost(WeaponDraft draft, Attack attack, float stamina, float eitr) {
            bool takesEitr = TakesEitr(stamina);
            float cost = Tenths((takesEitr ? eitr : stamina) * draft.StaminaFactor);
            (attack.m_attackStamina, attack.m_attackEitr) = takesEitr ? (0f, cost) : (cost, 0f);
        }

        // What a gem does with a hit, by its share. On a projectile the game would put a spark in place of what that leaves behind.
        protected static void SetGem(WeaponDraft draft, Attack attack) {
            draft.AddGemTo(attack);
            draft.AddGemEffects();
            draft.Shared.m_attackStatusEffectChance *= draft.Gem?.NatureChance > 0f ? draft.Style.GemShare : 1f;
            draft.Weapon.Spark = attack.m_spawnOnHit;
            draft.Weapon.SparkChance = attack.m_spawnOnHitChance * draft.Style.GemShare;
            (attack.m_spawnOnHit, attack.m_spawnOnHitChance) = (null, 0f);
        }

        // Half of it a blow, as spirit alone leaves most of what lives unharmed. Pieces of a spell do too little for whole numbers.
        protected static HitData.DamageTypes Damage(WeaponDraft draft, Element element, HitData.DamageType blow, float total) {
            float half = Mathf.Round(total * 5f) / 10f;
            HitData.DamageTypes damage = default;
            switch (blow) {
                case HitData.DamageType.Slash: damage.m_slash += half; break;
                case HitData.DamageType.Pierce: damage.m_pierce += half; break;
                default: damage.m_blunt += half; break;
            }
            Spells.Add(ref damage, element, half);
            damage.m_slash = Tenths(damage.m_slash);
            damage.m_pierce = Tenths(damage.m_pierce);
            damage.m_blunt = Tenths(damage.m_blunt);
            damage.m_fire = Tenths(damage.m_fire);
            damage.m_frost = Tenths(damage.m_frost);
            damage.m_lightning = Tenths(damage.m_lightning);
            damage.m_poison = Tenths(damage.m_poison);
            damage.m_spirit = Tenths(damage.m_spirit);
            // Not rounded, as a tenth is much of what a gem adds to a piece of a spell.
            draft.AddGemDamage(ref damage);
            return damage;
        }
    }
}
