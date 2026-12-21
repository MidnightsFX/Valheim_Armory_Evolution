using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.Api {

    // Something parts can be made of. It goes into nothing until ArmoryParts.AddStats says what it gives a part.
    public sealed class NewMaterial {
        // Letters, digits and single underscores, starting with a letter, and nobody else's: begin it with your mod's. It is
        // saved in items and is the material's key in Materials.yaml, so never change it.
        public string Name;
        // Its English name. For other languages add $vae_material_<name in lower case> to your own localization.
        public string Text;
        // The slots it goes into: those that take this kind. Without one it goes only where it is named.
        public MaterialKind Kind;
        // A material of the mod, which lends this one what it does not have: the look, the game's weapon of its tier, the forge
        // level, and what the other parts of a plain weapon are made of.
        public string Like = "Bronze";
        // The prefab of the item whose picture stands for it at the forge.
        public string Item;
        // The level the Weapon Forge needs to work it, from 1 to 7.
        public int? ForgeLevel;
    }
}
