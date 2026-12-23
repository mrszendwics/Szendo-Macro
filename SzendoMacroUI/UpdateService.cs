using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SzendoMacroUI;

internal sealed record UpdateRelease(
	Version Version,
	string Tag,
	string Title,
	string DownloadUrl,
	long Size,
	string? Notes,
	string HtmlUrl);

internal sealed record UpdateCheckResult(
	bool Success,
	bool UpdateAvailable,
	Version CurrentVersion,
	UpdateRelease? Release,
	string Message);

internal sealed record UpdateProgress(long BytesReceived, long? TotalBytes)
{
	public double? Percent => TotalBytes is > 0 ? Math.Clamp(BytesReceived * 100.0 / TotalBytes.Value, 0, 100) : null;
}

internal sealed record UpdateInstallResult(bool Success, string Message);

internal static class UpdateService
{
	private const string LatestReleaseApi = "https://api.github.com/repos/mrszendwics/Szendo-Macro/releases/latest";
	private const string UpdateFilePrefix = "SzendoMacro-Update-";
	private const long MinimumSetupSize = 50_000_000L;
	private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(20);
	private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(30);
	private static readonly TimeSpan AttemptCooldown = TimeSpan.FromHours(24);

	public static Version CurrentVersion
	{
		get
		{
			Assembly? entryAssembly = Assembly.GetEntryAssembly();
			Version? assemblyVersion = entryAssembly?.GetName().Version;
			if (assemblyVersion == null || (assemblyVersion.Major == 0 && assemblyVersion.Minor == 0 && assemblyVersion.Build <= 0))
			{
				// Some single-file publish configurations report a 0.0.0.0 assembly version.
				// Fall back to the informational version so the updater never re-offers
				// the already installed release in a loop.
				string? informationalVersion = entryAssembly?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
				if (TryParseVersion(informationalVersion ?? string.Empty, out Version? parsedVersion) && parsedVersion != null)
				{
					assemblyVersion = parsedVersion;
				}
			}
			return NormalizeVersion(assemblyVersion ?? new Version(0, 0, 0));
		}
	}

	public static string CurrentVersionText
	{
		get
		{
			Version current = CurrentVersion;
			return AppBuild.IsDeveloperBuild ? current.ToString(3) + "-dev" : current.ToString(3);
		}
	}

	private static string AttemptMarkerPath => Path.Combine(AppBuild.DataDirectory, "update-attempt.txt");

	public static async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
	{
		Version current = CurrentVersion;
		try
		{
			using HttpClient client = CreateClient();
			using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			timeout.CancelAfter(ApiTimeout);
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApi);
			request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
			using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, timeout.Token).ConfigureAwait(false);
			if (!response.IsSuccessStatusCode)
			{
				return new UpdateCheckResult(false, false, current, null, "Could not check for updates (GitHub returned HTTP " + (int)response.StatusCode + ").");
			}

			string json = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
			using JsonDocument document = JsonDocument.Parse(json);
			JsonElement root = document.RootElement;
			string tag = root.TryGetProperty("tag_name", out JsonElement tagElement) ? tagElement.GetString() ?? "" : "";
			if (!TryParseVersion(tag, out Version? latest))
			{
				return new UpdateCheckResult(false, false, current, null, "The latest release does not have a valid version tag.");
			}

			latest = NormalizeVersion(latest!);
			string title = root.TryGetProperty("name", out JsonElement titleElement) ? titleElement.GetString() ?? tag : tag;
			string? notes = root.TryGetProperty("body", out JsonElement bodyElement) ? bodyElement.GetString() : null;
			string htmlUrl = root.TryGetProperty("html_url", out JsonElement urlElement) ? urlElement.GetString() ?? "" : "";
			if (latest <= current)
			{
				ClearAttemptMarker(current);
				return new UpdateCheckResult(true, false, current, null, "You are running the latest version (v" + current.ToString(3) + ").");
			}

			string? downloadUrl = null;
			long assetSize = 0;
			if (root.TryGetProperty("assets", out JsonElement assets) && assets.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement asset in assets.EnumerateArray())
				{
					string name = asset.TryGetProperty("name", out JsonElement nameElement) ? nameElement.GetString() ?? "" : "";
					if (!name.Contains("Setup", StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}

					string? candidateUrl = asset.TryGetProperty("browser_download_url", out JsonElement downloadElement) ? downloadElement.GetString() : null;
					if (string.IsNullOrWhiteSpace(candidateUrl))
					{
						continue;
					}

					downloadUrl = candidateUrl;
					if (asset.TryGetProperty("size", out JsonElement sizeElement) && sizeElement.TryGetInt64(out long parsedSize))
					{
						assetSize = parsedSize;
					}
					break;
				}
			}

			if (string.IsNullOrWhiteSpace(downloadUrl))
			{
				return new UpdateCheckResult(false, false, current, null, "Update v" + latest.ToString(3) + " was found, but it has no setup download attached.");
			}

			UpdateRelease release = new UpdateRelease(latest, tag, string.IsNullOrWhiteSpace(title) ? "Szendo Macro v" + latest.ToString(3) : title, downloadUrl, assetSize, notes, htmlUrl);
			return new UpdateCheckResult(true, true, current, release, "Update v" + latest.ToString(3) + " is available. Installed version: v" + current.ToString(3) + ".");
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			return new UpdateCheckResult(false, false, current, null, "Update check cancelled.");
		}
		catch (OperationCanceledException)
		{
			return new UpdateCheckResult(false, false, current, null, "The update check timed out. Check your internet connection and try again.");
		}
		catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or InvalidOperationException or UriFormatException)
		{
			return new UpdateCheckResult(false, false, current, null, "Could not check for updates: " + exception.Message);
		}
		catch (Exception exception)
		{
			Program.RecordRecoverableException(exception, "Update check");
			return new UpdateCheckResult(false, false, current, null, "Could not check for updates right now. Please try again later.");
		}
	}

	public static async Task<UpdateInstallResult> InstallUpdateAsync(UpdateRelease release, IProgress<UpdateProgress>? progress = null, CancellationToken cancellationToken = default)
	{
		CleanupDownloadedInstallers();
		string partPath = Path.Combine(Path.GetTempPath(), UpdateFilePrefix + release.Version.ToString(3) + ".exe.part");
		string updatePath = Path.Combine(Path.GetTempPath(), UpdateFilePrefix + release.Version.ToString(3) + ".exe");
		try
		{
			if (!Uri.TryCreate(release.DownloadUrl, UriKind.Absolute, out Uri? downloadUri) || (downloadUri.Scheme != Uri.UriSchemeHttps && downloadUri.Scheme != Uri.UriSchemeHttp))
			{
				return new UpdateInstallResult(false, "The update download link is invalid.");
			}

			using HttpClient client = CreateClient();
			using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			timeout.CancelAfter(DownloadTimeout);
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, downloadUri);
			using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
			if (!response.IsSuccessStatusCode)
			{
				return new UpdateInstallResult(false, "The update download failed (GitHub returned HTTP " + (int)response.StatusCode + ").");
			}

			long? totalBytes = response.Content.Headers.ContentLength;
			if (release.Size > 0 && totalBytes.HasValue && totalBytes.Value != release.Size)
			{
				totalBytes = release.Size;
			}
			if (totalBytes.HasValue && totalBytes.Value < MinimumSetupSize)
			{
				return new UpdateInstallResult(false, "The update file on GitHub looks incomplete. Please try again later.");
			}

			progress?.Report(new UpdateProgress(0, totalBytes));
			try
			{
				if (File.Exists(partPath))
				{
					File.Delete(partPath);
				}
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
			}

			long received = 0;
			DateTime lastReport = DateTime.MinValue;
			using (Stream source = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false))
			using (FileStream destination = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024, useAsync: true))
			{
				byte[] buffer = new byte[1024 * 1024];
				int read;
				while ((read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), timeout.Token).ConfigureAwait(false)) > 0)
				{
					await destination.WriteAsync(buffer.AsMemory(0, read), timeout.Token).ConfigureAwait(false);
					received += read;
					DateTime now = DateTime.UtcNow;
					if ((now - lastReport).TotalMilliseconds >= 150 || (totalBytes.HasValue && received >= totalBytes.Value))
					{
						lastReport = now;
						progress?.Report(new UpdateProgress(received, totalBytes));
					}
				}
				await destination.FlushAsync(timeout.Token).ConfigureAwait(false);
			}

			long fileSize = new FileInfo(partPath).Length;
			if (totalBytes.HasValue && fileSize != totalBytes.Value)
			{
				TryDeleteFile(partPath);
				return new UpdateInstallResult(false, "The update download was incomplete (" + fileSize + " of " + totalBytes.Value + " bytes). Please try again.");
			}
			if (fileSize < MinimumSetupSize)
			{
				TryDeleteFile(partPath);
				return new UpdateInstallResult(false, "The downloaded update file is incomplete. Please try again.");
			}

			progress?.Report(new UpdateProgress(fileSize, totalBytes ?? fileSize));
			File.Move(partPath, updatePath, overwrite: true);
			try
			{
				Process.Start(new ProcessStartInfo
				{
					FileName = updatePath,
					Arguments = "--silent",
					UseShellExecute = true,
					WorkingDirectory = Path.GetDirectoryName(updatePath) ?? Path.GetTempPath()
				});
			}
			catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
			{
				TryDeleteFile(updatePath);
				return new UpdateInstallResult(false, "The update could not be started: " + exception.Message);
			}

			RecordAttempt(release.Version);
			return new UpdateInstallResult(true, "Update v" + release.Version.ToString(3) + " downloaded. Restarting Szendo Macro to install it...");
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			TryDeleteFile(partPath);
			return new UpdateInstallResult(false, "Update download cancelled.");
		}
		catch (OperationCanceledException)
		{
			TryDeleteFile(partPath);
			return new UpdateInstallResult(false, "The update download timed out. Check your internet connection and try again.");
		}
		catch (Exception exception) when (exception is HttpRequestException or IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
		{
			TryDeleteFile(partPath);
			return new UpdateInstallResult(false, "The update could not be installed: " + exception.Message);
		}
		catch (Exception exception)
		{
			TryDeleteFile(partPath);
			Program.RecordRecoverableException(exception, "Update installation");
			return new UpdateInstallResult(false, "The update could not be installed right now. Please try again later.");
		}
	}

	public static async Task<bool> CheckAndStartSetupAsync()
	{
		try
		{
			// Remove any setup file left behind by a previous update before checking again.
			CleanupDownloadedInstallers();
			// Never auto-install in development or controller builds.
			if (AppBuild.IsDeveloperBuild || AppBuild.IsControllerBuild)
			{
				return false;
			}

			UpdateCheckResult check = await CheckForUpdatesAsync().ConfigureAwait(false);
			if (!check.Success || !check.UpdateAvailable || check.Release == null)
			{
				return false;
			}
			if (WasRecentlyAttempted(check.Release.Version))
			{
				return false;
			}

			UpdateInstallResult result = await InstallUpdateAsync(check.Release).ConfigureAwait(false);
			return result.Success;
		}
		catch (Exception exception)
		{
			// Updating is optional; a network outage must never stop the macro from starting.
			Program.RecordRecoverableException(exception, "Startup update check");
			return false;
		}
	}

	/// <summary>
	/// Deletes updater setup downloads from the temp folder. The app only keeps these
	/// files while an update is being installed, so any leftover copy is removed on
	/// startup and before a new download to free the ~309 MB disk space.
	/// </summary>
	public static void CleanupDownloadedInstallers()
	{
		CleanupDownloadedInstallers(secureWipe: false, retryAttempts: 1);
	}

	/// <summary>
	/// Permanently removes leftover updater setup files. With <paramref name="secureWipe"/>
	/// the file contents are overwritten with zeros before unlinking so the ~309 MB setup
	/// is really gone, and <paramref name="retryAttempts"/> lets the cleanup win the race
	/// against a setup executable that is still shutting down.
	/// </summary>
	public static void CleanupDownloadedInstallers(bool secureWipe, int retryAttempts = 1)
	{
		retryAttempts = Math.Clamp(retryAttempts, 1, 30);
		for (int attempt = 1; attempt <= retryAttempts; attempt++)
		{
			bool allRemoved = true;
			try
			{
				string tempDirectory = Path.GetTempPath();
				foreach (string file in Directory.EnumerateFiles(tempDirectory, UpdateFilePrefix + "*"))
				{
					if (!TryWipeAndDelete(file, secureWipe))
					{
						allRemoved = false;
					}
				}
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
			{
				allRemoved = false;
			}

			if (allRemoved || attempt == retryAttempts)
			{
				return;
			}
			// The setup that launched this app may still be exiting; wait and retry.
			Thread.Sleep(500);
		}
	}

	private static bool TryWipeAndDelete(string path, bool secureWipe)
	{
		try
		{
			if (!File.Exists(path))
			{
				return true;
			}
			if (secureWipe)
			{
				// Overwrite the whole setup with zeros before deleting so the 309 MB
				// file cannot be recovered from free space afterwards.
				using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None, 1024 * 1024))
				{
					byte[] zeros = new byte[1024 * 1024];
					long remaining = stream.Length;
					while (remaining > 0)
					{
						int chunk = (int)Math.Min(zeros.Length, remaining);
						stream.Write(zeros, 0, chunk);
						remaining -= chunk;
					}
					stream.Flush(flushToDisk: true);
				}
			}
			File.Delete(path);
			return true;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
		{
			// Locked by a still-running setup or blocked by policy; the caller retries
			// or the next startup removes it.
			return false;
		}
	}

	private static HttpClient CreateClient()
	{
		HttpClient client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
		client.DefaultRequestHeaders.UserAgent.ParseAdd("SzendoMacro-Updater/2.0");
		return client;
	}

	private static bool TryParseVersion(string value, out Version? version)
	{
		version = null;
		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		string normalized = value.Trim().TrimStart('v', 'V').Split('-', '+')[0];
		if (string.IsNullOrWhiteSpace(normalized))
		{
			return false;
		}
		int dots = 0;
		foreach (char character in normalized)
		{
			if (character == '.')
			{
				dots++;
			}
			else if (!char.IsDigit(character))
			{
				return false;
			}
		}
		if (dots == 0)
		{
			normalized += ".0.0";
		}
		else if (dots == 1)
		{
			normalized += ".0";
		}
		return Version.TryParse(normalized, out version);
	}

	private static Version NormalizeVersion(Version version)
	{
		return new Version(version.Major, version.Minor, Math.Max(0, version.Build));
	}

	private static bool WasRecentlyAttempted(Version version)
	{
		try
		{
			if (!File.Exists(AttemptMarkerPath))
			{
				return false;
			}
			string[] parts = File.ReadAllText(AttemptMarkerPath).Trim().Split('|');
			if (parts.Length < 2 || !Version.TryParse(parts[0], out Version? attempted) || !DateTime.TryParse(parts[1], null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime attemptedUtc))
			{
				return false;
			}
			return NormalizeVersion(attempted) == version && DateTime.UtcNow - attemptedUtc.ToUniversalTime() < AttemptCooldown;
		}
		catch
		{
			return false;
		}
	}

	private static void RecordAttempt(Version version)
	{
		try
		{
			Directory.CreateDirectory(AppBuild.DataDirectory);
			File.WriteAllText(AttemptMarkerPath, NormalizeVersion(version).ToString(3) + "|" + DateTime.UtcNow.ToString("O"));
		}
		catch
		{
			// The marker only prevents repeated automatic installs; it is not required for updating.
		}
	}

	private static void ClearAttemptMarker(Version current)
	{
		try
		{
			if (!File.Exists(AttemptMarkerPath))
			{
				return;
			}
			string[] parts = File.ReadAllText(AttemptMarkerPath).Trim().Split('|');
			if (parts.Length == 0 || !Version.TryParse(parts[0], out Version? attempted) || NormalizeVersion(attempted) <= current)
			{
				File.Delete(AttemptMarkerPath);
			}
		}
		catch
		{
		}
	}

	private static void TryDeleteFile(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
	}
}
