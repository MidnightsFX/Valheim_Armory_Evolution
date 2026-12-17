using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Parts {

    // Draws the icons of builds and of the mod's own items, one a frame. Until its turn comes an item shows the icon of what
    // it was cloned from.
    internal class WeaponIcons : MonoBehaviour {
        private const int Size = 128;
        // The layer Jotunn draws item icons on; nothing in the world uses it.
        private const int Layer = 31;
        // Next to flat. The game's shaders do not work with an orthographic camera.
        private const float FieldOfView = 0.5f;

        // The whole weapon, pointing to the top right with its flat side to the viewer, like the game's swords.
        private static readonly Quaternion pose = Quaternion.Euler(0f, 0f, 45f) * Quaternion.Euler(-90f, 0f, 0f);
        // The game comes close to the head of an axe, its edge to the right, and lets the haft run out of the picture.
        private static readonly Quaternion axePose = Quaternion.Euler(0f, 0f, 37f) * Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 180f);
        // The same for a mace, at the game's steeper slant.
        private static readonly Quaternion macePose = Quaternion.Euler(0f, 0f, 45f) * Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 180f);
        // The back of the hand, knuckles up, and turned a little to show how far it stands off.
        private static readonly Quaternion fistPose = Quaternion.Euler(0f, 0f, 45f) * Quaternion.LookRotation(Vector3.right, Vector3.forward) * Quaternion.Euler(35f, 0f, 0f);
        // A shield face on, turned a little to show its rim.
        private static readonly Quaternion shieldTurn = Quaternion.Euler(0f, 15f, 0f);
        // Spikes do not reach the corners of their box, so the box may be larger than the picture.
        private const float HeadShare = 0.9f, SpikedShare = 1.35f;
        // How far up and to the right of the middle the head sits, as a share of the picture.
        private static readonly Vector3 headAt = new Vector3(0.03f, 0.04f, 0f);
        // How many metres of a spear or atgeir the picture is wide, and where its tip is.
        private const float SpearAcross = 0.75f;
        private static readonly Vector3 tipAt = new Vector3(0.42f, 0.42f, 0f);
        // Long side to the viewer and seen a little from above, like the game's bars.
        private static readonly Quaternion barPose = Quaternion.Euler(22f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f);

        // Corner to corner like the game's bows, the upper tip to the top right and the string above, turned a little to show the
        // limbs' faces as well as their curve.
        private static readonly Quaternion bowPose = Quaternion.AngleAxis(35f, new Vector3(-1f, 1f, 0f)) * Quaternion.LookRotation(new Vector3(-1f, 1f, 0f), new Vector3(-1f, -1f, 0f));

        // Seen from above, as the game draws its crossbows: the nose to the top right, turned a little to show the side of the stock.
        private static readonly Quaternion crossbowPose = Quaternion.AngleAxis(30f, new Vector3(-1f, 1f, 0f)) * Quaternion.LookRotation(new Vector3(-1f, 1f, 0f), Vector3.forward);

        // Below the world, out of reach of its torches and of the probes that give metal the game's sky to reflect.
        private static readonly Vector3 studio = new Vector3(0f, -2000f, 0f);
        // Together these make the game's own weapons come out as bright as in its icons. From straight ahead, flat polished metal
        // would throw the light back into the camera and come out white.
        private static readonly Quaternion light = Quaternion.Euler(50f, 210f, 0f);
        private const float LightPower = 1.2f, SkyBottom = 0.2f, SkyTop = 0.6f;
        private static readonly Color ambient = new Color(0.3f, 0.3f, 0.3f);
        // The brightness that is shown as full white.
        private const float White = 4f;

        private static readonly Queue<(ItemDrop.ItemData.SharedData Shared, Func<Sprite> Draw)> waiting = new Queue<(ItemDrop.ItemData.SharedData, Func<Sprite>)>();
        private static readonly Dictionary<WeaponType, GameObject> models = new Dictionary<WeaponType, GameObject>();
        private static Camera lens;

        internal static void Request(CompiledWeapon weapon) => Request(weapon.Shared, () => Draw(weapon.Build));

        internal static void RequestBar(ItemDrop.ItemData.SharedData shared, GameObject bar) => Request(shared, () => Draw(bar, barPose, Whole));

        private static void Request(ItemDrop.ItemData.SharedData shared, Func<Sprite> draw) {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) { waiting.Enqueue((shared, draw)); }
        }

        private void Update() {
            if (waiting.Count == 0 || WeaponItems.Ready == false) { return; }
            (ItemDrop.ItemData.SharedData shared, Func<Sprite> draw) = waiting.Dequeue();
            shared.m_icons[0] = draw();
        }

        private static Sprite Draw(WeaponBuild build) {
            if (models.TryGetValue(build.Type, out GameObject model) == false) {
                GameObject holder = new GameObject("VAE_IconModel");
                holder.SetActive(false);
                DontDestroyOnLoad(holder);
                models[build.Type] = model = Instantiate(WeaponItems.Prefab(build.Type, Metal.Iron).transform.Find("attach").gameObject, holder.transform);
                // A bow's or a crossbow's parts sit on a frame of their own, which has no renderer itself.
                foreach (Transform child in model.transform) {
                    if (child.GetComponent<MeshRenderer>() == null && child.name != "bow" && child.name != "crossbow") { child.gameObject.SetActive(false); }
                }
            }
            model.GetComponent<WeaponAssembler>().Show(build, bare: true);
            return build.Type switch {
                WeaponType.Axe or WeaponType.Battleaxe => Draw(model, axePose, weapon => Head(weapon, HeadShare)),
                WeaponType.Sledge => Draw(model, macePose, weapon => Head(weapon, HeadShare)),
                WeaponType.Mace => Draw(model, macePose, weapon => Head(weapon, PartCatalog.Styles(PartKind.MaceHead)[build.Lead.Style] == "SpikedMace" ? SpikedShare : HeadShare)),
                WeaponType.Fist => Draw(model, fistPose, Whole),
                WeaponType.Spear or WeaponType.Atgeir => Draw(model, pose, Point),
                _ when PartCatalog.IsShield(build.Type) => Draw(model, shieldTurn * Quaternion.Inverse(WeaponAssembler.Facing(build.Type)), Whole),
                _ when PartCatalog.IsBow(build.Type) => Draw(model, bowPose * Quaternion.Inverse(WeaponAssembler.BowFrame), Whole),
                _ when PartCatalog.IsCrossbow(build.Type) => Draw(model, crossbowPose, Whole),
                _ => Draw(model, pose, Whole),
            };
        }

        // The middle of a picture and how far it reaches across.
        private static (Vector3 Middle, float Across) Whole(GameObject item) {
            Bounds bounds = default;
            foreach (MeshRenderer part in item.GetComponentsInChildren<MeshRenderer>()) {
                if (bounds.size == Vector3.zero) { bounds = part.bounds; } else { bounds.Encapsulate(part.bounds); }
            }
            return (bounds.center, Mathf.Max(bounds.size.x, bounds.size.y) * 0.92f + 0.09f);
        }

        private static (Vector3 Middle, float Across) Head(GameObject weapon, float share) {
            Bounds bounds = weapon.GetComponent<WeaponAssembler>().Part(0).bounds;
            float across = Mathf.Max(bounds.size.x, bounds.size.y) / share;
            return (bounds.center - lens.transform.TransformDirection(headAt) * across, across);
        }

        // All spears and atgeirs at one scale, so a long head also looks long.
        private static (Vector3 Middle, float Across) Point(GameObject weapon) {
            Vector3 tip = weapon.transform.TransformPoint(Vector3.forward * weapon.GetComponent<WeaponAssembler>().Tip);
            return (tip - lens.transform.TransformDirection(tipAt) * SpearAcross, SpearAcross);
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

        private static Sprite Draw(GameObject item, Quaternion rotation, Func<GameObject, (Vector3 Middle, float Across)> frame) {
            if (lens == null) { lens = Lens(); }
            GameObject copy = Instantiate(item, studio, rotation);
            foreach (Transform part in copy.GetComponentsInChildren<Transform>(true)) { part.gameObject.layer = Layer; }
            (Vector3 middle, float across) = frame(copy);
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
                icon.SetPixels(raw.GetPixels().Select(Developed).ToArray());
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
        private static Color Developed(Color seen) {
            float peak = Mathf.Max(seen.r, seen.g, seen.b);
            float shown = Mathf.Min(peak * (1f + peak / (White * White)) / (1f + peak), 1f);
            Color color = peak > 0f ? (seen * (shown / peak)).gamma : Color.clear;
            color.a = Mathf.Clamp01(seen.a);
            return color;
        }
    }
}
