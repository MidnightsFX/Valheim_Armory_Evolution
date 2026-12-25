using System.Linq;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    internal static partial class TerminalManager {
        private static void Help(string[] args, TerminalOutput output) {
            output.Detail($"{ValheimArmoryEvolution.PluginName} commands:");
            foreach (ModCommand command in Registry.Values.OrderBy(command => command.Command)) {
                output.Detail($"  {command.Command}{(command.IsCheat ? " (cheat)" : "")} - {command.Description}");
            }
        }
    }
}
