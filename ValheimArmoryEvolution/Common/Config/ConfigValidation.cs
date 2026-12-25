using System;
using System.Collections.Generic;
using System.Linq;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    internal static class ConfigValidation {
        // "Did you mean ...?", or nothing when no name is close: one letter off for each four it has.
        internal static string SuggestKey(string unknownKey, IEnumerable<string> knownKeys) {
            string best = knownKeys.OrderBy(known => Distance(unknownKey, known)).FirstOrDefault();
            return best == null || Distance(unknownKey, best) > Math.Max(1, unknownKey.Length / 4) ? "" : $" Did you mean '{best}'?";
        }

        // Levenshtein's, in any casing.
        private static int Distance(string a, string b) {
            (a, b) = (a.ToLowerInvariant(), b.ToLowerInvariant());
            int[] previous = Enumerable.Range(0, b.Length + 1).ToArray();
            for (int i = 1; i <= a.Length; i++) {
                int[] current = new int[b.Length + 1];
                current[0] = i;
                for (int j = 1; j <= b.Length; j++) {
                    current[j] = Math.Min(Math.Min(current[j - 1], previous[j]) + 1, previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                }
                previous = current;
            }
            return previous[b.Length];
        }
    }
}
