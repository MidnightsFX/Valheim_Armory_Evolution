using Jotunn.Managers;
using System.Linq;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // The fire, steam, mist and lights of the stations and their add-ons, borrowed from pieces of the game's. Each stands at
    // a mark in the piece's model.
    internal static class StationEffects {
        private static readonly Color eitr = new Color(0.45f, 1f, 0.85f), eitrDeep = new Color(0.2f, 0.8f, 0.75f), glare = new Color(0.45f, 1f, 0.85f, 0.12f);
        private static readonly Color fire = new Color(1f, 0.62f, 0.38f), guck = new Color(0.62f, 1f, 0.15f), guckDeep = new Color(0.35f, 0.6f, 0.08f);
        private static readonly Color ectoplasm = new Color(0.4f, 1f, 0.75f), ectoplasmDeep = new Color(0.25f, 0.7f, 0.55f), bolt = new Color(0.48f, 0.8f, 1f);
        private static readonly Color frost = new Color(0.32f, 0.89f, 1f), mist = new Color(0.75f, 0.92f, 1f), mistDeep = new Color(0.45f, 0.65f, 0.8f, 0.5f);

        // The game's fire, smoke, light and warmth keep their places around its flames.
        internal static void Forge(StationModel station) {
            Transform fire = station.Prefab.GetComponent<CraftingStation>().m_inUseObject.transform;
            fire.localPosition += station.Mark("fire") - fire.Find("flames").localPosition;
        }

        // The game's workbench has a raven to explain it and offers what is made by hand. It shows nothing while it is used,
        // which is how add-ons know that their station is.
        internal static void Bench(StationModel station) {
            Object.DestroyImmediate(station.Prefab.transform.Find("GuidePoint").gameObject);
            CraftingStation bench = station.Prefab.GetComponent<CraftingStation>();
            bench.m_showBasicRecipies = false;
            bench.m_inUseObject = station.Child("InUse");
            bench.m_inUseObject.SetActive(false);
        }

        internal static void Altar(StationModel station) {
            Bench(station);
            Transform always = station.Prefab.transform, work = station.Prefab.GetComponent<CraftingStation>().m_inUseObject.transform;
            Lamp(always, station.Mark("ectoplasm"), ectoplasm, 1.2f, 2.5f);
            Lamp(always, station.Mark("fire"), fire, 1.2f, 2.5f);
            foreach (string mark in new[] { "ectoplasm", "fire" }) { Tint(Borrow("blackforge", "_enabled/flames/Magic Trails", work, station.Mark(mark)), ectoplasm, ectoplasmDeep); }
            Lamp(work, station.Mark("ectoplasm"), ectoplasm, 1.8f, 4f);
        }

        internal static void BoneVat(StationModel station) {
            Lamp(station.Prefab.transform, station.Mark("bubbles") + Vector3.up * 0.4f, guck, 1f, 2.5f);
            Simmer(station.Prefab.transform, "bubbles", station.Mark("bubbles"), 0.45f, guck, guckDeep);
            Simmer(AtWork(station), "steam", station.Mark("bubbles"), 0.45f, guck, guckDeep);
        }

        internal static void Font(StationModel station) => Frost(station, new Vector3(0.6f, 0.6f, 1f));

        internal static void Totem(StationModel station) {
            Transform work = AtWork(station);
            Borrow("MaceEldnerLightning", "attach/VFX/Lightning", work, station.Mark("sparks"), 1.6f);
            Lamp(work, station.Mark("sparks"), bolt, 1.8f, 5f);
        }

        internal static void Web(StationModel station) {
            Lamp(station.Prefab.transform, station.Mark("threads") + Vector3.forward * 0.3f, mist, 0.8f, 2.5f);
            Tint(Borrow("blackforge", "_enabled/flames/Magic Trails", AtWork(station), station.Mark("threads"), 1.3f), mist, frost);
        }

        // As long and as narrow as the water.
        internal static void Trough(StationModel station) => Steam(station, AtWork(station), new Vector3(1.7f, 0.6f, 1f));

        internal static void Steamer(StationModel station) {
            Transform work = AtWork(station);
            Steam(station, work, new Vector3(0.4f, 0.4f, 1f));
            // The pot sits almost on the embers and would hide flames as narrow as the forge's.
            ParticleSystem flames = Borrow("forge", "_enabled/flames", work, station.Mark("fire"), 0.7f).GetComponent<ParticleSystem>();
            ParticleSystem.ShapeModule ring = flames.shape;
            ring.radius = 0.33f;
            ring.radiusThickness = 0.15f;
            ParticleSystem.EmissionModule more = flames.emission;
            more.rateOverTimeMultiplier *= 2.5f;
            Light(Borrow("forge", "_enabled/Point light", work, station.Mark("fire") + Vector3.up * 0.5f), fire, 2.5f, 4f);
        }

        internal static void Bellows(StationModel station) {
            AtWork(station);
            WearNTear wear = station.Prefab.GetComponent<WearNTear>();
            station.Prefab.GetComponent<AddonAtWork>().Moving = new[] { wear.m_new, wear.m_worn }.SelectMany(stage => stage.GetComponentsInChildren<SkinnedMeshRenderer>(true)).ToArray();
        }

        internal static void EitrVat(StationModel station) {
            Simmer(station.Prefab.transform, "bubbles", station.Mark("liquid"), 0.2f, eitr, eitrDeep);
            EitrLamp(station);
        }

        internal static void EitrLamp(StationModel station) {
            Light(Borrow("piece_dvergr_lantern_pole", "New/Point Light", station.Prefab.transform, station.Mark("eitr")), eitr, 1.1f, 2.5f);
            Tint(Always(station, "piece_dvergr_lantern_pole", "New/flare", "eitr", 0.35f), glare, glare);
            Tint(Borrow("blackforge", "_enabled/flames/Magic Trails", AtWork(station), station.Mark("motes"), 0.7f), eitr, eitrDeep);
        }

        private static void Simmer(Transform parent, string effect, Vector3 at, float radius, Color color, Color deep) {
            GameObject made = Borrow("piece_cauldron", "HaveFire/" + effect, parent, at);
            Tint(made, color, deep);
            ParticleSystem.ShapeModule shape = made.GetComponent<ParticleSystem>().shape;
            shape.radius = radius;
        }

        internal static void Crucible(StationModel station) => Embers(station, "flames", "smoke");

        internal static void Press(StationModel station) => Embers(station, "smoke");

        private static void Embers(StationModel station, params string[] atWork) {
            Always(station, "forge", "_enabled/sparcs (1)", "embers");
            Borrow("blackforge", "Ambient Light", station.Prefab.transform, station.Mark("fire"));
            Transform work = AtWork(station);
            foreach (string effect in atWork) { Borrow("forge", "_enabled/" + effect, work, station.Mark("fire"), 0.7f); }
        }

        internal static void MouldTable(StationModel station) => Frost(station, new Vector3(1.2f, 1.8f, 1f));

        internal static void StringingFrame(StationModel station) => Frost(station, new Vector3(1.2f, 0.4f, 1f));

        private static void Frost(StationModel station, Vector3 sparksOver) {
            Tint(Always(station, "blackforge", "Ambient Effects/Rising Smoke (Circle)", "mist"), mist, mistDeep);
            Transform work = AtWork(station);
            GameObject sparks = Borrow("piece_FrostFoundry", "Working/Particles/sparcs (1)", work, station.Mark("mist"));
            foreach (Transform flame in sparks.transform.Cast<Transform>().ToList()) { Object.DestroyImmediate(flame.gameObject); }
            ParticleSystem.ShapeModule shape = sparks.GetComponent<ParticleSystem>().shape;
            shape.scale = sparksOver;
            Light(Borrow("piece_FrostFoundry", "Working/Point light", work, station.Mark("frost")), frost, 1.2f, 3f);
        }

        private static void Steam(StationModel station, Transform work, Vector3 over) {
            ParticleSystem.ShapeModule shape = Borrow("piece_cauldron", "HaveFire/steam", work, station.Mark("steam")).GetComponent<ParticleSystem>().shape;
            shape.scale = over;
        }

        // What its effects stand under that show only while its station is used.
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

        private static void Lamp(Transform parent, Vector3 at, Color color, float power, float range) {
            Light(Borrow("piece_dvergr_lantern_pole", "New/Point Light", parent, at), color, power, range);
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
