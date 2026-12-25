using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ValheimArmoryEvolution.Common {
    // Waits until a setting has stopped changing, as while someone types it, before the work of applying it is done.
    internal static class ConfigChangeDebouncer {
        private static readonly Dictionary<object, (Action Action, float At)> pending = new Dictionary<object, (Action, float)>();

        // key: a later call with the same one takes the place of the earlier.
        internal static void Schedule(object key, Action action) => Schedule(key, action, ValConfig.ConfigApplyDelay.Value);

        internal static void Schedule(object key, Action action, float delay) {
            if (delay <= 0f) {
                action();
                return;
            }
            // Gone while the game closes, when Jotunn still puts settings back.
            BepInEx.ThreadingHelper host = BepInEx.ThreadingHelper.Instance;
            if (host == null) { return; }
            bool waiting = pending.ContainsKey(key);
            pending[key] = (action, Time.realtimeSinceStartup + delay);
            if (waiting == false) { host.StartCoroutine(Run(key)); }
        }

        private static IEnumerator Run(object key) {
            // WaitForSeconds does not reliably work on that object.
            while (Time.realtimeSinceStartup < pending[key].At) { yield return null; }
            Action action = pending[key].Action;
            pending.Remove(key);
            action();
        }
    }
}
