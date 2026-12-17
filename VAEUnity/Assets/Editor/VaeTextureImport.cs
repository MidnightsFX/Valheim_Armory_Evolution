using UnityEditor;
using UnityEngine;

// The part textures come from ArtSource/make_textures.py, the shields' paints from ArtSource/shield_paints.py. Like the
// game's own weapon textures they show hard pixels.
public class VaeTextureImport : AssetPostprocessor {
    private void OnPreprocessTexture() {
        if (assetPath.StartsWith("Assets/VAE/Bundle/Textures/") == false) { return; }
        TextureImporter importer = (TextureImporter)assetImporter;
        bool normal = assetPath.EndsWith("_n.png");
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = normal == false && assetPath.EndsWith("_m.png") == false;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        // A page of paints is four by four copies of the 256 pixel sheet.
        importer.maxTextureSize = assetPath.Contains("_Paint") ? 1024 : 256;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
