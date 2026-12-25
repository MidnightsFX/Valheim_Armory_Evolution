using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Combat {

    // Calls the creatures of the staff that let it go, gives them their strength and makes room for them.
    internal sealed class Summoning : MonoBehaviour, IProjectile {
        [SerializeField] internal EffectList Before, After;

        public string GetTooltipString(int itemQuality) => "";

        public void Setup(Character owner, Vector3 velocity, float hitNoise, HitData hitData, ItemDrop.ItemData item, ItemDrop.ItemData ammo) {
            if (owner is Player player && WeaponItems.TryGetBuild(item, out WeaponBuild build)) { Call(player, WeaponCompiler.Get(build), item.m_quality); }
            Destroy(gameObject, 1f);
        }

        private void Call(Player player, CompiledWeapon staff, int quality) {
            Summon called = Summons.CallOf(staff.Head);
            SummonedKind kind = Summons.All[called];
            GameObject creature = ZNetScene.instance.GetPrefab(Summons.CreatureOf(called));
            Summoned.MakeRoom(player, (float)kind.Each / kind.MostAt(quality));
            for (int i = 0; i < kind.Each; i++) {
                float turn = (i - (kind.Each - 1) / 2f) * 40f;
                Vector3 at = Ground(player, player.transform.position + Quaternion.Euler(0f, turn, 0f) * player.transform.forward * 3f);
                Before.Create(at, Quaternion.identity);
                Instantiate(creature, at, Quaternion.LookRotation(player.transform.forward)).GetComponent<Summoned>().Begin(player, staff, quality);
                After.Create(at, Quaternion.identity);
            }
        }

        private static Vector3 Ground(Player player, Vector3 at) {
            return Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 8f, Targeting.Solid) ? hit.point : player.transform.position;
        }
    }

    // On each summoned creature. Whose it is stays with it when it is told to wait, which the game forgets.
    internal sealed class Summoned : MonoBehaviour {
        private const float Farthest = 150f;
        private static readonly int ownerKey = "VAE_summoner".GetStableHashCode(), buildKey = "VAE_summon_build".GetStableHashCode(), qualityKey = "VAE_summon_quality".GetStableHashCode();

        [SerializeField] internal Summon Kind;
        private ZNetView view;
        private Tameable tame;
        private BaseAI mind;
        // In this game, which may have come near it long after it was called.
        private float seen;

        private void Awake() {
            (view, tame, mind) = (GetComponent<ZNetView>(), GetComponent<Tameable>(), GetComponent<BaseAI>());
            seen = Time.time;
            if (view.IsValid()) { InvokeRepeating(nameof(Check), 1f, 1f); }
        }

        private long OwnerID => view.IsValid() ? view.GetZDO().GetLong(ownerKey) : 0L;
        // Null when they are not near.
        private Player Owner => OwnerID == 0L ? null : Player.GetPlayer(OwnerID);
        private int Quality => view.IsValid() ? view.GetZDO().GetInt(qualityKey, 1) : 1;
        // The staff it came from as it was then, or null.
        private CompiledWeapon Staff => view.IsValid() && WeaponBuild.TryParse(view.GetZDO().GetString(buildKey), out WeaponBuild build) ? WeaponCompiler.Get(build) : null;
        // Each takes up its part of one whole, so that a full pack of one kind leaves no room for another.
        internal float Share => 1f / Summons.All[Kind].MostAt(Quality);

        internal void Begin(Player owner, CompiledWeapon staff, int quality) {
            (float health, float damage) = Summons.Growth(staff.Head, quality);
            health = Mathf.Round(staff.SummonHealth * health);
            damage *= staff.SummonDamage * (1f + owner.GetSkillLevel(Skills.SkillType.BloodMagic) * 0.02f);
            ZDO data = view.GetZDO();
            data.Set(ownerKey, owner.GetPlayerID());
            data.Set(buildKey, staff.Build.ToText());
            data.Set(qualityKey, quality);
            data.Set(ZDOVars.s_randomSkillFactor, damage / Summons.All[Kind].OwnDamage);
            Character body = GetComponent<Character>();
            body.SetMaxHealth(health);
            body.SetHealth(health);
            tame.Command(owner, message: false);
        }

        // Whose deed it is: a summon's is its owner's.
        internal static Character Master(Character one) => one != null && one.TryGetComponent(out Summoned summoned) ? summoned.Owner : one;

        internal static List<Summoned> Of(Player owner) => Character.GetAllCharacters().Select(one => one.GetComponent<Summoned>()).Where(one => one != null && one.OwnerID == owner.GetPlayerID()).ToList();

        internal static void MakeRoom(Player owner, float needed) {
            List<Summoned> all = Of(owner).OrderByDescending(one => one.mind.GetTimeSinceSpawned().TotalSeconds).ToList();
            float taken = all.Sum(one => one.Share);
            foreach (Summoned one in all) {
                if (taken + needed <= 1.001f) { break; }
                taken -= one.Share;
                one.tame.UnSummon();
            }
        }

        private void Check() {
            if (view.IsValid() == false || view.IsOwner() == false) { return; }
            float lasts = Summons.All[Kind].Lasts;
            Player owner = Owner;
            bool lost = owner == null ? Time.time - seen > 5f : Vector3.Distance(owner.transform.position, transform.position) > Farthest;
            if (lost || (lasts > 0f && mind.GetTimeSinceSpawned().TotalSeconds > lasts)) { tame.UnSummon(); }
        }

        // What its staff adds to a hit, whatever its owner holds by then.
        private void Add(Character target, HitData hit) {
            CompiledWeapon staff = Staff;
            if (staff == null) { return; }
            // The game has put in how much harder it strikes than others of its kind, which says nothing of how far it throws.
            float strength = view.GetZDO().GetFloat(ZDOVars.s_randomSkillFactor, 1f);
            if (strength > 0f) { hit.m_pushForce *= staff.Shared.m_attackForce / (Summons.All[Kind].OwnPush * strength); }
            hit.m_itemLevel = (short)Quality;
            if (staff.Build.Gem == Gem.None) { return; }

            Player owner = Owner;
            HitData.DamageTypes gem = staff.SummonGem;
            for (int level = 1; level < Quality; level++) { gem.Add(staff.SummonGemPerLevel); }
            hit.m_damage.Add(gem);
            float perMissing = staff.Shared.m_attack.m_damageMultiplierPerMissingHP;
            if (perMissing > 0f && owner != null) { hit.m_damage.Modify(1f + (owner.GetMaxHealth() - owner.GetHealth()) * perMissing); }
            hit.m_variant = staff.Shared.m_hitVariant;
            StatusEffect mark = staff.Shared.m_attackStatusEffect;
            bool due = staff.Build.Gem != Gem.AncientOrange || SpellPiece.IsDue(target);
            if (mark != null && due && Random.value <= staff.Shared.m_attackStatusEffectChance) { hit.m_statusEffectHash = mark.NameHash(); }
            SpellPiece.Strike(staff, 1f, owner != null ? owner : hit.GetAttacker(), transform.forward, target, null);
        }

        [HarmonyPatch(typeof(Character), nameof(Character.Damage))]
        private static class Character_Damage {
            private static void Prefix(Character __instance, HitData hit) {
                if (hit.GetAttacker() is Character attacker && attacker != null && attacker.TryGetComponent(out Summoned summoned)) { summoned.Add(__instance, hit); }
            }
        }

        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Damage))]
        private static class WearNTear_Damage {
            private static bool Prefix(WearNTear __instance, HitData hit) {
                Character attacker = hit.GetAttacker();
                return attacker == null || attacker.GetComponent<Summoned>() == null || __instance.m_piece == null || __instance.m_piece.IsPlacedByPlayer() == false;
            }
        }
    }
}
