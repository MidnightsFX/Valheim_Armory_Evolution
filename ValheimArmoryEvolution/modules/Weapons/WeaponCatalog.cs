using System;
using System.Collections.Generic;
using System.Linq;
using ValheimArmoryEvolution.modules.Forging;

namespace ValheimArmoryEvolution.modules.Weapons {

    // A type as its station offers it: one weapon, or two made as one item.
    internal record struct WeaponKind(WeaponType Type, bool Dual);

    // Every weapon type, material and gem there is. A new weapon type is a file in Types and a line here.
    internal static class WeaponCatalog {
        // In the order their stations show them in.
        internal static readonly IReadOnlyList<WeaponDefinition> All = new WeaponDefinition[] {
            Sword.Definition, Axe.Definition, Mace.Definition, Knife.Definition, Fist.Definition, Spear.Definition,
            Atgeir.Definition, Greatsword.Definition, Battleaxe.Definition, Sledge.Definition, Pickaxe.Definition,
            Buckler.Definition, RoundShield.Definition, KiteShield.Definition, TowerShield.Definition,
            Shortbow.Definition, Longbow.Definition, Greatbow.Definition,
            LightCrossbow.Definition, Crossbow.Definition, HeavyCrossbow.Definition,
            ThrowingSpear.Definition, ThrowingAxe.Definition,
            Staff.Definition, Wand.Definition, SummonStaff.Definition, Focus.Definition, Relic.Definition,
        };

        // Kind by kind, each in the order of its tiers, which the forge shows them in. Another mod's come after the rest of their kind.
        internal static readonly List<PartMaterial> Materials = new List<PartMaterial> {
            PartMaterial.Bronze, PartMaterial.Iron, PartMaterial.Silver, PartMaterial.BlackMetal, PartMaterial.Mistlands, PartMaterial.Flametal, PartMaterial.Embersteel, PartMaterial.Gold,
            PartMaterial.Wood, PartMaterial.Corewood, PartMaterial.Finewood, PartMaterial.AncientBark, PartMaterial.WrithanRoots, PartMaterial.TarredWood, PartMaterial.YggdrasilWood, PartMaterial.Ashwood, PartMaterial.Timberwood,
            PartMaterial.Bone, PartMaterial.WitheredBone, PartMaterial.UndeadBjornRibcage, PartMaterial.CharredBone, PartMaterial.Chitin, PartMaterial.Carapace, PartMaterial.SerpentScale,
            PartMaterial.DeerHide, PartMaterial.BearHide, PartMaterial.TrollHide, PartMaterial.RedJute, PartMaterial.Linen, PartMaterial.BlueJute, PartMaterial.MorgenSinew, PartMaterial.MooseSinew,
            PartMaterial.Fire, PartMaterial.Spirit, PartMaterial.Lightning, PartMaterial.Poison, PartMaterial.Frost,
        };
        internal static readonly MaterialKind[] Kinds = (MaterialKind[])Enum.GetValues(typeof(MaterialKind));
        // In the order the forge lists them, by when a player comes to them.
        internal static readonly Gem[] Gems = {
            Gem.None, Gem.Ruby, Gem.Amber, Gem.Silver, Gem.Thunderstone, Gem.DragonTear, Gem.Wisp, Gem.Bloodstone, Gem.Iolite, Gem.Jade,
            Gem.AncientBlack, Gem.AncientGreen, Gem.AncientOrange, Gem.AncientPurple, Gem.Frostfire, Gem.Thunderblood, Gem.Earthspirit,
        };

        internal static void Add(PartMaterial material) {
            int last = Materials.FindLastIndex(one => one.Kind == material.Kind);
            Materials.Insert(last < 0 ? Materials.Count : last + 1, material);
        }

        // The kinds that share each place in a station's window.
        internal static readonly ILookup<Station, WeaponKind[]> Groups = All.GroupBy(weapon => (weapon.Station, weapon.GroupToken))
            .ToLookup(group => group.Key.Station, group => group.SelectMany(KindsOf).ToArray());

        private static IEnumerable<WeaponKind> KindsOf(WeaponDefinition weapon) {
            yield return new WeaponKind(weapon.Type, false);
            if (weapon.ComesDual) { yield return new WeaponKind(weapon.Type, true); }
        }

        // Types can share one.
        internal static IEnumerable<GoldCast> Casts => All.Select(weapon => weapon.Cast).Where(cast => cast != null).Distinct();

        private static readonly WeaponDefinition[] byType = ((WeaponType[])Enum.GetValues(typeof(WeaponType)))
            .Select(type => All.FirstOrDefault(weapon => weapon.Type == type) ?? throw new InvalidOperationException($"{type} is missing from WeaponCatalog.All."))
            .ToArray();

        internal static WeaponDefinition Of(WeaponType type) => byType[(int)type];

        // Null when there is no weapon type of that name.
        internal static WeaponDefinition Find(string name) => All.FirstOrDefault(weapon => weapon.Type.ToString() == name);

        // Types and gems are numbered without gaps.
        internal static bool Has(WeaponType type) => (int)type < byType.Length;
        internal static bool Has(Gem gem) => (int)gem < Gems.Length;

        internal static string NameToken(Gem gem) => $"$vae_gem_{gem}".ToLowerInvariant();
    }
}
