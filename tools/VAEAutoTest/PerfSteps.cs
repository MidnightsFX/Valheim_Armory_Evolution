using System.Collections;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Profiling;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

namespace VAEAutoTest {

    // What the mod costs, to compare the runs of two versions: making its weapons at startup, the meshes and textures it
    // keeps, clicking through shapes at the forge, and finding an item's build.
    internal static class PerfSteps {
        private static readonly Stopwatch creating = new Stopwatch();

        internal static void Watch() {
            new Harmony("vae.autotest.perf").Patch(AccessTools.Method(typeof(WeaponItems), "Create"),
                prefix: new HarmonyMethod(AccessTools.Method(typeof(PerfSteps), nameof(Begin))), postfix: new HarmonyMethod(AccessTools.Method(typeof(PerfSteps), nameof(End))));
        }

        private static void Begin() => creating.Start();
        private static void End() => creating.Stop();

        internal static IEnumerator Run() {
            AutoTest.Log($"perf making the weapons took {creating.ElapsedMilliseconds} ms");
            yield return new WaitForSeconds(5f);
            AutoTest.Log($"perf at rest: {Kept()}");

            Stopwatch clicking = Stopwatch.StartNew();
            int clicks = 0;
            float longest = 0f;
            foreach (PartMaterial material in Families.Metals) {
                foreach (int part in WeaponBuild.Parts) {
                    WeaponBuild build = WeaponBuild.Default(WeaponType.Sword, PartMaterial.Iron);
                    int styles = build.Component(part).Shapes.Count;
                    for (int style = 0; style < styles; style++) {
                        Stopwatch one = Stopwatch.StartNew();
                        WeaponCompiler.Get(build.With(part, new PartChoice(style, material)).With(Gem.Ruby));
                        longest = Mathf.Max(longest, (float)one.Elapsed.TotalMilliseconds);
                        clicks++;
                    }
                }
            }
            AutoTest.Log($"perf {clicks} forge clicks took {clicking.Elapsed.TotalMilliseconds:0.0} ms, the longest {longest:0.0} ms");
            yield return new WaitForSeconds(10f);
            AutoTest.Log($"perf after the clicks: {Kept()}");

            ItemDrop.ItemData item = WeaponItems.Make(WeaponBuild.Default(WeaponType.Longbow, PartMaterial.Iron), 1, 0L, "");
            const int times = 100000;
            Stopwatch finding = Stopwatch.StartNew();
            for (int i = 0; i < times; i++) { WeaponItems.TryGetBuild(item, out _); }
            AutoTest.Log($"perf finding a build took {finding.Elapsed.TotalMilliseconds * 1000f / times:0.000} us");
        }

        private static string Kept() {
            Texture2D[] textures = Resources.FindObjectsOfTypeAll<Texture2D>();
            Mesh[] meshes = Resources.FindObjectsOfTypeAll<Mesh>();
            return $"{textures.Length} textures ({textures.Sum(Profiler.GetRuntimeMemorySizeLong) / 1048576f:0.0} MB), {meshes.Length} meshes ({meshes.Sum(Profiler.GetRuntimeMemorySizeLong) / 1048576f:0.0} MB)";
        }
    }
}
