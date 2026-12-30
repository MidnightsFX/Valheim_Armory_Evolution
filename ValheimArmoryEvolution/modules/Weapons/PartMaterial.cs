using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What a part is made of. Its name is saved in items, so never change it. Its number holds only until the game closes.
    internal sealed class PartMaterial {
        private static readonly List<PartMaterial> numbered = new List<PartMaterial> { null };

        internal static readonly PartMaterial
            Bronze = new PartMaterial(nameof(Bronze), MaterialKind.Metal, "Bronze"), Iron = new PartMaterial(nameof(Iron), MaterialKind.Metal, "Iron"),
            Silver = new PartMaterial(nameof(Silver), MaterialKind.Metal, "Silver"), BlackMetal = new PartMaterial(nameof(BlackMetal), MaterialKind.Metal, "BlackMetal"),
            Mistlands = new PartMaterial(nameof(Mistlands), MaterialKind.Metal, "Eitr"), Flametal = new PartMaterial(nameof(Flametal), MaterialKind.Metal, "FlametalNew"),
            Gold = new PartMaterial(nameof(Gold), MaterialKind.Metal, "Gold"), Embersteel = new PartMaterial(nameof(Embersteel), MaterialKind.Metal, "VAE_Embersteel"),
            Wood = new PartMaterial(nameof(Wood), MaterialKind.Wood, "Wood", Bronze), Bone = new PartMaterial(nameof(Bone), MaterialKind.Bone, "BoneFragments", Bronze),
            Corewood = new PartMaterial(nameof(Corewood), MaterialKind.Wood, "RoundLog", Bronze), Finewood = new PartMaterial(nameof(Finewood), MaterialKind.Wood, "FineWood", Bronze),
            AncientBark = new PartMaterial(nameof(AncientBark), MaterialKind.Wood, "ElderBark", Iron), TarredWood = new PartMaterial(nameof(TarredWood), MaterialKind.Wood, "Tar", BlackMetal),
            WrithanRoots = new PartMaterial(nameof(WrithanRoots), MaterialKind.Wood, "WrithanRoots", Iron),
            YggdrasilWood = new PartMaterial(nameof(YggdrasilWood), MaterialKind.Wood, "YggdrasilWood", Mistlands), Ashwood = new PartMaterial(nameof(Ashwood), MaterialKind.Wood, "Blackwood", Flametal),
            Timberwood = new PartMaterial(nameof(Timberwood), MaterialKind.Wood, "Frostwood", Gold), SerpentScale = new PartMaterial(nameof(SerpentScale), MaterialKind.Scale, "SerpentScale", Iron),
            DeerHide = new PartMaterial(nameof(DeerHide), MaterialKind.Leather, "DeerHide", Bronze), BearHide = new PartMaterial(nameof(BearHide), MaterialKind.Leather, "BjornHide", Bronze),
            TrollHide = new PartMaterial(nameof(TrollHide), MaterialKind.Leather, "TrollHide", Iron), RedJute = new PartMaterial(nameof(RedJute), MaterialKind.Leather, "JuteRed", Silver),
            Linen = new PartMaterial(nameof(Linen), MaterialKind.Leather, "LinenThread", BlackMetal), BlueJute = new PartMaterial(nameof(BlueJute), MaterialKind.Leather, "JuteBlue", Mistlands),
            MorgenSinew = new PartMaterial(nameof(MorgenSinew), MaterialKind.Leather, "MorgenSinew", Flametal), MooseSinew = new PartMaterial(nameof(MooseSinew), MaterialKind.Leather, "MooseSinew", Gold),
            WitheredBone = new PartMaterial(nameof(WitheredBone), MaterialKind.RareBone, "WitheredBone", Iron), UndeadBjornRibcage = new PartMaterial(nameof(UndeadBjornRibcage), MaterialKind.RareBone, "UndeadBjornRibcage", BlackMetal),
            CharredBone = new PartMaterial(nameof(CharredBone), MaterialKind.RareBone, "CharredBone", Flametal), Chitin = new PartMaterial(nameof(Chitin), MaterialKind.RareBone | MaterialKind.Shell, "Chitin", Iron),
            Carapace = new PartMaterial(nameof(Carapace), MaterialKind.Shell, "Carapace", Mistlands),
            Fire = new PartMaterial(nameof(Fire), MaterialKind.Essence, "SurtlingCore", Bronze), Spirit = new PartMaterial(nameof(Spirit), MaterialKind.Essence, "Ectoplasm", Bronze),
            Lightning = new PartMaterial(nameof(Lightning), MaterialKind.Essence, "HardAntler", Bronze), Poison = new PartMaterial(nameof(Poison), MaterialKind.Essence, "Guck", Iron),
            Frost = new PartMaterial(nameof(Frost), MaterialKind.Essence, "FreezeGland", Silver);

        internal readonly int Number;
        // Its key in Materials.yaml, the end of its looks' names, and what the console commands take.
        internal readonly string Name;
        internal readonly MaterialKind Kind;
        // The item whose picture stands for it at the forge.
        internal readonly string Item;
        // What it is called, for the game to translate. Another mod's may be no token but the words themselves.
        internal readonly string NameToken;
        // One of the mod's own, which lends another mod's what that does not have: itself for the mod's own.
        internal readonly PartMaterial Like;
        // The metal found beside it, which a metal is itself, and what a weapon of that metal is wound with and has its haft of.
        private readonly PartMaterial metal;
        private PartMaterial leather, wood;

        static PartMaterial() {
            (Bronze.leather, Bronze.wood) = (BearHide, Corewood);
            (Iron.leather, Iron.wood) = (TrollHide, AncientBark);
            (Silver.leather, Silver.wood) = (RedJute, Finewood);
            (BlackMetal.leather, BlackMetal.wood) = (Linen, TarredWood);
            (Mistlands.leather, Mistlands.wood) = (BlueJute, YggdrasilWood);
            (Flametal.leather, Flametal.wood) = (MorgenSinew, Ashwood);
            (Embersteel.leather, Embersteel.wood) = (MorgenSinew, Ashwood);
            (Gold.leather, Gold.wood) = (MooseSinew, Timberwood);
        }

        private PartMaterial(string name, MaterialKind kind, string item, PartMaterial metal = null) {
            Number = numbered.Count;
            (Name, Kind, Item, NameToken) = (name, kind, item, $"$vae_material_{name}".ToLowerInvariant());
            Like = this;
            this.metal = metal ?? this;
            numbered.Add(this);
        }

        // Another mod's.
        internal PartMaterial(PartMaterial like, string name, MaterialKind kind, string item, string text) {
            Number = numbered.Count;
            (Name, Kind, Item, NameToken, Like) = (name, kind, item, text, like);
            metal = kind == MaterialKind.Metal ? this : like.metal;
            (leather, wood) = (like.metal.leather, like.metal.wood);
            numbered.Add(this);
        }

        // False for another mod's.
        internal bool IsOwn => Like == this;

        // Null for 0, which stands for none.
        internal static PartMaterial Numbered(int number) => number < numbered.Count ? numbered[number] : null;

        // Null when there is none of that name.
        internal static PartMaterial Find(string name) => numbered.Find(material => material != null && material.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        // The material itself where it is of one of the kinds, else the metal, leather or wood beside it, else the first of a kind.
        internal PartMaterial Beside(MaterialKind kinds) {
            if ((kinds & Kind) != 0) { return this; }
            return (kinds & MaterialKind.Metal) != 0 ? metal : (kinds & MaterialKind.Leather) != 0 ? metal.leather : (kinds & MaterialKind.Wood) != 0 ? metal.wood : WeaponCatalog.Materials.First(one => (kinds & one.Kind) != 0);
        }

        public override string ToString() => Name;
    }
}
