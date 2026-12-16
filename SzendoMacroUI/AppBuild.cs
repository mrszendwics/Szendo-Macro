using System;
using System.IO;

namespace SzendoMacroUI;

internal static class AppBuild
{
#if SZENDO_DEV_BUILD
	public const bool IsDeveloperBuild = true;
	public const bool IsControllerBuild = false;
	public const string DisplayName = "Szendo Macro DEV";
	public const string DataDirectoryName = "SZENDO Macro Dev";
	public const string StartupValueName = "Szendo Macro Dev";
#elif SZENDO_CONTROLLER_BUILD
	public const bool IsDeveloperBuild = false;
	public const bool IsControllerBuild = true;
	public const string DisplayName = "Szendo Macro Controller";
	public const string DataDirectoryName = "SZENDO Macro Controller";
	public const string StartupValueName = "Szendo Macro Controller";
#else
	public const bool IsDeveloperBuild = false;
	public const bool IsControllerBuild = false;
	public const string DisplayName = "Szendo Macro";
	public const string DataDirectoryName = "SZENDO Macro Premium";
	public const string StartupValueName = "Szendo Macro";
#endif

	public static string DataDirectory => Path.Combine(
		Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
		DataDirectoryName);
}
