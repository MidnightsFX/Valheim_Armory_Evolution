using System.ComponentModel;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal class GemStats {
        public string Item;
        public Damages Damage;
        public Damages DamagePerLevel;
        [DefaultValue(1f)] public float Stamina = 1f;
        public float DamagePerMissingHealth;
        public float SparkChance;
        public float NatureChance;
        public GlowStats Glow;
        public DarkMistStats DarkMist;
        public SiphonStats Siphon;
        public SunderStats Sunder;
        public GravityMarkStats GravityMark;
    }

    internal class GlowStats {
        public float MistRange;
        public float LightRange;
    }

    internal class DarkMistStats {
        public float Duration;
        public float Weakens;
        public float OnBosses;
    }

    internal class SiphonStats {
        public float Duration;
        public float Interval;
        public float Health;
        public float Stamina;
        public int MostEnemies;
        public float KillStamina;
    }

    internal class SunderStats {
        public float Duration;
        public float PerStack;
        public int MostStacks;
    }

    internal class GravityMarkStats {
        public float Duration;
        public float Interval;
        public float PullRange;
        public float PullStrength;
        public int MostPulled;
        public bool PullsBosses;
        public float BlastRange;
        public float BlastDamage;
        public float BlastDamagePerLevel;
        public bool AffectsTamed;
    }
}
