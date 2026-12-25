using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using Object = UnityEngine.Object;

namespace ValheimArmoryEvolution.modules.Combat {

    internal enum Summon { Skeleton, Wraith, Ulv, Bjorn, Seeker, Twitcher, Barka }

    // A creature of the game's as the summoning staffs call it. How strong it is comes from the staff.
    internal sealed class SummonedKind {
        internal string Source;
        internal float Scale = 1f;
        // The game strikes from the very end of its reach. A creature made smaller then often misses, as a large body curves away near the ground.
        internal float Closer = 1f;
        // How many answer a cast, how many there are at most at each quality, and how many seconds they stay, 0 for as long as they live.
        internal int Each = 1;
        internal int[] Most;
        internal float Lasts;
        internal Pathfinding.AgentType Paths = Pathfinding.AgentType.Humanoid;
        // Of the light on its staff.
        internal Color Light;
        // What its own attacks do on average, which those of a summoned one are measured against.
        internal float OwnDamage, OwnPush;

        internal int MostAt(int quality) => Most[Mathf.Clamp(quality, 1, Most.Length) - 1];
    }

    internal static class Summons {
        internal static readonly Dictionary<Summon, SummonedKind> All = new Dictionary<Summon, SummonedKind> {
            { Summon.Skeleton, new SummonedKind { Source = "Skeleton_Friendly", Most = new[] { 1, 2, 3, 4 }, Light = new Color(1f, 0.42f, 0.70f) } },
            { Summon.Wraith, new SummonedKind { Source = "Wraith", Most = new[] { 1, 1, 2, 2 }, Light = new Color(0.45f, 1f, 0.78f) } },
            { Summon.Ulv, new SummonedKind { Source = "Ulv", Most = new[] { 1, 1, 2, 2 }, Light = new Color(0.40f, 0.85f, 1f) } },
            { Summon.Bjorn, new SummonedKind { Source = "Unbjorn", Scale = 0.5f, Most = new[] { 1, 1, 1, 2 }, Paths = Pathfinding.AgentType.HumanoidBig, Light = new Color(1f, 0.20f, 0.12f) } },
            { Summon.Seeker, new SummonedKind { Source = "SeekerBrute", Scale = 0.5f, Closer = 0.65f, Most = new[] { 1, 1, 1, 2 }, Paths = Pathfinding.AgentType.HumanoidBig, Light = new Color(0.25f, 1f, 0.65f) } },
            { Summon.Twitcher, new SummonedKind { Source = "Charred_Twitcher_Summoned", Each = 3, Lasts = 90f, Most = new[] { 3, 5, 7, 9 }, Light = new Color(1f, 0.50f, 0.15f) } },
            { Summon.Barka, new SummonedKind { Source = "Barka", Scale = 0.35f, Closer = 0.7f, Most = new[] { 1, 1, 2, 2 }, Paths = Pathfinding.AgentType.HumanoidBig, Light = new Color(0.55f, 0.82f, 1f) } },
        };

        // What a summoning staff lets go of.
        internal static GameObject Call { get; private set; }

        internal static Summon CallOf(SummonIdol head) => (Summon)((int)head / 2);
        internal static string CreatureOf(Summon kind) => $"VAE_Summoned{kind}";
        internal static string NameOf(Summon kind) => $"$vae_summon_{kind}".ToLowerInvariant();

        // Of the two heads of a creature, the one whose summons last longer. The other one's strike harder.
        internal static bool IsTough(SummonIdol head) {
            switch (head) {
                case SummonIdol.Barrow: case SummonIdol.Shroud: case SummonIdol.Trophy: case SummonIdol.Roaring: case SummonIdol.Mandibles: case SummonIdol.Three: case SummonIdol.Crowned: return true;
                default: return false;
            }
        }

        // How many times its health and damage a summon of a quality has. A quality that calls one more gives each a little of
        // what its head is good at, and one that does not gives more of it and some of the other too.
        internal static (float Health, float Damage) Growth(SummonIdol head, int quality) {
            SummonedKind kind = All[CallOf(head)];
            float strong = 1f, weak = 1f;
            for (int level = 2; level <= quality; level++) {
                bool more = kind.MostAt(level) > kind.MostAt(level - 1);
                strong += more ? 0.05f : 0.15f;
                weak += more ? 0f : 0.05f;
            }
            return IsTough(head) ? (strong, weak) : (weak, strong);
        }

        internal static void Create() {
            foreach (Summon kind in All.Keys) { AddCreature(kind, All[kind]); }

            GameObject call = PrefabManager.Instance.CreateClonedPrefab("VAE_SummonCall", "staff_skeleton_spawn");
            SpawnAbility old = call.GetComponent<SpawnAbility>();
            Summoning ability = call.AddComponent<Summoning>();
            (ability.Before, ability.After) = (old.m_preSpawnEffects, old.m_spawnEffects);
            Object.DestroyImmediate(old);
            PrefabManager.Instance.AddPrefab(new CustomPrefab(call, false));
            Call = call;
        }

        private static void AddCreature(Summon summon, SummonedKind kind) {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(CreatureOf(summon), kind.Source);
            GameObject friend = PrefabManager.Instance.GetPrefab("Skeleton_Friendly");
            prefab.transform.localScale *= kind.Scale;
            // Goes when its owner's game does, so none is left behind in a world.
            prefab.GetComponent<ZNetView>().m_persistent = false;

            Humanoid body = prefab.GetComponent<Humanoid>();
            body.m_name = NameOf(summon);
            body.m_faction = Character.Faction.Players;
            body.m_group = "";
            body.m_boss = false;
            body.m_defeatSetGlobalKey = "";
            // A roar only holds up the start of a fight.
            body.m_defaultItems = body.m_defaultItems.Where(Hits).ToArray();
            body.m_randomWeapon = body.m_randomWeapon.Where(Hits).ToArray();
            if (kind.Scale != 1f) {
                // It would leave a body of full size.
                body.m_deathEffects = friend.GetComponent<Humanoid>().m_deathEffects;
                GameObject[] Smaller(GameObject[] items) => items.Select(item => Resized(item, kind)).ToArray();
                body.m_defaultItems = Smaller(body.m_defaultItems);
                body.m_randomWeapon = Smaller(body.m_randomWeapon);
                body.m_randomSets = body.m_randomSets.Select(set => new Humanoid.ItemSet { m_name = set.m_name, m_items = Smaller(set.m_items) }).ToArray();
            }
            ItemDrop.ItemData.SharedData[] attacks = body.m_defaultItems.Concat(body.m_randomWeapon).Concat(body.m_randomSets.SelectMany(set => set.m_items))
                .Where(item => item != null).Select(item => item.GetComponent<ItemDrop>().m_itemData.m_shared).Where(shared => DamageOf(shared) > 0f && shared.m_itemType != ItemDrop.ItemData.ItemType.Shield).ToArray();
            (kind.OwnDamage, kind.OwnPush) = (attacks.Average(DamageOf), attacks.Average(shared => shared.m_attackForce));

            foreach (Component part in new[] { typeof(CharacterDrop), typeof(CharacterTimedDestruction), typeof(Growup), typeof(Procreation) }.SelectMany(prefab.GetComponents)) { Object.DestroyImmediate(part); }

            MonsterAI mind = prefab.GetComponent<MonsterAI>();
            mind.m_pathAgentType = kind.Paths;
            mind.m_fleeIfLowHealth = mind.m_fallAsleepDistance = mind.m_maxChaseDistance = mind.m_circleTargetInterval = 0f;
            mind.m_sleeping = mind.m_fleeIfNotAlerted = mind.m_avoidFire = mind.m_afraidOfFire = mind.m_attackPlayerObjects = mind.m_enableHuntPlayer = mind.m_despawnInDay
                = mind.m_eventCreature = mind.m_aggravatable = mind.m_circulateWhileCharging = false;
            mind.m_spawnMessage = mind.m_deathMessage = "";
            mind.m_consumeItems = new List<ItemDrop>();
            // It walks behind its owner and so often looks away from what they fight.
            mind.m_viewRange = 30f;
            mind.m_viewAngle = 180f;
            mind.m_hearRange = 9999f;
            mind.m_alertRange = 20f;
            mind.m_randomMoveRange = 3f;

            Tameable tame = prefab.GetComponent<Tameable>() ?? prefab.AddComponent<Tameable>();
            foreach (System.Reflection.FieldInfo field in typeof(Tameable).GetFields()) { field.SetValue(tame, field.GetValue(friend.GetComponent<Tameable>())); }
            tame.m_commandable = true;
            // Summoned lets go of those told to stay as well, which the game would not.
            tame.m_unsummonDistance = 0f;
            tame.m_unsummonOnOwnerLogoutSeconds = 0f;
            prefab.AddComponent<Summoned>().Kind = summon;

            SummonLooks.Dress(summon, prefab);
            PrefabManager.Instance.AddPrefab(new CustomPrefab(prefab, false));
        }

        // Without what only fells trees and breaks rock.
        private static float DamageOf(ItemDrop.ItemData.SharedData shared) => shared.m_damages.GetTotalDamage() - shared.m_damages.m_chop - shared.m_damages.m_pickaxe;

        private static bool Hits(GameObject item) {
            ItemDrop.ItemData.SharedData shared = item != null ? item.GetComponent<ItemDrop>().m_itemData.m_shared : null;
            return shared == null || shared.m_itemType == ItemDrop.ItemData.ItemType.Shield || shared.m_attack.m_attackType != Attack.AttackType.None || shared.m_attack.m_attackAnimation == "";
        }

        // Neither reach nor bursts follow a creature's size in the game.
        private static GameObject Resized(GameObject item, SummonedKind kind) {
            if (item == null) { return null; }
            float scale = kind.Scale;
            string name = "VAE_Small" + item.name;
            if (PrefabManager.Instance.GetPrefab(name) is GameObject made && made != null) { return made; }
            GameObject copy = PrefabManager.Instance.CreateClonedPrefab(name, item);
            ItemDrop.ItemData.SharedData shared = copy.GetComponent<ItemDrop>().m_itemData.m_shared;
            shared.m_aiAttackRange *= scale * kind.Closer;
            shared.m_aiAttackRangeMin *= scale;
            shared.m_aiAttackInterval = Mathf.Max(3f, shared.m_aiAttackInterval * scale);
            Attack attack = shared.m_attack;
            attack.m_attackRange *= scale;
            attack.m_attackRayWidth *= scale;
            attack.m_attackHeight *= scale;
            foreach (EffectList effects in new[] { shared.m_hitEffect, shared.m_hitTerrainEffect, shared.m_startEffect, shared.m_triggerEffect, shared.m_trailStartEffect, attack.m_hitEffect, attack.m_hitTerrainEffect, attack.m_startEffect, attack.m_triggerEffect, attack.m_trailStartEffect }) {
                foreach (EffectList.EffectData effect in effects.m_effectPrefabs) { SummonLooks.Resize(effect, scale); }
            }
            ItemManager.Instance.AddItem(new CustomItem(copy, fixReference: false));
            return copy;
        }
    }
}
