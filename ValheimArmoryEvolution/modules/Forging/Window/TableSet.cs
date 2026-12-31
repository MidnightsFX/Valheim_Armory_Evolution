using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Forging {

    // What the window needs to know of a station's table. Everything is in meters as seen by who stands in front of it: across to
    // the right, up from the ground, and away.
    internal sealed class TableSet {
        // The middle of what is shown, how high the table is, and how high a weapon lies on it.
        internal float Across, Top, Lie;
        // The room a weapon has and where its middle is.
        internal float Long, Deep, WeaponAt;
        // The rows of the parts and of the weapon types. Beside: the words are to the right of the parts, not over them.
        internal float PartsAt, PartsWide, Socket, KindsAt, KindsWide, KindSize;
        internal bool Beside;
        // Millimeters from a hollow to the words over it.
        internal float Above;
        // Whether the words are on light wood, and so burnt into it.
        internal bool Burnt;
        // Meters for one unit of the layout, and how far down a screen of 1080 the middle between the rows is.
        internal float Unit, Down;
        internal Color Glow;
        internal (Vector3 At, Color Color, float Strength, float Range)[] Lamps;

        internal float Away => (PartsAt + KindsAt) / 2f;

        private static readonly Dictionary<Station, TableSet> all = new Dictionary<Station, TableSet> {
            [Station.WeaponForge] = new TableSet {
                Across = -0.5f, Top = 0.802f, Lie = 0.935f, Long = 1.12f, Deep = 0.62f, WeaponAt = -0.09f, PartsAt = 0.355f, PartsWide = 1.26f, Socket = 0.112f, KindsAt = -0.515f, KindsWide = 1.2f, KindSize = 0.092f,
                Above = 40f, Unit = 0.00124f, Down = 662f, Glow = new Color(1f, 0.66f, 0.27f), Lamps = new[] { (new Vector3(-0.5f, 0.98f, -0.08f), new Color(1f, 0.45f, 0.15f), 1.5f, 0.9f) },
            },
            [Station.BowyerBench] = new TableSet {
                Across = 0f, Top = 0.848f, Lie = 0.848f, Long = 1.16f, Deep = 0.32f, WeaponAt = -0.018f, PartsAt = 0.232f, PartsWide = 1.40f, Socket = 0.092f, KindsAt = -0.24f, KindsWide = 1.0f, KindSize = 0.078f, Beside = true, Burnt = true,
                Unit = 0.00102f, Down = 640f, Glow = new Color(1f, 0.8f, 0.42f), Lamps = new (Vector3, Color, float, float)[0],
            },
            [Station.SeidrAltar] = new TableSet {
                Across = 0f, Top = 0.886f, Lie = 0.886f, Long = 1.1f, Deep = 0.40f, WeaponAt = -0.1f, PartsAt = 0.138f, PartsWide = 1.12f, Socket = 0.1f, KindsAt = -0.365f, KindsWide = 0.62f, KindSize = 0.085f, Burnt = true,
                Above = 8f, Unit = 0.00108f, Down = 660f, Glow = new Color(0.45f, 1f, 0.82f), Lamps = new[] { (new Vector3(0f, 1.36f, 0.43f), new Color(1f, 0.62f, 0.38f), 0.45f, 1.2f), (new Vector3(0f, 1.0f, -0.7f), new Color(0.4f, 1f, 0.75f), 1.2f, 0.9f) },
            },
        };

        internal static TableSet Of(Station station) => all[station];

        // The station's own look, with nothing in the weapon's way. Turned so that its front is towards the viewer.
        internal static void Model(Station station, Transform parent, int layer) {
            Transform front = new GameObject("station").transform;
            front.SetParent(parent, false);
            front.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Transform model = ValheimArmoryEvolution.EmbeddedResourceBundle.LoadAsset<GameObject>(station.PrefabName.Substring("VAE_".Length) + ".fbx").transform;
            Transform Part(string name) => model.Cast<Transform>().FirstOrDefault(part => part.name.StartsWith(name));
            // One with nothing on its table to begin with has no other shape for this.
            GameObject made = Object.Instantiate((Part("table_") ?? Part("new_")).gameObject, front, false);
            made.layer = layer;
            Renderer built = PrefabManager.Instance.GetPrefab(station.PrefabName).transform.Find("New").GetComponentsInChildren<Renderer>(true).First(mesh => mesh.name.StartsWith("new_"));
            string LooksOf(string name) => name.Substring(name.LastIndexOf('_') + 1);
            string looks = LooksOf(built.name);
            made.GetComponent<Renderer>().sharedMaterials = LooksOf(made.name.Replace("(Clone)", "")).Select(look => built.sharedMaterials[looks.IndexOf(look)]).ToArray();
        }
    }
}
