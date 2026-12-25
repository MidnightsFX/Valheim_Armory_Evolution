#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // Where a command writes: the terminal it was typed into, in color, and the log.
    internal class TerminalOutput {
        private readonly Terminal terminal;

        internal TerminalOutput(Terminal terminal) => this.terminal = terminal;

        internal void Info(string line) {
            Logger.LogInfo(line);
            Print(line, "#34D399");
        }

        internal void Error(string line) {
            Logger.LogError(line);
            Print(line, "#F87171");
        }

        // Not in the log.
        internal void Detail(string line) => Print(line, "#60A5FA");

        private void Print(string line, string color) => terminal.AddString(ValConfig.EnableTerminalColors.Value ? $"<color={color}>{line}</color>" : line);
    }
}
