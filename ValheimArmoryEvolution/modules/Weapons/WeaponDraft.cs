using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Gems;

namespace ValheimArmoryEvolution.modules.Weapons {

    // A build while its stats are worked out: what they come from, and the steps that more than one family takes.
    internal sealed class WeaponDraft {
        internal readonly CompiledWeapon Weapon;
        internal readonly WeaponBuild Build;
        // What the shapes of the parts do together.
        internal readonly PartStyle Style;
        // What the shapes and the gem do to the cost of every attack.
        internal float StaminaFactor => Style.Stamina * (Gem?.Stamina ?? 1f);
        // The game's weapon of the same tier, and ours, which starts as a copy of it.
        internal readonly ItemDrop.ItemData.SharedData Vanilla, Shared;
        // Null for no gem, and the mark for one that leaves none.
        internal readonly GemStats Gem;
        internal readonly GemMark Mark;
        // The game's weapon with this gem, null when it has none, and the same one without a gem.
        internal readonly ItemDrop.ItemData.SharedData WithGem, Plain;
        private readonly GameWeapons game;

        // A plain draft keeps the weight of the shapes, and what the type says. without: a part whose shape does nothing.
        internal WeaponDraft(CompiledWeapon weapon, bool plain = false, int? without = null) {
            Weapon = weapon;
            Build = weapon.Build;
            game = Build.Definition.Game;
            Style = Combined(Build, without);
            if (plain) {
                float weight = Style.Weight;
                Style = Build.Definition.PlainStyle(Build);
                Style.Weight = weight;
            }
            Weapon.Style = Style;
            Vanilla = WeaponItems.SharedOf(Build.Definition.VanillaOf(Build));
            Shared = weapon.Shared ??= Copy(Vanilla);
            Gem = WeaponSettings.Stats(Build.Gem);
            Mark = GemMarks.Of(Build.Gem);
            if (Build.Definition.TakesGem) {
                // The game has no weapon with earthspirit, so that sounds like jade.
                WithGem = game.WithGems.TryGetValue(Build.Gem == Weapons.Gem.Earthspirit ? Weapons.Gem.Jade : Build.Gem, out string name) ? WeaponItems.SharedOf(name) : null;
                Plain = WeaponItems.SharedOf(game.WithoutGem);
            }

            Shared.m_name = $"{(Build.Dual ? "$vae_dual " : "")}{Build.Lead.Material.NameToken} {Build.Component(0).ShapeToken(Build.Lead.Style)}";
            Shared.m_description = Build.Definition.DescriptionToken(Build.Dual);
            // Two made as one weigh and slow as much as one in each hand, which the game adds up.
            Shared.m_weight = Style.Weight * Build.Count;
            Shared.m_movementModifier = Style.MoveSpeed * Build.Count;
            Shared.m_blockStaminaModifier = Style.BlockStamina * Build.Count;
            Shared.m_dodgeStaminaModifier = Style.DodgeStamina * Build.Count;
            Shared.m_runStaminaModifier = Style.RunStamina * Build.Count;
        }

        internal void SetDamage(Damages damage, Damages perLevel, EndStats end) {
            Shared.m_damages = Rounded(damage, Style.Damage, Style.Chop, Style.Mining);
            // The game's battleaxes gain half a point of chop a level.
            Shared.m_damagesPerLevel = Rounded(perLevel, chopStep: 0.5f);
            AddGemDamage(ref Shared.m_damages);
            AddGemDamage(ref Shared.m_damagesPerLevel);
            Shared.m_attackForce = Mathf.Round(end.Knockback * Style.Knockback);
            Shared.m_backstabBonus = Tenths(end.Backstab * Style.Backstab);
        }

        internal void AddGemDamage(ref HitData.DamageTypes damage) {
            if (Gem?.DamageShare != null) { damage.Add(Gem.DamageShare.Of(damage)); }
        }

        internal void SetBlock(float block, float blockPerLevel, float deflection, float deflectionPerLevel, float parry) {
            Shared.m_blockPower = Mathf.Round(block * Style.Block);
            Shared.m_blockPowerPerLevel = blockPerLevel;
            Shared.m_deflectionForce = Mathf.Round(deflection * Style.Deflection);
            Shared.m_deflectionForcePerLevel = deflectionPerLevel;
            Shared.m_timedBlockBonus = Tenths(parry * Style.Parry);
        }

        internal void SetDurability(float durability, float perLevel) {
            // Both hands wear out the one item.
            Shared.m_maxDurability = Mathf.Round(durability * Style.Durability) * Build.Count;
            Shared.m_durabilityPerLevel = perLevel * Build.Count;
        }

        // What a gem does with every hit of this attack.
        internal void AddGemTo(Attack attack) {
            attack.m_damageMultiplierPerMissingHP = Gem?.DamagePerMissingHealth ?? 0f;
            if (Gem?.SparkChance > 0f) {
                // Thunderblood's is red, and only the game's gold weapons have it.
                string like = Build.Gem == Weapons.Gem.Thunderblood ? (game.Bloodlit ?? game.Tiers[PartMaterial.Gold]) + "_BloodLightning" : game.WithGems[Weapons.Gem.Iolite];
                attack.m_spawnOnHit = WeaponItems.SharedOf(like).m_attack.m_spawnOnHit;
                attack.m_spawnOnHitChance = Gem.SparkChance;
            }
        }

        // What is seen, heard and left on an enemy by a gem. Takes the weapon's attack as it is, so it comes last.
        internal void AddGemEffects() {
            Shared.m_equipEffect = With(Vanilla.m_equipEffect, WithGem?.m_equipEffect ?? Mark?.DrawEffect, Plain.m_equipEffect);
            Shared.m_attack.m_hitEffect = With(Shared.m_attack.m_hitEffect, WithGem?.m_attack.m_hitEffect ?? Mark?.HitEffect, Plain.m_attack.m_hitEffect);
            Shared.m_hitVariant = HitVariant(Build.Gem);
            Shared.m_attackStatusEffect = Mark;
            Shared.m_attackStatusEffectChance = 1f;
            if (Gem?.NatureChance > 0f) {
                Shared.m_attackStatusEffect = WeaponItems.SharedOf(game.WithGems[Weapons.Gem.Jade]).m_attackStatusEffect;
                Shared.m_attackStatusEffectChance = Gem.NatureChance;
            }
        }

        // The color a target burns or is shocked in: orange and blue, blue and red, or green. A creature hit by a weapon that
        // names none burns in all three at once.
        private static short HitVariant(Gem gem) {
            switch (gem) {
                case Weapons.Gem.Frostfire: case Weapons.Gem.Thunderblood: return 1;
                case Weapons.Gem.Earthspirit: return 2;
                default: return 0;
            }
        }

        // Adds the sounds and bursts that tell the game's weapon with a gem from the plain one.
        internal static EffectList With(EffectList effects, EffectList gem, EffectList plain) {
            if (gem == null) { return effects; }
            IEnumerable<EffectList.EffectData> extra = gem.m_effectPrefabs.Where(effect => plain.m_effectPrefabs.All(known => known.m_prefab != effect.m_prefab));
            return new EffectList { m_effectPrefabs = effects.m_effectPrefabs.Concat(extra).ToArray() };
        }

        // The tooltip prints these numbers as they are.
        internal static float Tenths(float value) => Mathf.Round(value * 10f) / 10f;
        internal static float Hundredths(float value) => Mathf.Round(value * 100f) / 100f;

        private static PartStyle Combined(WeaponBuild build, int? without) {
            PartStyle total = new PartStyle();
            foreach (PartStyle part in build.Parts.Where(part => part != without).Select(part => WeaponSettings.Style(build, part))) {
                total.Damage *= part.Damage;
                total.Chop *= part.Chop;
                total.Stamina *= part.Stamina;
                total.Block *= part.Block;
                total.Deflection *= part.Deflection;
                total.Parry *= part.Parry;
                total.Knockback *= part.Knockback;
                total.Backstab *= part.Backstab;
                total.Durability *= part.Durability;
                total.Stagger *= part.Stagger;
                total.Sweep *= part.Sweep;
                total.SwingMove *= part.SwingMove;
                total.Adrenaline *= part.Adrenaline;
                total.Throw *= part.Throw;
                total.ThrowSpeed *= part.ThrowSpeed;
                total.Lunge *= part.Lunge;
                total.LungeDistance *= part.LungeDistance;
                total.LungeStagger *= part.LungeStagger;
                total.DrawTime *= part.DrawTime;
                total.ArrowSpeed *= part.ArrowSpeed;
                total.ReloadTime *= part.ReloadTime;
                total.BoltSpeed *= part.BoltSpeed;
                total.Mining *= part.Mining;
                total.Dig *= part.Dig;
                total.GemShare *= part.GemShare;
                total.Health *= part.Health;
                total.Cooldown *= part.Cooldown;
                total.HealthUse *= part.HealthUse;
                total.BloodMagic *= part.BloodMagic;
                total.Slash += part.Slash;
                total.Pierce += part.Pierce;
                total.Blunt += part.Blunt;
                total.Range += part.Range;
                total.MoveSpeed += part.MoveSpeed;
                total.BlockStamina += part.BlockStamina;
                total.DodgeStamina += part.DodgeStamina;
                total.RunStamina += part.RunStamina;
                total.ParryStamina += part.ParryStamina;
                total.HurtStamina += part.HurtStamina;
                total.Weight += part.Weight;
                total.Spread += part.Spread;
                total.EitrRegen += part.EitrRegen;
                total.HealthCost += part.HealthCost;
                total.HealthDrain += part.HealthDrain;
                total.Rest += part.Rest;
                total.EitrCost += part.EitrCost;
                total.Infusion += part.Infusion;
                total.KeepsLoaded |= part.KeepsLoaded;
            }
            return total;
        }

        private HitData.DamageTypes Rounded(Damages damages, float factor = 1f, float chopFactor = 1f, float miningFactor = 1f, float chopStep = 1f) {
            HitData.DamageTypes result = damages?.ToGame(factor) ?? default;
            result.m_slash = Mathf.Round(result.m_slash);
            result.m_pierce = Mathf.Round(result.m_pierce);
            result.m_blunt = Mathf.Round(result.m_blunt);
            Share(ref result);
            result.m_chop = Mathf.Round((damages?.Chop ?? 0f) * chopFactor / chopStep) * chopStep;
            result.m_pickaxe = Mathf.Round(result.m_pickaxe * miningFactor);
            result.m_fire = Mathf.Round(result.m_fire);
            result.m_frost = Mathf.Round(result.m_frost);
            result.m_lightning = Mathf.Round(result.m_lightning);
            result.m_poison = Mathf.Round(result.m_poison);
            result.m_spirit = Mathf.Round(result.m_spirit);
            return result;
        }

        // What the shares leave over stays as the material has it, and the sum stays the same.
        private void Share(ref HitData.DamageTypes damage) {
            float given = Style.Slash + Style.Pierce + Style.Blunt;
            if (given <= 0f) { return; }
            float total = damage.m_slash + damage.m_pierce + damage.m_blunt, kept = Mathf.Max(0f, 1f - given), whole = given + kept;
            float slash = damage.m_slash * kept + total * Style.Slash, blunt = damage.m_blunt * kept + total * Style.Blunt;
            damage.m_pierce = Mathf.Round((damage.m_pierce * kept + total * Style.Pierce) / whole);
            float left = total - damage.m_pierce;
            damage.m_slash = slash > 0f ? Mathf.Round(left * slash / (slash + blunt)) : 0f;
            damage.m_blunt = left - damage.m_slash;
        }

        private static ItemDrop.ItemData.SharedData Copy(ItemDrop.ItemData.SharedData shared) {
            ItemDrop.ItemData.SharedData copy = (ItemDrop.ItemData.SharedData)memberwiseClone.Invoke(shared, null);
            copy.m_icons = new[] { shared.m_icons[0] };
            return copy;
        }

        private static readonly System.Reflection.MethodInfo memberwiseClone = HarmonyLib.AccessTools.Method(typeof(object), "MemberwiseClone");
    }
}
