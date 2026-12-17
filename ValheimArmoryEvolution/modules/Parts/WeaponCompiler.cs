using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Gems;

namespace ValheimArmoryEvolution.modules.Parts {

    internal class CompiledWeapon {
        internal WeaponBuild Build;
        internal ItemDrop.ItemData.SharedData Shared;
        internal Recipe Recipe;
        internal float DrawnWalk = 1f, DrawnRun, SkilledDraw = 0.2f;
        internal float ReloadWalk = 1f, ReloadRun, SkilledReload = 0.5f;
    }

    // Turns a build into the item data the game reads. Every weapon of the same build shares one result, and a settings
    // change rewrites the results in place, so weapons already in the world follow it.
    internal static class WeaponCompiler {
        private static readonly Dictionary<ulong, CompiledWeapon> compiled = new Dictionary<ulong, CompiledWeapon>();

        internal static void Register() {
            WeaponSettings.Changed += () => {
                foreach (CompiledWeapon weapon in compiled.Values) { Fill(weapon); }
            };
        }

        internal static CompiledWeapon Get(WeaponBuild build) {
            if (compiled.TryGetValue(build.Code, out CompiledWeapon weapon)) { return weapon; }
            weapon = new CompiledWeapon { Build = build };
            compiled.Add(build.Code, weapon);
            Fill(weapon);
            WeaponIcons.Request(weapon);
            return weapon;
        }

        // The plain weapons are compiled before the bars and casts that only this mod has exist, so their recipes lack those.
        internal static void RefillRecipes() {
            foreach (CompiledWeapon weapon in compiled.Values) { WeaponRecipes.Fill(weapon); }
        }

        private static void Fill(CompiledWeapon weapon) {
            if (PartCatalog.IsShield(weapon.Build.Type)) {
                FillShield(weapon);
                return;
            }
            if (PartCatalog.IsBow(weapon.Build.Type)) {
                FillBow(weapon);
                return;
            }
            if (PartCatalog.IsCrossbow(weapon.Build.Type)) {
                FillCrossbow(weapon);
                return;
            }
            WeaponBuild build = weapon.Build;
            LeadMetal lead = (LeadMetal)WeaponSettings.Metal(build, 0);
            GuardMetal guard = (GuardMetal)WeaponSettings.Metal(build, 1);
            GripMetal grip = (GripMetal)WeaponSettings.Metal(build, 2);
            EndMetal end = (EndMetal)WeaponSettings.Metal(build, 3);
            PartStyle style = Combined(build);
            GemStats gem = WeaponSettings.Stats(build.Gem);

            GameWeapons game = WeaponItems.Vanilla(build.Type);
            ItemDrop.ItemData.SharedData vanilla = WeaponItems.SharedOf(game.Tiers[build.Lead.Metal]);
            ItemDrop.ItemData.SharedData withGem = game.WithGems.TryGetValue(build.Gem, out string name) ? WeaponItems.SharedOf(name) : null;
            ItemDrop.ItemData.SharedData shared = weapon.Shared ??= vanilla.Copy();

            shared.m_name = $"{PartCatalog.NameToken(build.Lead.Metal)} {PartCatalog.NameToken(build.Kind(0), build.Lead.Style)}";
            shared.m_description = $"$vae_{build.Type}_description".ToLowerInvariant();
            // The game's fist weapons are a pair in one item; ours are one a hand.
            shared.m_itemType = build.Type == WeaponType.Fist ? ItemDrop.ItemData.ItemType.OneHandedWeapon : vanilla.m_itemType;
            ItemDrop.ItemData.SharedData combo = game.Combo == null ? vanilla : WeaponItems.SharedOf(game.Combo);
            shared.m_animationState = combo.m_animationState;
            shared.m_weight = style.Weight;
            shared.m_movementModifier = style.MoveSpeed;
            shared.m_toolTier = lead.ToolTier;

            shared.m_damages = Rounded(lead.Damage, style, style.Damage, style.Chop);
            shared.m_damagesPerLevel = Rounded(lead.DamagePerLevel, style, chopStep: 0.5f);
            if (gem?.Damage != null) { shared.m_damages.Add(gem.Damage.ToGame()); }

            shared.m_blockPower = Mathf.Round(guard.Block * style.Block);
            shared.m_blockPowerPerLevel = guard.BlockPerLevel;
            shared.m_deflectionForce = Mathf.Round(guard.Deflection * style.Deflection);
            shared.m_deflectionForcePerLevel = guard.DeflectionPerLevel;
            shared.m_timedBlockBonus = Tenths(guard.Parry * style.Parry);
            shared.m_attackForce = Mathf.Round(end.Knockback * style.Knockback);
            shared.m_backstabBonus = Tenths(end.Backstab * style.Backstab);
            shared.m_maxDurability = Mathf.Round(grip.Durability * style.Durability);
            shared.m_durabilityPerLevel = grip.DurabilityPerLevel;

            float staminaFactor = grip.StaminaFactor * style.Stamina * (gem?.Stamina ?? 1f);
            shared.m_attack = Attack(combo.m_attack, game, lead.Stamina * staminaFactor, style.Range, gem);
            shared.m_secondaryAttack = Attack(game.Combo == null ? vanilla.m_secondaryAttack : WeaponMoves.Slam(vanilla), game, lead.SecondaryStamina * staminaFactor, style.Range, gem);
            EffectList hits = vanilla.m_hitEffect;
            if (game.Combo != null) {
                // The weapon's own effects would play with both attacks, so each carries those of the weapon it comes from, as
                // Valheim Armory's sledges do.
                Carry(shared.m_attack, combo);
                Carry(shared.m_secondaryAttack, vanilla);
                shared.m_startEffect = shared.m_triggerEffect = shared.m_trailStartEffect = shared.m_hitTerrainEffect = hits = new EffectList();
            }

            ItemDrop.ItemData.SharedData plain = WeaponItems.SharedOf(game.WithoutGem);
            shared.m_hitEffect = hits.With(withGem?.m_hitEffect, plain.m_hitEffect);
            GemMark mark = GemMarks.Of(build.Gem);
            shared.m_equipEffect = vanilla.m_equipEffect.With(withGem?.m_equipEffect ?? mark?.DrawEffect, plain.m_equipEffect);
            shared.m_attack.m_hitEffect = shared.m_attack.m_hitEffect.With(withGem?.m_attack.m_hitEffect ?? mark?.HitEffect, plain.m_attack.m_hitEffect);

            if (build.Type == WeaponType.Spear) {
                Attack throwing = shared.m_secondaryAttack;
                throwing.m_damageMultiplier *= style.Throw;
                throwing.m_projectileVel *= style.ThrowSpeed;
                throwing.m_attackProjectile = ThrownSpear.Prefab(build.Lead.Metal);
                // The game leaves an attack's own effects out of a throw; ThrownSpear hands these to what flies.
                throwing.m_hitEffect = Landing(vanilla).With(withGem == null ? mark?.HitEffect : Landing(withGem), Landing(plain));
            }

            shared.m_attackStatusEffect = mark;
            shared.m_attackStatusEffectChance = 1f;
            if (gem?.NatureChance > 0f) {
                shared.m_attackStatusEffect = WeaponItems.SharedOf(game.WithGems[Gem.Jade]).m_attackStatusEffect;
                shared.m_attackStatusEffectChance = gem.NatureChance;
            }

            WeaponRecipes.Fill(weapon);
        }

        // A shield keeps everything else of the game's shield of its shape and tier: its bash, sounds and adrenaline.
        private static void FillShield(CompiledWeapon weapon) {
            WeaponBuild build = weapon.Build;
            FaceMetal face = (FaceMetal)WeaponSettings.Metal(build, 0);
            RimMetal rim = (RimMetal)WeaponSettings.Metal(build, 2);
            PartStyle style = Combined(build);
            ItemDrop.ItemData.SharedData vanilla = WeaponItems.SharedOf(WeaponItems.Vanilla(build.Type).Tiers[build.Lead.Metal]);
            ItemDrop.ItemData.SharedData shared = weapon.Shared ??= vanilla.Copy();

            shared.m_name = $"{PartCatalog.NameToken(build.Lead.Metal)} {PartCatalog.NameToken(build.Kind(0), build.Lead.Style)}";
            shared.m_description = $"$vae_{build.Type}_description".ToLowerInvariant();
            shared.m_weight = face.Weight + style.Weight;
            shared.m_movementModifier = style.MoveSpeed;
            shared.m_blockPower = Mathf.Round(face.Block * style.Block);
            shared.m_blockPowerPerLevel = face.BlockPerLevel;
            shared.m_deflectionForce = Mathf.Round(face.Deflection * style.Deflection);
            shared.m_deflectionForcePerLevel = face.DeflectionPerLevel;
            shared.m_timedBlockBonus = Tenths(face.Parry * style.Parry);
            shared.m_maxDurability = Mathf.Round(rim.Durability * style.Durability);
            shared.m_durabilityPerLevel = rim.DurabilityPerLevel;
            WeaponRecipes.Fill(weapon);
        }

        private static void FillBow(CompiledWeapon weapon) {
            WeaponBuild build = weapon.Build;
            LimbMetal limb = (LimbMetal)WeaponSettings.Metal(build, 0);
            BowGripMetal grip = (BowGripMetal)WeaponSettings.Metal(build, 1);
            Attack attack = FillShooter(weapon, limb.Damage, limb.DamagePerLevel, (EndMetal)WeaponSettings.Metal(build, 2),
                (RimMetal)WeaponSettings.Metal(build, 3), out PartStyle style, out GemStats gem);
            attack.m_drawDurationMin = Mathf.Round(limb.DrawTime * style.DrawTime * 100f) / 100f;
            attack.m_drawStaminaDrain = Tenths(limb.DrawStamina * grip.StaminaFactor * style.Stamina * (gem?.Stamina ?? 1f));
            attack.m_projectileVel = Mathf.Round(limb.ArrowSpeed * style.ArrowSpeed);
            attack.m_projectileAccuracy = Mathf.Max(0f, Tenths(grip.Spread + style.Spread));
            weapon.DrawnWalk = limb.DrawnWalk;
            weapon.DrawnRun = limb.DrawnRun;
            weapon.SkilledDraw = limb.SkilledDraw;
        }

        // The game's crossbows never get steadier with skill, so the spread is the same at every skill.
        private static void FillCrossbow(CompiledWeapon weapon) {
            WeaponBuild build = weapon.Build;
            ProdMetal prod = (ProdMetal)WeaponSettings.Metal(build, 0);
            Attack attack = FillShooter(weapon, prod.Damage, prod.DamagePerLevel, (EndMetal)WeaponSettings.Metal(build, 2),
                (RimMetal)WeaponSettings.Metal(build, 1), out PartStyle style, out GemStats gem);
            attack.m_reloadTime = Mathf.Round(prod.ReloadTime * style.ReloadTime * 100f) / 100f;
            attack.m_reloadStaminaDrain = Tenths(prod.ReloadStamina * style.Stamina * (gem?.Stamina ?? 1f));
            attack.m_projectileVel = Mathf.Round(prod.BoltSpeed * style.BoltSpeed);
            attack.m_projectileAccuracy = Mathf.Max(0f, Tenths(prod.Spread + style.Spread));
            weapon.ReloadWalk = prod.ReloadWalk;
            weapon.ReloadRun = prod.ReloadRun;
            weapon.SkilledReload = prod.SkilledReload;
        }

        // The game adds a bow's or crossbow's damage to that of the arrow or bolt it shoots, so what the gem adds rides on every shot.
        private static Attack FillShooter(CompiledWeapon weapon, Damages damage, Damages damagePerLevel, EndMetal end, RimMetal body, out PartStyle style, out GemStats gem) {
            WeaponBuild build = weapon.Build;
            style = Combined(build);
            gem = WeaponSettings.Stats(build.Gem);

            GameWeapons game = WeaponItems.Vanilla(build.Type);
            ItemDrop.ItemData.SharedData vanilla = WeaponItems.SharedOf(game.Tiers[build.Lead.Metal]);
            ItemDrop.ItemData.SharedData withGem = game.WithGems.TryGetValue(build.Gem, out string name) ? WeaponItems.SharedOf(name) : null;
            ItemDrop.ItemData.SharedData shared = weapon.Shared ??= vanilla.Copy();

            shared.m_name = $"{PartCatalog.NameToken(build.Lead.Metal)} {PartCatalog.NameToken(build.Kind(0), build.Lead.Style)}";
            shared.m_description = $"$vae_{build.Type}_description".ToLowerInvariant();
            shared.m_weight = style.Weight;
            shared.m_movementModifier = style.MoveSpeed;
            shared.m_damages = Rounded(damage, style, style.Damage);
            shared.m_damagesPerLevel = Rounded(damagePerLevel, style);
            if (gem?.Damage != null) { shared.m_damages.Add(gem.Damage.ToGame()); }
            shared.m_attackForce = Mathf.Round(end.Knockback * style.Knockback);
            shared.m_backstabBonus = Tenths(end.Backstab * style.Backstab);
            shared.m_maxDurability = Mathf.Round(body.Durability * style.Durability);
            shared.m_durabilityPerLevel = body.DurabilityPerLevel;

            Attack attack = shared.m_attack = vanilla.m_attack.Clone();
            attack.m_damageMultiplierPerMissingHP = gem?.DamagePerMissingHealth ?? 0f;
            if (gem?.SparkChance > 0f) {
                attack.m_spawnOnHit = WeaponItems.SharedOf(game.WithGems[Gem.Iolite]).m_attack.m_spawnOnHit;
                attack.m_spawnOnHitChance = gem.SparkChance;
            }

            ItemDrop.ItemData.SharedData plain = WeaponItems.SharedOf(game.WithoutGem);
            GemMark mark = GemMarks.Of(build.Gem);
            shared.m_equipEffect = vanilla.m_equipEffect.With(withGem?.m_equipEffect ?? mark?.DrawEffect, plain.m_equipEffect);
            attack.m_hitEffect = attack.m_hitEffect.With(withGem?.m_attack.m_hitEffect ?? mark?.HitEffect, plain.m_attack.m_hitEffect);
            shared.m_attackStatusEffect = mark;
            shared.m_attackStatusEffectChance = 1f;
            if (gem?.NatureChance > 0f) {
                shared.m_attackStatusEffect = WeaponItems.SharedOf(game.WithGems[Gem.Jade]).m_attackStatusEffect;
                shared.m_attackStatusEffectChance = gem.NatureChance;
            }
            WeaponRecipes.Fill(weapon);
            return attack;
        }

        private static Attack Attack(Attack vanilla, GameWeapons game, float stamina, float extraRange, GemStats gem) {
            Attack attack = vanilla.Clone();
            attack.m_attackStamina = Tenths(stamina);
            // For a throw this is how far in front of the hand it starts.
            if (attack.m_attackProjectile == null) { attack.m_attackRange += extraRange; }
            attack.m_damageMultiplierPerMissingHP = gem?.DamagePerMissingHealth ?? 0f;
            if (gem?.SparkChance > 0f) {
                attack.m_spawnOnHit = WeaponItems.SharedOf(game.WithGems[Gem.Iolite]).m_attack.m_spawnOnHit;
                attack.m_spawnOnHitChance = gem.SparkChance;
            }
            return attack;
        }

        private static void Carry(Attack attack, ItemDrop.ItemData.SharedData weapon) {
            attack.m_startEffect = weapon.m_startEffect.Then(attack.m_startEffect);
            attack.m_triggerEffect = weapon.m_triggerEffect.Then(attack.m_triggerEffect);
            attack.m_trailStartEffect = weapon.m_trailStartEffect.Then(attack.m_trailStartEffect);
            attack.m_hitEffect = weapon.m_hitEffect.Then(attack.m_hitEffect);
            attack.m_hitTerrainEffect = weapon.m_hitTerrainEffect.Then(attack.m_hitTerrainEffect);
        }

        private static EffectList Then(this EffectList first, EffectList second) => new EffectList { m_effectPrefabs = first.m_effectPrefabs.Concat(second.m_effectPrefabs).ToArray() };

        private static EffectList Landing(ItemDrop.ItemData.SharedData spear) => spear.m_secondaryAttack.m_attackProjectile.GetComponent<Projectile>().m_hitEffects;

        // Adds the sounds and bursts that tell the game's weapon with a gem from the plain one.
        private static EffectList With(this EffectList effects, EffectList gem, EffectList plain) {
            if (gem == null) { return effects; }
            IEnumerable<EffectList.EffectData> extra = gem.m_effectPrefabs.Where(effect => plain.m_effectPrefabs.All(known => known.m_prefab != effect.m_prefab));
            return new EffectList { m_effectPrefabs = effects.m_effectPrefabs.Concat(extra).ToArray() };
        }

        private static PartStyle Combined(WeaponBuild build) {
            PartStyle total = new PartStyle();
            foreach (PartStyle part in WeaponBuild.Parts.Select(part => WeaponSettings.Style(build, part))) {
                total.Damage *= part.Damage;
                total.Chop *= part.Chop;
                total.Stamina *= part.Stamina;
                total.Block *= part.Block;
                total.Deflection *= part.Deflection;
                total.Parry *= part.Parry;
                total.Knockback *= part.Knockback;
                total.Backstab *= part.Backstab;
                total.Durability *= part.Durability;
                total.Throw *= part.Throw;
                total.ThrowSpeed *= part.ThrowSpeed;
                total.DrawTime *= part.DrawTime;
                total.ArrowSpeed *= part.ArrowSpeed;
                total.ReloadTime *= part.ReloadTime;
                total.BoltSpeed *= part.BoltSpeed;
                total.Slash += part.Slash;
                total.Pierce += part.Pierce;
                total.Blunt += part.Blunt;
                total.Range += part.Range;
                total.MoveSpeed += part.MoveSpeed;
                total.Weight += part.Weight;
                total.Spread += part.Spread;
            }
            return total;
        }

        // The game's battleaxes gain half a point of chop a level.
        private static HitData.DamageTypes Rounded(Damages damages, PartStyle style, float factor = 1f, float chopFactor = 1f, float chopStep = 1f) {
            HitData.DamageTypes result = damages?.ToGame(factor) ?? default;
            result.m_slash = Mathf.Round(result.m_slash);
            result.m_pierce = Mathf.Round(result.m_pierce);
            result.m_blunt = Mathf.Round(result.m_blunt);
            Share(ref result, style);
            result.m_chop = Mathf.Round((damages?.Chop ?? 0f) * chopFactor / chopStep) * chopStep;
            result.m_fire = Mathf.Round(result.m_fire);
            result.m_frost = Mathf.Round(result.m_frost);
            result.m_lightning = Mathf.Round(result.m_lightning);
            result.m_poison = Mathf.Round(result.m_poison);
            result.m_spirit = Mathf.Round(result.m_spirit);
            return result;
        }

        // What the shares leave over stays as the metal has it, and the sum stays the same.
        private static void Share(ref HitData.DamageTypes damage, PartStyle style) {
            float given = style.Slash + style.Pierce + style.Blunt;
            if (given <= 0f) { return; }
            float total = damage.m_slash + damage.m_pierce + damage.m_blunt, kept = Mathf.Max(0f, 1f - given), whole = given + kept;
            float slash = damage.m_slash * kept + total * style.Slash, blunt = damage.m_blunt * kept + total * style.Blunt;
            damage.m_pierce = Mathf.Round((damage.m_pierce * kept + total * style.Pierce) / whole);
            float left = total - damage.m_pierce;
            damage.m_slash = slash > 0f ? Mathf.Round(left * slash / (slash + blunt)) : 0f;
            damage.m_blunt = left - damage.m_slash;
        }

        // The tooltip prints these numbers as they are.
        private static float Tenths(float value) => Mathf.Round(value * 10f) / 10f;

        private static ItemDrop.ItemData.SharedData Copy(this ItemDrop.ItemData.SharedData shared) {
            ItemDrop.ItemData.SharedData copy = (ItemDrop.ItemData.SharedData)memberwiseClone.Invoke(shared, null);
            copy.m_icons = new[] { shared.m_icons[0] };
            return copy;
        }

        private static readonly System.Reflection.MethodInfo memberwiseClone = HarmonyLib.AccessTools.Method(typeof(object), "MemberwiseClone");
    }
}
