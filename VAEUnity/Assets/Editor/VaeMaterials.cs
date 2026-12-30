using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Creates the part materials that do not exist yet, one for each set of textures from ArtSource/make_textures.py and named
// like it. Existing ones are left alone, so edits made in the editor stay.
// The mod gives every one of them the game's own Custom/Creature shader when it loads them.
public static class VaeMaterials {
    private const string Folder = "Assets/VAE/Materials";
    private const string Textures = "Assets/VAE/Textures";
    // How strongly a set with a glow of its own shines, by the metal or essence its name ends in, and a gem by its whole name.
    private static readonly Dictionary<string, float> Glows = new Dictionary<string, float> {
        { "Mistlands", 1.2f }, { "Embersteel", 1.6f }, { "Fire", 1.6f }, { "Spirit", 1.4f }, { "Lightning", 1.6f }, { "Poison", 1.4f }, { "Frost", 1.2f },
        { "Skeleton", 1.4f }, { "Wraith", 1.4f }, { "Ulv", 1.4f }, { "Bjorn", 1.6f }, { "Seeker", 1.4f }, { "Twitcher", 1.6f }, { "Barka", 1.2f },
        { "SummonStaffBody", 1.4f }, { "SummonStaffSecondBody", 1.4f },
        { "Blood", 1.6f }, { "RelicFirstBody", 1.6f }, { "RelicSecondBody", 1.6f }, { "FocusFirstBody", 1.6f }, { "FocusSecondBody", 1.6f }, { "EmberBody", 1.6f },
        { "Gem_Ruby", 0.30f }, { "Gem_Amber", 0.30f }, { "Gem_Silver", 0.10f }, { "Gem_DragonTear", 0.5f }, { "Gem_Wisp", 1.6f }, { "Gem_Bloodstone", 2.5f },
        { "Gem_Iolite", 2.5f }, { "Gem_Jade", 2.5f }, { "Gem_AncientBlack", 2.0f }, { "Gem_AncientGreen", 3.0f }, { "Gem_AncientOrange", 3.0f },
        { "Gem_AncientPurple", 3.0f }, { "Gem_Thunderstone", 1.0f }, { "Gem_Frostfire", 2.5f }, { "Gem_Thunderblood", 2.5f }, { "Gem_Earthspirit", 2.5f },
    };

    private static readonly string[] Metals = { "Bronze", "Iron", "Silver", "BlackMetal", "Mistlands", "Flametal", "Embersteel", "Gold" };

    [MenuItem("VAE/Create Missing Materials")]
    public static void CreateMissing() {
        Directory.CreateDirectory(Folder);
        foreach (string name in Directory.GetFiles(Textures, "*.png").Select(Path.GetFileNameWithoutExtension)) {
            // Maps that go with a set, the shields' paints, and the orb, which has a material of the game's.
            if (name.StartsWith("Orb_") || name.EndsWith("_m") || name.EndsWith("_n") || name.EndsWith("_e") || name.Contains("_Paint")) { continue; }
            bool glows = name.StartsWith("Gem_") || File.Exists($"{Textures}/{name}_e.png");
            Create(name, glows ? Glows[name.StartsWith("Gem_") ? name : name.Split('_').Last()] : 0f);
        }
        AssetDatabase.SaveAssets();
    }

    private static void Create(string name, float glow) {
        string path = $"{Folder}/{name}.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) { return; }
        // As metallic as the game's flametal bar. Bone and wood are drawn on layouts of metal too and are none.
        float metallic = name.Contains("Metal_") && Metals.Contains(name.Split('_').Last()) || name.Contains("__") ? 1f : name.StartsWith("Ingot_") ? 0.6f : 0f;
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
