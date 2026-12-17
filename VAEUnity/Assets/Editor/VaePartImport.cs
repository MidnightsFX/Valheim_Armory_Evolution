using UnityEditor;
using UnityEngine;

// The part FBXs come from ArtSource/build_parts.py, already in metres and in the joint standard's axes. Materials are
// picked at runtime from the part's metal, so none are imported. A bow's parts and a crossbow's prod and its glow carry the
// shape they bend to when drawn, which the mod blends in on the CPU, so it has to read them.
public class VaePartImport : AssetPostprocessor {
    private void OnPreprocessModel() {
        if (assetPath.StartsWith("Assets/VAE/Bundle/Parts/") == false) { return; }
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
        importer.importBlendShapes = bow;
        importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
        importer.isReadable = bow;
    }
}
