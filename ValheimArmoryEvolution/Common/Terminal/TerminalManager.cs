using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // This mod's console commands.
    internal static partial class TerminalManager {
        internal const string CommandPrefix = "vae";

        internal static readonly Dictionary<string, ModCommand> Registry = new Dictionary<string, ModCommand>(StringComparer.OrdinalIgnoreCase);

        internal static void Execute(string name, Terminal.ConsoleEventArgs typed) {
            TerminalOutput output = new TerminalOutput(typed.Context);
            try {
                Registry[name].Action(typed.Args.Skip(1).ToArray(), output);
            } catch (Exception e) {
                output.Error($"{name} failed: {e.Message}");
                Logger.LogError(e.ToString());
            }
        }

        // The game completes only a command's first argument. This gives it the words for the one being typed, whichever it is,
        // and that word, whose letters it replaces.
        [HarmonyPatch(typeof(Terminal))]
        private static class Terminal_TabOptions {
            [HarmonyPrefix, HarmonyPatch(nameof(Terminal.tabCycle)), HarmonyPatch(nameof(Terminal.updateSearch))]
            private static void Options(Terminal __instance, ref string word, ref List<string> options, bool usePrefix) {
                // The command's own name is being typed.
                if (usePrefix || __instance.m_input == null) { return; }
                string[] words = __instance.m_input.text.Split(' ');
                // The chat has a / before a command.
                string name = __instance.m_tabPrefix == char.MinValue ? words[0] : words[0].TrimStart(__instance.m_tabPrefix);
                if (words.Length < 2 || Registry.TryGetValue(name, out ModCommand command) == false) { return; }
                List<string> resolved = command.Options(words);
                if (resolved.Count > 0) { (options, word) = (resolved, words.Last()); }
            }
        }
    }
}
