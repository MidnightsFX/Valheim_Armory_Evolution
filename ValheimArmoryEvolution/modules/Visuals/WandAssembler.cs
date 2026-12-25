using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // A staff made short.
    internal class WandAssembler : StaffAssembler {
        // Where a spell leaves the hand of the one who casts it.
        internal static Vector3 TipOf(Humanoid who) {
            GameObject held = who.m_visEquipment.m_rightItemInstance;
            WandAssembler wand = held == null ? null : held.GetComponentInChildren<WandAssembler>();
            return (wand != null ? wand.Middle : who.m_visEquipment.m_rightHand).position;
        }
    }
}
