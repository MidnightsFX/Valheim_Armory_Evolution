using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace ValheimArmoryEvolution.modules.Gems {

    // On the effect that a marked creature wears: the gem's glow over its whole body, and particles round it. The game sends
    // other players the bare effect, so it carries whose it is and every machine does the rest by itself.
    internal class MarkLook : MonoBehaviour {
        // The body the particles are laid out for.
        internal const float Radius = 0.5f, Height = 2f;
        // How far its strands get in their lifetime.
        private const float StrandLength = 3f;

        private static readonly KeyValuePair<int, int> wearerKey = ZDO.GetHashZDOID("vae_wearer"), markerKey = ZDO.GetHashZDOID("vae_marker");
        private static readonly int strengthKey = "vae_strength".GetStableHashCode();
        private static readonly int colorId = Shader.PropertyToID("_Color"), pushId = Shader.PropertyToID("_VertPush");

        // Set on the prefab.
        public Material Shell;
        public Transform Body;
        // Points at whoever left the mark. Only life that is drawn out has a way to go.
        public Transform Stream;

        private readonly List<GameObject> skins = new List<GameObject>();
        private readonly List<Material> shells = new List<Material>();
        private readonly Dictionary<ParticleSystem, float> rates = new Dictionary<ParticleSystem, float>();
        private ZNetView view;
        private Character wearer, marker;
        private ZDOID markerId;
        private float strength = 1f;

        private ZDO Data => view.GetZDO();
        // Once it is unloaded, its mark still is on the creature.
        private bool Lives => view != null && view.IsValid();

        internal void Wear(Character creature) { if (Lives) { Data.Set(wearerKey, creature.GetZDOID()); } }

        internal void Follow(Character marker) { if (Lives) { Data.Set(markerKey, marker.GetZDOID()); } }

        internal void Strengthen(float share) { if (Lives) { Data.Set(strengthKey, share); } }

        private void Awake() {
            view = GetComponent<ZNetView>();
            Body.gameObject.SetActive(false);
        }

        private void LateUpdate() {
            if (Lives == false) { return; }
            if (wearer == null) {
                wearer = Find(Data.GetZDOID(wearerKey));
                if (wearer == null) { return; }
                PutOn();
            }
            transform.position = wearer.GetCenterPoint();
            // The game unloads it when the place it has in the world, not on screen, is left behind.
            if (view.IsOwner()) { Data.SetPosition(transform.position); }
            if (Stream != null) { Aim(); }
            float now = Data.GetFloat(strengthKey, 1f);
            if (now != strength) { Show(now); }
        }

        private void Aim() {
            ZDOID id = Data.GetZDOID(markerKey);
            if (id != markerId || marker == null) {
                markerId = id;
                marker = Find(id);
                if (marker == null) { return; }
            }
            Vector3 way = marker.GetCenterPoint() - transform.position;
            if (way != Vector3.zero) { Stream.rotation = Quaternion.LookRotation(way); }
            Stream.localScale = new Vector3(1f, 1f, Mathf.Clamp(way.magnitude / Body.localScale.z / StrandLength, 0.2f, 2f));
        }

        private static Character Find(ZDOID id) {
            GameObject found = ZNetScene.instance.FindInstance(id);
            return found == null ? null : found.GetComponent<Character>();
        }

        private void PutOn() {
            float size = wearer.m_collider.radius * wearer.transform.localScale.x / Radius;
            float stretch = wearer.GetHeight() * wearer.transform.localScale.y / size / Height;
            Body.localScale = Vector3.one * size;
            foreach (ParticleSystem particles in Body.GetComponentsInChildren<ParticleSystem>(true)) {
                // A creature that was out of sight comes back as another, and finds them laid out.
                if (rates.ContainsKey(particles)) { continue; }
                ParticleSystem.ShapeModule shape = particles.shape;
                shape.length *= stretch;
                shape.position *= stretch;
                rates[particles] = particles.emission.rateOverTimeMultiplier * Mathf.Max(1f, stretch);
            }

            foreach (SkinnedMeshRenderer mesh in wearer.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                // Some are empty, and some may be the skins of other marks.
                if (mesh.sharedMesh != null && mesh.sharedMaterial != null && mesh.sharedMaterial.shader != Shell.shader) { Cover(mesh, size); }
            }
            Show(Data.GetFloat(strengthKey, 1f));
            Body.gameObject.SetActive(true);
        }

        // A second skin over the creature's own.
        private void Cover(SkinnedMeshRenderer mesh, float size) {
            Material shell = new Material(Shell);
            // How far it stands off is in the units of the mesh, and many a creature's are centimeters. Which of the two says so differs.
            float unit = Mathf.Max(mesh.transform.lossyScale.x, mesh.rootBone == null ? 0f : mesh.rootBone.lossyScale.x);
            shell.SetFloat(pushId, Shell.GetFloat(pushId) * Mathf.Max(1f, size) / unit);
            SkinnedMeshRenderer skin = new GameObject(Shell.name) { layer = mesh.gameObject.layer }.AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(mesh.transform, false);
            skin.sharedMesh = mesh.sharedMesh;
            skin.bones = mesh.bones;
            skin.rootBone = mesh.rootBone;
            skin.localBounds = mesh.localBounds;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.sharedMaterials = Enumerable.Repeat(shell, mesh.sharedMesh.subMeshCount).ToArray();
            skins.Add(skin.gameObject);
            shells.Add(shell);
        }

        private void Show(float share) {
            strength = share;
            // The glow lies over the body, so less of it is a clearer one. A darker one would blacken the creature.
            Color color = Shell.GetColor(colorId);
            color.a *= share;
            foreach (Material shell in shells) { shell.SetColor(colorId, color); }
            foreach (KeyValuePair<ParticleSystem, float> entry in rates) {
                ParticleSystem.EmissionModule emission = entry.Key.emission;
                emission.rateOverTimeMultiplier = entry.Value * share;
            }
        }

        private void OnDestroy() {
            skins.ForEach(Destroy);
            shells.ForEach(Destroy);
        }
    }
}
