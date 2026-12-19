using Jotunn.Managers;
using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // The fire, steam, mist and lights of the Weapon Forge's add-ons, borrowed from pieces of the game's. Each stands at a
    // mark in the piece's model.
    internal static class StationEffects {
        private static readonly Color eitr = new Color(0.45f, 1f, 0.85f), eitrDeep = new Color(0.2f, 0.8f, 0.75f), glare = new Color(0.45f, 1f, 0.85f, 0.12f);
        private static readonly Color frost = new Color(0.32f, 0.89f, 1f), mist = new Color(0.75f, 0.92f, 1f), mistDeep = new Color(0.45f, 0.65f, 0.8f, 0.5f);

        internal static void Trough(StationModel station) {
            ParticleSystem steam = Borrow("piece_cauldron", "HaveFire/steam", AtWork(station), station.Mark("steam")).GetComponent<ParticleSystem>();
            // As long and as narrow as the water.
            ParticleSystem.ShapeModule shape = steam.shape;
            shape.scale = new Vector3(1.7f, 0.6f, 1f);
        }

        internal static void Bellows(StationModel station) {
            AtWork(station);
            WearNTear wear = station.Prefab.GetComponent<WearNTear>();
            station.Prefab.GetComponent<AddonAtWork>().Moving = new[] { wear.m_new, wear.m_worn }.SelectMany(stage => stage.GetComponentsInChildren<SkinnedMeshRenderer>(true)).ToArray();
        }

        internal static void Etcher(StationModel station) {
            Light(Borrow("piece_dvergr_lantern_pole", "New/Point Light", station.Prefab.transform, station.Mark("eitr")), eitr, 1.1f, 2.5f);
            Tint(Always(station, "piece_dvergr_lantern_pole", "New/flare", "eitr", 0.35f), glare, glare);
            Tint(Borrow("blackforge", "_enabled/flames/Magic Trails", AtWork(station), station.Mark("motes"), 0.7f), eitr, eitrDeep);
        }

        internal static void Crucible(StationModel station) {
            Always(station, "forge", "_enabled/sparcs (1)", "embers");
            Borrow("blackforge", "Ambient Light", station.Prefab.transform, station.Mark("fire"));
            Transform work = AtWork(station);
            foreach (string effect in new[] { "flames", "smoke" }) { Borrow("forge", "_enabled/" + effect, work, station.Mark("fire"), 0.7f); }
        }

        internal static void MouldTable(StationModel station) {
            Tint(Always(station, "blackforge", "Ambient Effects/Rising Smoke (Circle)", "mist"), mist, mistDeep);
            Transform work = AtWork(station);
            GameObject sparks = Borrow("piece_FrostFoundry", "Working/Particles/sparcs (1)", work, station.Mark("mist"));
            foreach (Transform flame in sparks.transform.Cast<Transform>().ToList()) { Object.DestroyImmediate(flame.gameObject); }
            ParticleSystem.ShapeModule shape = sparks.GetComponent<ParticleSystem>().shape;
            shape.scale = new Vector3(1.2f, 1.8f, 1f);
            Light(Borrow("piece_FrostFoundry", "Working/Point light", work, station.Mark("frost")), frost, 1.2f, 3f);
        }

        // What its effects stand under that show only while the forge is used.
        private static Transform AtWork(StationModel station) {
            GameObject effects = station.Child("Effects");
            effects.SetActive(false);
            station.Prefab.AddComponent<AddonAtWork>().Effects = effects;
            return effects.transform;
        }

        // An effect that always shows, but not from afar.
        private static GameObject Always(StationModel station, string prefab, string path, string mark, float scale = 1f) {
            LODGroup near = station.Child("Ambient").AddComponent<LODGroup>();
            near.localReferencePoint = station.Mark(mark);
            near.size = 1f;
            GameObject effect = Borrow(prefab, path, near.transform, station.Mark(mark), scale);
            near.SetLODs(new[] { new LOD(0.05f, effect.GetComponents<Renderer>()) });
            return effect;
        }

        private static GameObject Borrow(string prefab, string path, Transform parent, Vector3 at, float scale = 1f) {
            Transform effect = PrefabManager.Instance.GetPrefab(prefab).transform.Find(path);
            GameObject made = Object.Instantiate(effect.gameObject, parent, false);
            made.name = effect.name;
            made.transform.localPosition = at;
            made.transform.localScale *= scale;
            made.SetActive(true);
            return made;
        }

        private static void Tint(GameObject effect, Color one, Color other) {
            ParticleSystem.MainModule main = effect.GetComponent<ParticleSystem>().main;
            main.startColor = new ParticleSystem.MinMaxGradient(one, other);
        }

        private static void Light(GameObject lamp, Color color, float power, float range) {
            Light light = lamp.GetComponent<Light>();
            light.color = color;
            light.intensity = power;
            light.range = range;
            light.shadows = LightShadows.None;
        }
    }
}
