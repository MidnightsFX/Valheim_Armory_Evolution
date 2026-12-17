using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("ValheimArmoryEvolution")]
[assembly: AssemblyProduct("ValheimArmoryEvolution")]
[assembly: AssemblyCopyright("Copyright © 2026")]
[assembly: ComVisible(false)]
[assembly: AssemblyVersion(ValheimArmoryEvolution.ValheimArmoryEvolution.PluginVersion)]
[assembly: AssemblyFileVersion(ValheimArmoryEvolution.ValheimArmoryEvolution.PluginVersion)]

// The development-only test plugin in tools/VAEAutoTest checks the mod's internals directly.
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("VAEAutoTest")]
