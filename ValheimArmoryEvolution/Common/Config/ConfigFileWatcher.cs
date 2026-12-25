using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // Looks now and then whether a file has changed. A FileSystemWatcher says so several times for one save, and on a thread of
    // its own.
    internal class ConfigFileWatcher : MonoBehaviour {
        private static readonly Dictionary<string, (DateTime Written, long Length)> stamps = new Dictionary<string, (DateTime, long)>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Action> callbacks = new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);
        private float nextPoll;

        internal static void Register(string path, Action onChanged) {
            callbacks[path] = onChanged;
            RefreshStamp(path);
        }

        // After writing a file ourselves, which is no change to react to.
        internal static void RefreshStamp(string path) => stamps[path] = Stamp(path);

        private static (DateTime, long) Stamp(string path) {
            FileInfo file = new FileInfo(path);
            return file.Exists ? (file.LastWriteTimeUtc, file.Length) : default;
        }

        private void Update() {
            if (Time.unscaledTime < nextPoll) { return; }
            nextPoll = Time.unscaledTime + ValConfig.ConfigPollIntervalSeconds.Value;
            foreach (string path in callbacks.Keys.ToArray()) {
                (DateTime, long) stamp = Stamp(path);
                if (stamp == default || stamp == stamps[path]) { continue; }
                stamps[path] = stamp;
                try {
                    callbacks[path]();
                } catch (Exception e) {
                    Logger.LogWarning($"Could not take the changes to {path}: {e.Message}");
                }
            }
        }
    }
}
