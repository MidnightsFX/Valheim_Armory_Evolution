#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    internal static class TerminalArgs {
        internal static string GetString(this string[] args, int index, string fallback = "") {
            return args == null || args.Length <= index ? fallback : args[index];
        }
    }
}
