using System.Collections.Generic;
using System.ComponentModel;

namespace ValheimArmoryEvolution.modules.Weapons {

    // Numbers that stand together under one name.
    internal abstract class NumberSet { }

    internal class Damages : NumberSet {
        public float Slash, Pierce, Blunt, Chop, Pickaxe, Fire, Frost, Lightning, Poison, Spirit;

        internal HitData.DamageTypes ToGame(float factor = 1f) => new HitData.DamageTypes {
            m_slash = Slash * factor, m_pierce = Pierce * factor, m_blunt = Blunt * factor, m_chop = Chop * factor, m_pickaxe = Pickaxe * factor,
            m_fire = Fire * factor, m_frost = Frost * factor, m_lightning = Lightning * factor,
            m_poison = Poison * factor, m_spirit = Spirit * factor,
        };

        // These as shares of a hit, whose chop and mining hurt nothing alive.
        internal HitData.DamageTypes Of(HitData.DamageTypes hit) => ToGame(hit.GetTotalDamage() - hit.m_chop - hit.m_pickaxe);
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

    // A staff's core sets what its spell does and takes. Damage is all of it together, half of which is the element's. Without
    // Stamina it always takes eitr.
    internal class CoreStats : PartStats {
        public float Damage;
        public float DamagePerLevel;
        public float Stamina;
        public float Eitr;
    }

    // A summoning staff's idol: the health and the damage a hit of a creature whose shape changes neither. Without Stamina a cast
    // always takes eitr.
    internal class IdolStats : PartStats {
        public float Health;
        public float Damage;
        public float Stamina;
        public float Eitr;
    }

    // One number for each head of a relic, a Moth's being its reach alone.
    internal class Powers : NumberSet {
        public float Briar, Bloodwall, Brood, Flask, Howl, Grasp, Seed, Basin, Mantis, Pyre, Viper, Fetter, Twins;

        internal float Of(RelicHead head) => head switch {
            RelicHead.Briar => Briar, RelicHead.Bloodwall => Bloodwall, RelicHead.Brood => Brood, RelicHead.Flask => Flask, RelicHead.Howl => Howl,
            RelicHead.Grasp => Grasp, RelicHead.Seed => Seed, RelicHead.Basin => Basin, RelicHead.Mantis => Mantis, RelicHead.Pyre => Pyre,
            RelicHead.Viper => Viper, RelicHead.Fetter => Fetter, RelicHead.Twins => Twins,
            _ => 0f,
        };
    }

    // EyeReach: how far away a Mantis or a Moth takes its holder.
    internal class RelicStats : PartStats {
        public Powers Power;
        public Powers PowerPerLevel;
        public float EyeReach;
    }

    // Haste: the part of the wait between two uses, or of what a raised ward takes, that is left out.
    internal class SettingStats : PartStats {
        public float Haste;
    }

    // A focus's head. Infusion: the part of every hit beside it that is added in its element. Power: what its shares of damage
    // are of.
    internal class FocusStats : PartStats {
        public float Infusion;
        public float InfusionPerLevel;
        public float Power;
        public float PowerPerLevel;
    }

    internal class HolderStats : PartStats {
        public float EitrRegen;
        public float Knockback;
    }

    internal class StaffStats : PartStats {
        public float Durability;
        public float DurabilityPerLevel;
        public float Block;
        public float Deflection;
        public float DeflectionPerLevel;
        public float Parry;
    }
}
