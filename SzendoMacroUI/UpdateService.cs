using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace SzendoMacroUI;

internal static class UpdateService
{
    private const string LatestReleaseApi = "https://api.github.com/repos/samsunghuto67/Szendo-Macro/releases/latest";

    public static async Task<bool> CheckAndStartSetupAsync()
    {
        try
        {
            using HttpClient client = new() { Timeout = TimeSpan.FromSeconds(8) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SzendoMacro-Updater");
            using JsonDocument document = JsonDocument.Parse(await client.GetStringAsync(LatestReleaseApi));
            JsonElement root = document.RootElement;
            string tag = root.TryGetProperty("tag_name", out JsonElement tagElement) ? tagElement.GetString() ?? "" : "";
            if (!TryParseVersion(tag, out Version? latest)) return false;
            Version current = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0);
            if (latest <= current) return false;

            string? downloadUrl = null;
            if (root.TryGetProperty("assets", out JsonElement assets))
            {
                foreach (JsonElement asset in assets.EnumerateArray())
                {
                    string name = asset.TryGetProperty("name", out JsonElement nameElement) ? nameElement.GetString() ?? "" : "";
                    if (name.Contains("Setup", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.TryGetProperty("browser_download_url", out JsonElement urlElement) ? urlElement.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(downloadUrl)) break;
                    }
                }
            }
            if (string.IsNullOrWhiteSpace(downloadUrl)) return false;

            string updatePath = Path.Combine(Path.GetTempPath(), "SzendoMacro-Update-" + latest + ".exe");
            byte[] setup = await client.GetByteArrayAsync(downloadUrl);
            await File.WriteAllBytesAsync(updatePath, setup);
            Process.Start(new ProcessStartInfo
            {
                FileName = updatePath,
                Arguments = "--silent",
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(updatePath) ?? Path.GetTempPath()
            });
            return true;
        }
        catch
        {
            // Updating is optional; a network outage must never stop the macro from starting.
            return false;
        }
    }

    private static bool TryParseVersion(string value, out Version? version)
    {
        string normalized = value.Trim().TrimStart('v', 'V').Split('-', '+')[0];
        return Version.TryParse(normalized, out version);
    }
}
