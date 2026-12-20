using BepInEx;
using System;
using System.Collections;
using System.Linq;
using System.Security.Permissions;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;
using ValheimAutoTest;

// Lets the steps read the game's private fields directly, as the mod does.
#pragma warning disable CS0618
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
#pragma warning restore CS0618

namespace VAEAutoTest {
    // This mod's in-game checks; the .csproj says how to run them.
    [BepInPlugin("vae.autotest", "VAE tests", "0.1.0")]
    [BepInDependency(AutoTest.Guid)]
    [BepInDependency(ValheimArmoryEvolution.ValheimArmoryEvolution.PluginGUID)]
    public class Plugin : BaseUnityPlugin {
        private void Awake() {
            PerfSteps.Watch();
            Step("perf", PerfSteps.Run);
            Step("codes", CodeSteps.Run);
            Step("core", CoreSteps.Carry);
            Step("fit", CoreSteps.Fit);
            Step("looks", LookSteps.Run);
            Step("swordgrips", SwordSteps.Run);
            Step("handles", HandleSteps.Run);
            Step("ownmetals", LookSteps.OwnMetals);
            Step("axes", LookSteps.Axes);
            Step("maces", LookSteps.Maces);
            Step("knives", LookSteps.Knives);
            Step("fists", FistSteps.Looks);
            Step("worn", FistSteps.Worn);
            Step("spears", LookSteps.Spears);
            Step("atgeirs", LookSteps.Atgeirs);
            Step("greatswords", LookSteps.Greatswords);
            Step("battleaxes", LookSteps.Battleaxes);
            Step("sledges", LookSteps.Sledges);
            Step("icons", IconSteps.Run);
            Step("auras", AuraSteps.Run);
            Step("axeauras", AuraSteps.Axes);
            Step("maceauras", AuraSteps.Maces);
            Step("knifeauras", AuraSteps.Knives);
            Step("fistauras", AuraSteps.Fists);
            Step("spearauras", AuraSteps.Spears);
            Step("atgeirauras", AuraSteps.Atgeirs);
            Step("greatswordauras", AuraSteps.Greatswords);
            Step("battleaxeauras", AuraSteps.Battleaxes);
            Step("sledgeauras", AuraSteps.Sledges);
            Step("stationlooks", StationSteps.Looks);
            Step("stationbuild", StationSteps.Building);
            Step("stationlevels", StationSteps.Levels);
            Step("forge", ForgeSteps.Run);
            Step("forgeworld", ForgeSteps.World);
            Step("forgeturn", ForgeSteps.Turning);
            Step("gems", GemSteps.Run);
            Step("gemmounts", GemSteps.Mounts);
            Step("marks", MarkSteps.Run);
            Step("moves", MoveSteps.Swords);
            Step("axemoves", MoveSteps.Axes);
            Step("macemoves", MoveSteps.Maces);
            Step("knifemoves", MoveSteps.Knives);
            Step("fistmoves", MoveSteps.Fists);
            Step("pierce", MoveSteps.Pierce);
            Step("spearmoves", MoveSteps.Spears);
            Step("atgeirmoves", MoveSteps.Atgeirs);
            Step("greatswordmoves", MoveSteps.Greatswords);
            Step("battleaxemoves", MoveSteps.Battleaxes);
            Step("sledgemoves", MoveSteps.Sledges);
            Step("throws", SpearSteps.Throws);
            Step("lunge", LungeSteps.Probe);
            Step("throwgems", SpearSteps.Gems);
            Step("throwends", SpearSteps.Ends);
            Step("trees", TreeSteps.Run);
            Step("hints", DualSteps.Hints);
            Step("dual", DualSteps.Run);
            Step("death", DualSteps.Death);
            Step("hands", HandSteps.Run);
            foreach (WeaponType type in new[] { WeaponType.Atgeir, WeaponType.Greatsword, WeaponType.Battleaxe, WeaponType.Sledge }) {
                string name = type.ToString().ToLowerInvariant();
                Step(type == WeaponType.Atgeir ? "hold" : name + "hold", () => TwoHandSteps.Hold(type));
                Step(name + "film", () => TwoHandSteps.Films(type));
                Step(name + "hands", () => TwoHandSteps.Hands(type));
            }
            Step("smash", TwoHandSteps.Smash);
            Step("slam", TwoHandSteps.Slam);
            Step("hook", TwoHandSteps.Hook);
            Step("shieldnumbers", ShieldSteps.Numbers);
            Step("shieldblock", ShieldSteps.Blocking);
            Step("shieldlooks", ShieldSteps.Looks);
            Step("shieldheld", ShieldSteps.Held);
            Step("shieldpaint", ShieldSteps.Painted);
            Step("shieldclear", ShieldSteps.Clearance);
            Step("bownumbers", BowSteps.Numbers);
            Step("bowshoot", BowSteps.Shooting);
            Step("bowgems", BowSteps.Gems);
            Step("bowmove", BowSteps.Moving);
            Step("bowlooks", BowSteps.Looks);
            Step("bowglow", BowSteps.Glow);
            Step("bowaura", BowSteps.Auras);
            Step("bowhang", BowSteps.Hanging);
            foreach (WeaponType size in new[] { WeaponType.Shortbow, WeaponType.Longbow, WeaponType.Greatbow }) {
                Step(size.ToString().ToLowerInvariant() + "held", () => BowSteps.Held(size));
                Step(size.ToString().ToLowerInvariant() + "film", () => BowSteps.Films(size));
            }
            Step("shieldforge", ForgeSteps.Shields);
            Step("bowforge", ForgeSteps.Bows);
            Step("xbownumbers", CrossbowSteps.Numbers);
            Step("xbowshoot", CrossbowSteps.Shooting);
            Step("xbowgems", CrossbowSteps.Gems);
            Step("xbowmove", CrossbowSteps.Moving);
            Step("xbowlooks", CrossbowSteps.Looks);
            Step("xbowforge", ForgeSteps.Crossbows);
            Step("xbowglow", CrossbowSteps.Glow);
            Step("xbowaura", CrossbowSteps.Auras);
            foreach (WeaponType kind in Families.Crossbows) {
                Step(kind.ToString().ToLowerInvariant() + "held", () => CrossbowSteps.Held(kind));
                Step(kind.ToString().ToLowerInvariant() + "film", () => CrossbowSteps.Films(kind));
            }
            if (AutoTest.Role != "" && AutoTest.IsServer == false) {
                Step("multi", MultiSteps.Run);
                Step("multixbow", MultiSteps.Crossbows);
                Step("multibow", MultiSteps.BowsOnly);
                Step("multistation", MultiSteps.Stations);
                Step("multilunge", MultiSteps.Lunges);
            }
        }

        private static void Step(string name, Func<IEnumerator> run) {
            string wanted = AutoTest.Setting("VAE");
            if (wanted == "" || wanted.Split(',').Contains(name)) { AutoTest.AddWorldStep(name, () => Ashore(run)); }
        }

        // A game starts where the last test in its slot ended, which may be deadly, under snow, or at sea, and a swimmer holds no weapon.
        private static IEnumerator Ashore(Func<IEnumerator> run) {
            for (float until = Time.time + 60f; Time.time < until && (Player.m_localPlayer == null || Player.m_localPlayer.IsDead());) { yield return new WaitForSeconds(3f); }
            Player me = Player.m_localPlayer;
            if (me != null && (me.IsSwimming() || Heightmap.FindBiome(me.transform.position) != Heightmap.Biome.Meadows) && ZoneSystem.instance.GetLocationIcon("StartTemple", out Vector3 land)) {
                me.TeleportTo(land + Vector3.up * 2f, me.transform.rotation, distantTeleport: true);
                yield return new WaitForSeconds(1f);
                while (me.IsTeleporting()) { yield return null; }
                yield return new WaitForSeconds(2f);
            }
            // A run that was stopped leaves its trolls in the world, where they fall from the arena onto the start stones, kill
            // the player and smash what the next steps build.
            Arena.Clear();
            yield return run();
        }
    }
}
