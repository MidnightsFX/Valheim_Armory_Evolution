using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Visuals;
using ValheimArmoryEvolution.modules.Weapons;
using static ValheimArmoryEvolution.modules.Gems.Pieces;

namespace ValheimArmoryEvolution.modules.Gems {

    // What a gem from the Ashlands or the Deep North puts round a blade or a head: a glowing shell, particles and for
    // most a light.
    //
    // Bloodstone, iolite and jade wear what the game puts on its own Nidhogg with that stone, and the orbs the fire and
    // lightning of its gold swords. It has no weapons with the ancient gems, so theirs are made up of the same pieces, each
    // after what its gem does. All are laid out along a blade and fitted to a head afterwards.
    internal static class GemAura {
        // The game's effects are made for the Nidhogg's blade: where that starts on its model, and how long it is.
        private static readonly Vector3 niedhoggShoulder = new Vector3(0f, 0.33f, 0f);
        private const float NiedhoggLength = 0.94f;
        // That model's blade points along Y, ours along Z.
        private static readonly Quaternion turned = Quaternion.Euler(90f, 0f, 0f);
        // From along the weapon to along a head that lies across it.
        private static readonly Quaternion sideways = Quaternion.Euler(0f, 90f, 0f);

        private const string OnBlade = "attach/default/glow";
        private static readonly int colorId = Shader.PropertyToID("_Color");

        private static readonly string[] fire = { "fx_Torch_Basic", "flames" };

        private static readonly Dictionary<Gem, GameObject> patterns = new Dictionary<Gem, GameObject>();

        internal static bool Has(Gem gem) => gem >= Gem.Bloodstone && gem != Gem.Thunderstone;

        // Between two heights on a blade or head; null for a gem without one. around: a head on a haft, which what does not wind
        // along the weapon gathers round, as it does on the game's own axes with these gems. across: that head is long to both
        // sides of its haft, so what winds goes round the head from one end to the other.
        internal static GameObject AddTo(Transform lead, Gem gem, Mesh shell, float from, float to, Bounds? around = null, bool across = false) {
            if (Has(gem) == false) { return null; }

            GameObject aura = Object.Instantiate(PatternOf(gem), lead, false);
            aura.GetComponent<MeshFilter>().sharedMesh = shell;
            float scale = (to - from) / NiedhoggLength;
            foreach (Transform piece in aura.transform) {
                if (across && around is Bounds bar && piece.TryGetComponent(out ParticleSystem winding) && Winds(winding)) {
                    float size = bar.size.x / NiedhoggLength;
                    piece.localPosition = sideways * piece.localPosition * size + new Vector3(bar.min.x, bar.center.y, bar.center.z);
                    piece.localRotation = sideways * piece.localRotation;
                    piece.localScale *= size;
                    continue;
                }
                piece.localPosition = piece.localPosition * scale + Vector3.forward * from;
                piece.localScale *= scale;
                if (around is Bounds head) { Gather(piece, head, scale, gem == Gem.Thunderblood ? 0.3f : 0.6f); }
                // The game's fire has flames of one size on a sword and on a greatsword; grown, they burn white.
                if (scale > 1f && fire.Contains(piece.name)) {
                    ParticleSystem.MainModule main = piece.GetComponent<ParticleSystem>().main;
                    main.scalingMode = ParticleSystemScalingMode.Shape;
                }
            }
            aura.layer = lead.gameObject.layer;
            return OnLayer(aura);
        }

        // The game's glows die away towards one end of their texture: bloodstone's where it starts, the others' where it ends. A
        // hammer's shell has the start on its faces, so that the glow fades out towards them, and is turned round for the others.
        private static readonly Dictionary<Mesh, Mesh> turnedShells = new Dictionary<Mesh, Mesh>();

        internal static Mesh Shell(PartModel shell, Gem gem) {
            if (shell.HasMark("fades") == false || gem == Gem.Bloodstone || gem == Gem.AncientBlack) { return shell.Mesh; }
            if (turnedShells.TryGetValue(shell.Mesh, out Mesh other) == false) {
                turnedShells[shell.Mesh] = other = Object.Instantiate(shell.Mesh);
                Vector2[] uv = other.uv;
                for (int i = 0; i < uv.Length; i++) { uv[i].y = 1f - uv[i].y; }
                other.uv = uv;
            }
            return other;
        }

        // Up both limbs of a bow from the end of its grip to its nocks: a shell over each limb, and what starts along a blade
        // started on that shell instead, so it follows the limb's curve and its bend. A bow's lower limb is its upper one
        // turned half round about the way it faces, so both take the upper one's shell. shells: what the bow bends as it is drawn.
        internal static GameObject AddToBow(Transform frame, Gem gem, Mesh shell, float from, Vector3 top, out MeshFilter[] shells) {
            GameObject aura = new GameObject("aura") { layer = frame.gameObject.layer };
            aura.transform.SetParent(frame, false);
            shells = new MeshFilter[2];
            for (int side = 0; side < 2; side++) {
                GameObject limb = new GameObject(side == 0 ? "upper" : "lower", typeof(MeshFilter), typeof(MeshRenderer)) { layer = aura.layer };
                limb.transform.SetParent(aura.transform, false);
                limb.transform.localRotation = side == 0 ? Quaternion.identity : Quaternion.AngleAxis(180f, Vector3.up);
                shells[side] = limb.GetComponent<MeshFilter>();
                shells[side].sharedMesh = shell;
                limb.GetComponent<MeshRenderer>().sharedMaterial = PatternOf(gem).GetComponent<MeshRenderer>().sharedMaterial;
                Line(limb, gem, top.normalized * from, top);
            }
            return OnLayer(aura);
        }

        // A crossbow's shell covers every limb of its prod, and each limb has lines of its own from its root to its tip. Each
        // line's sparks spread over the whole shell, so a prod of four limbs is as thick with them as one of two.
        internal static GameObject AddToCrossbow(Transform frame, Gem gem, PartModel shell, out MeshFilter[] shells) {
            GameObject aura = new GameObject("aura", typeof(MeshFilter), typeof(MeshRenderer)) { layer = frame.gameObject.layer };
            aura.transform.SetParent(frame, false);
            shells = new[] { aura.GetComponent<MeshFilter>() };
            shells[0].sharedMesh = shell.Mesh;
            aura.GetComponent<MeshRenderer>().sharedMaterial = PatternOf(gem).GetComponent<MeshRenderer>().sharedMaterial;
            for (int i = 0; shell.HasMark($"root_{i}"); i++) { Line(aura, gem, shell.Mark($"root_{i}"), shell.Mark($"tip_{i}")); }
            return OnLayer(aura);
        }

        private static GameObject PatternOf(Gem gem) {
            if (patterns.TryGetValue(gem, out GameObject pattern) == false) { patterns[gem] = pattern = Pattern(gem); }
            return pattern;
        }

        // What an aura has beside its shell, along one limb from its root to its tip.
        private static void Line(GameObject limb, Gem gem, Vector3 root, Vector3 tip) {
            float scale = (tip - root).magnitude / NiedhoggLength;
            Transform line = new GameObject("line").transform;
            line.SetParent(limb.transform, false);
            line.SetLocalPositionAndRotation(root, Quaternion.LookRotation(tip - root, Vector3.up));
            foreach (Transform original in PatternOf(gem).transform) {
                Transform piece = Object.Instantiate(original, line, false);
                piece.name = original.name;
                piece.localPosition *= scale;
                piece.localScale *= scale;
                if (piece.TryGetComponent(out ParticleSystem particles)) { OnShell(particles, limb.GetComponent<MeshRenderer>()); }
            }
        }

        private static GameObject OnLayer(GameObject aura) {
            foreach (Transform piece in aura.GetComponentsInChildren<Transform>(true)) { piece.gameObject.layer = aura.layer; }
            return aura;
        }

        // Ribbons, which start from a ring at one end of the blade, and what circles it.
        private static bool Winds(ParticleSystem particles) => particles.shape.shapeType == ParticleSystemShapeType.Circle
            || particles.velocityOverLifetime.enabled && particles.velocityOverLifetime.orbitalZ.constantMax != 0f;

        private static void OnShell(ParticleSystem particles, MeshRenderer shell) {
            ParticleSystem.ShapeModule shape = particles.shape;
            // Lightning and spores shoot from a cone at the grip. They and what winds keep to the line from grip to tip as to a
            // blade, since started on the shell they would fly off it, or circle something to one side of the limb.
            if (shape.shapeType == ParticleSystemShapeType.Cone || Winds(particles)) { return; }
            shape.shapeType = ParticleSystemShapeType.MeshRenderer;
            shape.meshRenderer = shell;
            shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
            shape.position = Vector3.zero;
            shape.rotation = Vector3.zero;
            shape.scale = Vector3.one;
        }

        private static void Gather(Transform piece, Bounds head, float scale, float crowd) {
            if (piece.TryGetComponent(out ParticleSystem particles) == false) {
                piece.localPosition = head.center;
                return;
            }
            ParticleSystem.ShapeModule shape = particles.shape;
            // Ribbons, which start from a ring at one end of the weapon.
            if (shape.shapeType == ParticleSystemShapeType.Circle) { return; }
            piece.localPosition = new Vector3(head.center.x, head.center.y, head.min.z);
            shape.shapeType = ParticleSystemShapeType.ConeVolume;
            shape.angle = 0f;
            shape.length = head.size.z / scale;
            shape.scale = new Vector3(1f + head.extents.x / scale / shape.radius, 1f + head.extents.y / scale / shape.radius, 1f);
            // With so little room they crowd, and what runs up a blade would shoot out over the head.
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTimeMultiplier *= crowd;
            float share = head.size.z / scale / NiedhoggLength;
            ParticleSystem.MainModule main = particles.main;
            main.startSpeedMultiplier *= share;
            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.zMultiplier *= share;
        }

        private static GameObject Pattern(Gem gem) {
            GameObject aura = new GameObject("aura", typeof(MeshFilter), typeof(MeshRenderer));
            aura.transform.SetParent(Holder, false);
            switch (gem) {
                case Gem.AncientBlack: Mist(aura.transform); break;
                case Gem.AncientGreen: Siphon(aura.transform); break;
                case Gem.AncientOrange: Sunder(aura.transform); break;
                case Gem.AncientPurple: Gravity(aura.transform); break;
                case Gem.Frostfire: Frostfire(aura.transform); break;
                case Gem.Thunderblood: Thunderblood(aura.transform); break;
                case Gem.Earthspirit: Earthspirit(aura.transform); break;
                default:
                    Transform glow = PrefabManager.Instance.GetPrefab(Wearer(gem)).transform.Find(OnBlade);
                    aura.GetComponent<MeshRenderer>().sharedMaterial = glow.GetComponent<MeshRenderer>().sharedMaterial;
                    foreach (Transform piece in glow) { Take(aura.transform, gem, piece.name); }
                    if (gem == Gem.Iolite) {
                        // The game's clouds move with its sword.
                        ParticleSystem.MainModule clouds = aura.transform.Find("Clouds").GetComponent<ParticleSystem>().main;
                        clouds.simulationSpace = ParticleSystemSimulationSpace.World;
                    }
                    break;
            }
            return aura;
        }

        // Heavy black mist that pours off the blade and hangs where it was swung.
        private static void Mist(Transform aura) {
            Shell(aura, Gem.Bloodstone, new Color(0.02f, 0.015f, 0.035f));

            ParticleSystem mist = Take(aura, Gem.Iolite, "Clouds");
            ParticleSystem.MainModule main = mist.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.6f);
            main.startColor = new Color(0.04f, 0.035f, 0.06f, 0.4f);
            main.gravityModifier = 0.006f;
            Rate(mist, 32f);
            ParticleSystem.ColorOverLifetimeModule fade = mist.colorOverLifetime;
            fade.color = FadeInAndOut();

            ParticleSystem shreds = Take(aura, Gem.Bloodstone, "Swirls");
            main = shreds.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.01f, 0.01f, 0.02f), new Color(0.34f, 0.3f, 0.48f));

            // A pale haze behind it, without which nobody would see black mist at night.
            ParticleSystem haze = Take(aura, Gem.Jade, "Spores");
            main = haze.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            Rate(haze, 10f);
            Around(haze, 0.03f);
            Shine(haze, Pale, Color.black);
        }

        // Life drawn out of the air and wound down the blade into the hand.
        private static void Siphon(Transform aura) {
            Shell(aura, Gem.Jade, new Color(0.1f, 0.75f, 0.5f));

            ParticleSystem streams = Take(aura, Gem.Bloodstone, "Swirls");
            streams.transform.localPosition = new Vector3(0f, 0f, NiedhoggLength);
            ParticleSystem.MainModule main = streams.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 1.9f);
            main.startColor = new ParticleSystem.MinMaxGradient(DeepTeal, Teal);
            main.startSize = 0.03f;
            Rate(streams, 3f);
            Move(streams, along: -0.5f, outward: -0.04f, turnFrom: -5f, turnTo: -3f);
            LightTrails(streams);

            ParticleSystem motes = Take(aura, Gem.Jade, "Spores");
            main = motes.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.07f);
            Rate(motes, 22f);
            Around(motes, 0.28f);
            Move(motes, along: -0.15f, outward: -0.2f, turnFrom: -1.5f, turnTo: -0.5f);
            Shine(motes, DeepTeal * 2f, Teal * 5f);

            Light(aura, Gem.Jade, new Color(0.25f, 0.9f, 0.65f), 0.8f);
        }

        // Cracks of heat that snap open along the blade and throw off splinters.
        private static void Sunder(Transform aura) {
            Material shell = Shell(aura, Gem.Jade, new Color(1.3f, 0.32f, 0.02f));
            shell.SetFloat("_TexScale", 2.5f);
            shell.SetFloat("_ScrollSpeed", 0.3f);

            ParticleSystem cracks = OfGold(aura, "BloodLightning/VFX/Sparcs");
            ParticleSystem.MainModule main = cracks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            main.startColor = Hot;
            Rate(cracks, 9f);
            Around(cracks, 0.04f);
            Glow(cracks, new Color(3.2f, 0.9f, 0.05f));

            ParticleSystem splinters = Take(aura, Gem.Jade, "Spores_World");
            main = splinters.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.gravityModifier = 0.2f;
            Rate(splinters, 45f);
            Around(splinters, 0.03f);
            Shine(splinters, Hot * 7f, new Color(0.9f, 0.1f, 0f));
            ParticleSystem.LimitVelocityOverLifetimeModule drag = splinters.limitVelocityOverLifetime;
            drag.enabled = false;

            Light(aura, Gem.Iolite, new Color(1f, 0.42f, 0.08f), 1f);
        }

        // Everything near the blade circles it and falls in.
        private static void Gravity(Transform aura) {
            Shell(aura, Gem.Jade, new Color(0.3f, 0.04f, 0.75f));

            ParticleSystem rings = Take(aura, Gem.Bloodstone, "Swirls");
            ParticleSystem.MainModule main = rings.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.7f);
            main.startColor = new ParticleSystem.MinMaxGradient(DeepViolet, Violet);
            main.startSize = 0.02f;
            Rate(rings, 5f);
            Around(rings, 0.16f);
            Move(rings, along: 0f, outward: -0.12f, turnFrom: 7f, turnTo: 5f);
            LightTrails(rings);
            ParticleSystem.TrailModule trails = rings.trails;
            trails.minVertexDistance = 0.03f;

            ParticleSystem motes = Take(aura, Gem.Jade, "Spores");
            main = motes.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            Rate(motes, 26f);
            Around(motes, 0.34f);
            Move(motes, along: 0f, outward: -0.3f, turnFrom: 3f, turnTo: 1.5f);
            Shine(motes, DeepViolet, Violet * 6f);

            ParticleSystem dark = Take(aura, Gem.Iolite, "Clouds");
            main = dark.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
            main.startColor = new Color(0.09f, 0.03f, 0.2f, 0.7f);
            Rate(dark, 8f);
            ParticleSystem.ColorOverLifetimeModule fade = dark.colorOverLifetime;
            fade.color = FadeInAndOut();

            Light(aura, Gem.Jade, new Color(0.6f, 0.2f, 1f), 0.6f);
        }

        // Cold blue fire that turns violet as it dies.
        private static void Frostfire(Transform aura) {
            Shell(aura, Gem.Jade, new Color(0.08f, 0.5f, 1f));
            Flames(aura);
            Light(aura, Gem.Jade, new Color(0.09f, 0.66f, 0.86f), 0.8f);
        }

        // The same fire in green, with jade's spores in it.
        private static void Earthspirit(Transform aura) {
            Shell(aura, Gem.Jade, new Color(0.1f, 0.75f, 0.15f));
            foreach (ParticleSystem flames in Flames(aura)) { GreenFire(flames); }
            foreach (string spores in new[] { "Spores", "Spores_World" }) { Take(aura, Gem.Jade, spores); }
            Light(aura, Gem.Jade, GreenLight, 0.8f);
        }

        // Red lightning in a cloud of blood.
        private static void Thunderblood(Transform aura) {
            Shell(aura, Gem.Iolite, new Color(1f, 0.08f, 0.03f));
            foreach (string bolts in new[] { "Lightning (3)", "Lightning (1)" }) { OfGold(aura, "BloodLightning/VFX/" + bolts); }
            foreach (string cloud in new[] { "Clouds", "Sparcs" }) { Around(OfGold(aura, "BloodLightning/VFX/" + cloud), 0.04f); }
            Light(aura, Gem.Iolite, new Color(0.86f, 0.19f, 0.09f), 1f);
        }

        private static ParticleSystem[] Flames(Transform aura) {
            ParticleSystem[] flames = fire.Select(one => OfGold(aura, "FrostFire/Burny vfx/" + one)).ToArray();
            foreach (ParticleSystem one in flames) { Around(one, 0.02f); }
            return flames;
        }

        // The game's weapon that wears this gem's effects.
        private static string Wearer(Gem gem) => Sword.Definition.Game.WithGems[gem];

        private static ParticleSystem Take(Transform aura, Gem gem, string piece) => Take(aura, Wearer(gem), $"{OnBlade}/{piece}");

        private static ParticleSystem Take(Transform aura, string weapon, string path) {
            Transform piece = Copy(aura, weapon, path);
            piece.localPosition = turned * (piece.localPosition - niedhoggShoulder);
            piece.localRotation = turned * piece.localRotation;
            return piece.GetComponent<ParticleSystem>();
        }

        // The effects of the gold swords are laid out for another blade, so each starts where ours does.
        private static ParticleSystem OfGold(Transform aura, string path) {
            int split = path.IndexOf('/');
            Transform piece = Copy(aura, "SwordGold_" + path.Substring(0, split), "attach/default" + path.Substring(split));
            piece.localPosition = Vector3.zero;
            piece.localRotation = Quaternion.identity;
            return piece.GetComponent<ParticleSystem>();
        }

        private static Material Shell(Transform aura, Gem like, Color color) {
            Transform glow = PrefabManager.Instance.GetPrefab(Wearer(like)).transform.Find(OnBlade);
            Material material = new Material(glow.GetComponent<MeshRenderer>().sharedMaterial);
            material.SetColor(colorId, color);
            aura.GetComponent<MeshRenderer>().sharedMaterial = material;
            return material;
        }

        private static void Light(Transform aura, Gem like, Color color, float intensity) {
            Take(aura, like, "Point light");
            Light light = aura.Find("Point light").GetComponent<Light>();
            light.color = color;
            light.intensity = intensity;
        }

        // All along the blade.
        private static void Around(ParticleSystem particles, float radius) => Pieces.Around(particles, radius, NiedhoggLength);
    }
}
