using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Forging;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Weapons {

    internal enum CrossbowStirrup { Loop, Hooked, Spurred, Ringed, Broad, Capped, Clawed, Horned, Anchor, Jawed }

    // Its prod sets its tier and how it shoots, its stock holds the gem and sets how long it lasts, its stirrup how hard the
    // bolt strikes, and its spanner only how it loads.
    internal sealed class CrossbowWeapon : ShooterWeapon {
        // The game's crossbows start in the Mistlands; Valheim Armory's fill the tiers before.
        private static readonly GameWeapons crossbows = new GameWeapons {
            Base = "CrossbowArbalest",
            Tiers = new Dictionary<PartMaterial, string> {
                { PartMaterial.Bronze, "VACrossbowBronze" }, { PartMaterial.Iron, "VACrossbowIron" }, { PartMaterial.Silver, "VACrossbowSilver" },
                { PartMaterial.BlackMetal, "VACrossbowBlackmetal" }, { PartMaterial.Mistlands, "CrossbowArbalest" },
                { PartMaterial.Flametal, "CrossbowRipper" }, { PartMaterial.Embersteel, "CrossbowRipper" }, { PartMaterial.Gold, "CrossbowGold" },
            },
            WithGems = new Dictionary<Gem, string> {
                { Gem.Bloodstone, "CrossbowRipperBlood" }, { Gem.Iolite, "CrossbowRipperLightning" }, { Gem.Jade, "CrossbowRipperNature" },
            },
            WithoutGem = "CrossbowRipper",
        };

        internal readonly WeaponComponent<ProdStats> Prod;
        internal readonly WeaponComponent<RimStats> Stock;
        internal readonly WeaponComponent<EndStats> Stirrup;

        internal CrossbowWeapon(WeaponType type, WeaponComponent<ProdStats> prod, WeaponComponent<RimStats> stock, WeaponComponent<FittingStats> spanner)
            : this(type, prod, stock, new WeaponComponent<CrossbowStirrup, EndStats>("Stirrup"), spanner) { }

        private CrossbowWeapon(WeaponType type, WeaponComponent<ProdStats> prod, WeaponComponent<RimStats> stock, WeaponComponent<EndStats> stirrup, WeaponComponent<FittingStats> spanner)
            : base(type, prod, stock, stirrup, spanner) {
            (Prod, Stock, Stirrup) = (prod, stock, stirrup);
            GripSheet = "CrossbowGrip";
            Game = crossbows;
            Icon = _ => IconView.Crossbow;
            // On its butt, seen from above and turned about its stock to show the side and the prod's spread.
            Upright = Quaternion.AngleAxis(30f, Vector3.up) * Quaternion.Euler(-90f, 0f, 0f);
        }

        internal override string GroupToken => "$vae_type_crossbows";
        internal override void Compile(WeaponDraft draft) => ShooterCompiler.Fill(draft, this);
        internal override IEnumerable<StatLine> Stats(CompiledWeapon weapon, int quality) => WeaponStats.Crossbow(weapon, quality);
    }
}
