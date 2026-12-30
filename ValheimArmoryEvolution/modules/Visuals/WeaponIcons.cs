using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Draws the icons of builds and of the mod's own items and pieces, one a frame. Until its turn comes each shows the icon
    // of what it was cloned from.
    internal class WeaponIcons : MonoBehaviour {
        private const int Size = 128;
        // The layer Jotunn draws item icons on; nothing in the world uses it.
        private const int Layer = 31;
        // Next to flat. The game's shaders do not work with an orthographic camera.
        private const float FieldOfView = 0.5f;

        // Below the world, out of reach of its torches and of the probes that give metal the game's sky to reflect.
        private static readonly Vector3 studio = new Vector3(0f, -2000f, 0f);
        // Together these make the game's own weapons come out as bright as in its icons. From straight ahead, flat polished metal
        // would throw the light back into the camera and come out white.
        private static readonly Quaternion light = Quaternion.Euler(50f, 210f, 0f);
        private const float LightPower = 1.2f, SkyBottom = 0.2f, SkyTop = 0.6f;
        private static readonly Color ambient = new Color(0.3f, 0.3f, 0.3f);
        // The brightness that is shown as full white.
        private const float White = 4f;

        private static readonly Queue<(Action<Sprite> Show, Func<Sprite> Draw)> waiting = new Queue<(Action<Sprite>, Func<Sprite>)>();
        private static readonly Dictionary<WeaponType, GameObject> models = new Dictionary<WeaponType, GameObject>();
        private static Camera lens;

        internal static event Action Drawn;

        // Only for weapons that are seen somewhere: what the forge window compares and clicks through needs none.
        internal static void Request(CompiledWeapon weapon) {
            if (weapon.HasIcon) { return; }
            weapon.HasIcon = true;
            Request(weapon.Shared, () => Draw(weapon.Build));
        }

        internal static void RequestItem(ItemDrop.ItemData.SharedData shared, GameObject looks, IconView view = null) => Request(shared, () => Draw(looks, view ?? IconView.Bar));

        internal static void RequestPiece(GameObject piece, GameObject looks) {
            Request(icon => {
                piece.GetComponent<Piece>().m_icon = icon;
                if (piece.TryGetComponent(out CraftingStation station)) { station.m_icon = icon; }
            }, () => Draw(looks, IconView.Piece));
        }

        private static void Request(ItemDrop.ItemData.SharedData shared, Func<Sprite> draw) => Request(icon => shared.m_icons[0] = icon, draw);

        private static void Request(Action<Sprite> show, Func<Sprite> draw) {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) { waiting.Enqueue((show, draw)); }
        }

        private void Update() {
            if (waiting.Count == 0 || WeaponItems.Ready == false) { return; }
            (Action<Sprite> show, Func<Sprite> draw) = waiting.Dequeue();
            show(draw());
            Drawn?.Invoke();
        }

        private static Sprite Draw(WeaponBuild build) {
            if (models.TryGetValue(build.Type, out GameObject model) == false) {
                GameObject holder = new GameObject("VAE_IconModel");
                holder.SetActive(false);
                DontDestroyOnLoad(holder);
                models[build.Type] = model = Instantiate(WeaponItems.Prefab(build.Type, PartMaterial.Iron).transform.Find("attach").gameObject, holder.transform);
            }
            model.GetComponent<WeaponAssembler>().Show(build, bare: true);
            foreach (WeaponAssembler weapon in model.GetComponentsInChildren<WeaponAssembler>(true)) {
                // Only its parts, the frame some sit on, and the second of a pair.
                Transform frame = weapon.Part(0).transform.parent;
                foreach (Transform child in weapon.transform) {
                    if (child.GetComponent<MeshRenderer>() == null && child.GetComponent<WeaponAssembler>() == null && child != frame) { child.gameObject.SetActive(false); }
                }
            }
            return Draw(model, build.Dual ? build.Definition.DualIcon : build.Definition.Icon(build.Lead.Style));
        }

        private static Camera Lens() {
            GameObject room = new GameObject("VAE_IconStudio");
            room.transform.position = studio;
            DontDestroyOnLoad(room);
            room.SetActive(false);

            Camera camera = new GameObject("camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(room.transform, false);
            // The poses turn the side to show towards the far end of Z.
            camera.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << Layer;
            camera.fieldOfView = FieldOfView;
            camera.farClipPlane = 1000f;
            camera.allowHDR = true;

            Light lamp = new GameObject("light", typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(room.transform, false);
            lamp.transform.rotation = light;
            lamp.type = LightType.Directional;
            lamp.cullingMask = 1 << Layer;
            lamp.intensity = LightPower;

            ReflectionProbe probe = new GameObject("sky", typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();
            probe.transform.SetParent(room.transform, false);
            probe.mode = ReflectionProbeMode.Custom;
            probe.size = Vector3.one * 20f;
            probe.customBakedTexture = Sky();
            return camera;
        }

        private static Sprite Draw(GameObject item, IconView view) {
            if (lens == null) { lens = Lens(); }
            GameObject copy = Instantiate(item, studio, view.Pose);
            foreach (Hangings hangings in copy.GetComponentsInChildren<Hangings>(true)) { hangings.Settle(); }
            foreach (Transform part in copy.GetComponentsInChildren<Transform>(true)) { part.gameObject.layer = Layer; }
            (Vector3 middle, float across) = view.Frame(copy, lens.transform);
            foreach (BowDraw bow in copy.GetComponentsInChildren<BowDraw>(true)) { bow.Thicken(across / Size); }
            lens.transform.position = middle + Vector3.forward * (across / 2f / Mathf.Tan(FieldOfView / 2f * Mathf.Deg2Rad));

            // The world's fog would hide the item from a camera this far back, and its sun and ambient light reach every place.
            bool fog = RenderSettings.fog;
            AmbientMode skyMode = RenderSettings.ambientMode;
            Color sky = RenderSettings.ambientLight;
            Light[] suns = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(sun => sun.type == LightType.Directional && sun.enabled).ToArray();
            RenderTexture before = RenderTexture.active;
            RenderTexture drawn = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGBHalf);
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            foreach (Light sun in suns) { sun.enabled = false; }
            Texture2D raw = new Texture2D(Size, Size, TextureFormat.RGBAHalf, false, linear: true);
            try {
                lens.transform.parent.gameObject.SetActive(true);
                lens.targetTexture = drawn;
                lens.Render();
                RenderTexture.active = drawn;
                raw.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0);
                // Inventory slots show icons at a fraction of this size, where a thin blade breaks up without mipmaps.
                Texture2D icon = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
                Color[] pixels = raw.GetPixels();
                for (int i = 0; i < pixels.Length; i++) { pixels[i] = Developed(pixels[i], view.Exposure); }
                icon.SetPixels(pixels);
                icon.Apply(updateMipmaps: true, makeNoLongerReadable: true);
                return Sprite.Create(icon, new Rect(0f, 0f, Size, Size), Vector2.one / 2f);
            } finally {
                lens.targetTexture = null;
                lens.transform.parent.gameObject.SetActive(false);
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(drawn);
                RenderSettings.fog = fog;
                RenderSettings.ambientMode = skyMode;
                RenderSettings.ambientLight = sky;
                foreach (Light sun in suns) { sun.enabled = true; }
                DestroyImmediate(copy);
                Destroy(raw);
            }
        }

        // A plain sky for metal to reflect, lighter towards the top.
        private static Cubemap Sky() {
            const int size = 16;
            Cubemap sky = new Cubemap(size, TextureFormat.RGBAHalf, mipChain: true);
            for (CubemapFace face = CubemapFace.PositiveX; face <= CubemapFace.NegativeZ; face++)
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) {
                float across = (x + 0.5f) / size * 2f - 1f, down = (y + 0.5f) / size * 2f - 1f;
                float up = face == CubemapFace.PositiveY ? 1f : face == CubemapFace.NegativeY ? -1f : -down;
                float shade = Mathf.Lerp(SkyBottom, SkyTop, up / Mathf.Sqrt(1f + across * across + down * down) / 2f + 0.5f);
                sky.SetPixel(face, x, y, new Color(shade, shade, shade));
            }
            sky.Apply();
            return sky;
        }

        // Highlights are far brighter than an icon can show. Brought down by their brightest channel they keep their color.
        private static Color Developed(Color seen, float exposure) {
            float peak = Mathf.Max(seen.r, seen.g, seen.b), lit = peak * exposure;
            float shown = Mathf.Min(lit * (1f + lit / (White * White)) / (1f + lit), 1f);
            Color color = peak > 0f ? (seen * (shown / peak)).gamma : Color.clear;
            color.a = Mathf.Clamp01(seen.a);
            return color;
        }
    }
}
