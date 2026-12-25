using UnityEngine;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Shows the effects of a station's add-on, and works its bellows, while this player works at that station near it.
    // The game shows the fire of a forge in use the same way, to the player who uses it.
    internal class AddonAtWork : MonoBehaviour {
        private const float CheckSeconds = 0.3f, BreathSeconds = 2.2f;

        // Set on the prefab, and copied with it by Unity.
        [SerializeField] internal GameObject Effects;
        [SerializeField] internal SkinnedMeshRenderer[] Moving;

        private StationExtension extension;
        private bool used;
        // How far into a breath the bellows are, from 0 to 1.
        private float breath;

        private void Awake() {
            // The ghost of one being placed has no data of its own.
            if (GetComponent<ZNetView>().GetZDO() == null) { return; }
            extension = GetComponent<StationExtension>();
            InvokeRepeating(nameof(Check), Random.Range(0f, CheckSeconds), CheckSeconds);
        }

        private void Check() {
            CraftingStation station = extension.FindClosestStationInRange(transform.position);
            used = station != null && station.m_inUseObject != null && station.m_inUseObject.activeSelf;
            if (Effects != null && Effects.activeSelf != used) { Effects.SetActive(used); }
        }

        private void Update() {
            if (Moving == null || Moving.Length == 0 || (used == false && breath == 0f)) { return; }
            breath += Time.deltaTime / BreathSeconds;
            // A breath begun is finished, so they come to rest open.
            if (breath >= 1f) { breath = used ? breath - 1f : 0f; }
            foreach (SkinnedMeshRenderer bellows in Moving) { bellows.SetBlendShapeWeight(0, 50f - 50f * Mathf.Cos(breath * 2f * Mathf.PI)); }
        }
    }
}
