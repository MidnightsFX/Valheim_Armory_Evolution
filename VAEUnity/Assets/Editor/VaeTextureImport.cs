using UnityEditor;
using UnityEngine;

// The part textures come from ArtSource/make_textures.py, the shields' paints from ArtSource/shield_paints.py and the
// Weapon Forge's and its add-ons' from ArtSource/paint_stations.py. Like the game's own textures they show hard pixels.
public class VaeTextureImport : AssetPostprocessor {
    private void OnPreprocessTexture() {
        if (assetPath.StartsWith("Assets/VAE/Bundle/Textures/") == false && assetPath.StartsWith("Assets/VAE/Bundle/Stations/") == false) { return; }
        TextureImporter importer = (TextureImporter)assetImporter;
        bool normal = assetPath.EndsWith("_n.png");
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = normal == false && assetPath.EndsWith("_m.png") == false;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Point;
        // The game's orbs let theirs drift round them.
        importer.wrapMode = assetPath.Contains("/Orb_") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        // A page of paints is four by four copies of the 256 pixel sheet.
        importer.maxTextureSize = assetPath.Contains("_Paint") ? 1024 : 256;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
