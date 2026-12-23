using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;

[assembly: AssemblyCompany("SZENDO")]
[assembly: AssemblyConfiguration("Release")]
[assembly: AssemblyDescription("SZENDO gaming macro suite for Windows.")]
#if SZENDO_DEV_BUILD
[assembly: AssemblyFileVersion("2.1.0.0")]
[assembly: AssemblyInformationalVersion("2.1.0-dev")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyProduct("Szendo Macro Dev")]
[assembly: AssemblyTitle("Szendo Macro Dev")]
#else
[assembly: AssemblyFileVersion("2.1.0.0")]
[assembly: AssemblyInformationalVersion("2.1.0")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyProduct("Szendo Macro")]
[assembly: AssemblyTitle("Szendo Macro")]
#endif
[assembly: TargetPlatform("Windows7.0")]
[assembly: SupportedOSPlatform("Windows7.0")]


