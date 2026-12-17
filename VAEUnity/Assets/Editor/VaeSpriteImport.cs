using UnityEditor;
using UnityEngine;

// The images under Bundle/Sprites stand in for the game's UI sprites of the same name; the mod swaps in the real ones.
// Those under Bundle/Paints are the swatches of the shield paints, from ArtSource/shield_paints.py.
public class VaeSpriteImport : AssetPostprocessor {
    private const int Border = 16;

    private void OnPreprocessTexture() {
        bool swatch = assetPath.StartsWith("Assets/VAE/Bundle/Paints/");
        if (assetPath.StartsWith("Assets/VAE/Bundle/Sprites/") == false && swatch == false) { return; }
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        if (swatch == false) { importer.spriteBorder = new Vector4(Border, Border, Border, Border); }
    }
}
