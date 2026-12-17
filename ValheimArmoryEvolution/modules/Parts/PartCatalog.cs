using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Parts {

    // The styles of each part. A style's name is also its key in Parts.yaml, the end of its mesh and localization names,
    // and what the console command takes.
    internal static class PartCatalog {
        // A style's position is saved in items: add at the end, never reorder or remove.
        private static readonly string[][] styles = {
            new[] { "Short", "Arming", "Broad", "Long" },
            new[] { "Bar", "Boat", "Lobed", "DownCurved", "UpCurved", "Disc", "Wolf", "Dragon" },
            new[] { "Leather", "Wire", "Wood", "LongGrip" },
            new[] { "ThreeLobe", "FiveLobe", "TeaCosy", "BrazilNut", "Disc", "Ring", "Boat", "Faceted", "Wolf", "Raven" },
            // The first kind's names are kept apart from every other type's: they also name the movesets, the pair weights and the glows.
            // "Axe" and "Mace" do that for the one-handed heads.
            new[] { "HandAxe", "BeardedAxe", "BroadAxe", "DoubleAxe" },
            new[] { "Band", "Langets", "Socket", "Knotwork", "Wolf", "Dragon" },
            new[] { "Straight", "Curved", "Wrapped", "Long" },
            new[] { "Flat", "Knob", "Ring", "Spike", "Wolf", "Raven" },
            new[] { "KnobbedMace", "FlangedMace", "SpikedMace", "WarHammer" },
            new[] { "Band", "Langets", "Socket", "Knotwork", "Wolf", "Dragon" },
            new[] { "Straight", "Wrapped", "Iron", "Long" },
            new[] { "Flat", "Knob", "Ring", "Spike", "Wolf", "Raven" },
            new[] { "Hooked", "Dagger", "Seax", "Kris" },
            new[] { "Band", "Oval", "Cross", "Horned", "Wolf", "Dragon" },
            new[] { "Leather", "Wood", "Antler", "Wire" },
            new[] { "Flat", "Knob", "Ring", "Beak", "Wolf", "Raven" },
            new[] { "Knuckles", "Claws", "PunchBlade", "Gauntlet" },
            new[] { "Band", "Scales", "Studded", "Knotwork", "Wolf", "Dragon" },
            new[] { "Leather", "Linen", "Fur", "Mail" },
            new[] { "Strap", "Plated", "Fur", "Spiked", "Wolf", "Raven" },
            new[] { "Javelin", "Leaf", "Winged", "Hewing" },
            new[] { "Band", "Langets", "Rings", "Feathers", "Wolf", "Dragon" },
            new[] { "Straight", "Wrapped", "Carved", "Long" },
            new[] { "Cap", "Knob", "Ring", "Spike", "Wolf", "Raven" },
            new[] { "Lucerne", "Atgeir", "Glaive", "Halberd" },
            new[] { "Band", "Langets", "Rondel", "Tassel", "Wolf", "Dragon" },
            new[] { "Straight", "Wrapped", "Carved", "Banded" },
            new[] { "Cap", "Spike", "Knob", "Ring", "Wolf", "Raven" },
            new[] { "Zweihander", "Greatsword", "Messer", "Flamberge" },
            new[] { "Cross", "Claymore", "Ring", "Swept", "Wolf", "Dragon" },
            new[] { "Leather", "Wire", "Wood", "Cord" },
            new[] { "Wheel", "Pear", "ScentStopper", "Faceted", "Wolf", "Raven" },
            new[] { "Bearded", "Dane", "Double", "Moon" },
            new[] { "Band", "Langets", "Rivets", "Knotwork", "Wolf", "Dragon" },
            new[] { "Straight", "Wrapped", "Carved", "Banded" },
            new[] { "Cap", "Spike", "Knob", "Ring", "Wolf", "Raven" },
            new[] { "Rune", "Maul", "Beaked", "Spiked" },
            new[] { "Band", "Langets", "Straps", "Studs", "Wolf", "Dragon" },
            new[] { "Straight", "Wrapped", "Banded", "Carved" },
            new[] { "Knob", "Ring", "Spike", "Stone", "Wolf", "Raven" },
            new[] { "Ribbed", "Plate", "Ringed", "Fluted" },
            new[] { "Dome", "Spiked", "Cone", "Flanged", "Wolf", "Dragon" },
            new[] { "Band", "Rolled", "Studded", "Notched" },
            new[] { "Rivets", "Cross", "Ring", "Knot", "Wolf", "Raven" },
            new[] { "Planked", "Banded", "Plated", "Spoked" },
            new[] { "Dome", "Spiked", "Cone", "Flanged", "Wolf", "Dragon" },
            new[] { "Band", "Rawhide", "Studded", "Double" },
            new[] { "Rivets", "Cross", "Ring", "Knot", "Wolf", "Raven" },
            new[] { "Leather", "Banded", "Plated", "Scaled" },
            new[] { "Dome", "Spiked", "Cone", "Flanged", "Wolf", "Dragon" },
            new[] { "Band", "Rawhide", "Studded", "Double" },
            new[] { "Rivets", "Cross", "Ring", "Knot", "Wolf", "Raven" },
            new[] { "Planked", "Bound", "Plated", "Studded" },
            new[] { "Dome", "Spiked", "Cone", "Flanged", "Wolf", "Dragon" },
            new[] { "Band", "Rawhide", "Studded", "Double" },
            new[] { "Rivets", "Cross", "Ring", "Knot", "Wolf", "Raven" },
            new[] { "Horn", "Recurve", "Reflex", "Hunter" },
            new[] { "Wrapped", "Carved", "Plated", "Antler" },
            new[] { "Horn", "Capped", "Hooked", "Spur", "Wolf", "Dragon" },
            new[] { "Sinew", "Leather", "Bands", "Runes", "Feathers", "Fur" },
            new[] { "Flatbow", "Selfbow", "Backed", "Warbow" },
            new[] { "Wrapped", "Carved", "Plated", "Antler" },
            new[] { "Horn", "Capped", "Hooked", "Spur", "Wolf", "Dragon" },
            new[] { "Sinew", "Leather", "Bands", "Runes", "Feathers", "Fur" },
            new[] { "Laminated", "Heavy", "Boned", "Bladed" },
            new[] { "Wrapped", "Carved", "Plated", "Antler" },
            new[] { "Horn", "Capped", "Hooked", "Spur", "Wolf", "Dragon" },
            new[] { "Sinew", "Leather", "Bands", "Runes", "Feathers", "Fur" },
            new[] { "LightHorn", "LightWooden", "LightRecurve", "LightSteel" },
            new[] { "Straight", "Thick", "Carved", "Forged" },
            new[] { "Loop", "Hooked", "Spurred", "Ringed", "Broad", "Capped" },
            new[] { "ThumbLever", "BeltHook", "GoatsFoot", "PushLever", "CordPulley", "SlidingRack" },
            new[] { "Composite", "Wooden", "Recurved", "Steel" },
            new[] { "Straight", "Tiller", "Carved", "Plated" },
            new[] { "Loop", "Hooked", "Spurred", "Ringed", "Broad", "Capped" },
            new[] { "GoatsFoot", "BeltClaw", "Lever", "Pulley", "Windlass", "Cranequin" },
            new[] { "HeavyLaminated", "HeavySteel", "HeavyBoxed", "HeavyWinged" },
            new[] { "Tiller", "Braced", "Plated", "Bone" },
            new[] { "Loop", "Hooked", "Spurred", "Ringed", "Broad", "Capped" },
            new[] { "Windlass", "DoubleWindlass", "Cranequin", "Ratchet", "Screw", "GearedWinch" },
        };

        // The plain one of each weapon type's first kind: the arming blade, the bearded and the flanged head, the dagger,
        // the claws, the leaf, the atgeir, the greatsword, the Dane axe and the maul, the buckler's plate face, the round and
        // kite shields' banded ones and the tower's bound one, the recurve, self and heavy limbs, the
        // light and standard crossbows' wooden prods and the heavy's steel one.
        internal const int PlainLead = 1;

        internal static readonly WeaponType[] Types = (WeaponType[])Enum.GetValues(typeof(WeaponType));
        internal static readonly WeaponType[] Shields = { WeaponType.Buckler, WeaponType.RoundShield, WeaponType.KiteShield, WeaponType.TowerShield };
        internal static readonly WeaponType[] Bows = { WeaponType.Shortbow, WeaponType.Longbow, WeaponType.Greatbow };
        internal static readonly WeaponType[] Crossbows = { WeaponType.LightCrossbow, WeaponType.Crossbow, WeaponType.HeavyCrossbow };
        internal static readonly WeaponType[] Weapons = Types.Except(Shields).Except(Bows).Except(Crossbows).ToArray();

        internal static bool IsShield(WeaponType type) => type is >= WeaponType.Buckler and <= WeaponType.TowerShield;
        internal static bool IsBow(WeaponType type) => type is >= WeaponType.Shortbow and <= WeaponType.Greatbow;
        internal static bool IsCrossbow(WeaponType type) => type is >= WeaponType.LightCrossbow and <= WeaponType.HeavyCrossbow;
        // The types that share one place in the forge's column, each with a tab of its own; null for the others.
        internal static WeaponType[] Family(WeaponType type) => IsShield(type) ? Shields : IsBow(type) ? Bows : IsCrossbow(type) ? Crossbows : null;
        internal static readonly PartKind[] Kinds = (PartKind[])Enum.GetValues(typeof(PartKind));

        // In the order of their tiers, which the forge shows them in.
        internal static readonly Metal[] Metals = {
            Metal.Bronze, Metal.Iron, Metal.Silver, Metal.BlackMetal, Metal.Mistlands, Metal.Flametal, Metal.Embersteel, Metal.Gold,
        };
        internal static readonly Gem[] Gems = (Gem[])Enum.GetValues(typeof(Gem));

        internal static IReadOnlyList<string> Styles(PartKind kind) => styles[(int)kind];

        // Such as "Axes".
        internal static string NameToken(WeaponType type) => $"$vae_type_{type}".ToLowerInvariant();
        internal static string NameToken(PartKind kind) => $"$vae_{kind}".ToLowerInvariant();
        internal static string NameToken(PartKind kind, int style) => $"$vae_{kind}_{styles[(int)kind][style]}".ToLowerInvariant();
        internal static string NameToken(Metal metal) => $"$vae_metal_{metal}".ToLowerInvariant();
        internal static string NameToken(Gem gem) => $"$vae_gem_{gem}".ToLowerInvariant();
    }
}
