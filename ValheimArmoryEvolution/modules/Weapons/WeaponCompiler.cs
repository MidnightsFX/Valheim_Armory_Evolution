using System.Collections.Generic;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal class CompiledWeapon {
        internal WeaponBuild Build;
        internal PartStyle Style;
        internal ItemDrop.ItemData.SharedData Shared;
        internal Attack Secondary;
        internal Recipe Recipe;
        internal bool HasIcon;
        internal float DrawnWalk = 1f, DrawnRun, SkilledDraw = 0.2f;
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
            compiled.Add(build, weapon);
            Fill(weapon);
            return weapon;
        }

        internal static bool IsForged(ItemDrop.ItemData item, Attack secondary) => WeaponItems.TryGetBuild(item, out WeaponBuild build) && Get(build).Secondary == secondary;

        // The build without its gem and with shapes that change nothing, which the forge window measures what the shapes and
        // the gem do against. Never an item: it has no recipe or icon.
        internal static CompiledWeapon Plain(WeaponBuild build) {
            build = build.With(Gem.None).Painted(0);
            if (plain.TryGetValue(build, out CompiledWeapon weapon)) { return weapon; }
            weapon = new CompiledWeapon { Build = build };
            plain.Add(build, weapon);
            build.Definition.Compile(new WeaponDraft(weapon, plain: true));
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
