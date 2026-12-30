using BepInEx.Configuration;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    // The game's own weapons of one type, which lend ours what they do not work out themselves.
    internal sealed class GameWeapons {
        // What the prefabs are cloned from.
        internal string Base;
        // One a tier: sounds, hit effects and trail. For a shield, its bash, block sounds and adrenaline.
        internal Dictionary<PartMaterial, string> Tiers;
        // That of a material none is made of, as another mod may bring, is the one of what it is like, or of the metal beside that.
        // Valheim Armory's are only there along with it.
        internal string Tier(PartMaterial material) {
            string prefab = Tiers.TryGetValue(material, out string own) || Tiers.TryGetValue(material.Like, out own) ? own : Tiers[material.Like.Beside(MaterialKind.Metal)];
            return PrefabManager.Instance.GetPrefab(prefab) == null ? Base : prefab;
        }
        // Those with an Ashlands gem: what that gem does and how it looks. And the same weapon without one.
        internal Dictionary<Gem, string> WithGems;
        internal string WithoutGem;
        // The gold weapon whose thunderblood one sparks as ours do, where the tier's has none.
        internal string Bloodlit;
        // Where ours fight as Valheim Armory's sledges do: in the stance and with the attack of this weapon, and with the tier's
        // own attack as the secondary.
        internal string Combo;
    }

    // The leading part of a Nord gold weapon, cast at the black forge and hardened in a frost foundry.
    internal sealed class GoldCast {
        // Its prefab, and the cast of the game's that it looks like. The prefab is named in Materials.yaml.
        internal string Item, Looks;
        // For its cost setting: what it is called there, how many are cast, what weapon they are for, and the cost.
        internal string Name, Number = "a", Weapon, Mould;
        internal int Gold = 13, Made = 1;

        internal ConfigEntry<string> Cost { get; private set; }

        internal void Bind() {
            Cost = ValConfig.BindServerConfig("Weapon Forge", $"Cast Nord Gold {Name} Cost", $"Gold:{Gold}, {Mould}:1",
                $"What casting {Number} Nord gold {Name.ToLowerInvariant()} at the black forge takes, as Item:amount, separated by commas. The cast is hardened in a frost foundry before it goes into {Weapon}.");
        }
    }

    // A weapon type: the components it takes and all that sets it apart from other types. Each has a file in Types, and
    // the families derived from this class hold what only some types need.
    internal abstract class WeaponDefinition {
        internal readonly WeaponType Type;
        internal readonly IReadOnlyList<WeaponComponent> Components;
        internal GameWeapons Game;
        // Null for a type whose gold parts are forged from bars.
        internal GoldCast Cast;
        // The texture layouts of its parts: their metal, one texture for each, and what it is held by.
        internal string MetalSheet, GripSheet;
        // Of the types that share a place in the station's column, the one that place shows and opens with.
        internal bool LeadsGroup;
        // How it turns in the hand that holds it; null where the game's own way will do.
        internal Hold Hold;
        // How far it hangs from the game's own place on the back, in the units of the bone it hangs from.
        internal Vector3 BackOffset;
        // Whether two can be made as one item.
        internal bool ComesDual;
        // By the shape of the leading part.
        internal Func<int, IconView> Icon = _ => IconView.Whole;
        // Of two made as one item.
        internal IconView DualIcon = IconView.Crossed;
        // How it stands in the station's preview, and how far it reaches to every side there where its meshes would say too much.
        internal Quaternion Upright = Quaternion.Euler(-90f, 0f, 0f);
        internal float? Girth;

        protected WeaponDefinition(WeaponType type, params WeaponComponent[] components) {
            Type = type;
            Components = components;
            for (int part = 0; part < components.Length; part++) { components[part].JoinTo(type, part); }
            MetalSheet = type + "Metal";
        }

        // Such as "Axes".
        internal string NameToken => $"$vae_type_{Type}".ToLowerInvariant();
        internal string DescriptionToken(bool dual) => $"$vae_{Type}{(dual ? "_dual" : "")}_description".ToLowerInvariant();
        // Where it is made, changed, upgraded and repaired.
        internal virtual Station Station => Station.WeaponForge;
        // Types with the same one share a place in their station's column, with a tab for each.
        internal virtual string GroupToken => NameToken;

        internal virtual bool TakesGem => true;
        internal virtual bool TakesPaint => false;
        // The part the gem sits on.
        internal virtual int GemPart => 1;
        internal virtual int GemPartOf(WeaponBuild build) => GemPart;

        // What runes and stones shine like that are of none of its materials, by the end of the name of an essence's sheet, and
        // all of those there are.
        internal virtual string RunesOf(WeaponBuild build) => null;
        internal virtual IEnumerable<string> LightSheets => new string[0];

        // The sheet of what a part shows that is of none of its materials; null where it has none.
        internal virtual string BodyOf(WeaponBuild build, int part) => Components[part].BodyOf(build[part].Style);
        // All those there are of one.
        internal virtual IEnumerable<string> BodySheets(string body) => new[] { body };

        // The game's weapon its stats start as a copy of.
        internal virtual string VanillaOf(WeaponBuild build) => Game.Tier(build.Lead.Material);
        // What the shapes still do in the weapon that the forge window measures them against.
        internal virtual PartStyle PlainStyle(WeaponBuild build) => new PartStyle();
        // What the forge window says a part's shape does.
        internal virtual string EffectOf(WeaponBuild build, int part) => WeaponStats.Describe(WeaponSettings.Style(build, part));

        internal abstract void Compile(WeaponDraft draft);
        internal abstract WeaponAssembler AddAssembler(GameObject attach);
        internal abstract IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality);
    }
}
