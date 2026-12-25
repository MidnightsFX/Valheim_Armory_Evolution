using Jotunn.Managers;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Gems {

    // What the gems' effects are put together with: pieces of the game's own, and the turns that make each fit its gem.
    internal static class Pieces {
        internal static readonly Color GreenLight = new Color(0.15f, 0.9f, 0.3f);
        // Those of the ancient gems, on a weapon and on whom it marks.
        internal static readonly Color Pale = new Color(0.75f, 0.68f, 1.15f), Teal = new Color(0.55f, 1f, 0.8f), DeepTeal = new Color(0.02f, 0.45f, 0.35f), Hot = new Color(1f, 0.5f, 0.08f), Violet = new Color(0.75f, 0.4f, 1f), DeepViolet = new Color(0.25f, 0.03f, 0.6f);

        private const string LightningTrails = "attach/default/glow/Lightning";

        private static Transform holder;

        // Keeps effects that are only copied from asleep.
        internal static Transform Holder {
            get {
                if (holder == null) {
                    holder = new GameObject("VAE_Effects").transform;
                    holder.gameObject.SetActive(false);
                    Object.DontDestroyOnLoad(holder.gameObject);
                }
                return holder;
            }
        }

        internal static Transform Copy(Transform parent, string prefab, string path) {
            Transform original = PrefabManager.Instance.GetPrefab(prefab).transform.Find(path);
            Transform piece = Object.Instantiate(original, parent);
            piece.name = original.name;
            return piece;
        }

        // Starts particles anywhere along a line, this far from it or closer.
        internal static void Around(ParticleSystem particles, float radius, float length, float from = 0f) {
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.ConeVolume;
            shape.position = Vector3.forward * from;
            shape.scale = Vector3.one;
            shape.angle = 0f;
            shape.length = length;
            shape.radius = radius;
            shape.radiusThickness = 0.3f;
        }

        internal static void Rate(ParticleSystem particles, float rate) {
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = rate;
        }

        internal static void Move(ParticleSystem particles, float along, float outward, float turnFrom, float turnTo) {
            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.z = along;
            velocity.radial = outward;
            // The three have to be given in the same form.
            velocity.orbitalX = velocity.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.orbitalZ = new ParticleSystem.MinMaxCurve(turnFrom, turnTo);
        }

        // The lightning's trails add light, where the blood's cover what is behind them.
        internal static void LightTrails(ParticleSystem particles) {
            particles.GetComponent<ParticleSystemRenderer>().trailMaterial =
                PrefabManager.Instance.GetPrefab("SwordNiedhoggLightning").transform.Find(LightningTrails).GetComponent<ParticleSystemRenderer>().trailMaterial;
        }

        // The spores' material and the rings' take their colors from here instead of from the particles: the middle's and the rim's.
        internal static void Shine(ParticleSystem particles, Color from, Color to) {
            ParticleSystem.CustomDataModule data = particles.customData;
            data.SetColor(ParticleSystemCustomData.Custom1, Turning(from, to));
            data.SetColor(ParticleSystemCustomData.Custom2, Turning(from, to * 0.3f));
        }

        // The game's blue fire in earthspirit's green.
        internal static void GreenFire(ParticleSystem flames) => Shine(flames, new Color(0.4f, 2.4f, 0.35f), new Color(0.03f, 0.55f, 0.12f));

        private static Gradient Turning(Color from, Color to) {
            Gradient gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        internal static Gradient FadeInAndOut() {
            Gradient gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        internal static void Glow(ParticleSystem particles, Color color) {
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = new Material(renderer.sharedMaterial);
            renderer.sharedMaterial.SetColor("_EmissionColor", color);
        }
    }
}
