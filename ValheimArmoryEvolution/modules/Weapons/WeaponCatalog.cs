using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // Every weapon type, metal and gem there is. A new weapon type is a file in Types and a line here.
    internal static class WeaponCatalog {
        // In the order the forge shows them in.
        internal static readonly IReadOnlyList<WeaponDefinition> All = new WeaponDefinition[] {
            Sword.Definition, Axe.Definition, Mace.Definition, Knife.Definition, Fist.Definition, Spear.Definition,
            Atgeir.Definition, Greatsword.Definition, Battleaxe.Definition, Sledge.Definition,
            Buckler.Definition, RoundShield.Definition, KiteShield.Definition, TowerShield.Definition,
            Shortbow.Definition, Longbow.Definition, Greatbow.Definition,
            LightCrossbow.Definition, Crossbow.Definition, HeavyCrossbow.Definition,
        };

        // In the order of their tiers, which the forge shows them in.
        internal static readonly Metal[] Metals = {
            Metal.Bronze, Metal.Iron, Metal.Silver, Metal.BlackMetal, Metal.Mistlands, Metal.Flametal, Metal.Embersteel, Metal.Gold,
        };
        internal static readonly Gem[] Gems = (Gem[])Enum.GetValues(typeof(Gem));

        // The types that share each place in the forge's column.
        internal static readonly IReadOnlyList<IReadOnlyList<WeaponDefinition>> Groups = All.GroupBy(weapon => weapon.GroupToken).Select(group => group.ToArray()).ToArray();

        private static readonly WeaponDefinition[] byType = ((WeaponType[])Enum.GetValues(typeof(WeaponType)))
            .Select(type => All.FirstOrDefault(weapon => weapon.Type == type) ?? throw new InvalidOperationException($"{type} is missing from WeaponCatalog.All."))
            .ToArray();

        internal static WeaponDefinition Of(WeaponType type) => byType[(int)type];

        // Null when there is no weapon type of that name.
        internal static WeaponDefinition Find(string name) => All.FirstOrDefault(weapon => weapon.Type.ToString() == name);

        // Types, metals and gems are numbered without gaps.
        internal static bool Has(WeaponType type) => (int)type < byType.Length;
        internal static bool Has(Metal metal) => metal >= Metal.Bronze && (int)metal <= Metals.Length;
        internal static bool Has(Gem gem) => (int)gem < Gems.Length;

        internal static string NameToken(Metal metal) => $"$vae_metal_{metal}".ToLowerInvariant();
        internal static string NameToken(Gem gem) => $"$vae_gem_{gem}".ToLowerInvariant();
    }
}
