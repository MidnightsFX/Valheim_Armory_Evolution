using Jotunn.Managers;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;
using static ValheimArmoryEvolution.modules.Gems.Pieces;

namespace ValheimArmoryEvolution.modules.Gems {

    // What the four ancient gems' marks look and sound like. Each carries on the glow of the weapon that leaves it, and is
    // put together from the game's own pieces and sounds.
    internal static class MarkLooks {
        private const string Blood = "SwordNiedhoggBlood", Lightning = "SwordNiedhoggLightning", Nature = "SwordNiedhoggNature", Gold = "SwordGold_BloodLightning";
        private const string OnBlade = "attach/default/glow/";

        // The range that the gravity mark's pull and blast are laid out for.
        private const float Reach = 6f;

        private static readonly Color pale = new Color(0.75f, 0.68f, 1.15f);
        private static readonly Color teal = new Color(0.55f, 1f, 0.8f), deepTeal = new Color(0.02f, 0.45f, 0.35f);
        private static readonly Color hot = new Color(1f, 0.5f, 0.08f);
        private static readonly Color violet = new Color(0.75f, 0.4f, 1f), deepViolet = new Color(0.25f, 0.03f, 0.6f);

        private static GameObject pull, blast, shatter, drink, feast;

        internal static void Add() {
            DarkMist(GemMarks.Of(Gem.AncientBlack));
            Siphon(GemMarks.Of(Gem.AncientGreen));
            Sunder(GemMarks.Of(Gem.AncientOrange));
            Gravity(GemMarks.Of(Gem.AncientPurple));
        }

        internal static void Pull(Vector3 at, float range) => Burst(pull, at, range);

        internal static void Blast(Vector3 at, float range) => Burst(blast, at, range);

        internal static void Shatter(Vector3 at) => Object.Instantiate(shatter, at, Quaternion.identity);

        // Only on the machine of the player who is paid.
        internal static void Drink(Player player, bool kill) {
            Object.Instantiate(kill ? feast : drink, player.GetCenterPoint(), Quaternion.identity, player.transform);
        }

        private static void Burst(GameObject effect, Vector3 at, float range) {
            Object.Instantiate(effect, at, Quaternion.identity).GetComponent<ZNetView>().SetLocalScale(Vector3.one * (range / Reach));
        }

        // Heavy black mist that clings to the creature, and a whisper as it closes in.
        private static void DarkMist(GemMark mark) {
            MarkLook look = Look(mark, Blood, new Color(0.02f, 0.015f, 0.035f, 0.5f));

            ParticleSystem mist = Take(look.Body, Lightning, OnBlade + "Clouds");
            ParticleSystem.MainModule main = mist.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startColor = new Color(0.04f, 0.035f, 0.06f, 0.45f);
            main.gravityModifier = 0.008f;
            Rate(mist, 32f);
            Around(mist, 0.8f, 1.9f, -0.8f);
            ParticleSystem.ColorOverLifetimeModule fade = mist.colorOverLifetime;
            fade.color = FadeInAndOut();

            ParticleSystem shreds = Take(look.Body, Blood, OnBlade + "Swirls");
            main = shreds.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
            main.startSize = 0.1f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.01f, 0.01f, 0.02f), new Color(0.34f, 0.3f, 0.48f));
            Rate(shreds, 3f);
            Around(shreds, 0.7f, 0.8f, -0.8f);
            Move(shreds, along: 0.6f, outward: -0.05f, turnFrom: 2f, turnTo: 4f);

            // A pale haze, without which nobody would see black mist at night.
            ParticleSystem haze = Take(look.Body, Nature, OnBlade + "Spores");
            main = haze.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            Rate(haze, 7f);
            Around(haze, 0.5f, 1.6f, -0.7f);
            Shine(haze, pale * 0.24f, Color.black);

            Sound(look.Body, "fx_GP_Player", 0.3f, 0.8f, 0.95f, clip: "DarkMagic_DeathWhisper");

            GameObject hit = Hit(mark, pale * 0.6f, out ParticleSystem sparks);
            Glow(sparks, pale * 0.8f);
            ParticleSystem puff = Take(hit.transform, Lightning, OnBlade + "Clouds");
            main = Once(puff, 5);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startColor = new Color(0.03f, 0.025f, 0.05f, 0.45f);
            Ball(puff, 0.15f);
            fade = puff.colorOverLifetime;
            fade.color = FadeInAndOut();
            Sound(hit.transform, "sfx_weapons_blood_impact", 0.8f, 0.6f, 0.75f);
            Sound(hit.transform, "sfx_ghost_alert", 0.35f, 1.2f, 1.5f);

            Draw(mark, "sfx_ghost_idle", 0.8f, 0.9f, 1.15f);
        }

        // Life that streams out of the creature toward whoever marked it.
        private static void Siphon(GemMark mark) {
            MarkLook look = Look(mark, Nature, new Color(0.05f, 0.36f, 0.24f, 0.6f));
            look.Stream = new GameObject("stream").transform;
            look.Stream.SetParent(look.Body, false);

            ParticleSystem strands = Take(look.Stream, Blood, OnBlade + "Swirls");
            ParticleSystem.MainModule main = strands.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(deepTeal * 0.75f, teal * 0.75f);
            main.startSize = 0.06f;
            Rate(strands, 4.5f);
            Ball(strands, 0.5f);
            Move(strands, along: 2.4f, outward: -0.3f, turnFrom: -1.6f, turnTo: 1.6f);
            LightTrails(strands);

            ParticleSystem motes = Take(look.Stream, Nature, OnBlade + "Spores");
            main = motes.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            Rate(motes, 16f);
            Ball(motes, 0.6f);
            Move(motes, along: 1.5f, outward: -0.3f, turnFrom: -1f, turnTo: 1f);
            Shine(motes, deepTeal * 1.5f, teal * 3.5f);

            Light(look.Body, Nature, new Color(0.25f, 0.9f, 0.65f), 0.75f);
            Sound(look.Body, "sfx_blobLava_explosion", 0.3f, 1.1f, 1.25f, clip: "DarkMagic_SoulSteal2");

            GameObject hit = Hit(mark, new Color(0.1f, 0.75f, 0.5f), out ParticleSystem sparks);
            Inward(sparks, 0.7f, 3f);
            Sound(hit.transform, "sfx_weapons_nature_impact", 0.7f, 1.15f, 1.35f);
            Sound(hit.transform, "vfx_StaminaUpgrade", 0.3f, 1.4f, 1.7f, clip: "DarkMagic_SpellImpact19");

            drink = Absorb("vfx_VAE_Siphon_drink", 14);
            feast = Absorb("vfx_VAE_Siphon_feast", 45);
            Sound(feast.transform, "sfx_Potion_health_Start", 0.5f, 1.2f, 1.35f);

            Draw(mark, "sfx_Potion_frostresist_Start", 0.7f, 0.75f, 0.9f);
        }

        // Motes that the player takes in.
        private static GameObject Absorb(string name, int count) {
            GameObject effect = new GameObject(name);
            effect.transform.SetParent(Holder, false);
            ParticleSystem motes = Take(effect.transform, Nature, OnBlade + "Spores");
            ParticleSystem.MainModule main = Once(motes, count);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            Inward(motes, 1.1f, 2f);
            Shine(motes, deepTeal * 2f, teal * 5f);
            TimedDestruction end = effect.AddComponent<TimedDestruction>();
            end.m_timeout = 3f;
            end.m_triggerOnAwake = true;
            return effect;
        }

        // Glowing cracks that spread with every hit.
        private static void Sunder(GemMark mark) {
            MarkLook look = Look(mark, Nature, new Color(0.9f, 0.23f, 0.015f, 0.6f));
            look.Shell.SetFloat("_TexScale", 2.5f);
            look.Shell.SetFloat("_ScrollSpeed", 0.05f);

            ParticleSystem cracks = Cracks(look.Body);
            ParticleSystem.MainModule main = cracks.main;
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            Rate(cracks, 8f);
            Around(cracks, 0.5f, 1.8f, -0.9f);

            ParticleSystem splinters = Splinters(look.Body);
            Rate(splinters, 25f);
            Around(splinters, 0.5f, 1.8f, -0.9f);

            GameObject hit = Hit(mark, new Color(1f, 0.4f, 0.05f), out ParticleSystem sparks);
            main = sparks.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            main.gravityModifier = 0.6f;
            ParticleSystem crack = Cracks(hit.transform);
            main = Once(crack, 2);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            Ball(crack, 0.2f);
            Sound(hit.transform, "sfx_bomblava_rocks", 0.7f, 1.35f, 1.7f);

            // The hit that brings the last of it.
            shatter = Empty("fx_VAE_Sunder_full", 4f);
            crack = Cracks(shatter.transform);
            main = Once(crack, 7);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            Ball(crack, 0.7f);
            ParticleSystem chips = Splinters(shatter.transform);
            main = Once(chips, 30);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            Ball(chips, 0.5f);
            Ring(shatter.transform, 3.5f, 0.3f, hot * 2f, new Color(0.45f, 0.05f, 0f));
            Sound(shatter.transform, "fx_StaffShield_Break", 0.8f, 1.15f, 1.3f, clip: "Weapons_Protector_Shield_Break");

            Draw(mark, "sfx_ui_player_firedamage_ignite", 1f, 0.9f, 1.1f);
        }

        private static ParticleSystem Cracks(Transform parent) {
            ParticleSystem cracks = Take(parent, Gold, "attach/default/VFX/Sparcs");
            cracks.transform.localPosition = Vector3.zero;
            cracks.transform.localRotation = Quaternion.identity;
            ParticleSystem.MainModule main = cracks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startColor = hot;
            Glow(cracks, new Color(3.2f, 0.9f, 0.05f));
            return cracks;
        }

        private static ParticleSystem Splinters(Transform parent) {
            ParticleSystem splinters = Take(parent, Nature, OnBlade + "Spores_World");
            ParticleSystem.MainModule main = splinters.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.gravityModifier = 0.35f;
            Shine(splinters, hot * 7f, new Color(0.9f, 0.1f, 0f));
            ParticleSystem.LimitVelocityOverLifetimeModule drag = splinters.limitVelocityOverLifetime;
            drag.enabled = false;
            return splinters;
        }

        // Rings that close round a dark middle. Every pull draws a wide one in, and the creature's death throws it all out.
        private static void Gravity(GemMark mark) {
            MarkLook look = Look(mark, Nature, new Color(0.3f, 0.04f, 0.75f, 0.5f));

            ParticleSystem rings = Take(look.Body, Blood, OnBlade + "Swirls");
            ParticleSystem.MainModule main = rings.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startColor = new ParticleSystem.MinMaxGradient(deepViolet * 0.75f, violet * 0.75f);
            main.startSize = 0.06f;
            Rate(rings, 5f);
            Around(rings, 1.1f, 1.4f, -0.7f);
            Move(rings, along: 0f, outward: -0.45f, turnFrom: 5f, turnTo: 3.5f);
            LightTrails(rings);

            ParticleSystem motes = Take(look.Body, Nature, OnBlade + "Spores");
            main = motes.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            Rate(motes, 20f);
            Around(motes, 1.4f, 1.8f, -0.9f);
            Move(motes, along: 0f, outward: -0.9f, turnFrom: 2f, turnTo: 1f);
            Shine(motes, deepViolet * 0.75f, violet * 4f);

            ParticleSystem dark = Take(look.Body, Lightning, OnBlade + "Clouds");
            main = dark.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            main.startColor = new Color(0.09f, 0.03f, 0.2f, 0.4f);
            Rate(dark, 9f);
            Around(dark, 0.8f, 1.1f, -0.95f);
            ParticleSystem.ColorOverLifetimeModule fade = dark.colorOverLifetime;
            fade.color = FadeInAndOut();

            Light(look.Body, Nature, new Color(0.6f, 0.2f, 1f), 0.75f);

            GameObject hit = Hit(mark, new Color(0.5f, 0.12f, 1f), out ParticleSystem sparks);
            Inward(sparks, 0.9f, 4f);
            Closing(Ring(hit.transform, 1.8f, 0.3f, deepViolet * 1.5f, violet * 2f));
            Sound(hit.transform, "fx_guardstone_permitted_removed", 0.6f, 0.75f, 0.95f, clip: "Scifi_Forcefield");

            pull = Empty("fx_VAE_GravityMark_pull", 4f);
            ParticleSystem wave = Ring(pull.transform, Reach * 2f, 0.55f, deepViolet, violet * 1.5f);
            Closing(wave);
            wave.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ParticleSystem streaks = Take(pull.transform, "fx_ShieldCharge_5", "Sparks");
            foreach (Transform child in streaks.transform.Cast<Transform>().ToList()) { Object.DestroyImmediate(child.gameObject); }
            main = Once(streaks, 24);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.6f);
            main.startColor = violet;
            Inward(streaks, Reach * 0.9f, 9f);
            ParticleSystem.ShapeModule flat = streaks.shape;
            flat.scale = new Vector3(1f, 0.15f, 1f);
            Sound(pull.transform, "sfx_frozenking_frozentwirl_coldvortex", 0.35f, 0.75f, 0.9f);

            blast = PrefabManager.Instance.CreateClonedPrefab("vfx_VAE_GravityBlast", "vfx_BombBlob_explode_morkhalla");
            foreach (ParticleSystem particles in blast.GetComponentsInChildren<ParticleSystem>(true)) {
                main = particles.main;
                main.startColor = new Color(0.45f, 0.12f, 0.85f, 0.45f);
                Glow(particles, new Color(0.45f, 0.12f, 0.85f) * 0.35f);
            }
            blast.GetComponent<ZNetView>().m_syncInitialScale = true;
            Ring(blast.transform, Reach * 2f, 0.4f, violet * 0.9f, deepViolet * 0.5f);
            ParticleSystem rays = Take(blast.transform, "fx_Adrenaline1", "flare/Burst Sparks");
            main = Once(rays, 20);
            main.startColor = violet;
            Sound(blast.transform, "fx_goblinking_nova", 0.9f, 0.85f, 0.95f, clip: "EnergySword_Shockwave3");
            Sound(blast.transform, "fx_DvergerMage_Support_hit", 0.7f, 0.8f, 0.95f, clip: "Enemy_Dverger_Ring_Impact");
            PrefabManager.Instance.AddPrefab(blast);

            Draw(mark, "fx_guardstone_permitted_add", 0.5f, 0.6f, 0.7f);
        }

        private static MarkLook Look(GemMark mark, string like, Color color) {
            GameObject effect = Empty("vfx_" + mark.name, 0f);
            MarkLook look = effect.AddComponent<MarkLook>();
            look.Body = new GameObject("body").transform;
            look.Body.SetParent(effect.transform, false);
            // The pieces are laid out along Z.
            look.Body.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            look.Shell = new Material(PrefabManager.Instance.GetPrefab(like).transform.Find(OnBlade.TrimEnd('/')).GetComponent<MeshRenderer>().sharedMaterial) { name = mark.name, color = color };
            mark.m_startEffects = Just(effect);
            return look;
        }

        // An effect that the game shows to everyone nearby, for some seconds or until it is taken away.
        private static GameObject Empty(string name, float seconds) {
            GameObject effect = PrefabManager.Instance.CreateClonedPrefab(name, "fx_Immobilize");
            foreach (Transform child in effect.transform.Cast<Transform>().ToList()) { Object.DestroyImmediate(child.gameObject); }
            effect.GetComponent<ZNetView>().m_syncInitialScale = true;
            TimedDestruction end = effect.GetComponent<TimedDestruction>();
            if (seconds > 0f) { end.m_timeout = seconds; } else { Object.DestroyImmediate(end); }
            PrefabManager.Instance.AddPrefab(effect);
            return effect;
        }

        // The game's burst for its swords with jade.
        private static GameObject Hit(GemMark mark, Color color, out ParticleSystem sparks) {
            GameObject hit = PrefabManager.Instance.CreateClonedPrefab($"fx_{mark.name}_hit", "fx_natureweapon_hit");
            Light flash = hit.GetComponentInChildren<Light>(true);
            flash.color = color;
            flash.intensity *= 0.5f;
            sparks = hit.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = sparks.main;
            main.startColor = color;
            Glow(sparks, color * 1.4f);
            PrefabManager.Instance.AddPrefab(hit);
            mark.HitEffect = Just(hit);
            return hit;
        }

        private static void Draw(GemMark mark, string prefab, float volume, float low, float high) {
            GameObject draw = PrefabManager.Instance.CreateClonedPrefab($"sfx_{mark.name}_draw", "sfx_weapons_blood_enable");
            Play(draw.GetComponent<ZSFX>(), prefab, volume, low, high, "");
            PrefabManager.Instance.AddPrefab(draw);
            mark.DrawEffect = Just(draw);
        }

        private static EffectList Just(GameObject effect) => new EffectList { m_effectPrefabs = new[] { new EffectList.EffectData { m_prefab = effect } } };

        private static void Light(Transform body, string like, Color color, float intensity) {
            Transform piece = Copy(body, like, OnBlade + "Point light");
            piece.localPosition = Vector3.zero;
            Light light = piece.GetComponent<Light>();
            light.color = color;
            light.intensity = intensity;
        }

        private static ParticleSystem Take(Transform parent, string prefab, string path) {
            Transform piece = Copy(parent, prefab, path);
            piece.localPosition = Vector3.zero;
            piece.localRotation = Quaternion.identity;
            ParticleSystem particles = piece.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            return particles;
        }

        private static ParticleSystem.MainModule Once(ParticleSystem particles, int count) {
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.prewarm = false;
            Rate(particles, 0f);
            particles.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            return main;
        }

        private static void Ball(ParticleSystem particles, float radius) {
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.position = Vector3.zero;
            shape.scale = Vector3.one;
            shape.radius = radius;
            shape.radiusThickness = 1f;
        }

        // From this far away into the middle.
        private static void Inward(ParticleSystem particles, float radius, float speed) {
            Ball(particles, radius);
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.radiusThickness = 0.2f;
            ParticleSystem.MainModule main = particles.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(-speed * 1.2f, -speed);
            main.startLifetime = new ParticleSystem.MinMaxCurve(radius / speed * 0.6f, radius / speed * 0.8f);
        }

        private static ParticleSystem Ring(Transform parent, float size, float seconds, Color from, Color to) {
            ParticleSystem ring = Take(parent, "fx_ShieldCharge_5", "Sparks/Ring");
            ParticleSystem.MainModule main = ring.main;
            main.startSize = size;
            main.startLifetime = seconds;
            // The game's is drawn off its middle, by more the wider it is.
            ring.GetComponent<ParticleSystemRenderer>().pivot = Vector3.zero;
            Shine(ring, from, to);
            return ring;
        }

        // Turns a ring that spreads into one that draws in.
        private static void Closing(ParticleSystem ring) {
            ParticleSystem.SizeOverLifetimeModule size = ring.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.05f));
            ParticleSystem.ColorOverLifetimeModule fade = ring.colorOverLifetime;
            fade.color = FadeInAndOut();
        }

        private static void Sound(Transform effect, string prefab, float volume, float low, float high, string clip = "") {
            GameObject sound = Object.Instantiate(PrefabManager.Instance.GetPrefab("sfx_weapons_blood_impact"), effect);
            sound.name = "sfx";
            Object.DestroyImmediate(sound.GetComponent<TimedDestruction>());
            Object.DestroyImmediate(sound.GetComponent<ZNetView>());
            Play(sound.GetComponent<ZSFX>(), prefab, volume, low, high, clip);
        }

        // The sounds of another of the game's effects. clip: how their names begin, where that effect has others too.
        private static void Play(ZSFX sound, string prefab, float volume, float low, float high, string clip) {
            sound.m_audioClips = PrefabManager.Instance.GetPrefab(prefab).GetComponentsInChildren<ZSFX>(true)
                .SelectMany(source => source.m_audioClips).Where(sample => sample.name.StartsWith(clip)).ToArray();
            sound.m_minVol = volume * 0.9f;
            sound.m_maxVol = volume;
            sound.m_minPitch = low;
            sound.m_maxPitch = high;
        }
    }
}
