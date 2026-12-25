using System;
using System.Collections.Generic;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // A console command that offers other words for each of its arguments, which neither the game's own nor Jotunn's can.
    internal class ModCommand : Terminal.ConsoleCommand {
        internal readonly Action<string[], TerminalOutput> Action;
        // Of the whole line so far, split at its spaces.
        internal readonly Func<string[], List<string>> Options;

        internal ModCommand(string command, string description, Action<string[], TerminalOutput> action, Func<string[], List<string>> options = null, bool isCheat = false)
            : base(command, description, (Terminal.ConsoleEvent)(args => TerminalManager.Execute(command, args)), isCheat) {
            Action = action;
            Options = options ?? (_ => new List<string>());
            // The game asks for a list before TerminalManager gives it the right one.
            m_tabOptionsFetcher = () => new List<string>();
            TerminalManager.Registry[command] = this;
        }
    }
}
