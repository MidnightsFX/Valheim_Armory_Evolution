using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;
using ValheimAutoTest;

namespace VAEAutoTest {

    // Records what the game shows and sounds like: numbered pictures and a wave file, in step with each other however
    // long a picture takes. ArtSource/make_film.py puts them together.
    internal static class Film {
        private const int PerSecond = 30, Wide = 1280, High = 720;

        internal static IEnumerator Record(string name, Vector3 from, Vector3 at, float seconds, IEnumerator scene) {
            string folder = Path.Combine(AutoTest.ShotDir, name);
            Directory.CreateDirectory(folder);
            GameCamera camera = GameCamera.instance;
            camera.enabled = false;
            GameObject[] texts = { Hud.instance.m_rootObject, EnemyHud.instance.gameObject, MessageHud.instance.gameObject };
            foreach (GameObject text in texts) { text.SetActive(false); }
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            RenderTexture small = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Texture2D picture = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            List<float> sound = new List<float>();

            Time.captureFramerate = PerSecond;
            AudioRenderer.Start();
            Player.m_localPlayer.StartCoroutine(scene);
            for (int frame = 0; frame < seconds * PerSecond; frame++) {
                yield return new WaitForEndOfFrame();
                // The harness holds the game silent. Nothing is heard while this records either way.
                AudioListener.volume = 1f;
                using (NativeArray<float> samples = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * Channels, Allocator.Temp)) {
                    if (AudioRenderer.Render(samples)) { sound.AddRange(samples.ToArray()); }
                }
                Texture2D screen = ScreenCapture.CaptureScreenshotAsTexture();
                Graphics.Blit(screen, small);
                RenderTexture.active = small;
                picture.ReadPixels(new Rect(0f, 0f, Wide, High), 0, 0);
                RenderTexture.active = null;
                Object.Destroy(screen);
                File.WriteAllBytes(Path.Combine(folder, $"{frame:0000}.jpg"), picture.EncodeToJPG(92));
            }
            AudioRenderer.Stop();
            Time.captureFramerate = 0;
            Save(Path.Combine(folder, "sound.wav"), sound);
            Object.Destroy(small);
            Object.Destroy(picture);
            foreach (GameObject text in texts) { text.SetActive(true); }
            camera.enabled = true;
            AutoTest.Log($"film {name}: {seconds:0.#} s, {sound.Count / Channels / (float)AudioSettings.outputSampleRate:0.#} s of sound");
        }

        private static int Channels => AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;

        private static void Save(string path, List<float> sound) {
            using (BinaryWriter file = new BinaryWriter(File.Create(path))) {
                int rate = AudioSettings.outputSampleRate, bytes = sound.Count * 2;
                file.Write("RIFF".ToCharArray()); file.Write(36 + bytes); file.Write("WAVEfmt ".ToCharArray());
                file.Write(16); file.Write((short)1); file.Write((short)Channels); file.Write(rate); file.Write(rate * Channels * 2); file.Write((short)(Channels * 2)); file.Write((short)16);
                file.Write("data".ToCharArray()); file.Write(bytes);
                foreach (float sample in sound) { file.Write((short)(Mathf.Clamp(sample, -1f, 1f) * short.MaxValue)); }
            }
        }
    }
}
