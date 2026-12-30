using HarmonyLib;
using Jotunn.Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.Common;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // The mod's settings files: written to the config folder, read again when they change, and sent to everyone on a server.
    // Jotunn does the last only for the settings in BepInEx's own file.
    internal static class YamlConfigManager {
        private static readonly List<YamlConfigFile> files = new List<YamlConfigFile>();
        private static bool isQuitting;

        static YamlConfigManager() => Application.quitting += () => isQuitting = true;

        internal static YamlConfigFile Find(string fileName) => files.First(file => file.FileName == fileName);

        // Whether the settings in force are another machine's.
        private static bool IsClient => ZNet.instance != null && ZNet.instance.IsServer() == false;

        internal static void Register(YamlConfigFile file) {
            files.Add(file);
            file.Path = Path.Combine(BepInEx.Paths.ConfigPath, ValConfig.cfgFolder, file.FileName);
            file.Prepare();
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(file.Path));
                DefaultsUpgrade.Run(file.Path, file.DefaultText, file.Released, (own, was, now) => DefaultsUpgrade.MergeYaml(own, was, now, file.Header));
            } catch (Exception e) {
                // Broken yaml ends up here too, and reading it says where. It is brought up to date once it is mended.
                Logger.LogWarning($"{file.FileName} could not be brought up to date: {e.Message}");
            }
            Read(file);

            file.Rpc = NetworkManager.Instance.AddRPC($"{ValheimArmoryEvolution.PluginName}_{Path.GetFileNameWithoutExtension(file.FileName)}", FromClient, (_, package) => FromServer(file, package));
            SynchronizationManager.Instance.AddInitialSynchronization(file.Rpc, () => Package(file));
            // Many editors empty a file before they write it, which looks like two changes.
            ConfigFileWatcher.Register(file.Path, () => ConfigChangeDebouncer.Schedule(file, () => ReloadFromDisk(file)));
        }

        internal static void ReloadFromDisk(YamlConfigFile file) {
            // A server's settings give way to the file once this game leaves it.
            if (IsClient) { return; }
            if (Read(file) && ZNet.instance != null) { file.Rpc.SendPackage(ZNet.instance.m_peers, Package(file)); }
        }

        private static bool Read(YamlConfigFile file) {
            try {
                if (File.Exists(file.Path) == false) {
                    File.WriteAllText(file.Path, file.DefaultText);
                    ConfigFileWatcher.RefreshStamp(file.Path);
                }
                return file.LoadFrom(DefaultsUpgrade.Read(file.Path));
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
                Logger.LogError($"{file.FileName} could not be read: {e.Message}");
                return file.AppliedText == null && file.LoadFrom(file.DefaultText);
            }
        }

        internal static void RevalidatePrefabDependent() {
            foreach (YamlConfigFile file in files.Where(file => file.NeedsPrefabs)) { file.Revalidate(); }
        }

        // Only the server's settings count, whoever claims to have sent others: the sender of these is what they say it is.
        private static IEnumerator FromClient(long sender, ZPackage package) {
            yield break;
        }

        private static IEnumerator FromServer(YamlConfigFile file, ZPackage package) {
            file.FromServer = true;
            file.LoadFrom(package.ReadString());
            yield break;
        }

        private static ZPackage Package(YamlConfigFile file) {
            ZPackage package = new ZPackage();
            package.Write(file.AppliedText);
            return package;
        }

        // However a game ends, by leaving, losing the connection or being refused, this goes last.
        [HarmonyPatch(typeof(ZNet), nameof(ZNet.OnDestroy))]
        private static class ZNet_OnDestroy {
            private static void Postfix() {
                // The weapons that would take on the settings are destroyed by then.
                if (isQuitting) { return; }
                foreach (YamlConfigFile file in files.Where(file => file.FromServer)) {
                    file.FromServer = false;
                    Read(file);
                }
            }
        }
    }
}
