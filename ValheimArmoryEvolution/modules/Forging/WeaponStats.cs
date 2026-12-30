using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Forging {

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

    // What the shapes and the gem do to a stat. IsWhole: a weapon without them has none of it, so the stat is itself the change.
    internal readonly struct StatChange {
        internal readonly string Name, Color, Text;
        internal readonly bool IsWhole;

        internal StatChange(string name, string color, string text, bool isWhole) {
            Name = name;
            Color = color;
            Text = text;
            IsWhole = isWhole;
        }
    }

    internal static class WeaponStats {
        private const string Better = "#7fd35f", Worse = "#ff6a4d", Plain = "#b8b8b8", SignedShare = "+0.#\\%;-0.#\\%;0\\%";

        // What Describe says of a shape that changes nothing.
        internal const string NoEffect = "$vae_effect_none";

        private const string YesOrNo = "'$menu_yes';;'$menu_no'";

        private static IEnumerable<StatLine> Works(WeaponDefinition weapon, int toolTier) =>
            weapon is MeleeWeapon melee ? melee.Works.Select(work => new StatLine(work.Token, toolTier >= work.Tier ? 1f : 0f, YesOrNo)) : Enumerable.Empty<StatLine>();

        internal static IEnumerable<StatLine> Melee(CompiledWeapon weapon, int quality) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            foreach ((string name, float value) in Values(shared.m_damages, shared.m_damagesPerLevel, quality)) { yield return new StatLine(name, value); }
            foreach (StatLine line in Works(weapon.Build.Definition, shared.m_toolTier)) { yield return line; }
            yield return new StatLine("$item_staminause", shared.m_attack.m_attackStamina, lowerIsBetter: true);
            bool lunges = weapon.Build.Definition is MeleeWeapon { Lunges: true }, thrown = weapon.Build.Definition is MeleeWeapon { Throwing: not null };
            yield return new StatLine(lunges ? "$vae_stat_lungestamina" : thrown ? "$vae_stat_throwstamina" : "$vae_stat_secondary", shared.m_secondaryAttack.m_attackStamina, lowerIsBetter: true);
            foreach (StatLine line in Special(weapon, quality)) { yield return line; }
            yield return new StatLine("$vae_stat_reach", shared.m_attack.m_attackRange, "0.# m");
            yield return new StatLine("$item_blockarmor", shared.m_blockPower + shared.m_blockPowerPerLevel * (quality - 1));
            yield return new StatLine("$item_parrybonus", shared.m_timedBlockBonus, "0.#x");
            yield return new StatLine("$item_blockforce", shared.m_deflectionForce + shared.m_deflectionForcePerLevel * (quality - 1));
            yield return new StatLine("$item_knockback", shared.m_attackForce);
            yield return new StatLine("$item_backstab", shared.m_backstabBonus, "0.#x");
            foreach (StatLine line in Striking(weapon.Style)) { yield return line; }
            foreach (StatLine line in Wear(shared, quality)) { yield return line; }
        }

        // What a throw does, or a lunge.
        private static IEnumerable<StatLine> Special(CompiledWeapon weapon, int quality) {
            if (weapon.Build.Definition is not MeleeWeapon melee || (melee.Lunges == false && melee.Throwing == null)) { yield break; }
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            Swing swing = MovesetSettings.Of(weapon.Build).Secondary;
            // Without what only trees take.
            float whole = Values(shared.m_damages, shared.m_damagesPerLevel, quality).Sum(type => type.Item2) - shared.m_damages.m_chop - shared.m_damagesPerLevel.m_chop * (quality - 1);
            float damage = whole * shared.m_secondaryAttack.m_damageMultiplier * swing.Damage;
            if (melee.Lunges == false) {
                yield return new StatLine("$vae_stat_throw", damage, "0");
                yield return new StatLine("$vae_stat_throwspeed", shared.m_secondaryAttack.m_projectileVel, "0.# m/s");
                yield break;
            }
            bool own = OwnMoves.Has(swing.Animation);
            yield return new StatLine("$vae_stat_lunge", damage * (own ? OwnMoves.Hits(swing.Animation) : 1), "0");
            if (own) { yield return new StatLine("$vae_stat_lungedistance", OwnMoves.Way(swing.Animation) * weapon.Style.LungeDistance, "0.# m"); }
        }

        // What shapes do to a weapon one strikes with that the game's own tooltip says nothing of, as far as they do it. Each is
        // how far it is from that of a weapon without them.
        internal static IEnumerable<StatLine> Striking(PartStyle style) {
            StatLine[] lines = {
                new StatLine("$vae_stat_stagger", (style.Stagger - 1f) * 100f, SignedShare), new StatLine("$vae_stat_sweep", (style.Sweep - 1f) * 100f, SignedShare), new StatLine("$vae_stat_dig", (style.Dig - 1f) * 100f, SignedShare),
                new StatLine("$vae_stat_swingmove", (style.SwingMove - 1f) * 100f, SignedShare), new StatLine("$vae_stat_adrenaline", (style.Adrenaline - 1f) * 100f, SignedShare),
                new StatLine("$vae_stat_parrystamina", style.ParryStamina, "+0.#;-0.#;0"), new StatLine("$vae_stat_hurtstamina", style.HurtStamina * -100f, "+0.#;-0.#;0", lowerIsBetter: true),
            };
            return lines.Where(line => Math.Abs(line.Value) > 0.001f);
        }

        internal static string InTooltip(CompiledWeapon weapon, int quality) {
            IEnumerable<StatLine> lines = weapon.Relic != null ? Working(weapon.Relic, quality) : weapon.Focus != null ? Working(weapon.Focus, quality) : weapon.Build.Definition is SummonWeapon ? Called(weapon, quality) : weapon.Build.Definition is WandWeapon ? Charged(weapon.Shared) : weapon.Build.Definition is MeleeWeapon ? Special(weapon, quality).Concat(Striking(weapon.Style)) : Enumerable.Empty<StatLine>();
            return string.Concat(lines.Select(line => $"\n{line.Name}: <color=orange>{Text(line.Value, line.Format)}</color>"));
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
            Attack attack = weapon.Shared.m_attack;
            return Shooter(weapon, quality, new StatLine("$vae_stat_draw", attack.m_drawDurationMin, "0.## s", lowerIsBetter: true), new StatLine("$vae_stat_drawstamina", attack.m_drawStaminaDrain, lowerIsBetter: true),
                "$vae_stat_arrowspeed", ("$vae_stat_drawnwalk", weapon.DrawnWalk), ("$vae_stat_drawnrun", weapon.DrawnRun));
        }

        internal static IEnumerable<StatLine> Crossbow(CompiledWeapon weapon, int quality) {
            Attack attack = weapon.Shared.m_attack;
            IEnumerable<StatLine> lines = Shooter(weapon, quality, new StatLine("$vae_stat_reload", attack.m_reloadTime, "0.## s", lowerIsBetter: true), new StatLine("$vae_stat_reloadstamina", attack.m_reloadStaminaDrain, lowerIsBetter: true),
                "$vae_stat_boltspeed", ("$vae_stat_reloadwalk", weapon.ReloadWalk), ("$vae_stat_reloadrun", weapon.ReloadRun));
            return weapon.Style.KeepsLoaded ? lines.Append(new StatLine("$vae_stat_keepsloaded", 1f, YesOrNo)) : lines;
        }

        private static IEnumerable<StatLine> Shooter(CompiledWeapon weapon, int quality, StatLine time, StatLine stamina, string speed, (string Name, float Share) walk, (string Name, float Share) run) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            foreach ((string name, float value) in Values(shared.m_damages, shared.m_damagesPerLevel, quality)) { yield return new StatLine(name, value); }
            yield return time;
            yield return stamina;
            yield return new StatLine(speed, shared.m_attack.m_projectileVel);
            yield return new StatLine("$vae_stat_spread", shared.m_attack.m_projectileAccuracy, "0.#°", lowerIsBetter: true);
            yield return new StatLine("$item_knockback", shared.m_attackForce);
            yield return new StatLine("$item_backstab", shared.m_backstabBonus, "0.#x");
            yield return new StatLine(walk.Name, walk.Share * 100f, "0\\%");
            yield return new StatLine(run.Name, run.Share * 100f, "0\\%;;'$menu_no'");
            foreach (StatLine line in Wear(shared, quality)) { yield return line; }
        }

        internal static IEnumerable<StatLine> Staff(CompiledWeapon weapon, int quality) {
            ItemDrop.ItemData.SharedData shared = weapon.Shared;
            foreach ((string name, float value) in Values(shared.m_damages, shared.m_damagesPerLevel, quality)) { yield return new StatLine(name, value); }
            foreach (StatLine line in Holding(shared, quality)) { yield return line; }
        }

        internal static IEnumerable<StatLine> Wand(CompiledWeapon weapon, int quality) {
            bool casts = true;
            foreach (StatLine line in Staff(weapon, quality)) {
                yield return line;
                if (casts && line.Name is "$item_eitruse" or "$item_staminause") {
                    casts = false;
                    foreach (StatLine charged in Charged(weapon.Shared)) { yield return charged; }
                }
            }
        }

        private static IEnumerable<StatLine> Charged(ItemDrop.ItemData.SharedData shared) {
            Attack plain = shared.m_attack, charged = shared.m_secondaryAttack;
            yield return new StatLine("$vae_stat_charged", charged.m_damageMultiplier / plain.m_damageMultiplier, "0.#x");
            yield return new StatLine("$vae_stat_chargedcost", charged.m_attackEitr > 0f ? charged.m_attackEitr : charged.m_attackStamina, lowerIsBetter: true);
        }

        private static IEnumerable<StatLine> Holding(ItemDrop.ItemData.SharedData shared, int quality) {
            yield return SpellCost(shared.m_attack.m_attackStamina, shared.m_attack.m_attackEitr);
            yield return new StatLine("$item_eitrregen_modifier", shared.m_eitrRegenModifier * 100f, SignedShare);
            yield return new StatLine("$item_blockarmor", shared.m_blockPower);
            yield return new StatLine("$item_parrybonus", shared.m_timedBlockBonus, "0.#x");
            yield return new StatLine("$item_blockforce", shared.m_deflectionForce + shared.m_deflectionForcePerLevel * (quality - 1));
            yield return new StatLine("$item_knockback", shared.m_attackForce);
            foreach (StatLine line in Wear(shared, quality)) { yield return line; }
        }

        // What the creatures a staff calls are like, without what its holder's skill adds.
        private static IEnumerable<StatLine> Called(CompiledWeapon weapon, int quality) {
            (float health, float damage) = Summons.Growth(weapon.Head, quality);
            yield return new StatLine("$vae_stat_summonhealth", weapon.SummonHealth * health, "0");
            yield return new StatLine("$vae_stat_summondamage", weapon.SummonDamage * damage);
            HitData.DamageTypes gem = WeaponSettings.Stats(weapon.Build.Gem)?.DamageShare?.ToGame(weapon.SummonDamage * damage) ?? default;
            foreach ((string name, float value) in Values(gem, default, quality)) { yield return new StatLine(name, value); }
            yield return new StatLine("$vae_stat_summons", Summons.All[Summons.CallOf(weapon.Head)].MostAt(quality), "0");
        }

        internal static IEnumerable<StatLine> Summoning(CompiledWeapon weapon, int quality) {
            foreach (StatLine line in Called(weapon, quality)) { yield return line; }
            yield return new StatLine("$item_healthuse", weapon.Shared.m_attack.m_attackHealthPercentage, "0.#\\%", lowerIsBetter: true);
            foreach (StatLine line in Holding(weapon.Shared, quality)) { yield return line; }
        }

        private static StatLine Powered(RelicRule rule, float power) => new StatLine(rule.Text, power * (rule.Format.Contains("%") ? 100f : 1f), rule.Format);

        private static IEnumerable<StatLine> Working(RelicPower relic, int quality) {
            RelicRule rule = relic.Rule;
            if (rule.Text != null) { yield return Powered(rule, relic.At(quality)); }
            if (relic.ReachAt(quality) > 0f) { yield return new StatLine("$vae_stat_reach", relic.ReachAt(quality), "0.# m"); }
            yield return new StatLine(rule.Ward ? "$vae_stat_raise" : "$item_healthuse", relic.Cost * 100f, "0.#\\%", lowerIsBetter: true);
            if (relic.Drain > 0f) { yield return new StatLine("$vae_stat_drain", relic.Drain * 100f, "0.#\\%", lowerIsBetter: true); }
            if (relic.Cooldown > 0f) { yield return new StatLine("$vae_stat_cooldown", relic.Cooldown, "0.# s", lowerIsBetter: true); }
        }

        private static IEnumerable<StatLine> Working(FocusPower focus, int quality) {
            yield return new StatLine("$vae_stat_infusion", focus.InfusionAt(quality) * 100f, "0.#\\%");
            yield return new StatLine("$vae_stat_focuspower", focus.PowerAt(quality));
            yield return new StatLine("$item_eitruse", focus.Eitr, "0.#", lowerIsBetter: true);
            yield return new StatLine("$vae_stat_cooldown", focus.Cooldown, "0.# s", lowerIsBetter: true);
        }

        internal static IEnumerable<StatLine> Focus(CompiledWeapon weapon, int quality) => Working(weapon.Focus, quality).Concat(Wear(weapon.Shared, quality));

        internal static IEnumerable<StatLine> Relic(CompiledWeapon weapon, int quality) {
            IEnumerable<StatLine> after = weapon.Relic.Rule.Ward ? Shield(weapon, quality) : Wear(weapon.Shared, quality);
            return Working(weapon.Relic, quality).Concat(after);
        }

        private static StatLine SpellCost(float stamina, float eitr) => eitr > 0f ? new StatLine("$item_eitruse", eitr, lowerIsBetter: true) : new StatLine("$item_staminause", stamina, lowerIsBetter: true);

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
                ("$vae_stat_chop", damage.m_chop, perLevel.m_chop), ("$vae_stat_mining", damage.m_pickaxe, perLevel.m_pickaxe),
            };
            return types.Select(type => (type.Item1, type.Item2 + type.Item3 * (quality - 1))).Where(type => type.Item2 > 0f);
        }

        // One of the game's weapons as a forged one, to compare with what it becomes.
        internal static CompiledWeapon Vanilla(ItemDrop.ItemData item, WeaponBuild becomes) => new CompiledWeapon { Build = becomes.With(Gem.None), Style = new PartStyle(), Shared = item.m_shared };

        // Three columns: names; values, with the value of the weapon it is now where that differs; and how far the shapes and
        // the gem take each value from what the same weapon would have without them.
        internal static (string names, string values, string changes) Compare(CompiledWeapon next, int nextQuality, CompiledWeapon now, int nowQuality, CompiledWeapon plain) {
            List<StatLine> after = next.Build.Definition.Stats(next, nextQuality).ToList();
            List<StatLine> before = now == null ? after : now.Build.Definition.Stats(now, nowQuality).ToList();
            List<StatLine> bare = plain.Build.Definition.Stats(plain, nextQuality).ToList();
            List<string> names = new List<string>(), values = new List<string>(), changes = new List<string>();
            foreach (string name in after.Concat(before).Select(line => line.Name).Distinct()) {
                StatLine made = after.FirstOrDefault(line => line.Name == name), old = before.FirstOrDefault(line => line.Name == name);
                StatLine shown = made.Name != null ? made : old;
                string value = Text(made.Value, shown.Format);
                float change = made.Value - old.Value;
                if (Math.Abs(change) > 0.001f) {
                    value = $"<color={Plain}>{Text(old.Value, shown.Format)}</color>  <color={(change > 0f != shown.LowerIsBetter ? Better : Worse)}>{value}</color>";
                }
                names.Add(name);
                values.Add(value);
                changes.Add(made.Name == null ? "" : Change(made, bare.FirstOrDefault(line => line.Name == name).Value));
            }
            return (string.Join("\n", names), string.Join("\n", values), string.Join("\n", changes));
        }

        // A share of what it was, or the difference where the number is itself a share, an angle or a length, or was nothing.
        private static string Change(StatLine line, float from) {
            string text = ChangeText(line, from);
            return text == "" ? "" : $"<color={ColorOf(line, from)}>{text}</color>";
        }

        private static string ColorOf(StatLine line, float from) => line.Value > from != line.LowerIsBetter ? Better : Worse;

        private static string ChangeText(StatLine line, float from) {
            float change = line.Value - from;
            if (Math.Abs(change) < 0.001f || line.Format == YesOrNo) { return ""; }
            if (from == 0f || line.Format.Contains("%") || line.Format.Contains("°") || line.Format.Contains(" m")) {
                return Text(change, Signed(line.Format));
            }
            float share = change / from * 100f;
            return Text(share, Math.Abs(share) < 9.95f ? "+0.#\\%;-0.#\\%" : "+0\\%;-0\\%");
        }

        // The names are those the game's tooltip has them under, where it has them.
        internal static IEnumerable<StatChange> Changes(CompiledWeapon weapon, int quality, CompiledWeapon plain) {
            List<StatLine> bare = plain.Build.Definition.Stats(plain, quality).ToList();
            foreach (StatLine line in weapon.Build.Definition.Stats(weapon, quality)) {
                float from = bare.FirstOrDefault(one => one.Name == line.Name).Value;
                string text = ChangeText(line, from), name = line.Name switch {
                    "$vae_stat_speed" => "$item_movement_modifier",
                    "$vae_stat_drawstamina" => "$item_staminahold",
                    _ => line.Name,
                };
                if (text != "") { yield return new StatChange(name, ColorOf(line, from), text, from == 0f); }
            }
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
            Factor(style.Health, "$vae_effect_health");
            Factor(style.Chop, "$vae_effect_chop");
            Factor(style.Mining, "$vae_effect_mining");
            Factor(style.Dig, "$vae_effect_dig");
            foreach ((string type, float share) in new[] { ("slash", style.Slash), ("pierce", style.Pierce), ("blunt", style.Blunt) }) {
                if (share > 0f) { effects.Add($"$inventory_{type} {Text(share * 100f, "0\\%")}"); }
            }
            Factor(style.Stamina, "$vae_effect_stamina", lowerIsBetter: true);
            Factor(style.Cooldown, "$vae_effect_cooldown", lowerIsBetter: true);
            if (style.Infusion != 0f) { Add(style.Infusion > 0f, Text(style.Infusion * 100f, "+0.#\\%;-0.#\\%"), "$vae_effect_infusion"); }
            Factor(style.HealthUse, "$vae_effect_healthuse", lowerIsBetter: true);
            Factor(style.BloodMagic, "$vae_effect_bloodmagic");
            Factor(style.DrawTime, "$vae_effect_draw", lowerIsBetter: true);
            Factor(style.ArrowSpeed, "$vae_effect_arrowspeed");
            Factor(style.ReloadTime, "$vae_effect_reload", lowerIsBetter: true);
            Factor(style.BoltSpeed, "$vae_effect_boltspeed");
            if (style.KeepsLoaded) { effects.Add($"<color={Better}>$vae_effect_keepsloaded</color>"); }
            if (style.Spread != 0f) { Add(style.Spread < 0f, Text(style.Spread, "+0.#°;-0.#°"), "$vae_effect_spread"); }
            Factor(style.Throw, "$vae_effect_throw");
            Factor(style.ThrowSpeed, "$vae_effect_throwspeed");
            Factor(style.Lunge, "$vae_effect_lunge");
            Factor(style.LungeDistance, "$vae_effect_lungedistance");
            Factor(style.LungeStagger, "$vae_effect_lungestagger");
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
            if (style.EitrRegen != 0f) { Add(style.EitrRegen > 0f, Text(style.EitrRegen * 100f, "+0.#\\%;-0.#\\%"), "$vae_effect_eitrregen"); }
            if (style.MoveSpeed != 0f) { Add(style.MoveSpeed > 0f, Text(style.MoveSpeed * 100f, "+0.#\\%;-0.#\\%"), "$vae_effect_speed"); }
            return effects.Count == 0 ? NoEffect : string.Join(", ", effects);
        }

        // What a part of a shape takes from a material, in a weapon of a quality.
        internal static IEnumerable<StatLine> Of(WeaponComponent component, int shape, PartMaterial material, int quality = 1) {
            int levels = quality - 1;
            switch (WeaponSettings.Tier(material).Of(component)) {
                case LeadStats lead:
                    foreach (StatLine line in Damage(lead.Damage, lead.DamagePerLevel, quality)) { yield return line; }
                    yield return new StatLine("$item_staminause", lead.Stamina, lowerIsBetter: true);
                    foreach (StatLine line in Works(WeaponCatalog.Of(component.Weapon), lead.ToolTier)) { yield return line; }
                    break;
                case GuardStats guard:
                    yield return new StatLine("$item_blockarmor", guard.Block + guard.BlockPerLevel * levels);
                    yield return new StatLine("$item_parrybonus", guard.Parry, "0.#x");
                    break;
                case GripStats grip:
                    yield return new StatLine("$item_staminause", grip.StaminaFactor, "x0.##", lowerIsBetter: true);
                    yield return new StatLine("$item_durability", grip.Durability + grip.DurabilityPerLevel * levels);
                    break;
                case EndStats end:
                    yield return new StatLine("$item_knockback", end.Knockback);
                    yield return new StatLine("$item_backstab", end.Backstab, "0.#x");
                    break;
                case FaceStats face:
                    yield return new StatLine("$item_blockarmor", face.Block + face.BlockPerLevel * levels);
                    yield return new StatLine("$item_blockforce", face.Deflection + face.DeflectionPerLevel * levels);
                    if (face.Parry > 1f) { yield return new StatLine("$item_parrybonus", face.Parry, "0.#x"); }
                    break;
                case RimStats rim:
                    yield return new StatLine("$item_durability", rim.Durability + rim.DurabilityPerLevel * levels);
                    break;
                case LimbStats limb:
                    foreach (StatLine line in Damage(limb.Damage, limb.DamagePerLevel, quality)) { yield return line; }
                    yield return new StatLine("$vae_stat_draw", limb.DrawTime, "0.## s", lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_drawstamina", limb.DrawStamina, lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_arrowspeed", limb.ArrowSpeed);
                    break;
                case BowGripStats grip:
                    yield return new StatLine("$vae_stat_drawstamina", grip.StaminaFactor, "x0.##", lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_spread", grip.Spread, "0.#°", lowerIsBetter: true);
                    break;
                case ProdStats prod:
                    foreach (StatLine line in Damage(prod.Damage, prod.DamagePerLevel, quality)) { yield return line; }
                    yield return new StatLine("$vae_stat_reload", prod.ReloadTime, "0.## s", lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_reloadstamina", prod.ReloadStamina, lowerIsBetter: true);
                    yield return new StatLine("$vae_stat_boltspeed", prod.BoltSpeed);
                    break;
                case CoreStats core:
                    // One core of a wand beside another does and takes a part of what a staff's does.
                    PartStyle share = component.Weapon == WeaponType.Wand ? WeaponSettings.Style(component, shape) : new PartStyle();
                    yield return new StatLine("$vae_stat_spell", (core.Damage + core.DamagePerLevel * levels) * share.Damage);
                    yield return SpellCost(core.Stamina * share.Stamina, MagicWeapon.TakesEitr(core.Stamina) ? core.Eitr * share.Stamina : 0f);
                    break;
                case IdolStats idol:
                    (float health, float damage) = Summons.Growth(((SummonWeapon)WeaponCatalog.Of(component.Weapon)).HeadOf(shape), quality);
                    yield return new StatLine("$vae_stat_summonhealth", idol.Health * health);
                    yield return new StatLine("$vae_stat_summondamage", idol.Damage * damage);
                    yield return SpellCost(idol.Stamina, MagicWeapon.TakesEitr(idol.Stamina) ? idol.Eitr : 0f);
                    break;
                case FocusStats focus:
                    yield return new StatLine("$vae_stat_infusion", (focus.Infusion + focus.InfusionPerLevel * levels) * 100f, "0.#\\%");
                    yield return new StatLine("$vae_stat_focuspower", focus.Power + focus.PowerPerLevel * levels);
                    break;
                case RelicStats relic:
                    RelicHead head = ((RelicWeapon)WeaponCatalog.Of(component.Weapon)).HeadOf(shape);
                    RelicRule rule = Relics.All[head];
                    float power = (relic.Power?.Of(head) ?? 0f) + (relic.PowerPerLevel?.Of(head) ?? 0f) * levels;
                    if (rule.Ward) { yield return new StatLine("$item_blockarmor", power); }
                    if (rule.Text != null) { yield return Powered(rule, power); }
                    if (rule.PowerIsReach) { yield return new StatLine("$vae_stat_reach", power, "0.# m"); }
                    if (head is RelicHead.Mantis or RelicHead.Moth) { yield return new StatLine("$vae_stat_reach", relic.EyeReach, "0.# m"); }
                    break;
                case SettingStats setting:
                    yield return new StatLine("$vae_stat_cooldown", setting.Haste * -100f, SignedShare, lowerIsBetter: true);
                    break;
                case HolderStats holder:
                    yield return new StatLine("$item_eitrregen_modifier", holder.EitrRegen * 100f, SignedShare);
                    yield return new StatLine("$item_knockback", holder.Knockback);
                    break;
                case StaffStats staff:
                    yield return new StatLine("$item_durability", staff.Durability + staff.DurabilityPerLevel * levels);
                    yield return new StatLine("$item_blockarmor", staff.Block);
                    break;
            }
        }

        private static IEnumerable<StatLine> Damage(Damages damage, Damages perLevel, int quality) => Values((damage ?? new Damages()).ToGame(), (perLevel ?? new Damages()).ToGame(), quality).Select(type => new StatLine(type.Item1, type.Item2));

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
