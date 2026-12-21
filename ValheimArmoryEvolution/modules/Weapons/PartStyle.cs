using System.ComponentModel;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What a part's shape does, on top of what its material gives. Everything multiplies except Slash, Pierce and Blunt, which
    // part of those three damages together is of that kind, and those from Range to Spread, which are added up.
    // API.StyleStat has the name of each field.
    internal class PartStyle {
        [DefaultValue(1f)] public float Damage = 1f;
        [DefaultValue(1f)] public float Chop = 1f;
        [DefaultValue(1f)] public float Stamina = 1f;
        [DefaultValue(1f)] public float Block = 1f;
        [DefaultValue(1f)] public float Deflection = 1f;
        [DefaultValue(1f)] public float Parry = 1f;
        [DefaultValue(1f)] public float Knockback = 1f;
        [DefaultValue(1f)] public float Backstab = 1f;
        [DefaultValue(1f)] public float Durability = 1f;
        [DefaultValue(1f)] public float Stagger = 1f;
        [DefaultValue(1f)] public float Sweep = 1f;
        [DefaultValue(1f)] public float SwingMove = 1f;
        [DefaultValue(1f)] public float Adrenaline = 1f;
        [DefaultValue(1f)] public float Throw = 1f;
        [DefaultValue(1f)] public float ThrowSpeed = 1f;
        [DefaultValue(1f)] public float DrawTime = 1f;
        [DefaultValue(1f)] public float ArrowSpeed = 1f;
        [DefaultValue(1f)] public float ReloadTime = 1f;
        [DefaultValue(1f)] public float BoltSpeed = 1f;
        public float Slash;
        public float Pierce;
        public float Blunt;
        public float Range;
        public float MoveSpeed;
        public float BlockStamina;
        public float DodgeStamina;
        public float RunStamina;
        public float ParryStamina;
        // Stamina off a swing for each point of health its wielder has lost.
        public float HurtStamina;
        public float Weight;
        // Degrees an arrow or bolt may stray.
        public float Spread;
        // How many times what its material costs.
        [DefaultValue(1f)] public float Cost = 1f;
    }
}
