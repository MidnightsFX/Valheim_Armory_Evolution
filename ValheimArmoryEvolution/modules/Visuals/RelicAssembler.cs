using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Held upright by its grip, which with its setting is drawn where the hand is. Its own collider is on the item, as a
    // shield's is.
    internal class RelicAssembler : WeaponAssembler {
        // Where its blood comes from and goes to.
        [SerializeField] internal Transform Heart;

        // The blood in the relic someone holds, or the middle of a focus, or the hand that would hold either.
        internal static Vector3 HeartOf(Humanoid who) {
            GameObject held = who.m_visEquipment.m_leftItemInstance;
            RelicAssembler relic = held == null ? null : held.GetComponentInChildren<RelicAssembler>();
            return (relic != null ? relic.Heart : who.m_visEquipment.m_leftHand).position;
        }

        protected override void Build(WeaponDefinition weapon) {
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
            AddParts(weapon, transform);
            Heart = new GameObject("heart").transform;
            Heart.SetParent(parts[0].transform, false);
        }

        protected void Place(PartModel[] models, string seat) {
            parts[0].transform.localPosition = models[1].Mark(seat);
            Heart.localPosition = models[0].Mark("heart");
        }

        protected override void Join(WeaponBuild build, PartModel[] models, bool carried, bool bare, bool leftHand) {
            Place(models, "relic");
            RelicHead head = ((RelicWeapon)build.Definition).HeadOf(build.Lead.Style);
            if (TryGetComponent(out BloodShield shown)) { Destroy(shown); }
            if (carried && leftHand && Relics.All[head].Ward) { gameObject.AddComponent<BloodShield>().Tower = head == RelicHead.Bloodwall; }
        }
    }
}
