using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ValheimArmoryEvolution.modules.Parts;

namespace ValheimArmoryEvolution.modules.Forging {

    // The numbers and short texts the forge window shows.
    internal static class WeaponStats {
        private const string Better = "#7fd35f", Worse = "#ff6a4d", Plain = "#b8b8b8";

        private readonly struct Line {
            internal readonly string Name, Format;
            internal readonly float Value;
            internal readonly bool LowerIsBetter;

            internal Line(string name, float value, string format = "0.#", bool lowerIsBetter = false) {
                Name = name;
                Value = value;
                Format = format;
                LowerIsBetter = lowerIsBetter;
            }
        }

        // The only trees of the game that not every metal here can cut.
        private const string FellsToughest = "$vae_stat_fells", YesOrNo = "'$menu_yes';;'$menu_no'";
        private static int Fells(int toolTier) => toolTier >= 4 ? 1 : 0;

        private static IEnumerable<Line> Lines(CompiledWeapon weapon, int quality) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            if (shared.m_itemType == ItemDrop.ItemData.ItemType.Shield) {
                foreach (Line line in BlockLines(shared, quality)) { yield return line; }
                yield break;
            }
            if (shared.m_itemType == ItemDrop.ItemData.ItemType.Bow) {
                foreach (Line line in PartCatalog.IsCrossbow(weapon.Build.Type) ? CrossbowLines(weapon, quality) : BowLines(weapon, quality)) { yield return line; }
                yield break;
            }
            foreach ((string name, float value) in Values(shared.m_damages, shared.m_damagesPerLevel, quality)) { yield return new Line(name, value); }
            if (shared.m_skillType == Skills.SkillType.Axes) { yield return new Line(FellsToughest, Fells(shared.m_toolTier), YesOrNo); }
            yield return new Line("$item_staminause", shared.m_attack.m_attackStamina, lowerIsBetter: true);
            yield return new Line("$vae_stat_secondary", shared.m_secondaryAttack.m_attackStamina, lowerIsBetter: true);
            if (shared.m_secondaryAttack.m_attackType == Attack.AttackType.Projectile) {
                yield return new Line("$vae_stat_throw", Values(shared.m_damages, shared.m_damagesPerLevel, quality).Sum(type => type.Item2) * shared.m_secondaryAttack.m_damageMultiplier, "0");
            }
            yield return new Line("$vae_stat_reach", shared.m_attack.m_attackRange, "0.# m");
            yield return new Line("$item_blockarmor", shared.m_blockPower + shared.m_blockPowerPerLevel * (quality - 1));
            yield return new Line("$item_parrybonus", shared.m_timedBlockBonus, "0.#x");
            yield return new Line("$item_blockforce", shared.m_deflectionForce + shared.m_deflectionForcePerLevel * (quality - 1));
            yield return new Line("$item_knockback", shared.m_attackForce);
            yield return new Line("$item_backstab", shared.m_backstabBonus, "0.#x");
            foreach (Line line in Wear(shared, quality)) { yield return line; }
        }

        // A tower shield cannot parry at all, which the game shows by leaving the line out.
        private static IEnumerable<Line> BlockLines(ItemDrop.ItemData.SharedData shared, int quality) {
            yield return new Line("$item_blockarmor", shared.m_blockPower + shared.m_blockPowerPerLevel * (quality - 1));
            yield return new Line("$item_blockforce", shared.m_deflectionForce + shared.m_deflectionForcePerLevel * (quality - 1));
            if (shared.m_timedBlockBonus > 1f) { yield return new Line("$item_parrybonus", shared.m_timedBlockBonus, "0.#x"); }
            foreach (Line line in Wear(shared, quality)) { yield return line; }
        }

        private static IEnumerable<Line> BowLines(CompiledWeapon weapon, int quality) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            foreach ((string name, float value) in Values(shared.m_damages, shared.m_damagesPerLevel, quality)) { yield return new Line(name, value); }
            yield return new Line("$vae_stat_draw", shared.m_attack.m_drawDurationMin, "0.## s", lowerIsBetter: true);
            yield return new Line("$vae_stat_drawstamina", shared.m_attack.m_drawStaminaDrain, lowerIsBetter: true);
            yield return new Line("$vae_stat_arrowspeed", shared.m_attack.m_projectileVel);
            yield return new Line("$vae_stat_spread", shared.m_attack.m_projectileAccuracy, "0.#°", lowerIsBetter: true);
            yield return new Line("$item_knockback", shared.m_attackForce);
            yield return new Line("$item_backstab", shared.m_backstabBonus, "0.#x");
            yield return new Line("$vae_stat_drawnwalk", weapon.DrawnWalk * 100f, "0\\%");
            yield return new Line("$vae_stat_drawnrun", weapon.DrawnRun * 100f, "0\\%;;'$menu_no'");
            foreach (Line line in Wear(shared, quality)) { yield return line; }
        }

        private static IEnumerable<Line> CrossbowLines(CompiledWeapon weapon, int quality) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            foreach ((string name, float value) in Values(shared.m_damages, shared.m_damagesPerLevel, quality)) { yield return new Line(name, value); }
            yield return new Line("$vae_stat_reload", shared.m_attack.m_reloadTime, "0.## s", lowerIsBetter: true);
            yield return new Line("$vae_stat_reloadstamina", shared.m_attack.m_reloadStaminaDrain, "0.#", lowerIsBetter: true);
            yield return new Line("$vae_stat_boltspeed", shared.m_attack.m_projectileVel);
            yield return new Line("$vae_stat_spread", shared.m_attack.m_projectileAccuracy, "0.#°", lowerIsBetter: true);
            yield return new Line("$item_knockback", shared.m_attackForce);
            yield return new Line("$item_backstab", shared.m_backstabBonus, "0.#x");
            yield return new Line("$vae_stat_reloadwalk", weapon.ReloadWalk * 100f, "0\\%");
            yield return new Line("$vae_stat_reloadrun", weapon.ReloadRun * 100f, "0\\%;;'$menu_no'");
            foreach (Line line in Wear(shared, quality)) { yield return line; }
        }

        private static IEnumerable<Line> Wear(ItemDrop.ItemData.SharedData shared, int quality) {
            yield return new Line("$item_durability", shared.m_maxDurability + shared.m_durabilityPerLevel * (quality - 1));
            yield return new Line("$vae_stat_speed", shared.m_movementModifier * 100f, "+0.#\\%;-0.#\\%;0\\%");
            yield return new Line("$item_weight", shared.m_weight, "0.##", lowerIsBetter: true);
        }

        private static IEnumerable<(string, float)> Values(HitData.DamageTypes damage, HitData.DamageTypes perLevel, int quality) {
            (string, float, float)[] types = {
                ("$inventory_slash", damage.m_slash, perLevel.m_slash), ("$inventory_pierce", damage.m_pierce, perLevel.m_pierce),
                ("$inventory_blunt", damage.m_blunt, perLevel.m_blunt), ("$inventory_fire", damage.m_fire, perLevel.m_fire),
                ("$inventory_frost", damage.m_frost, perLevel.m_frost), ("$inventory_lightning", damage.m_lightning, perLevel.m_lightning),
                ("$inventory_poison", damage.m_poison, perLevel.m_poison), ("$inventory_spirit", damage.m_spirit, perLevel.m_spirit),
                ("$vae_stat_chop", damage.m_chop, perLevel.m_chop),
            };
            return types.Select(type => (type.Item1, type.Item2 + type.Item3 * (quality - 1))).Where(type => type.Item2 > 0f);
        }

        // Two columns: names, and values with the change from the weapon it is now. Without one to compare with, only
        // the values.
        internal static (string names, string values) Compare(CompiledWeapon next, int nextQuality, CompiledWeapon now, int nowQuality) {
            List<Line> after = Lines(next, nextQuality).ToList();
            List<Line> before = now == null ? after : Lines(now, nowQuality).ToList();
            List<string> names = new List<string>(), values = new List<string>();
            foreach (string name in after.Concat(before).Select(line => line.Name).Distinct()) {
                Line new_ = after.FirstOrDefault(line => line.Name == name), old = before.FirstOrDefault(line => line.Name == name);
                Line shown = new_.Name != null ? new_ : old;
                string value = Text(new_.Value, shown.Format);
                float change = new_.Value - old.Value;
                if (Math.Abs(change) > 0.001f) {
                    value = $"<color={Plain}>{Text(old.Value, shown.Format)}</color>  <color={(change > 0f != shown.LowerIsBetter ? Better : Worse)}>{value}</color>";
                }
                names.Add(name);
                values.Add(value);
            }
            return (string.Join("\n", names), string.Join("\n", values));
        }

        private static string Text(float value, string format) => value.ToString(format, CultureInfo.InvariantCulture);

        // What a part's shape does, such as "+20% damage, +30% stamina use".
        internal static string Describe(PartStyle style) {
            List<string> effects = new List<string>();
            void Factor(float factor, string token, bool lowerIsBetter = false) {
                if (Math.Abs(factor - 1f) > 0.001f) { Add(factor > 1f != lowerIsBetter, Text((factor - 1f) * 100f, "+0\\%;-0\\%"), token); }
            }
            void Add(bool good, string amount, string token) => effects.Add($"<color={(good ? Better : Worse)}>{amount}</color> {token}");
            Factor(style.Damage, "$vae_effect_damage");
            Factor(style.Chop, "$vae_effect_chop");
            foreach ((string type, float share) in new[] { ("slash", style.Slash), ("pierce", style.Pierce), ("blunt", style.Blunt) }) {
                if (share > 0f) { effects.Add($"$inventory_{type} {Text(share * 100f, "0\\%")}"); }
            }
            Factor(style.Stamina, "$vae_effect_stamina", lowerIsBetter: true);
            Factor(style.DrawTime, "$vae_effect_draw", lowerIsBetter: true);
            Factor(style.ArrowSpeed, "$vae_effect_arrowspeed");
            Factor(style.ReloadTime, "$vae_effect_reload", lowerIsBetter: true);
            Factor(style.BoltSpeed, "$vae_effect_boltspeed");
            if (style.Spread != 0f) { Add(style.Spread < 0f, Text(style.Spread, "+0.#°;-0.#°"), "$vae_effect_spread"); }
            Factor(style.Throw, "$vae_effect_throw");
            Factor(style.ThrowSpeed, "$vae_effect_throwspeed");
            Factor(style.Block, "$vae_effect_block");
            Factor(style.Deflection, "$vae_effect_blockforce");
            Factor(style.Parry, "$vae_effect_parry");
            Factor(style.Knockback, "$vae_effect_knockback");
            Factor(style.Backstab, "$vae_effect_backstab");
            Factor(style.Durability, "$vae_effect_durability");
            if (style.Range != 0f) { Add(style.Range > 0f, Text(style.Range, "+0.# m;-0.# m"), "$vae_effect_reach"); }
            if (style.MoveSpeed != 0f) { Add(style.MoveSpeed > 0f, Text(style.MoveSpeed * 100f, "+0.#\\%;-0.#\\%"), "$vae_effect_speed"); }
            return effects.Count == 0 ? "$vae_effect_none" : string.Join(", ", effects);
        }

        // What a part takes from its metal.
        internal static string Describe(PartKind kind, Metal metal) {
            string text = WeaponSettings.Tier(metal).Of(kind) switch {
                LeadMetal lead => string.Join("\n", Values((lead.Damage ?? new Damages()).ToGame(), default, 1).Select(type => $"{type.Item1}: {type.Item2:0.#}"))
                    + $"\n$item_staminause: {lead.Stamina:0.#}" + (kind == PartKind.Head ? $"\n$vae_stat_fells: {Text(Fells(lead.ToolTier), YesOrNo)}" : ""),
                GuardMetal guard => $"$item_blockarmor: {guard.Block:0.#}\n$item_parrybonus: {guard.Parry:0.#}x",
                GripMetal grip => $"$item_staminause: x{grip.StaminaFactor:0.##}\n$item_durability: {grip.Durability:0.#}",
                EndMetal end => $"$item_knockback: {end.Knockback:0.#}\n$item_backstab: {end.Backstab:0.#}x",
                FaceMetal face => $"$item_blockarmor: {face.Block:0.#}\n$item_blockforce: {face.Deflection:0.#}" + (face.Parry > 1f ? $"\n$item_parrybonus: {face.Parry:0.#}x" : ""),
                RimMetal rim => $"$item_durability: {rim.Durability:0.#}",
                LimbMetal limb => string.Join("\n", Values((limb.Damage ?? new Damages()).ToGame(), default, 1).Select(type => $"{type.Item1}: {type.Item2:0.#}"))
                    + $"\n$vae_stat_draw: {limb.DrawTime:0.##} s\n$vae_stat_drawstamina: {limb.DrawStamina:0.#}\n$vae_stat_arrowspeed: {limb.ArrowSpeed:0.#}",
                BowGripMetal grip => $"$vae_stat_drawstamina: x{grip.StaminaFactor:0.##}\n$vae_stat_spread: {grip.Spread:0.#}°",
                ProdMetal prod => string.Join("\n", Values((prod.Damage ?? new Damages()).ToGame(), default, 1).Select(type => $"{type.Item1}: {type.Item2:0.#}"))
                    + $"\n$vae_stat_reload: {prod.ReloadTime:0.##} s\n$vae_stat_reloadstamina: {prod.ReloadStamina:0.#}\n$vae_stat_boltspeed: {prod.BoltSpeed:0.#}",
                _ => "",
            };
            return $"<color=orange>{PartCatalog.NameToken(metal)}</color>\n{text}";
        }
    }
}
