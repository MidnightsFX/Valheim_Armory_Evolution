using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using Object = UnityEngine.Object;

namespace ValheimArmoryEvolution.modules.Combat {

    // What is the same for a head whatever it is made of: whether it is raised to block, how it does that, and what its power
    // is called and written like.
    internal sealed class RelicRule {
        internal bool Ward, PowerIsReach;
        internal float BlockForce, Parry;
        // Null where the power is said by other numbers.
        internal string Text, Format = "0";
    }

    // The powers of the blood relics. How strong each is comes from the build of the one that is held.
    internal static class Relics {
        private const string Share = "0.#\\%";
        internal static readonly Dictionary<RelicHead, RelicRule> All = new Dictionary<RelicHead, RelicRule> {
            { RelicHead.Briar, new RelicRule { Ward = true, BlockForce = 30f, Parry = 2.5f } },
            { RelicHead.Bloodwall, new RelicRule { Ward = true, BlockForce = 100f } },
            { RelicHead.Brood, new RelicRule { Text = "$vae_stat_vigor" } },
            { RelicHead.Flask, new RelicRule { Text = "$vae_stat_flask" } },
            { RelicHead.Howl, new RelicRule { Text = "$vae_stat_thrown", Format = "0.# m" } },
            { RelicHead.Grasp, new RelicRule { PowerIsReach = true } },
            { RelicHead.Seed, new RelicRule { Text = "$vae_stat_regrowth", Format = Share } },
            { RelicHead.Basin, new RelicRule { Text = "$vae_stat_regrowth", Format = Share } },
            { RelicHead.Mantis, new RelicRule { Text = "$vae_stat_strike" } },
            { RelicHead.Moth, new RelicRule() },
            { RelicHead.Pyre, new RelicRule { Text = "$vae_stat_drunk", Format = Share } },
            { RelicHead.Viper, new RelicRule { Text = "$vae_stat_drunk", Format = Share } },
            { RelicHead.Fetter, new RelicRule { Text = "$vae_stat_bond", Format = Share } },
            { RelicHead.Twins, new RelicRule { Text = "$vae_stat_bond", Format = Share } },
        };
        // The part of its holder's health below which a ward cannot be raised, and what a
        // ward teaches for each point of damage it blocks.
        private const float LeastHealth = 0.1f, WardTeaches = 1f / 100f;
        private const string BloodKey = "VAE_blood";

        internal static void Create() => PowerRest.Create(typeof(RelicHead));

        // Null for anything but a relic.
        private static CompiledWeapon Of(ItemDrop.ItemData item) =>
            item != null && WeaponItems.TryGetBuild(item, out WeaponBuild build) && build.Definition is RelicWeapon ? WeaponCompiler.Get(build) : null;
        private static RelicHead? Which(ItemDrop.ItemData item) => Of(item)?.Relic.Head;
        internal static RelicHead? Held(Humanoid who) => Which(who.m_leftItem);
        // Swimming and climbing a ladder put hands away, which is not swapping it out.
        private static ItemDrop.ItemData Worn(Humanoid who) => who.m_leftItem ?? who.m_hiddenLeftItem;

        private static float Saved(Player player) => 1f - PowerRest.SkillSaves * player.GetSkillFactor(Skills.SkillType.BloodMagic);

        private static void Pay(Player player, RelicPower relic) => Pay(player, relic, player.GetHealth() * relic.Cost * Saved(player));

        private static void Pay(Player player, RelicPower relic, float blood) {
            player.UseHealth(blood);
            player.RaiseSkill(Skills.SkillType.BloodMagic, relic.Learning);
        }

        internal static bool IsBusy(Player player) => player.IsDead() || player.InAttack() || player.InDodge() || player.IsStaggering() || player.IsTeleporting() || player.IsAttached();

        internal static bool Refuse(Player player, string why) {
            player.Message(MessageHud.MessageType.Center, why);
            return false;
        }

        internal static bool Use(Player player, bool alternate) {
            if (Foci.Held(player) != null) { return Foci.Use(player); }
            ItemDrop.ItemData item = player.m_leftItem;
            if (Of(item) is not CompiledWeapon weapon || weapon.Relic.Rule.Ward) { return false; }
            if (IsBusy(player)) { return false; }
            RelicPower relic = weapon.Relic;
            float power = relic.At(item.m_quality), reach = relic.ReachAt(item.m_quality);
            if (PowerRest.IsOn(player, relic.Head)) { return Refuse(player, "$vae_relic_resting"); }
            // Asked of other games, and paid for once one answers.
            if (relic.Head is RelicHead.Pyre or RelicHead.Viper) { return Drink(player, relic, item, power); }
            bool done = relic.Head switch {
                RelicHead.Brood => Fill(player, weapon, item, power),
                RelicHead.Flask => alternate ? Sip(player, item) : Fill(player, weapon, item, power),
                RelicHead.Howl or RelicHead.Grasp => Pulse(player, relic, power, reach),
                RelicHead.Seed => ReviveOne(player, relic, power),
                RelicHead.Basin => ReviveAll(player, relic, power),
                RelicHead.Mantis or RelicHead.Moth => Step(player, relic, power),
                RelicHead.Fetter or RelicHead.Twins => Bind(player, relic),
                _ => false,
            };
            if (done) { Spent(player, relic, item); }
            return done;
        }

        private static void Spent(Player player, RelicPower relic, ItemDrop.ItemData item) {
            bool outward = relic.Head is RelicHead.Seed or RelicHead.Mantis or RelicHead.Moth or RelicHead.Fetter or RelicHead.Twins;
            player.m_nview.InvokeRPC(ZNetView.Everybody, FocusHand.Message, outward);
            PowerRest.Begin(player, relic.Head, relic.Cooldown, item);
            Wear(item);
        }

        // The game takes a broken one out of the hand by itself.
        internal static void Wear(ItemDrop.ItemData item) {
            if (item.m_shared.m_useDurability) { item.m_durability -= item.m_shared.m_useDurabilityDrain * Game.m_durabilityRate; }
        }

        internal static float Blood(ItemDrop.ItemData jar) => jar.m_customData.TryGetValue(BloodKey, out string text) && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float blood) ? blood : 0f;
        private static void SetBlood(ItemDrop.ItemData jar, float blood) => jar.m_customData[BloodKey] = blood.ToString("0.##", CultureInfo.InvariantCulture);

        // Whatever lowers what a use takes lowers what is taken for the same blood in the jar.
        private static bool Fill(Player player, CompiledWeapon weapon, ItemDrop.ItemData jar, float most) {
            float room = most - Blood(jar);
            if (room < 1f) { return Refuse(player, "$vae_relic_full"); }
            float given = Mathf.Min(room, player.GetHealth() * weapon.Style.HealthCost);
            Pay(player, weapon.Relic, given * weapon.Style.HealthUse * Saved(player));
            SetBlood(jar, Blood(jar) + given);
            RelicEffects.Tell(player, RelicShow.Fill, points: new[] { Vector3.zero }, flags: new[] { weapon.Relic.Head == RelicHead.Brood });
            player.Message(MessageHud.MessageType.TopLeft, $"$vae_relic_blood: {Blood(jar):0}");
            return true;
        }

        private static bool Sip(Player player, ItemDrop.ItemData jar) {
            float drunk = Mathf.Min(Blood(jar), player.GetMaxHealth() - player.GetHealth());
            if (drunk < 1f) { return Refuse(player, Blood(jar) < 1f ? "$vae_relic_empty" : "$vae_relic_unhurt"); }
            SetBlood(jar, Blood(jar) - drunk);
            player.Heal(drunk);
            RelicEffects.Tell(player, RelicShow.Sip);
            return true;
        }

        [HarmonyPatch(typeof(Player), nameof(Player.GetTotalFoodValue))]
        private static class Player_GetTotalFoodValue {
            private static void Postfix(Player __instance, ref float hp) {
                // One made over from a flask can hold more than it may give.
                if (Worn(__instance) is ItemDrop.ItemData jar && Of(jar)?.Relic is RelicPower { Head: RelicHead.Brood } relic) { hp += Mathf.Min(Blood(jar), relic.At(jar.m_quality)); }
            }
        }

        private static bool Pulse(Player player, RelicPower relic, float power, float reach) {
            bool push = relic.Head == RelicHead.Howl;
            List<Character> near = Enemies(player, reach).Where(one => one.IsBoss() == false).ToList();
            if (near.Count == 0) { return Refuse(player, "$vae_relic_nomove"); }
            Pay(player, relic);
            RelicEffects.Tell(player, push ? RelicShow.Push : RelicShow.Pull, points: new[] { new Vector3(reach, 0f, 0f) });
            foreach (Character one in near) {
                Vector3 away = one.transform.position - player.transform.position;
                away.y = 0f;
                float meters = push ? power : Mathf.Max(0f, away.magnitude - one.GetRadius() - player.GetRadius() - 1.2f);
                if (one.m_body.mass >= 50f) { meters *= 0.5f; }
                // The game moves what is pushed at 20 m/s, for as long as the push is strong.
                HitData hit = new HitData {
                    m_point = one.GetCenterPoint(), m_dir = push ? away.normalized : -away.normalized,
                    m_pushForce = meters / 20f * 100f / 2.5f * one.m_body.mass, m_dodgeable = false, m_blockable = false, m_skill = Skills.SkillType.BloodMagic,
                };
                hit.SetAttacker(player);
                one.Damage(hit);
            }
            return true;
        }

        private static List<Character> Enemies(Player player, float range) => Targeting.Foes(player)
            .Where(one => Vector3.Distance(one.transform.position, player.transform.position) <= range).ToList();

        private static readonly int triedKey = "VAE_bowl_tried".GetStableHashCode();
        // What grows back by itself, but is no plant.
        private static readonly string[] noPlants = { "Branch", "DragonEgg", "Flint", "GlowWorm", "RoyalJelly" };

        private static bool CanGrowBack(Pickable plant) => plant.m_nview != null && plant.m_nview.IsValid() && plant.m_respawnTimeMinutes > 0f && plant.GetPicked() && plant.GetEnabled == 1
            && noPlants.Any(plant.name.Contains) == false && plant.m_nview.GetZDO().GetInt(triedKey, -1) != EnvMan.instance.GetDay();

        private static bool Chance(ZNetView plant, float chance) {
            plant.ClaimOwnership();
            plant.GetZDO().Set(triedKey, EnvMan.instance.GetDay());
            return UnityEngine.Random.value < chance;
        }

        // Once the blood is there.
        private static void GrowBack(Pickable plant) => RelicEffects.Later(RelicEffects.Watering, () => { if (plant != null) { plant.m_nview.InvokeRPC(ZNetView.Everybody, "RPC_SetPicked", false); } });

        private static bool ReviveAll(Player player, RelicPower relic, float chance) {
            List<Pickable> plants = Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None).Where(one => Vector3.Distance(one.transform.position, player.transform.position) <= relic.Reach && CanGrowBack(one)).ToList();
            if (plants.Count == 0) { return Refuse(player, "$vae_relic_noplants"); }
            Pay(player, relic);
            int grown = 0;
            bool[] took = plants.Select(one => Chance(one.m_nview, chance)).ToArray();
            for (int i = 0; i < plants.Count; i++) { if (took[i]) { GrowBack(plants[i]); grown++; } }
            RelicEffects.Tell(player, RelicShow.Water, points: plants.Select(one => one.transform.position).ToList(), flags: took);
            player.Message(MessageHud.MessageType.TopLeft, $"$vae_relic_regrown: {grown}/{plants.Count}");
            return true;
        }

        private static bool ReviveOne(Player player, RelicPower relic, float chance) {
            (Vector3 from, Vector3 ahead) = Aim(player);
            Vector3 at = Physics.Raycast(from, ahead, out RaycastHit ground, relic.Reach + 8f, Targeting.Solid) ? ground.point : player.transform.position + ahead * 3f;
            float Off(Component plant) => Vector3.Distance(plant.transform.position, at);
            bool Reached(Component plant) => Off(plant) <= 2.5f && Vector3.Distance(plant.transform.position, player.transform.position) <= relic.Reach;
            Pickable wild = Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None).Where(one => Reached(one) && CanGrowBack(one)).OrderBy(Off).FirstOrDefault();
            Plant young = Object.FindObjectsByType<Plant>(FindObjectsSortMode.None).Where(one => Reached(one) && one.m_nview.IsValid()).OrderBy(Off).FirstOrDefault();
            if (wild == null && young == null) { return Refuse(player, "$vae_relic_noplant"); }
            if (young != null && (wild == null || Off(young) < Off(wild))) {
                if (young.m_nview.GetZDO().GetInt(triedKey, -1) == EnvMan.instance.GetDay()) { return Refuse(player, "$vae_relic_tried"); }
                // Younger plants count as healthy wherever they stand.
                young.UpdateHealth(double.MaxValue);
                if (young.GetStatus() != Plant.Status.Healthy) { return Refuse(player, "$vae_relic_nogrow"); }
                Pay(player, relic);
                bool grew = Chance(young.m_nview, chance);
                RelicEffects.Tell(player, RelicShow.Water, points: new[] { young.transform.position }, flags: new[] { grew });
                if (grew) { RelicEffects.Later(RelicEffects.Watering, () => { if (young != null) { young.Grow(); } }); } else { player.Message(MessageHud.MessageType.Center, "$vae_relic_nothing"); }
                return true;
            }
            Pay(player, relic);
            bool took = Chance(wild.m_nview, chance);
            RelicEffects.Tell(player, RelicShow.Water, points: new[] { wild.transform.position }, flags: new[] { took });
            if (took) { GrowBack(wild); } else { player.Message(MessageHud.MessageType.Center, "$vae_relic_nothing"); }
            return true;
        }

        private static (Vector3 From, Vector3 Ahead) Aim(Player player) {
            GameCamera lens = GameCamera.instance;
            return lens != null && lens.enabled ? (lens.transform.position, lens.transform.forward) : (player.GetEyePoint(), player.m_lookDir);
        }

        internal static Character Aimed(Player player, float range, Func<Character, bool> fits) {
            (Vector3 from, Vector3 ahead) = Aim(player);
            float Off(Character one) => Vector3.Angle(ahead, one.GetCenterPoint() - from);
            // Something large and near fills more of the view.
            bool Meant(Character one) => Off(one) <= 6f + Mathf.Atan2(one.GetRadius(), Vector3.Distance(from, one.GetCenterPoint())) * Mathf.Rad2Deg;
            return Character.GetAllCharacters().Where(one => one != null && one != player && one.IsDead() == false && fits(one) && Vector3.Distance(one.transform.position, player.transform.position) <= range
                && Meant(one) && Targeting.Clear(player.GetEyePoint(), one.GetCenterPoint()))
                .OrderBy(Beside).ThenBy(one => Vector3.Distance(from, one.GetCenterPoint())).FirstOrDefault();

            // Meters by which the aim misses its body, so that of two in line the nearer is meant. A little is as good as none.
            float Beside(Character one) {
                Vector3 middle = one.GetCenterPoint(), miss = from + ahead * Vector3.Dot(middle - from, ahead) - middle;
                float over = Mathf.Max(0f, Mathf.Abs(miss.y) - one.GetHeight() / 2f), aside = Mathf.Max(0f, new Vector2(miss.x, miss.z).magnitude - one.GetRadius());
                return Mathf.Max(0f, new Vector2(over, aside).magnitude - 0.5f);
            }
        }

        private static bool Step(Player player, RelicPower relic, float power) {
            bool strikes = relic.Head == RelicHead.Mantis;
            Character target = Aimed(player, relic.Reach, one => strikes == false || Targeting.IsFoe(player, one));
            if (target == null) { return Refuse(player, "$vae_relic_nosight"); }
            if (Landing(player, target, out Vector3 at) == false) { return Refuse(player, "$vae_relic_noroom"); }
            Pay(player, relic);
            RelicEffects.Tell(player, strikes ? RelicShow.Strike : RelicShow.Step, target, new[] { player.transform.position, at });
            Vector3 facing = target.transform.position - at;
            facing.y = 0f;
            Quaternion turned = Quaternion.LookRotation(facing);
            player.transform.SetPositionAndRotation(at, turned);
            (player.m_body.position, player.m_body.rotation, player.m_body.linearVelocity) = (at, turned, Vector3.zero);
            // Else a step down from a height would hurt like a fall.
            player.m_maxAirAltitude = at.y;
            (player.m_lookYaw, player.m_lookPitch, player.m_lookDir) = (turned, 0f, facing.normalized);
            if (strikes) {
                HitData hit = new HitData { m_point = target.GetCenterPoint(), m_dir = facing.normalized, m_pushForce = 20f, m_staggerMultiplier = 2f, m_skill = Skills.SkillType.BloodMagic, m_dodgeable = false, m_blockable = false };
                hit.m_damage.m_pierce = power * player.GetRandomSkillFactor(Skills.SkillType.BloodMagic);
                hit.SetAttacker(player);
                target.Damage(hit);
            }
            return true;
        }

        // Beside the target, on the player's side if there is room.
        private static bool Landing(Player player, Character target, out Vector3 at) {
            Vector3 back = player.transform.position - target.transform.position;
            back.y = 0f;
            float reach = target.GetRadius() + player.GetRadius() + 0.8f;
            foreach (float turn in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f }) {
                Vector3 spot = target.transform.position + Quaternion.Euler(0f, turn, 0f) * back.normalized * reach;
                if (Physics.Raycast(spot + Vector3.up * 1.5f, Vector3.down, out RaycastHit floor, 4f, Targeting.Solid) == false || floor.normal.y < 0.6f) { continue; }
                at = floor.point + Vector3.up * 0.05f;
                if (Physics.CheckCapsule(at + Vector3.up * 0.6f, at + Vector3.up * 1.5f, 0.35f, Targeting.Solid) == false && Targeting.Clear(at + Vector3.up, target.GetCenterPoint())) { return true; }
            }
            at = default;
            return false;
        }

        private static RelicPower drinking;
        private static ItemDrop.ItemData chalice;
        private static float askedAt = -10f, healing, share;
        private static bool paid;

        // How much of a poison or a fire is left is known only to the game that runs the creature.
        private static bool Drink(Player player, RelicPower relic, ItemDrop.ItemData item, float power) {
            if (Time.time - askedAt < 1f) { return false; }
            List<Character> near = Enemies(player, relic.Reach);
            if (near.Count == 0) { return Refuse(player, "$vae_relic_noenemy"); }
            (drinking, chalice, share, askedAt, paid, healing) = (relic, item, power, Time.time, false, player.GetMaxHealth() * 0.5f);
            foreach (Character one in near) { one.m_nview.InvokeRPC("VAE_Drink", player.GetZDOID(), relic.Head == RelicHead.Pyre); }
            // Those with nothing to give do not answer.
            RelicEffects.Later(1f, () => { if (paid == false && player != null) { Refuse(player, relic.Head == RelicHead.Pyre ? "$vae_relic_noburning" : "$vae_relic_nopoisoned"); } });
            return true;
        }

        private static void Drunk(long sender, ZDOID from, float taken) {
            Player player = Player.m_localPlayer;
            if (player == null || Time.time - askedAt > 2f) { return; }
            if (paid == false) {
                paid = true;
                Pay(player, drinking);
                Spent(player, drinking, chalice);
            }
            float healed = Mathf.Min(healing, taken * share);
            healing -= healed;
            GameObject drained = ZNetScene.instance.FindInstance(from);
            if (drained != null) { RelicEffects.Tell(player, RelicShow.Drink, drained.GetComponent<Character>(), new[] { Vector3.zero }, new[] { drinking.Head == RelicHead.Pyre }); }
            player.Heal(healed);
        }

        private static void GiveUp(Character one, ZDOID to, bool fire) {
            if (one.m_nview.IsOwner() == false) { return; }
            int which = fire ? SEMan.s_statusEffectBurning : SEMan.s_statusEffectPoison;
            StatusEffect effect = one.GetSEMan().GetStatusEffect(which);
            float left = effect is SE_Burning burning ? burning.m_fireDamageLeft : effect is SE_Poison poison ? poison.m_damageLeft : 0f;
            GameObject drinker = ZNetScene.instance.FindInstance(to);
            if (left <= 0f || drinker == null) { return; }
            one.GetSEMan().RemoveStatusEffect(which);
            drinker.GetComponent<ZNetView>().InvokeRPC("VAE_Drunk", one.GetZDOID(), left);
        }

        [HarmonyPatch(typeof(Character), nameof(Character.Awake))]
        private static class Character_Awake {
            private static void Postfix(Character __instance) {
                if (__instance.m_nview == null || __instance.m_nview.GetZDO() == null) { return; }
                __instance.m_nview.Register<ZDOID, bool>("VAE_Drink", (_, to, fire) => GiveUp(__instance, to, fire));
                if (__instance is Player player) { RelicEffects.Listen(player); }
                if (__instance is Player) { __instance.m_nview.Register<ZDOID, float>("VAE_Drunk", Drunk); }
            }
        }

        internal static Character Bound { get; private set; }
        private static RelicHead bond;
        private static Player binder;

        private static bool IsFriend(Character one) => one.IsPlayer() == false && one.IsTamed();

        private static bool Bind(Player player, RelicPower relic) {
            Character target = Aimed(player, relic.Reach, one => one.IsPlayer() == false && (relic.Head == RelicHead.Fetter ? BaseAI.IsEnemy(player, one) : IsFriend(one)));
            if (target == null) { return Refuse(player, relic.Head == RelicHead.Fetter ? "$vae_relic_notenemy" : "$vae_relic_notfriend"); }
            if (target == Bound) { return Refuse(player, "$vae_relic_already"); }
            Pay(player, relic);
            (Bound, bond, binder) = (target, relic.Head, player);
            RelicEffects.Tell(player, RelicShow.Pay);
            RelicEffects.Bind(player, target, relic.Head == RelicHead.Twins);
            player.Message(MessageHud.MessageType.TopLeft, $"$vae_relic_bound: {target.GetHoverName()}");
            return true;
        }

        private static void HoldBond(Player player) {
            if (ReferenceEquals(Bound, null)) { return; }
            // Bound by an earlier self: before a death, or in a world since left.
            if (binder != player) { Bound = null; return; }
            string end = Bound == null || Bound.IsDead() ? "$vae_relic_gone"
                : Which(Worn(player)) != bond ? "$vae_relic_broken"
                : Vector3.Distance(Bound.transform.position, player.transform.position) > 40f ? "$vae_relic_torn" : null;
            if (end != null) {
                Bound = null;
                RelicEffects.Bind(player, null, false);
                player.Message(MessageHud.MessageType.TopLeft, end);
            }
        }

        // After armor and blocking, so it is what the player would really lose, burning and falling included.
        [HarmonyPatch(typeof(Character), nameof(Character.ApplyDamage))]
        private static class Character_ApplyDamage {
            private static void Prefix(Character __instance, HitData hit) {
                if (__instance != Player.m_localPlayer || Bound == null || __instance.IsDead()) { return; }
                ItemDrop.ItemData item = Worn((Player)__instance);
                if (Of(item) is not CompiledWeapon weapon || weapon.Relic.Head != bond) { return; }
                float off = weapon.Relic.At(item.m_quality), taken = hit.GetTotalDamage() * off;
                if (taken <= 0f) { return; }
                hit.ApplyModifier(1f - off);
                HitData passed = new HitData { m_point = Bound.GetCenterPoint(), m_dodgeable = false, m_blockable = false, m_hitType = HitData.HitType.Undefined };
                passed.m_damage.m_damage = bond == RelicHead.Twins ? taken * 0.5f : taken;
                Bound.Damage(passed);
                RelicEffects.Tell(Player.m_localPlayer, RelicShow.Shared, Bound);
            }
        }

        // Nothing is blocked with a focus, or with a relic that is no ward.
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.GetCurrentBlocker))]
        private static class Humanoid_GetCurrentBlocker {
            private static void Postfix(Humanoid __instance, ref ItemDrop.ItemData __result) {
                if ((Of(__result) is CompiledWeapon weapon && weapon.Relic.Rule.Ward == false) || Foci.Of(__result) != null) { __result = __instance.GetCurrentWeapon(); }
            }
        }

        private static bool IsWard(Humanoid who) => Of(who.m_leftItem)?.Relic.Rule.Ward == true;

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.IsBlocking))]
        private static class Humanoid_IsBlocking {
            private static void Postfix(Humanoid __instance, ref bool __result) {
                if (__result && __instance == Player.m_localPlayer && IsWard(__instance) && __instance.GetHealth() < __instance.GetMaxHealth() * LeastHealth) { __result = false; }
            }
        }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.BlockAttack))]
        private static class Humanoid_BlockAttack {
            private static void Prefix(Humanoid __instance, HitData hit, out (bool Parried, float Damage) __state) =>
                __state = (Held(__instance) == RelicHead.Briar && __instance.m_blockTimer != -1f && __instance.m_blockTimer < 0.25f, hit.GetTotalBlockableDamage());
            private static void Postfix(Humanoid __instance, HitData hit, bool __result, (bool Parried, float Damage) __state) {
                if (__result == false || __instance is not Player player || Of(player.m_leftItem)?.Relic is not RelicPower { Rule: { Ward: true } } relic) { return; }
                RelicEffects.Tell(player, __state.Parried ? RelicShow.Parried : RelicShow.Struck, points: new[] { hit.m_point });
                float blocked = __state.Damage - hit.GetTotalBlockableDamage();
                if (blocked > 0f) { player.RaiseSkill(Skills.SkillType.BloodMagic, blocked * WardTeaches * relic.Learning); }
            }
        }

        private static bool raised;
        private static float owed;

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UpdateBlock))]
        private static class Humanoid_UpdateBlock {
            private static void Postfix(Humanoid __instance, float dt) {
                if (__instance != Player.m_localPlayer) { return; }
                Player player = Player.m_localPlayer;
                if (Of(player.m_leftItem)?.Relic is not RelicPower { Rule: { Ward: true } } relic || player.IsBlocking() == false) { raised = false; return; }
                float whole = player.GetMaxHealth() * Saved(player);
                if (raised == false) { owed += whole * relic.Cost; }
                raised = true;
                owed += whole * relic.Drain * dt;
                if (owed < 1f) { return; }
                // Not UseHealth, which would flash the screen red all the while.
                player.SetHealth(Mathf.Max(1f, player.GetHealth() - owed));
                owed = 0f;
            }
        }

        private static float nextFade;

        [HarmonyPatch(typeof(Player), nameof(Player.Update))]
        private static class Player_Update {
            private static void Postfix(Player __instance) {
                if (__instance != Player.m_localPlayer || __instance.m_nview.IsValid() == false) { return; }
                HoldBond(__instance);
                if (Time.time >= nextFade) {
                    nextFade = Time.time + 10f;
                    if (Worn(__instance) is ItemDrop.ItemData jar && Which(jar) == RelicHead.Brood && Blood(jar) > 0f) { SetBlood(jar, Mathf.Max(0f, Blood(jar) - 1f)); }
                }
                if (__instance.TakeInput() == false) { return; }
                if (ZInput.GetKeyDown(ValConfig.RelicKey.Value, logWarning: false)) { Use(__instance, alternate: __instance.m_blocking); }
                if (PadUse() is bool held) { Use(__instance, alternate: held); }
            }
        }

        // On a controller it is the button that puts weapons away, with the one for alternative keys held, for which the game has
        // no use in any of its layouts. That one is the button that blocks, so a jar is drunk from by holding both.
        internal const string PadKey = "JoyHide", PadWith = "JoyAltKeys";
        private const float PadHold = 0.4f;
        private static float padDown = -1f;

        // Null while nothing is asked for, and else whether it was held.
        private static bool? PadUse() {
            if (ZInput.GetButtonDown(PadKey) && ZInput.GetButton(PadWith)) { padDown = Time.time; }
            if (padDown < 0f) { return null; }
            bool held = Time.time - padDown >= PadHold;
            if (held == false && ZInput.GetButton(PadKey)) { return null; }
            padDown = -1f;
            return held;
        }
    }
}
