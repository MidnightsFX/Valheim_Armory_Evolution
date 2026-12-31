using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace ValheimArmoryEvolution.modules.Forging {

    // The game's own picture, small enough that stretching it blurs it. Sits on the game's camera after its effects while the
    // window is open.
    internal class Backdrop : MonoBehaviour {
        private RenderTexture small, soft;

        internal Texture Picture => soft;

        // How much of the picture to let through: less of a bright sky or snow, which would drown the words on it.
        private const float Most = 0.34f, Brightest = 0.06f;
        internal float Share { get; private set; } = 0.15f;
        private float wanted = -1f, asked;
        private bool waiting, settled;

        private void Measure() {
            if (wanted >= 0f) { (Share, settled) = (settled ? Mathf.MoveTowards(Share, wanted, Time.unscaledDeltaTime * 0.3f) : wanted, true); }
            if (waiting || Time.unscaledTime < asked + 0.25f || SystemInfo.supportsAsyncGPUReadback == false) { return; }
            (waiting, asked) = (true, Time.unscaledTime);
            AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, answer => {
                waiting = false;
                if (answer.hasError) { return; }
                float[] light = answer.GetData<Color32>().Where((_, i) => i % 7 == 0).Select(pixel => ((Color)pixel).linear).Select(color => color.r * 0.21f + color.g * 0.72f + color.b * 0.07f).OrderBy(one => one).ToArray();
                wanted = Mathf.Min(Most, Brightest / Mathf.Max(0.001f, light[light.Length * 9 / 10]));
            });
        }

        internal static Backdrop Add() => GameCamera.instance == null ? null : GameCamera.instance.gameObject.AddComponent<Backdrop>();

        private void OnRenderImage(RenderTexture from, RenderTexture to) {
            Graphics.Blit(from, to);
            int width = from.width / 16, height = from.height / 16;
            if (small == null || small.width != width || small.height != height) {
                Release();
                small = new RenderTexture(width, height, 0) { wrapMode = TextureWrapMode.Clamp };
                soft = new RenderTexture(width * 4, height * 4, 0) { wrapMode = TextureWrapMode.Clamp };
            }
            RenderTexture last = from;
            for (int step = 2; step <= 8; step *= 2) {
                RenderTexture next = RenderTexture.GetTemporary(from.width / step, from.height / step, 0);
                Graphics.Blit(last, next);
                if (last != from) { RenderTexture.ReleaseTemporary(last); }
                last = next;
            }
            Graphics.Blit(last, small);
            RenderTexture.ReleaseTemporary(last);
            RenderTexture twice = RenderTexture.GetTemporary(width * 2, height * 2, 0);
            Graphics.Blit(small, twice);
            Graphics.Blit(twice, soft);
            RenderTexture.ReleaseTemporary(twice);
            Measure();
        }

        private void Release() {
            foreach (RenderTexture texture in new[] { small, soft }) {
                if (texture == null) { continue; }
                texture.Release();
                Destroy(texture);
            }
        }

        private void OnDestroy() => Release();
    }
}
