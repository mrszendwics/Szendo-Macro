using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal static class DiscordMembershipGate
{
	private const string ClientId = "1570853950817574922";
	private const string GuildId = "1442115155793019064";
	private const string VipRoleId = "1571971023861973092";
	private const string BoosterRoleId = "1475539902635577394";
	private const string OwnerRoleId = "1465730661368467682";
	private const string DevRoleId = "1570833125930442862";
	private const string SzendoSoldiersRoleId = "1467932970005430481";
	private const string BannedRetardRoleId = "1571981264909504542";
	private const string UnbanRoleId = "1585102824109379604";
	private const string BetaTesterRoleId = "1582807156888174603";
	private const string FullAccessRoleId1 = "1571908665735250011";
	private const string FullAccessRoleId2 = "1584445254462083083";
	private const string HelperRoleId = "1571907418634457128";
	private const string SrModRoleId = "1489235285509279766";
	private const string AdminRoleId = "1582519260780175440";
	private const string InviteUrl = "https://discord.gg/R2vZdDBmS4";
	private const string RedirectUri = "http://127.0.0.1:43829/callback";
	private const int RedirectPort = 43829;
	private const uint CryptProtectUiForbidden = 0x1;
	private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
	private static readonly SemaphoreSlim GateLock = new SemaphoreSlim(1, 1);
	private static readonly string TokenCachePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SZENDO Macro Premium", "discord-session-v3.bin");
	private static bool _cacheLoaded;
	private static string? _refreshToken;
	private static string? _accessToken;
	private static DateTimeOffset _accessTokenExpiresAt;
	private static DateTimeOffset _lastCheck;
	private static bool _isMember;
	private static LicenseTier _currentRank;
	private static string? _lastDenialReason;

	public static SynchronizationContext? UiSynchronizationContext { get; set; }

	public static bool IsMember => _isMember;
	public static LicenseTier CurrentRank => _currentRank;
	public static bool HasFullAccessRole { get; private set; }
	public static bool HasResetBuildingRole { get; private set; }

	public static bool EnsureMemberAtStartup()
	{
		try
		{
			bool member = CheckMembershipAsync(force: true).GetAwaiter().GetResult();
			if (member)
			{
				return true;
			}

			ShowJoinPrompt(null);
			return false;
		}
		catch (OperationCanceledException)
		{
			return false;
		}
		catch (Exception exception)
		{
			MessageBox.Show("Could not verify Discord server membership. Check your internet connection and restart the macro.\n\n" + exception.Message, "Discord verification failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
			return false;
		}
	}

	public static async Task<bool> CheckMembershipAsync(bool force = false)
	{
		await GateLock.WaitAsync().ConfigureAwait(false);
		try
		{
			if (force)
			{
				_lastDenialReason = null;
			}
			if (!force && _lastCheck != default && DateTimeOffset.UtcNow - _lastCheck < TimeSpan.FromMinutes(10))
			{
				return _isMember;
			}

			EnsureCacheLoaded();
			string accessToken = await GetAccessTokenAsync(forceRefresh: false).ConfigureAwait(false);
			DeviceAccessResult result;
			try
			{
				result = await CheckDiscordRankAsync(accessToken).ConfigureAwait(false);
			}
			catch (UnauthorizedAccessException)
			{
				_accessToken = null;
				string refreshedToken = await GetAccessTokenAsync(forceRefresh: true).ConfigureAwait(false);
				result = await CheckDiscordRankAsync(refreshedToken).ConfigureAwait(false);
			}
			_lastDenialReason = result.Allowed ? null : result.Reason;
			_isMember = result.Allowed;
			// A denial is authoritative. Never leave a previously granted rank active
			// after the server reports a ban, lost membership, or another denial.
			_currentRank = result.Allowed ? result.Rank : LicenseTier.None;
			if (!result.Allowed)
			{
				HasFullAccessRole = false;
				HasResetBuildingRole = false;
			}
			_lastCheck = DateTimeOffset.UtcNow;
			return result.Allowed;
		}
		finally
		{
			GateLock.Release();
		}
	}

	private static async Task<DeviceAccessResult> CheckDiscordRankAsync(string accessToken)
	{
		using HttpRequestMessage memberRequest = CreateDiscordRequest("https://discord.com/api/v10/users/@me/guilds/" + GuildId + "/member", accessToken);
		using HttpResponseMessage memberResponse = await Http.SendAsync(memberRequest).ConfigureAwait(false);
		if (memberResponse.StatusCode == HttpStatusCode.NotFound)
		{
			return new DeviceAccessResult(false, "Join the Szendo Tweaks Discord server to use Szendo Macro.", LicenseTier.None);
		}
		if (memberResponse.StatusCode == HttpStatusCode.Unauthorized || memberResponse.StatusCode == HttpStatusCode.Forbidden)
		{
			throw new UnauthorizedAccessException("Discord sign-in no longer grants access to server roles. Sign in again and approve the role scope.");
		}
		memberResponse.EnsureSuccessStatusCode();
		using JsonDocument memberDocument = JsonDocument.Parse(await memberResponse.Content.ReadAsStringAsync().ConfigureAwait(false));
		HashSet<string> roleIds = new HashSet<string>(StringComparer.Ordinal);
		if (memberDocument.RootElement.TryGetProperty("roles", out JsonElement roles) && roles.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement role in roles.EnumerateArray())
			{
				string? roleId = role.GetString();
				if (!string.IsNullOrWhiteSpace(roleId))
				{
					roleIds.Add(roleId);
				}
			}
		}
		// Szendo Soldiers is intentionally a base role; it never grants VIP,
		// Booster, Owner, or Dev access. The banned role blocks the application
		// before the main window opens, unless the unban role clears it.
		bool hasUnbanRole = roleIds.Contains(UnbanRoleId);
		if (roleIds.Contains(BannedRetardRoleId) && !hasUnbanRole)
		{
			return new DeviceAccessResult(false, "You have been banned from Szendo Macro. You can appeal here: " + InviteUrl, LicenseTier.None);
		}
		HasFullAccessRole = roleIds.Contains(BetaTesterRoleId)
			|| roleIds.Contains(FullAccessRoleId1)
			|| roleIds.Contains(FullAccessRoleId2)
			|| roleIds.Contains(SrModRoleId)
			|| roleIds.Contains(AdminRoleId);
		HasResetBuildingRole = roleIds.Contains(HelperRoleId);
		_ = SzendoSoldiersRoleId;
		LicenseTier rank = roleIds.Contains(OwnerRoleId) ? LicenseTier.Owner
			: roleIds.Contains(DevRoleId) ? LicenseTier.Dev
			: roleIds.Contains(BoosterRoleId) ? LicenseTier.Booster
			: roleIds.Contains(VipRoleId) ? LicenseTier.Vip
			: LicenseTier.None;
		return new DeviceAccessResult(true, "Discord rank verified.", rank);
	}

	private static HttpRequestMessage CreateDiscordRequest(string url, string accessToken)
	{
		HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
		return request;
	}

	public static void MarkMembershipUnavailable()
	{
		_isMember = false;
		_currentRank = LicenseTier.None;
		HasFullAccessRole = false;
		HasResetBuildingRole = false;
	}

	public static void ShowJoinPrompt(IWin32Window? owner)
	{
		if (!string.IsNullOrWhiteSpace(_lastDenialReason)
			&& _lastDenialReason.StartsWith("You have been banned from Szendo Macro", StringComparison.OrdinalIgnoreCase))
		{
			using BannedAccessForm bannedForm = new BannedAccessForm(_lastDenialReason);
			bannedForm.ShowDialog(owner);
			return;
		}
		if (!string.IsNullOrWhiteSpace(_lastDenialReason)
			&& !_lastDenialReason.StartsWith("Join the Szendo Tweaks Discord server", StringComparison.OrdinalIgnoreCase))
		{
			MessageBox.Show(owner, _lastDenialReason, "Szendo Macro access denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}

		DialogResult result = MessageBox.Show(owner, "To use Szendo Macro, you must join the Szendo Tweaks Discord server. Open the invite?", "Discord membership required", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
		if (result == DialogResult.Yes)
		{
			Process.Start(new ProcessStartInfo(InviteUrl) { UseShellExecute = true });
		}
	}

	private static async Task<string> GetAccessTokenAsync(bool forceRefresh)
	{
		EnsureCacheLoaded();
		if (!forceRefresh && !string.IsNullOrWhiteSpace(_accessToken) && _accessTokenExpiresAt > DateTimeOffset.UtcNow.AddMinutes(1))
		{
			return _accessToken;
		}

		if (!string.IsNullOrWhiteSpace(_refreshToken))
		{
			try
			{
				await RefreshTokenAsync().ConfigureAwait(false);
				return _accessToken!;
			}
			catch (InvalidRefreshTokenException)
			{
				_refreshToken = null;
				_accessToken = null;
				DeleteTokenCache();
			}
		}

		await AuthorizeAsync().ConfigureAwait(false);
		return _accessToken!;
	}

	private static Task<DialogResult> ShowSignInPromptAsync()
	{
		const string consentText = "Discord sign-in is required to verify Szendo Tweaks membership and rank roles. Szendo Macro requests your basic profile and your member roles in Szendo Tweaks; it cannot read messages or your full server list. Your encrypted login is remembered on this Windows account until you revoke it in Discord or sign in again. Continue?";
		SynchronizationContext? context = UiSynchronizationContext;
		if (context == null || SynchronizationContext.Current == context)
		{
			return Task.FromResult(MessageBox.Show(consentText, "Discord sign-in", MessageBoxButtons.OKCancel, MessageBoxIcon.Information));
		}
		TaskCompletionSource<DialogResult> completion = new TaskCompletionSource<DialogResult>(TaskCreationOptions.RunContinuationsAsynchronously);
		try
		{
			context.Post(delegate
			{
				try
				{
					completion.TrySetResult(MessageBox.Show(consentText, "Discord sign-in", MessageBoxButtons.OKCancel, MessageBoxIcon.Information));
				}
				catch (Exception exception)
				{
					completion.TrySetException(exception);
				}
			}, null);
		}
		catch (Exception exception)
		{
			completion.TrySetException(exception);
		}
		return completion.Task;
	}

	private static async Task RefreshTokenAsync()
	{
		Dictionary<string, string> values = new Dictionary<string, string>
		{
			["client_id"] = ClientId,
			["grant_type"] = "refresh_token",
			["refresh_token"] = _refreshToken!
		};
		await ExchangeTokenAsync(values).ConfigureAwait(false);
	}

	private static async Task AuthorizeAsync()
	{
		// The periodic membership check can reach this from a thread-pool
		// continuation. Always show the consent prompt on the UI thread so it can
		// never block or race with the window message loop during gameplay.
		DialogResult consent = await ShowSignInPromptAsync().ConfigureAwait(false);
		if (consent != DialogResult.OK)
		{
			throw new OperationCanceledException();
		}

		string verifier = CreateRandomToken(48);
		string state = CreateRandomToken(32);
		string challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
		string authorizeUrl = "https://discord.com/oauth2/authorize?client_id=" + Uri.EscapeDataString(ClientId)
			+ "&response_type=code&redirect_uri=" + Uri.EscapeDataString(RedirectUri)
			+ "&scope=identify%20guilds.members.read&state=" + Uri.EscapeDataString(state)
			+ "&code_challenge=" + Uri.EscapeDataString(challenge)
			+ "&code_challenge_method=S256";

		using TcpListener listener = new TcpListener(IPAddress.Loopback, RedirectPort);
		try
		{
			listener.Start(1);
		}
		catch (SocketException exception) when (exception.SocketErrorCode == SocketError.AddressAlreadyInUse)
		{
			throw new InvalidOperationException(
				"The Discord sign-in callback port " + RedirectPort + " is already in use. Close any other Szendo Macro instance or the app using this local port, then try again.",
				exception);
		}
		Process.Start(new ProcessStartInfo(authorizeUrl) { UseShellExecute = true });

		using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromMinutes(4));
		using TcpClient client = await listener.AcceptTcpClientAsync(timeout.Token).ConfigureAwait(false);
		client.NoDelay = true;
		using NetworkStream stream = client.GetStream();
		using StreamReader reader = new StreamReader(stream, Encoding.ASCII, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
		string? requestLine = await reader.ReadLineAsync(timeout.Token).ConfigureAwait(false);
		while (!string.IsNullOrEmpty(await reader.ReadLineAsync(timeout.Token).ConfigureAwait(false)))
		{
		}

		if (string.IsNullOrWhiteSpace(requestLine))
		{
			throw new InvalidOperationException("The Discord redirect returned an empty request.");
		}

		string[] requestParts = requestLine.Split(' ');
		if (requestParts.Length < 2 || !string.Equals(requestParts[0], "GET", StringComparison.Ordinal) || !Uri.TryCreate("http://127.0.0.1" + requestParts[1], UriKind.Absolute, out Uri? callbackUri) || callbackUri.AbsolutePath != "/callback")
		{
			await SendBrowserResponseAsync(stream, "400 Bad Request", "The redirect request is invalid.").ConfigureAwait(false);
			throw new InvalidOperationException("The Discord redirect URL is invalid.");
		}

		Dictionary<string, string> query = ParseQuery(callbackUri.Query);
		if (!query.TryGetValue("state", out string? receivedState) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(state), Encoding.UTF8.GetBytes(receivedState)))
		{
			await SendBrowserResponseAsync(stream, "400 Bad Request", "State verification failed. Close this page and try again.").ConfigureAwait(false);
			throw new InvalidOperationException("Discord redirect security verification failed.");
		}

		if (query.TryGetValue("error", out string? oauthError))
		{
			await SendBrowserResponseAsync(stream, "200 OK", "Discord sign-in was not completed. You can return to Szendo Macro.").ConfigureAwait(false);
			throw new InvalidOperationException("Discord sign-in was canceled: " + oauthError);
		}

		if (!query.TryGetValue("code", out string? code) || string.IsNullOrWhiteSpace(code))
		{
			await SendBrowserResponseAsync(stream, "400 Bad Request", "Discord did not return an authorization code.").ConfigureAwait(false);
			throw new InvalidOperationException("Discord did not return an authorization code.");
		}

		await SendBrowserResponseAsync(stream, "200 OK", "Discord sign-in completed. You can close this page and return to Szendo Macro.").ConfigureAwait(false);
		Dictionary<string, string> tokenRequest = new Dictionary<string, string>
		{
			["client_id"] = ClientId,
			["grant_type"] = "authorization_code",
			["code"] = code,
			["redirect_uri"] = RedirectUri,
			["code_verifier"] = verifier
		};
		await ExchangeTokenAsync(tokenRequest).ConfigureAwait(false);
	}

	private static async Task ExchangeTokenAsync(Dictionary<string, string> values)
	{
		using FormUrlEncodedContent content = new FormUrlEncodedContent(values);
		using HttpResponseMessage response = await Http.PostAsync("https://discord.com/api/v10/oauth2/token", content).ConfigureAwait(false);
		string responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
		if (!response.IsSuccessStatusCode)
		{
			if (values.TryGetValue("grant_type", out string? grantType) && grantType == "refresh_token" && responseText.Contains("invalid_grant", StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidRefreshTokenException();
			}
			throw new HttpRequestException("Discord OAuth token request failed (HTTP " + (int)response.StatusCode + ").");
		}

		using JsonDocument document = JsonDocument.Parse(responseText);
		JsonElement root = document.RootElement;
		_accessToken = root.GetProperty("access_token").GetString() ?? throw new InvalidOperationException("Discord did not return an access token.");
		int expiresIn = root.TryGetProperty("expires_in", out JsonElement expiresValue) ? expiresValue.GetInt32() : 604800;
		_accessTokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(expiresIn);
		if (root.TryGetProperty("refresh_token", out JsonElement refreshValue))
		{
			_refreshToken = refreshValue.GetString() ?? _refreshToken;
		}
		if (!string.IsNullOrWhiteSpace(_refreshToken))
		{
			SaveTokenCache(_refreshToken);
		}
	}

	private static void EnsureCacheLoaded()
	{
		if (_cacheLoaded)
		{
			return;
		}
		_cacheLoaded = true;
		if (!File.Exists(TokenCachePath))
		{
			return;
		}
		try
		{
			byte[] protectedData = File.ReadAllBytes(TokenCachePath);
			_refreshToken = Encoding.UTF8.GetString(Unprotect(protectedData));
		}
		catch
		{
			_refreshToken = null;
			DeleteTokenCache();
		}
	}

	private static void SaveTokenCache(string refreshToken)
	{
		string temporaryPath = TokenCachePath + ".tmp";
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(TokenCachePath)!);
			byte[] protectedData = Protect(Encoding.UTF8.GetBytes(refreshToken));
			File.WriteAllBytes(temporaryPath, protectedData);
			File.Move(temporaryPath, TokenCachePath, overwrite: true);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException or System.ComponentModel.Win32Exception)
		{
			// The session still works in memory if the token cache cannot be written.
			try
			{
				if (File.Exists(temporaryPath))
				{
					File.Delete(temporaryPath);
				}
			}
			catch
			{
			}
		}
	}

	private static void DeleteTokenCache()
	{
		try
		{
			if (File.Exists(TokenCachePath))
			{
				File.Delete(TokenCachePath);
			}
			if (File.Exists(TokenCachePath + ".tmp"))
			{
				File.Delete(TokenCachePath + ".tmp");
			}
		}
		catch
		{
		}
	}

	private static byte[] Protect(byte[] input)
	{
		DataBlob source = CreateBlob(input);
		DataBlob entropy = default;
		try
		{
			if (!CryptProtectData(ref source, "Szendo Macro Discord sign-in", ref entropy, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out DataBlob result))
			{
				throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
			}
			try
			{
				byte[] output = new byte[result.Length];
				Marshal.Copy(result.Data, output, 0, result.Length);
				return output;
			}
			finally
			{
				LocalFree(result.Data);
			}
		}
		finally
		{
			Marshal.FreeHGlobal(source.Data);
		}
	}

	private static byte[] Unprotect(byte[] input)
	{
		DataBlob source = CreateBlob(input);
		DataBlob entropy = default;
		try
		{
			if (!CryptUnprotectData(ref source, IntPtr.Zero, ref entropy, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out DataBlob result))
			{
				throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
			}
			try
			{
				byte[] output = new byte[result.Length];
				Marshal.Copy(result.Data, output, 0, result.Length);
				return output;
			}
			finally
			{
				LocalFree(result.Data);
			}
		}
		finally
		{
			Marshal.FreeHGlobal(source.Data);
		}
	}

	private static DataBlob CreateBlob(byte[] data)
	{
		IntPtr pointer = Marshal.AllocHGlobal(data.Length);
		Marshal.Copy(data, 0, pointer, data.Length);
		return new DataBlob { Length = data.Length, Data = pointer };
	}

	private static string CreateRandomToken(int byteCount)
	{
		return Base64Url(RandomNumberGenerator.GetBytes(byteCount));
	}

	private static string Base64Url(byte[] value)
	{
		return Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
	}

	private static Dictionary<string, string> ParseQuery(string query)
	{
		Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (string segment in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
		{
			string[] pair = segment.Split('=', 2);
			string key = Uri.UnescapeDataString(pair[0].Replace('+', ' '));
			string value = pair.Length > 1 ? Uri.UnescapeDataString(pair[1].Replace('+', ' ')) : string.Empty;
			values[key] = value;
		}
		return values;
	}

	private static async Task SendBrowserResponseAsync(NetworkStream stream, string status, string message)
	{
		byte[] body = Encoding.UTF8.GetBytes("<!doctype html><html><meta charset=\"utf-8\"><title>Szendo Macro</title><body style=\"font-family:Segoe UI,Arial,sans-serif;background:#111820;color:#eef4f1;padding:3rem\"><h2>Szendo Macro</h2><p>" + WebUtility.HtmlEncode(message) + "</p></body></html>");
		byte[] header = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
		await stream.WriteAsync(header).ConfigureAwait(false);
		await stream.WriteAsync(body).ConfigureAwait(false);
		await stream.FlushAsync().ConfigureAwait(false);
	}

	[DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
	private static extern bool CryptProtectData(ref DataBlob input, string description, ref DataBlob optionalEntropy, IntPtr reserved, IntPtr prompt, uint flags, out DataBlob output);

	[DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
	private static extern bool CryptUnprotectData(ref DataBlob input, IntPtr description, ref DataBlob optionalEntropy, IntPtr reserved, IntPtr prompt, uint flags, out DataBlob output);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr LocalFree(IntPtr memory);

	[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
	private struct DataBlob
	{
		public int Length;
		public IntPtr Data;
	}

	private sealed class InvalidRefreshTokenException : Exception
	{
	}
}
