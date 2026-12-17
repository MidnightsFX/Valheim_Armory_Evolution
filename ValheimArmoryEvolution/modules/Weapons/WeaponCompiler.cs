using System.Collections.Generic;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal class CompiledWeapon {
        internal WeaponBuild Build;
        internal ItemDrop.ItemData.SharedData Shared;
        internal Recipe Recipe;
        internal bool HasIcon;
        internal float DrawnWalk = 1f, DrawnRun, SkilledDraw = 0.2f;
        internal float ReloadWalk = 1f, ReloadRun, SkilledReload = 0.5f;
    }

    // Turns a build into the item data the game reads. Every weapon of the same build shares one result, and a settings
    // change rewrites the results in place, so weapons already in the world follow it.
    internal static class WeaponCompiler {
        private static readonly Dictionary<ulong, CompiledWeapon> compiled = new Dictionary<ulong, CompiledWeapon>();

        internal static void Register() {
            WeaponSettings.Changed += () => {
                foreach (CompiledWeapon weapon in compiled.Values) { Fill(weapon); }
            };
        }

        internal static CompiledWeapon Get(WeaponBuild build) {
            if (compiled.TryGetValue(build.Code, out CompiledWeapon weapon)) { return weapon; }
            weapon = new CompiledWeapon { Build = build };
            compiled.Add(build.Code, weapon);
            Fill(weapon);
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
