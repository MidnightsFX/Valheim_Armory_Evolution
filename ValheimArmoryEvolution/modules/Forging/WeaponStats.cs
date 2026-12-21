using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

    // One number of a weapon, as the forge window lists it.
    internal readonly struct StatLine {
        internal readonly string Name, Format;
        internal readonly float Value;
        internal readonly bool LowerIsBetter;

        internal StatLine(string name, float value, string format = "0.#", bool lowerIsBetter = false) {
            Name = name;
            Value = value;
            Format = format;
            LowerIsBetter = lowerIsBetter;
        }
    }

    // The numbers and short texts the forge window shows.
    internal static class WeaponStats {
        private const string Better = "#7fd35f", Worse = "#ff6a4d", Plain = "#b8b8b8", SignedShare = "+0.#\\%;-0.#\\%;0\\%";

        // The only trees of the game that not every metal here can cut.
        private const string FellsToughest = "$vae_stat_fells", YesOrNo = "'$menu_yes';;'$menu_no'";
        private static int Fells(int toolTier) => toolTier >= 4 ? 1 : 0;

        internal static IEnumerable<StatLine> Melee(CompiledWeapon weapon, int quality) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            foreach ((string name, float value) in Values(shared.m_damages, shared.m_damagesPerLevel, quality)) { yield return new StatLine(name, value); }
            if (shared.m_skillType == Skills.SkillType.Axes) { yield return new StatLine(FellsToughest, Fells(shared.m_toolTier), YesOrNo); }
            yield return new StatLine("$item_staminause", shared.m_attack.m_attackStamina, lowerIsBetter: true);
            yield return new StatLine("$vae_stat_secondary", shared.m_secondaryAttack.m_attackStamina, lowerIsBetter: true);
            if (shared.m_secondaryAttack.m_attackType == Attack.AttackType.Projectile) {
                yield return new StatLine("$vae_stat_throw", Values(shared.m_damages, shared.m_damagesPerLevel, quality).Sum(type => type.Item2) * shared.m_secondaryAttack.m_damageMultiplier, "0");
            }
            yield return new StatLine("$vae_stat_reach", shared.m_attack.m_attackRange, "0.# m");
            yield return new StatLine("$item_blockarmor", shared.m_blockPower + shared.m_blockPowerPerLevel * (quality - 1));
            yield return new StatLine("$item_parrybonus", shared.m_timedBlockBonus, "0.#x");
            yield return new StatLine("$item_blockforce", shared.m_deflectionForce + shared.m_deflectionForcePerLevel * (quality - 1));
            yield return new StatLine("$item_knockback", shared.m_attackForce);
            yield return new StatLine("$item_backstab", shared.m_backstabBonus, "0.#x");
            foreach (StatLine line in Striking(weapon.Style)) { yield return line; }
            foreach (StatLine line in Wear(shared, quality)) { yield return line; }
        }

        // What shapes do to a weapon one strikes with that the game's own tooltip says nothing of, as far as they do it. Each is
        // how far it is from that of a weapon without them.
        internal static IEnumerable<StatLine> Striking(PartStyle style) {
            StatLine[] lines = {
                new StatLine("$vae_stat_stagger", (style.Stagger - 1f) * 100f, SignedShare), new StatLine("$vae_stat_sweep", (style.Sweep - 1f) * 100f, SignedShare),
                new StatLine("$vae_stat_swingmove", (style.SwingMove - 1f) * 100f, SignedShare), new StatLine("$vae_stat_adrenaline", (style.Adrenaline - 1f) * 100f, SignedShare),
                new StatLine("$vae_stat_parrystamina", style.ParryStamina, "+0.#;-0.#;0"), new StatLine("$vae_stat_hurtstamina", style.HurtStamina * -100f, "+0.#;-0.#;0", lowerIsBetter: true),
            };
            return lines.Where(line => Math.Abs(line.Value) > 0.001f);
        }

        internal static string InTooltip(CompiledWeapon weapon) {
            if (weapon.Build.Definition is not MeleeWeapon) { return ""; }
            return string.Concat(Striking(weapon.Style).Select(line => $"\n{line.Name}: <color=orange>{Text(line.Value, line.Format)}</color>"));
        }

        // A tower shield cannot parry at all, which the game shows by leaving the line out.
        internal static IEnumerable<StatLine> Shield(CompiledWeapon weapon, int quality) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            yield return new StatLine("$item_blockarmor", shared.m_blockPower + shared.m_blockPowerPerLevel * (quality - 1));
            yield return new StatLine("$item_blockforce", shared.m_deflectionForce + shared.m_deflectionForcePerLevel * (quality - 1));
            if (shared.m_timedBlockBonus > 1f) { yield return new StatLine("$item_parrybonus", shared.m_timedBlockBonus, "0.#x"); }
            foreach (StatLine line in Wear(shared, quality)) { yield return line; }
        }

        internal static IEnumerable<StatLine> Bow(CompiledWeapon weapon, int quality) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            foreach ((string name, float value) in Values(shared.m_damages, shared.m_damagesPerLevel, quality)) { yield return new StatLine(name, value); }
            yield return new StatLine("$vae_stat_draw", shared.m_attack.m_drawDurationMin, "0.## s", lowerIsBetter: true);
            yield return new StatLine("$vae_stat_drawstamina", shared.m_attack.m_drawStaminaDrain, lowerIsBetter: true);
            yield return new StatLine("$vae_stat_arrowspeed", shared.m_attack.m_projectileVel);
            yield return new StatLine("$vae_stat_spread", shared.m_attack.m_projectileAccuracy, "0.#°", lowerIsBetter: true);
            yield return new StatLine("$item_knockback", shared.m_attackForce);
            yield return new StatLine("$item_backstab", shared.m_backstabBonus, "0.#x");
            yield return new StatLine("$vae_stat_drawnwalk", weapon.DrawnWalk * 100f, "0\\%");
            yield return new StatLine("$vae_stat_drawnrun", weapon.DrawnRun * 100f, "0\\%;;'$menu_no'");
            foreach (StatLine line in Wear(shared, quality)) { yield return line; }
        }

        internal static IEnumerable<StatLine> Crossbow(CompiledWeapon weapon, int quality) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            foreach ((string name, float value) in Values(shared.m_damages, shared.m_damagesPerLevel, quality)) { yield return new StatLine(name, value); }
            yield return new StatLine("$vae_stat_reload", shared.m_attack.m_reloadTime, "0.## s", lowerIsBetter: true);
            yield return new StatLine("$vae_stat_reloadstamina", shared.m_attack.m_reloadStaminaDrain, "0.#", lowerIsBetter: true);
            yield return new StatLine("$vae_stat_boltspeed", shared.m_attack.m_projectileVel);
            yield return new StatLine("$vae_stat_spread", shared.m_attack.m_projectileAccuracy, "0.#°", lowerIsBetter: true);
            yield return new StatLine("$item_knockback", shared.m_attackForce);
            yield return new StatLine("$item_backstab", shared.m_backstabBonus, "0.#x");
            yield return new StatLine("$vae_stat_reloadwalk", weapon.ReloadWalk * 100f, "0\\%");
            yield return new StatLine("$vae_stat_reloadrun", weapon.ReloadRun * 100f, "0\\%;;'$menu_no'");
            foreach (StatLine line in Wear(shared, quality)) { yield return line; }
        }

        private static IEnumerable<StatLine> Wear(ItemDrop.ItemData.SharedData shared, int quality) {
            yield return new StatLine("$item_durability", shared.m_maxDurability + shared.m_durabilityPerLevel * (quality - 1));
            yield return new StatLine("$vae_stat_speed", shared.m_movementModifier * 100f, SignedShare);
            StatLine[] uses = {
                new StatLine("$se_blockstamina", shared.m_blockStaminaModifier * 100f, SignedShare, lowerIsBetter: true),
                new StatLine("$se_dodgestamina", shared.m_dodgeStaminaModifier * 100f, SignedShare, lowerIsBetter: true),
                new StatLine("$se_runstamina", shared.m_runStaminaModifier * 100f, SignedShare, lowerIsBetter: true),
            };
            foreach (StatLine line in uses.Where(line => line.Value != 0f)) { yield return line; }
            yield return new StatLine("$item_weight", shared.m_weight, "0.##", lowerIsBetter: true);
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

        // Three columns: names; values, with the value of the weapon it is now where that differs; and how far the shapes and
        // the gem take each value from what the same weapon would have without them.
        internal static (string names, string values, string changes) Compare(CompiledWeapon next, int nextQuality, CompiledWeapon now, int nowQuality, CompiledWeapon plain) {
            List<StatLine> after = next.Build.Definition.Stats(next, nextQuality).ToList();
            List<StatLine> before = now == null ? after : now.Build.Definition.Stats(now, nowQuality).ToList();
            List<StatLine> bare = plain.Build.Definition.Stats(plain, nextQuality).ToList();
            List<string> names = new List<string>(), values = new List<string>(), changes = new List<string>();
            foreach (string name in after.Concat(before).Select(line => line.Name).Distinct()) {
                StatLine new_ = after.FirstOrDefault(line => line.Name == name), old = before.FirstOrDefault(line => line.Name == name);
                StatLine shown = new_.Name != null ? new_ : old;
                string value = Text(new_.Value, shown.Format);
                float change = new_.Value - old.Value;
                if (Math.Abs(change) > 0.001f) {
                    value = $"<color={Plain}>{Text(old.Value, shown.Format)}</color>  <color={(change > 0f != shown.LowerIsBetter ? Better : Worse)}>{value}</color>";
                }
                names.Add(name);
                values.Add(value);
                changes.Add(new_.Name == null ? "" : Change(new_, bare.FirstOrDefault(line => line.Name == name).Value));
            }
            return (string.Join("\n", names), string.Join("\n", values), string.Join("\n", changes));
        }

        // A share of what it was, or the difference where the number is itself a share, an angle or a length, or was nothing.
        private static string Change(StatLine line, float from) {
            float change = line.Value - from;
            if (Math.Abs(change) < 0.001f || line.Format == YesOrNo) { return ""; }
            string text;
            if (from == 0f || line.Format.Contains("%") || line.Format.Contains("°") || line.Format.Contains(" m")) {
                text = Text(change, Signed(line.Format));
            } else {
                float share = change / from * 100f;
                text = Text(share, Math.Abs(share) < 9.95f ? "+0.#\\%;-0.#\\%" : "+0\\%;-0\\%");
            }
            return $"<color={(change > 0f != line.LowerIsBetter ? Better : Worse)}>{text}</color>";
        }

        private static string Signed(string format) {
            string plain = format.Split(';')[0].TrimStart('+', 'x');
            return $"+{plain};-{plain}";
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
            Factor(style.Stagger, "$vae_effect_stagger");
            Factor(style.Sweep, "$vae_effect_sweep");
            Factor(style.SwingMove, "$vae_effect_swingmove");
            Factor(style.Adrenaline, "$vae_effect_adrenaline");
            Factor(1f + style.BlockStamina, "$vae_effect_blockstamina", lowerIsBetter: true);
            Factor(1f + style.DodgeStamina, "$vae_effect_dodgestamina", lowerIsBetter: true);
            Factor(1f + style.RunStamina, "$vae_effect_runstamina", lowerIsBetter: true);
            if (style.ParryStamina != 0f) { Add(style.ParryStamina > 0f, Text(style.ParryStamina, "+0.#;-0.#"), "$vae_effect_parrystamina"); }
            if (style.HurtStamina != 0f) { Add(style.HurtStamina > 0f, Text(style.HurtStamina * -100f, "+0.#;-0.#"), "$vae_effect_hurtstamina"); }
            if (style.Range != 0f) { Add(style.Range > 0f, Text(style.Range, "+0.# m;-0.# m"), "$vae_effect_reach"); }
            if (style.MoveSpeed != 0f) { Add(style.MoveSpeed > 0f, Text(style.MoveSpeed * 100f, "+0.#\\%;-0.#\\%"), "$vae_effect_speed"); }
            return effects.Count == 0 ? "$vae_effect_none" : string.Join(", ", effects);
        }

        // What a part takes from its material.
        internal static IEnumerable<StatLine> Of(WeaponComponent component, PartMaterial material) {
            switch (WeaponSettings.Tier(material).Of(component)) {
                case LeadStats lead:
                    foreach (StatLine line in Damage(lead.Damage)) { yield return line; }
                    yield return new StatLine("$item_staminause", lead.Stamina, lowerIsBetter: true);
                    if (WeaponCatalog.Of(component.Weapon) is MeleeWeapon { ShowsFelling: true }) { yield return new StatLine(FellsToughest, Fells(lead.ToolTier), YesOrNo); }
                    break;
                case GuardStats guard:
                    yield return new StatLine("$item_blockarmor", guard.Block);
                    yield return new StatLine("$item_parrybonus", guard.Parry, "0.#x");
                    break;
                case GripStats grip:
                    yield return new StatLine("$item_staminause", grip.StaminaFactor, "x0.##", lowerIsBetter: true);
                    yield return new StatLine("$item_durability", grip.Durability);
                    break;
                case EndStats end:
                    yield return new StatLine("$item_knockback", end.Knockback);
                    yield return new StatLine("$item_backstab", end.Backstab, "0.#x");
                    break;
                case FaceStats face:
                    yield return new StatLine("$item_blockarmor", face.Block);
                    yield return new StatLine("$item_blockforce", face.Deflection);
                    if (face.Parry > 1f) { yield return new StatLine("$item_parrybonus", face.Parry, "0.#x"); }
                    break;
                case RimStats rim:
                    yield return new StatLine("$item_durability", rim.Durability);
                    break;
                case LimbStats limb:
                    foreach (StatLine line in Damage(limb.Damage)) { yield return line; }
                    yield return new StatLine("$vae_stat_draw", limb.DrawTime, "0.## s", lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_drawstamina", limb.DrawStamina, lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_arrowspeed", limb.ArrowSpeed);
                    break;
                case BowGripStats grip:
                    yield return new StatLine("$vae_stat_drawstamina", grip.StaminaFactor, "x0.##", lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_spread", grip.Spread, "0.#°", lowerIsBetter: true);
                    break;
                case ProdStats prod:
                    foreach (StatLine line in Damage(prod.Damage)) { yield return line; }
                    yield return new StatLine("$vae_stat_reload", prod.ReloadTime, "0.## s", lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_reloadstamina", prod.ReloadStamina, lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_boltspeed", prod.BoltSpeed);
                    break;
            }
        }

        private static IEnumerable<StatLine> Damage(Damages damage) => Values((damage ?? new Damages()).ToGame(), default, 1).Select(type => new StatLine(type.Item1, type.Item2));

        // Numbers on one line, each with how far it is from another set's where one is given.
        internal static string Line(IEnumerable<StatLine> lines, IEnumerable<StatLine> from = null) {
            List<StatLine> these = lines.ToList(), those = from?.ToList();
            IEnumerable<string> names = these.Select(line => line.Name);
            if (those != null) { names = names.Concat(those.Select(line => line.Name)).Distinct(); }
            return string.Join(",  ", names.Select(name => {
                StatLine line = these.FirstOrDefault(one => one.Name == name), other = those?.FirstOrDefault(one => one.Name == name) ?? default;
                StatLine shown = line.Name != null ? line : other;
                string text = $"{name} {Text(line.Value, shown.Format)}";
                float change = line.Value - other.Value;
                if (those == null || Math.Abs(change) < 0.001f || shown.Format == YesOrNo) { return text; }
                return $"{text} <color={(change > 0f != shown.LowerIsBetter ? Better : Worse)}>({Text(change, Signed(shown.Format))})</color>";
            }));
        }
    }
}
