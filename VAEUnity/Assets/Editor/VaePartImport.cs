using UnityEditor;
using UnityEngine;

// The part FBXs come from ArtSource/build_parts.py, already in metres and in the joint standard's axes, and those of the
// stations and their add-ons from ArtSource/build_stations.py, the foods from ArtSource/build_foods.py. Materials are picked at runtime, so none are imported. A bow's parts and a crossbow's prod and its glow carry the
// shape they bend to when drawn, which the mod blends in on the CPU, so it has to read them.
public class VaePartImport : AssetPostprocessor {
    private void OnPreprocessModel() {
        bool station = assetPath.StartsWith("Assets/VAE/Bundle/Stations/");
        if (station == false && assetPath.StartsWith("Assets/VAE/Bundle/Parts/") == false && assetPath.StartsWith("Assets/VAE/Bundle/Foods/") == false) { return; }
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.globalScale = 1f;
        importer.useFileUnits = true;
        importer.bakeAxisConversion = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool bow = name.StartsWith("Shortbow") || name.StartsWith("Longbow") || name.StartsWith("Greatbow") || name.Contains("CrossbowProd") || name.Contains("CrossbowAura");
        importer.importBlendShapes = bow || station;
        importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
        // The mod turns a hammer's glow round for some gems.
        importer.isReadable = bow || name.StartsWith("MaceAura") || name.StartsWith("SledgeAura") || name.StartsWith("PickaxeAura");
    }
}
