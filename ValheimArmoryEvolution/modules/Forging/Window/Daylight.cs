using System;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Forging {

    // The light of a clear morning while this lasts. The game's sun reaches the table as well, and at night or in rain it would
    // leave what is burnt into the wood too dark to read.
    internal sealed class Daylight : IDisposable {
        private static readonly int sunColor = Shader.PropertyToID("_SunColor"), sunWay = Shader.PropertyToID("_SunDir"), ambientColor = Shader.PropertyToID("_AmbientColor"), wetness = Shader.PropertyToID("_Wet");
        private static readonly Color morning = new Color(1f, 0.772f, 0.484f), sky = new Color(0.463f, 0.574f, 0.706f);
        private static readonly Quaternion slanting = Quaternion.Euler(42.26f, 335.32f, 72.83f);
        private const float Strength = 1.7f;

        private readonly Light sun;
        private readonly Color color, ambient;
        private readonly float intensity, wet;
        private readonly Quaternion way;
        private readonly bool fog;

        internal Daylight() {
            sun = EnvMan.instance.m_dirLight;
            (color, intensity, way) = (sun.color, sun.intensity, sun.transform.rotation);
            (ambient, fog, wet) = (RenderSettings.ambientLight, RenderSettings.fog, Shader.GetGlobalFloat(wetness));
            Set(morning, Strength, slanting, sky, false, 0f);
        }

        public void Dispose() => Set(color, intensity, way, ambient, fog, wet);

        private void Set(Color shine, float strength, Quaternion turned, Color around, bool misty, float rain) {
            (sun.color, sun.intensity, sun.transform.rotation) = (shine, strength, turned);
            (RenderSettings.ambientLight, RenderSettings.fog) = (around, misty);
            // The game's shaders read these as well as the light itself.
            Shader.SetGlobalColor(sunColor, shine * strength);
            Shader.SetGlobalVector(sunWay, -(turned * Vector3.forward));
            Shader.SetGlobalColor(ambientColor, around);
            Shader.SetGlobalFloat(wetness, rain);
        }
    }
}
