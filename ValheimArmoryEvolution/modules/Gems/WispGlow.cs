using Jotunn.Managers;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Gems {

    // The light of a wisp set in a weapon, and a small copy of the space the Wisplight keeps free of mist.
    internal static class WispGlow {
        internal static GameObject AddTo(Transform bearer, Vector3 at, bool clearsMist) {
            GlowStats stats = WeaponSettings.Stats(Gem.Wisp).Glow;
            Transform wisplight = PrefabManager.Instance.GetPrefab("demister_ball").transform.Find("effects");
            GameObject glow = Object.Instantiate(wisplight.Find("Point light").gameObject, bearer);
            glow.transform.localPosition = at;
            // It fades the light with distance and sets the range each time.
            glow.GetComponent<LightLod>().m_baseRange = stats.LightRange;
            if (clearsMist) {
                GameObject field = Object.Instantiate(wisplight.Find("Particle System Force Field").gameObject, glow.transform);
                field.transform.localPosition = Vector3.zero;
                field.GetComponent<ParticleSystemForceField>().endRange = stats.MistRange;
            }
            return glow;
        }
    }
}
