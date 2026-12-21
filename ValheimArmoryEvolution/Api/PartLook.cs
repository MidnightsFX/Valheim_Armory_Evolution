using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.Api {

    // What a part looks like. Everything left out stays as the part would look without it, so a Tint alone recolors it.
    public sealed class PartLook {
        // Used in place of the mod's own material, with the shader of the game's weapons unless KeepShader is set.
        public Material Material;
        public bool KeepShader;

        // A texture on the layout of the part's mesh. One with an Albedo has no maps but those given beside it.
        public Texture2D Albedo;
        // How metallic it is in red, how shiny in alpha.
        public Texture2D MetallicGloss;
        public Texture2D Normal;
        public Texture2D Emission;
        public Color EmissionColor = Color.white;

        public Color? Tint;
        // From 0 to 1. With an Albedo, 1 for a metal and 0 for anything else unless it is set.
        public float? Metallic;

        // The looks a model came with: those of its mesh's materials, in order.
        public static PartLook[] Of(GameObject model, bool keepShader = false) {
            return model.GetComponentInChildren<Renderer>(true).sharedMaterials.Select(material => new PartLook { Material = material, KeepShader = keepShader }).ToArray();
        }
    }
}
