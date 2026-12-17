using System.IO;
using UnityEditor;
using UnityEngine;

// Creates the part materials that do not exist yet, over the textures of the same name from ArtSource/make_textures.py.
// Existing ones are left alone, so edits made in the editor stay.
// The mod gives every one of them the game's own Custom/Creature shader when it loads them.
public static class VaeMaterials {
    private const string Folder = "Assets/VAE/Bundle/Materials";
    private const string Textures = "Assets/VAE/Bundle/Textures";

    [MenuItem("VAE/Create Missing Materials")]
    public static void CreateMissing() {
        Directory.CreateDirectory(Folder);
        foreach (string type in new[] { "Metal_", "AxeMetal_", "MaceMetal_", "KnifeMetal_", "FistMetal_", "SpearMetal_", "AtgeirMetal_", "GreatswordMetal_", "BattleaxeMetal_", "SledgeMetal_", "SledgeHeadMetal_",
                                            "BucklerMetal_", "RoundShieldMetal_", "KiteShieldMetal_", "TowerShieldMetal_", "ShortbowMetal_", "LongbowMetal_", "GreatbowMetal_",
                                            "LightCrossbowMetal_", "CrossbowMetal_", "HeavyCrossbowMetal_", "CrossbowProdMetal_", "HeavyCrossbowProdMetal_", "HeavyCrossbowStockMetal_" }) {
            Create(type + "Bronze");
            Create(type + "Iron");
            Create(type + "Silver");
            Create(type + "BlackMetal");
            Create(type + "Mistlands", 1.2f);
            Create(type + "Flametal");
            Create(type + "Embersteel", 1.6f);
            Create(type + "Gold");
        }
        Create("Ingot_Embersteel", 1.6f);
        Create("Grip");
        Create("Haft");
        Create("MaceHaft");
        Create("KnifeGrip");
        Create("FistGrip");
        Create("SpearShaft");
        Create("AtgeirShaft");
        Create("GreatswordGrip");
        Create("BattleaxeHaft");
        Create("SledgeHaft");
        Create("BucklerWood");
        Create("RoundShieldWood");
        Create("KiteShieldWood");
        Create("TowerShieldWood");
        Create("BowGrip");
        Create("CrossbowGrip");

        Create("Gem_Ruby", 0.30f);
        Create("Gem_Amber", 0.30f);
        Create("Gem_Silver", 0.10f);
        Create("Gem_DragonTear", 0.5f);
        Create("Gem_Wisp", 1.6f);
        Create("Gem_Bloodstone", 2.5f);
        Create("Gem_Iolite", 2.5f);
        Create("Gem_Jade", 2.5f);
        Create("Gem_AncientBlack", 2.0f);
        Create("Gem_AncientGreen", 3.0f);
        Create("Gem_AncientOrange", 3.0f);
        Create("Gem_AncientPurple", 3.0f);
        AssetDatabase.SaveAssets();
    }

    private static void Create(string name, float glow = 0f) {
        string path = $"{Folder}/{name}.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) { return; }
        // As metallic as the game's flametal bar.
        float metallic = name.Contains("Metal_") ? 1f : name.StartsWith("Ingot_") ? 0.6f : 0f;
        bool gem = name.StartsWith("Gem_");
        Material material = new Material(Shader.Find("JVLmock_Custom/Creature"));
        material.SetTexture("_MainTex", Texture(name));
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_MetalGloss", 0.75f);
        if (gem) {
            material.SetFloat("_Glossiness", 0.4f);
        } else {
            // The gloss map's alpha is the shine of what is not metal.
            material.SetTexture("_MetallicGlossMap", Texture(name + "_m"));
            material.SetTexture("_BumpMap", Texture(name + "_n"));
            material.SetFloat("_UseGlossmap", 1f);
            material.SetFloat("_Glossiness", 1f);
        }
        if (glow > 0f) {
            material.SetTexture("_EmissionMap", Texture(gem ? name : name + "_e"));
            material.SetColor("_EmissionColor", Color.white * glow);
        }
        AssetDatabase.CreateAsset(material, path);
    }

    private static Texture2D Texture(string name) {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures}/{name}.png");
        if (texture == null) { throw new FileNotFoundException($"{Textures}/{name}.png is missing; run ArtSource/make_textures.py."); }
        return texture;
    }
}
