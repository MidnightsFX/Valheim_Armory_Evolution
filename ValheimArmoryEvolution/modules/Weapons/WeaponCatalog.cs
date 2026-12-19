using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // Every weapon type, material and gem there is. A new weapon type is a file in Types and a line here.
    internal static class WeaponCatalog {
        // In the order the forge shows them in.
        internal static readonly IReadOnlyList<WeaponDefinition> All = new WeaponDefinition[] {
            Sword.Definition, Axe.Definition, Mace.Definition, Knife.Definition, Fist.Definition, Spear.Definition,
            Atgeir.Definition, Greatsword.Definition, Battleaxe.Definition, Sledge.Definition,
            Buckler.Definition, RoundShield.Definition, KiteShield.Definition, TowerShield.Definition,
            Shortbow.Definition, Longbow.Definition, Greatbow.Definition,
            LightCrossbow.Definition, Crossbow.Definition, HeavyCrossbow.Definition,
        };

        // Kind by kind, each in the order of its tiers, which the forge shows them in.
        internal static readonly PartMaterial[] Materials = {
            PartMaterial.Bronze, PartMaterial.Iron, PartMaterial.Silver, PartMaterial.BlackMetal, PartMaterial.Mistlands, PartMaterial.Flametal, PartMaterial.Embersteel, PartMaterial.Gold,
            PartMaterial.Wood, PartMaterial.Corewood, PartMaterial.Finewood, PartMaterial.AncientBark, PartMaterial.TarredWood, PartMaterial.YggdrasilWood, PartMaterial.Ashwood, PartMaterial.Timberwood,
            PartMaterial.Bone, PartMaterial.WitheredBone, PartMaterial.UndeadBjornRibcage, PartMaterial.CharredBone, PartMaterial.Chitin, PartMaterial.Carapace, PartMaterial.SerpentScale,
            PartMaterial.DeerHide, PartMaterial.BearHide, PartMaterial.TrollHide, PartMaterial.RedJute, PartMaterial.Linen, PartMaterial.BlueJute, PartMaterial.MorgenSinew, PartMaterial.MooseSinew,
        };
        internal static readonly MaterialKind[] Kinds = (MaterialKind[])Enum.GetValues(typeof(MaterialKind));
        // The metal found beside a material that is none: what the parts of a plain weapon that cannot be of it are made of.
        private static readonly Dictionary<PartMaterial, PartMaterial> metalBeside = new Dictionary<PartMaterial, PartMaterial> {
            { PartMaterial.Wood, PartMaterial.Bronze }, { PartMaterial.Corewood, PartMaterial.Bronze }, { PartMaterial.Finewood, PartMaterial.Bronze }, { PartMaterial.Bone, PartMaterial.Bronze },
            { PartMaterial.AncientBark, PartMaterial.Iron }, { PartMaterial.TarredWood, PartMaterial.BlackMetal }, { PartMaterial.YggdrasilWood, PartMaterial.Mistlands },
            { PartMaterial.Ashwood, PartMaterial.Flametal }, { PartMaterial.Timberwood, PartMaterial.Gold }, { PartMaterial.SerpentScale, PartMaterial.Iron },
            { PartMaterial.DeerHide, PartMaterial.Bronze }, { PartMaterial.BearHide, PartMaterial.Bronze }, { PartMaterial.TrollHide, PartMaterial.Iron }, { PartMaterial.RedJute, PartMaterial.Silver },
            { PartMaterial.Linen, PartMaterial.BlackMetal }, { PartMaterial.BlueJute, PartMaterial.Mistlands }, { PartMaterial.MorgenSinew, PartMaterial.Flametal }, { PartMaterial.MooseSinew, PartMaterial.Gold },
            { PartMaterial.WitheredBone, PartMaterial.Iron }, { PartMaterial.UndeadBjornRibcage, PartMaterial.BlackMetal }, { PartMaterial.CharredBone, PartMaterial.Flametal },
            { PartMaterial.Chitin, PartMaterial.Iron }, { PartMaterial.Carapace, PartMaterial.Mistlands },
        };
        // And what a metal weapon's grip is wound with where it cannot be of the metal.
        private static readonly Dictionary<PartMaterial, PartMaterial> leatherBeside = new Dictionary<PartMaterial, PartMaterial> {
            { PartMaterial.Bronze, PartMaterial.BearHide }, { PartMaterial.Iron, PartMaterial.TrollHide }, { PartMaterial.Silver, PartMaterial.RedJute }, { PartMaterial.BlackMetal, PartMaterial.Linen },
            { PartMaterial.Mistlands, PartMaterial.BlueJute }, { PartMaterial.Flametal, PartMaterial.MorgenSinew }, { PartMaterial.Embersteel, PartMaterial.MorgenSinew }, { PartMaterial.Gold, PartMaterial.MooseSinew },
        };
        // And the wood of its haft.
        private static readonly Dictionary<PartMaterial, PartMaterial> woodBeside = new Dictionary<PartMaterial, PartMaterial> {
            { PartMaterial.Bronze, PartMaterial.Corewood }, { PartMaterial.Iron, PartMaterial.AncientBark }, { PartMaterial.Silver, PartMaterial.Finewood }, { PartMaterial.BlackMetal, PartMaterial.TarredWood },
            { PartMaterial.Mistlands, PartMaterial.YggdrasilWood }, { PartMaterial.Flametal, PartMaterial.Ashwood }, { PartMaterial.Embersteel, PartMaterial.Ashwood }, { PartMaterial.Gold, PartMaterial.Timberwood },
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

        // Types, materials and gems are numbered without gaps.
        internal static bool Has(WeaponType type) => (int)type < byType.Length;
        internal static bool Has(PartMaterial material) => material >= PartMaterial.Bronze && (int)material <= Materials.Length;
        internal static bool Has(Gem gem) => (int)gem < Gems.Length;

        internal static MaterialKind KindOf(PartMaterial material) {
            switch (material) {
                case PartMaterial.Bone: return MaterialKind.Bone;
                case PartMaterial.WitheredBone: case PartMaterial.UndeadBjornRibcage: case PartMaterial.CharredBone: return MaterialKind.RareBone;
                case PartMaterial.Chitin: case PartMaterial.Carapace: return MaterialKind.Shell;
                case PartMaterial.SerpentScale: return MaterialKind.Scale;
                default: return material >= PartMaterial.DeerHide ? MaterialKind.Leather : material >= PartMaterial.Wood ? MaterialKind.Wood : MaterialKind.Metal;
            }
        }

        // The material itself where it is of one of the kinds, else the metal, leather or wood beside it, else the first of a kind.
        internal static PartMaterial Beside(PartMaterial material, MaterialKind kinds) {
            if ((kinds & KindOf(material)) != 0) { return material; }
            PartMaterial metal = metalBeside.TryGetValue(material, out PartMaterial found) ? found : material;
            return (kinds & MaterialKind.Metal) != 0 ? metal : (kinds & MaterialKind.Leather) != 0 ? leatherBeside[metal] : (kinds & MaterialKind.Wood) != 0 ? woodBeside[metal] : Materials.First(one => (kinds & KindOf(one)) != 0);
        }

        internal static string NameToken(PartMaterial material) => $"$vae_material_{material}".ToLowerInvariant();
        internal static string NameToken(Gem gem) => $"$vae_gem_{gem}".ToLowerInvariant();
    }
}
