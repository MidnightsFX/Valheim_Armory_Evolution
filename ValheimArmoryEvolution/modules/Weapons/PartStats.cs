using System.Collections.Generic;
using System.ComponentModel;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal class Damages {
        public float Slash, Pierce, Blunt, Chop, Fire, Frost, Lightning, Poison, Spirit;

        internal HitData.DamageTypes ToGame(float factor = 1f) => new HitData.DamageTypes {
            m_slash = Slash * factor, m_pierce = Pierce * factor, m_blunt = Blunt * factor, m_chop = Chop * factor,
            m_fire = Fire * factor, m_frost = Frost * factor, m_lightning = Lightning * factor,
            m_poison = Poison * factor, m_spirit = Spirit * factor,
        };
    }

    internal class PartCost {
        public int Amount;
        public int PerLevel;
    }

    // What a part gets from its material, by the job it does in the weapon.
    internal abstract class PartStats {
        public Dictionary<string, PartCost> Cost;
        // What the material costs as one of a shape's other materials, by the name of its slot, where that is not Cost.
        public Dictionary<string, Dictionary<string, PartCost>> SlotCost;
    }

    internal class LeadStats : PartStats {
        public Damages Damage;
        public Damages DamagePerLevel;
        public float Stamina;
        public float SecondaryStamina;
        public int ToolTier;
    }

    internal class GuardStats : PartStats {
        public float Block;
        public float BlockPerLevel;
        public float Deflection;
        public float DeflectionPerLevel;
        public float Parry;
    }

    internal class GripStats : PartStats {
        public float StaminaFactor;
        public float Durability;
        public float DurabilityPerLevel;
    }

    internal class EndStats : PartStats {
        public float Knockback;
        public float Backstab;
    }

    // A shield's face sets how it blocks and how heavy it is, and its rim how long it lasts. Its boss and emblem only cost.
    internal class FaceStats : PartStats {
        public float Block;
        public float BlockPerLevel;
        public float Deflection;
        public float DeflectionPerLevel;
        public float Parry;
        public float Weight;
    }

    internal class RimStats : PartStats {
        public float Durability;
        public float DurabilityPerLevel;
    }

    internal class FittingStats : PartStats { }

    // A bow's limbs set how it shoots and how its holder moves while drawing it: DrawnWalk and DrawnRun are parts of walking
    // and running speed, and a DrawnRun of 0 cannot run while drawing, as with the game's bows.
    internal class LimbStats : PartStats {
        public Damages Damage;
        public Damages DamagePerLevel;
        public float DrawTime;
        [DefaultValue(0.2f)] public float SkilledDraw = 0.2f;
        public float DrawStamina;
        public float ArrowSpeed;
        [DefaultValue(1f)] public float DrawnWalk = 1f;
        public float DrawnRun;
    }

    // Spread: how far an arrow may stray, in degrees, when fully drawn.
    internal class BowGripStats : PartStats {
        [DefaultValue(1f)] public float StaminaFactor = 1f;
        public float Spread;
    }

    // A crossbow's prod sets how it shoots and how its holder moves while loading it: ReloadWalk and ReloadRun are parts of
    // walking and running speed, and a ReloadRun of 0 cannot run while loading, as with the game's crossbows. SkilledReload is
    // the share of the reload time left at full skill.
    internal class ProdStats : PartStats {
        public Damages Damage;
        public Damages DamagePerLevel;
        public float ReloadTime;
        [DefaultValue(0.5f)] public float SkilledReload = 0.5f;
        public float ReloadStamina;
        public float BoltSpeed;
        public float Spread;
        [DefaultValue(1f)] public float ReloadWalk = 1f;
        public float ReloadRun;
    }
}
