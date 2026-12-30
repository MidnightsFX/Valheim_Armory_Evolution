using System.Collections.Generic;
using System.ComponentModel;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What a part's shape does, on top of what its material gives. Everything multiplies except Slash, Pierce and Blunt, which
    // part of those three damages together is of that kind, and those from Range to Infusion, which are added up.
    // API.StyleStat has the name of each number but ForgeLevel; another mod's shape takes KeepsLoaded from the one it is outlined like.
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
        // Of the leap or spin of a spear that is not thrown: its damage, how far it carries, and how much it staggers.
        [DefaultValue(1f)] public float Lunge = 1f;
        [DefaultValue(1f)] public float LungeDistance = 1f;
        [DefaultValue(1f)] public float LungeStagger = 1f;
        [DefaultValue(1f)] public float DrawTime = 1f;
        [DefaultValue(1f)] public float ArrowSpeed = 1f;
        [DefaultValue(1f)] public float ReloadTime = 1f;
        [DefaultValue(1f)] public float BoltSpeed = 1f;
        // To rock, and the width of the hole a swing digs in the ground.
        [DefaultValue(1f)] public float Mining = 1f;
        [DefaultValue(1f)] public float Dig = 1f;
        // Of its gem's damage and chances that each hit of a spell has.
        [DefaultValue(1f)] public float GemShare = 1f;
        // Of what a staff summons.
        [DefaultValue(1f)] public float Health = 1f;
        // Of a relic: how long until it can be used again, the health it takes, and how fast its use teaches Blood Magic.
        [DefaultValue(1f)] public float Cooldown = 1f;
        [DefaultValue(1f)] public float HealthUse = 1f;
        [DefaultValue(1f)] public float BloodMagic = 1f;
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
        public float EitrRegen;
        // The part of its holder's health that a cast, or a use of a relic, takes, and what a raised ward takes a second.
        public float HealthCost;
        public float HealthDrain;
        // Seconds until a relic or a focus can be used again.
        public float Rest;
        // The eitr a use of a focus takes, and what it adds to the part of each hit that is added in its element.
        public float EitrCost;
        public float Infusion;
        // Whether a crossbow stays loaded when it is put away.
        public bool KeepsLoaded;
        // How many times what its material costs.
        [DefaultValue(1f)] public float Cost = 1f;
        // What the shape itself takes besides, and the level its station needs for it.
        public Dictionary<string, PartCost> Items;
        public int ForgeLevel;
    }
}
