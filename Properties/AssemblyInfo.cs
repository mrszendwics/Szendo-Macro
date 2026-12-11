using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;

[assembly: AssemblyCompany("SZENDO")]
[assembly: AssemblyConfiguration("Release")]
[assembly: AssemblyDescription("SZENDO gaming macro suite for Windows.")]
#if SZENDO_DEV_BUILD
[assembly: AssemblyFileVersion("1.5.90.0")]
[assembly: AssemblyInformationalVersion("1.5.90-dev")]
[assembly: AssemblyVersion("1.5.90.0")]
[assembly: AssemblyProduct("Szendo Macro Dev")]
[assembly: AssemblyTitle("Szendo Macro Dev")]
#else
[assembly: AssemblyFileVersion("1.5.90.0")]
[assembly: AssemblyInformationalVersion("1.5.90")]
[assembly: AssemblyProduct("Szendo Macro")]
[assembly: AssemblyTitle("Szendo Macro")]
#endif
[assembly: TargetPlatform("Windows7.0")]
[assembly: SupportedOSPlatform("Windows7.0")]


