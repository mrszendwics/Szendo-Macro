using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal static class DeviceBanApiClient
{
	private const string ApiPath = "api/v1/device/check";
	private const string ConsentVersion = "device-enforcement-v1";
	private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
private static readonly string ConsentPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SZENDO Macro Premium", "device-enforcement-consent.txt");

	public static async Task<DeviceAccessResult> CheckAsync(string discordAccessToken, string fingerprint)
	{
		EnsureConsent();
		Uri apiBase = ResolveApiBase();
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, new Uri(apiBase, ApiPath));
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", discordAccessToken);
		request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
		request.Content = new StringContent(JsonSerializer.Serialize(new { deviceFingerprint = fingerprint }), Encoding.UTF8, "application/json");
		using HttpResponseMessage response = await Http.SendAsync(request).ConfigureAwait(false);
		if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
		{
			throw new UnauthorizedAccessException("The enforcement service rejected Discord sign-in.");
		}
		if (!response.IsSuccessStatusCode)
		{
			throw new HttpRequestException("The enforcement service is unavailable (HTTP " + (int)response.StatusCode + "). Try again later.");
		}

		using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
		JsonElement root = document.RootElement;
		bool allowed = root.TryGetProperty("allowed", out JsonElement allowedValue) && allowedValue.ValueKind == JsonValueKind.True;
		string reason = root.TryGetProperty("reason", out JsonElement reasonValue) ? reasonValue.GetString() ?? "Access was denied." : "Access was denied.";
		LicenseTier rank = LicenseTier.None;
		if (root.TryGetProperty("rank", out JsonElement rankValue) && rankValue.ValueKind == JsonValueKind.String)
		{
			rank = rankValue.GetString()?.Trim().ToLowerInvariant() switch
			{
				"vip" => LicenseTier.Vip,
				"booster" => LicenseTier.Booster,
				"owner" => LicenseTier.Owner,
				"dev" => LicenseTier.Dev,
				_ => LicenseTier.None
			};
		}
		return new DeviceAccessResult(allowed, reason, rank);
	}

	private static Uri ResolveApiBase()
	{
		string? configured = Environment.GetEnvironmentVariable("SZENDOTWEAKS_DEVICE_API_URL");
		if (string.IsNullOrWhiteSpace(configured))
		{
			string configPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SZENDO Macro Premium", "device-api-url.txt");
			if (File.Exists(configPath))
			{
				configured = File.ReadAllText(configPath).Trim();
			}
		}
		configured = configured?.Trim();
		if (!Uri.TryCreate(configured, UriKind.Absolute, out Uri? uri)
			|| (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
			|| uri.Host.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("The Szendo Discord service URL is not configured. Set its public HTTPS URL in %LOCALAPPDATA%\\SZENDO Macro Premium\\device-api-url.txt, then restart the macro.");
		}
		return new Uri(uri.ToString().TrimEnd('/') + "/", UriKind.Absolute);
	}

	private static void EnsureConsent()
	{
		try
		{
			if (File.Exists(ConsentPath) && string.Equals(File.ReadAllText(ConsentPath).Trim(), ConsentVersion, StringComparison.Ordinal))
			{
				return;
			}
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}

		DialogResult answer = MessageBox.Show(
			"To enforce device bans, Szendo Macro sends a one-way SHA-256 device fingerprint and your Discord account ID to the Szendo enforcement service. Raw hardware serial values are not sent. The service stores the fingerprint and account association; the server owner can release a device block with /deviceunban. If you decline, the macro cannot continue. Continue?",
			"Device enforcement and privacy",
			MessageBoxButtons.YesNo,
			MessageBoxIcon.Information);
		if (answer != DialogResult.Yes)
		{
			throw new OperationCanceledException("Device enforcement was not accepted.");
		}

		Directory.CreateDirectory(Path.GetDirectoryName(ConsentPath)!);
		File.WriteAllText(ConsentPath, ConsentVersion);
	}
}

internal sealed record DeviceAccessResult(bool Allowed, string Reason, LicenseTier Rank);
