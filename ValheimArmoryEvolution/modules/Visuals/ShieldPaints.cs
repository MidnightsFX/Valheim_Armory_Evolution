using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // The paints of shield faces, from ArtSource/shield_paints.py: a swatch of each in the bundle, numbered from 1, and for
    // each layout with a face on it a texture of paints that the game's shader lays over the face. Paint p is square
    // (p - 1) % 15 + 1 of the game's _Style on that layout's texture (p - 1) / 15.
    internal static class ShieldPaints {
        private const int PerPage = 15;
        private const string Prefix = "Paint_";
        private static readonly int style = Shader.PropertyToID("_Style"), styleTexture = Shader.PropertyToID("_StyleTex"), useStyles = Shader.PropertyToID("_UseStyles");
        private static readonly List<(string Name, Sprite Swatch)> paints = new List<(string, Sprite)>();
        // Set on a copy of the material rather than on its renderers: the game's own effects replace what is set there.
        private static readonly Dictionary<(Material, int), Material> painted = new Dictionary<(Material, int), Material>();
        private static AssetBundle bundle;

        internal static int Count => paints.Count;

        internal static void Load(AssetBundle from) {
            bundle = from;
            paints.Clear();
            // Named Paint_<number>_<name>, the number two digits.
            foreach (Sprite swatch in bundle.LoadAllAssets<Sprite>().Where(sprite => sprite.name.StartsWith(Prefix, StringComparison.Ordinal)).OrderBy(sprite => sprite.name, StringComparer.Ordinal)) {
                paints.Add((swatch.name.Substring(Prefix.Length + 3), swatch));
            }
        }

        // What it is saved as in items, so a paint is never renamed. Its number changes with the paints before it.
        internal static string Key(int paint) => paint >= 1 && paint <= Count ? paints[paint - 1].Name : "None";
        // 0, for bare, for one this version does not have. Before 1.0 it was saved as its number.
        internal static int Numbered(string key) => byte.TryParse(key, out byte number) ? number : paints.FindIndex(paint => paint.Name == key) + 1;

        internal static Sprite Swatch(int paint) => paint >= 1 && paint <= Count ? paints[paint - 1].Swatch : null;

        // A paint added without a text of its own is called by its name, a space before each capital.
        internal static string Name(int paint) {
            if (paint < 1 || paint > Count) { return Localization.instance.Localize("$vae_paint_none"); }
            string name = paints[paint - 1].Name, text = Localization.instance.Localize("$vae_paint_" + name.ToLowerInvariant());
            return text.StartsWith("[", StringComparison.Ordinal) ? Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ") : text;
        }

        // layout: what the paint textures of the material's layout are called before _Paint, such as RoundShieldWood.
        internal static Material On(Material material, string layout, int paint) {
            if (paint < 1 || paint > Count || material == null) { return material; }
            if (painted.TryGetValue((material, paint), out Material found)) { return found; }
            Texture2D page = bundle.LoadAsset<Texture2D>($"{layout}_Paint{(paint - 1) / PerPage}");
            Material copy = material;
            // A layout with no face on it has no paint.
            if (page != null) {
                copy = new Material(material) { name = $"{material.name} paint {paint}" };
                copy.SetFloat(useStyles, 1f);
                copy.SetTexture(styleTexture, page);
                copy.SetFloat(style, (paint - 1) % PerPage + 1);
            }
            painted[(material, paint)] = copy;
            return copy;
        }
    }
}
