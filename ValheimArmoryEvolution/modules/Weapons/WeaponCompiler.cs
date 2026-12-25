using System.Collections.Generic;
using ValheimArmoryEvolution.modules.Combat;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal class CompiledWeapon {
        internal WeaponBuild Build;
        internal PartStyle Style;
        internal ItemDrop.ItemData.SharedData Shared;
        internal Attack Secondary;
        internal Recipe Recipe;
        internal bool HasIcon;
        internal float DrawnWalk = 1f, DrawnRun, SkilledDraw = 0.2f;
        // What a spell leaves where it hits, by chance, which for other weapons is the attack's.
        internal UnityEngine.GameObject Spark;
        internal float SparkChance;
        // Of a staff that summons: its head, how strong one creature is, and what its gem adds to each hit of one.
        internal SummonIdol Head;
        internal float SummonHealth, SummonDamage;
        internal HitData.DamageTypes SummonGem, SummonGemPerLevel;
        // Null for all but a relic.
        internal RelicPower Relic;
        // Null for all but a focus.
        internal FocusPower Focus;
        internal float ReloadWalk = 1f, ReloadRun, SkilledReload = 0.5f;
    }

    // Turns a build into the item data the game reads. Every weapon of the same build shares one result, and a settings
    // change rewrites the results in place, so weapons already in the world follow it.
    internal static class WeaponCompiler {
        private static readonly Dictionary<WeaponBuild, CompiledWeapon> compiled = new Dictionary<WeaponBuild, CompiledWeapon>(), plain = new Dictionary<WeaponBuild, CompiledWeapon>();

        internal static void Register() {
            WeaponSettings.Changed += () => {
                foreach (CompiledWeapon weapon in compiled.Values) { Fill(weapon); }
                foreach (CompiledWeapon weapon in plain.Values) { weapon.Build.Definition.Compile(new WeaponDraft(weapon, plain: true)); }
            };
        }

        internal static CompiledWeapon Get(WeaponBuild build) {
            if (compiled.TryGetValue(build, out CompiledWeapon weapon)) { return weapon; }
            weapon = new CompiledWeapon { Build = build };
            Fill(weapon);
            // Not before it is whole, or an error would leave the rest of the game with half a weapon.
            compiled[build] = weapon;
            return weapon;
        }

        internal static bool IsForged(ItemDrop.ItemData item, Attack secondary) => WeaponItems.TryGetBuild(item, out WeaponBuild build) && Get(build).Secondary == secondary;

        // The build without its gem and with shapes that change nothing, which the forge window measures what the shapes and
        // the gem do against. Never an item: it has no recipe or icon.
        internal static CompiledWeapon Plain(WeaponBuild build) {
            build = build.With(Gem.None).Painted(0);
            if (plain.TryGetValue(build, out CompiledWeapon weapon)) { return weapon; }
            weapon = new CompiledWeapon { Build = build };
            build.Definition.Compile(new WeaponDraft(weapon, plain: true));
            plain[build] = weapon;
            return weapon;
        }

        // The plain weapons are compiled before the bars and casts that only this mod has exist, so their recipes lack those.
        internal static void RefillRecipes() {
            foreach (CompiledWeapon weapon in compiled.Values) { WeaponRecipes.Fill(weapon); }
        }

        private static void Fill(CompiledWeapon weapon) {
            weapon.Build.Definition.Compile(new WeaponDraft(weapon));
            WeaponRecipes.Fill(weapon);
        }
    }
}
