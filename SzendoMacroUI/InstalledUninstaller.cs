using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SzendoMacroUI;

internal static class InstalledUninstaller
{
    private const string ProductFolder = "Szendo Macro";
    private const string UninstallKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Szendo Macro";
    private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
    private const string StartupValueName = "Szendo Macro";
    private const string LegacyStartupValueName = "SZENDO Macro Premium";
    private const int MoveFileDelayUntilReboot = 4;

    [DllImport("kernel32.dll", EntryPoint = "MoveFileExW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MoveFileEx(string existingFileName, string? newFileName, int flags);

    public static void Run()
    {
        string installDirectory = Path.GetFullPath(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            ProductFolder)).TrimEnd(Path.DirectorySeparatorChar);
        string currentDirectory = Path.GetFullPath(AppContext.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar);

        // The uninstaller is intentionally limited to the per-user Programs
        // folder, but use the actual running executable instead of assuming a
        // fixed filename. This also handles versioned/renamed installed builds.
        string currentExecutable = Path.GetFullPath(Environment.ProcessPath ??
            Path.Combine(currentDirectory, "Szendo Macro.exe"));

        if (!string.Equals(installDirectory, currentDirectory, StringComparison.OrdinalIgnoreCase)
            || !currentDirectory.StartsWith(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("The uninstaller can only remove the registered Szendo Macro installation.",
                "Uninstall blocked", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (MessageBox.Show("Remove Szendo Macro and its shortcuts?\n\nYour profiles and settings will be kept. Windows will finish removing the program file after a restart.",
            "Uninstall Szendo Macro", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            ScheduleProgramRemoval(installDirectory, currentExecutable);
            RemoveShortcuts();
            RemoveRegistration();

            MessageBox.Show("Szendo Macro has been removed from Windows startup and Installed Apps. The program file will be deleted after the next restart. Your profiles and settings were kept.",
                "Uninstall scheduled", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is Win32Exception || ex is System.Security.SecurityException)
        {
            MessageBox.Show("Uninstall could not complete.\n\n" + ex.Message,
                "Uninstall error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void ScheduleProgramRemoval(string installDirectory, string currentExecutable)
    {
        if (!File.Exists(currentExecutable))
        {
            throw new FileNotFoundException("The installed Szendo Macro executable was not found.", currentExecutable);
        }

        if (!MoveFileEx(currentExecutable, null, MoveFileDelayUntilReboot))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not schedule the running application for removal.");
        }

        foreach (string file in Directory.GetFiles(installDirectory))
        {
            if (!string.Equals(Path.GetFullPath(file), currentExecutable, StringComparison.OrdinalIgnoreCase))
            {
                MoveFileEx(file, null, MoveFileDelayUntilReboot);
            }
        }

        // Windows removes the directory once the scheduled files are gone.
        MoveFileEx(installDirectory, null, MoveFileDelayUntilReboot);
    }

    private static void RemoveShortcuts()
    {
        string startMenuFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs",
            ProductFolder);
        DeleteIfPresent(Path.Combine(startMenuFolder, "Szendo Macro.lnk"));
        DeleteIfPresent(Path.Combine(startMenuFolder, "Uninstall Szendo Macro.lnk"));

        if (Directory.Exists(startMenuFolder) && Directory.GetFileSystemEntries(startMenuFolder).Length == 0)
        {
            Directory.Delete(startMenuFolder);
        }

        DeleteIfPresent(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            "Szendo Macro.lnk"));
    }

    private static void DeleteIfPresent(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void RemoveRegistration()
    {
        using (RegistryKey? runKey = Registry.CurrentUser.OpenSubKey(RunKey, writable: true))
        {
            runKey?.DeleteValue(StartupValueName, throwOnMissingValue: false);
            runKey?.DeleteValue(LegacyStartupValueName, throwOnMissingValue: false);
        }

        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, throwOnMissingSubKey: false);
    }
}
