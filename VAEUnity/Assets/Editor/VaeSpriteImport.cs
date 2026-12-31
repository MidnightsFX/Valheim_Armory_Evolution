using UnityEditor;
using UnityEngine;

// The images under Assets/VAE/Sprites are the forge window's pictures of the weapon types, and those under Assets/VAE/Paints the
// swatches of the shield paints, from ArtSource/shield_paints.py.
public class VaeSpriteImport : AssetPostprocessor {
    private void OnPreprocessTexture() {
        if (assetPath.StartsWith("Assets/VAE/Sprites/") == false && assetPath.StartsWith("Assets/VAE/Paints/") == false) { return; }
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
