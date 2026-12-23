using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace SzendoMacroUI;

/// <summary>
/// Reversible input / ping / FPS tweaks shown on the Tweaks page (Hone-style
/// Windows optimizations). Every action first exports the registry keys it
/// touches to the given backup folder. Tweaks that need administrator rights
/// run a single hidden, elevated PowerShell script.
/// </summary>
internal static class TweakActions
{
	public static void Apply(string tweakId, string backupDirectory)
	{
		switch (tweakId)
		{
		case "MOUSE_FEEDBACK":
			Backup(backupDirectory, ("HKCU\\Control Panel\\Mouse", "mouse.reg"));
			SetHkcuString("Control Panel\\Mouse", "MouseTrails", "0");
			SetHkcuString("Control Panel\\Mouse", "ClickLock", "0");
			SetHkcuString("Control Panel\\Mouse", "SnapToDefaultButton", "0");
			SetHkcuString("Control Panel\\Mouse", "MouseHoverTime", "0");
			break;
		case "FOCUS_RECOVERY":
			Backup(backupDirectory, ("HKCU\\Control Panel\\Desktop", "desktop.reg"));
			SetHkcuDword("Control Panel\\Desktop", "ForegroundLockTimeout", 0);
			SetHkcuDword("Control Panel\\Desktop", "ActiveWindowTracking", 0);
			break;
		case "ACCESSIBILITY_KEYS":
			Backup(backupDirectory, ("HKCU\\Control Panel\\Accessibility\\StickyKeys", "stickykeys.reg"), ("HKCU\\Control Panel\\Accessibility\\Keyboard Response", "keyboard-response.reg"), ("HKCU\\Control Panel\\Accessibility\\ToggleKeys", "togglekeys.reg"));
			SetHkcuString("Control Panel\\Accessibility\\StickyKeys", "Flags", "506");
			SetHkcuString("Control Panel\\Accessibility\\Keyboard Response", "Flags", "122");
			SetHkcuString("Control Panel\\Accessibility\\ToggleKeys", "Flags", "58");
			break;
		case "INPUT_QUEUE":
			Backup(backupDirectory, ("HKLM\\SYSTEM\\CurrentControlSet\\Services\\mouclass\\Parameters", "mouclass-parameters.reg"), ("HKLM\\SYSTEM\\CurrentControlSet\\Services\\kbdclass\\Parameters", "kbdclass-parameters.reg"));
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				$m = 'HKLM:\SYSTEM\CurrentControlSet\Services\mouclass\Parameters'
				$k = 'HKLM:\SYSTEM\CurrentControlSet\Services\kbdclass\Parameters'
				if (-not (Test-Path $m)) { New-Item -Path $m -Force | Out-Null }
				if (-not (Test-Path $k)) { New-Item -Path $k -Force | Out-Null }
				New-ItemProperty -Path $m -Name 'MouseDataQueueSize' -Value 200 -PropertyType DWord -Force | Out-Null
				New-ItemProperty -Path $k -Name 'KeyboardDataQueueSize' -Value 200 -PropertyType DWord -Force | Out-Null
				""");
			break;
		case "GAME_DVR":
			Backup(backupDirectory, ("HKCU\\System\\GameConfigStore", "gameconfigstore.reg"), ("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "gamedvr.reg"), ("HKCU\\Software\\Microsoft\\GameBar", "gamebar.reg"), ("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR", "gamedvr-policy.reg"));
			SetHkcuDword("System\\GameConfigStore", "GameDVR_Enabled", 0);
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled", 0);
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "HistoricalCaptureEnabled", 0);
			SetHkcuDword("Software\\Microsoft\\GameBar", "AutoGameModeEnabled", 1);
			SetHkcuDword("Software\\Microsoft\\GameBar", "AllowAutoGameMode", 1);
			SetHkcuDword("Software\\Microsoft\\GameBar", "ShowStartupPanel", 0);
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				$p = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\GameDVR'
				if (-not (Test-Path $p)) { New-Item -Path $p -Force | Out-Null }
				New-ItemProperty -Path $p -Name 'AllowGameDVR' -Value 0 -PropertyType DWord -Force | Out-Null
				""");
			break;
		case "FULLSCREEN_OPT":
			Backup(backupDirectory, ("HKCU\\System\\GameConfigStore", "gameconfigstore.reg"));
			SetHkcuDword("System\\GameConfigStore", "GameDVR_FSEBehaviorMode", 2);
			SetHkcuDword("System\\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 1);
			SetHkcuDword("System\\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible", 1);
			SetHkcuDword("System\\GameConfigStore", "GameDVR_EFSEFeatureFlags", 0);
			break;
		case "VISUAL_FX":
			Backup(backupDirectory, ("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VisualEffects", "visualfx.reg"), ("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "personalize.reg"), ("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "explorer-advanced.reg"), ("HKCU\\Control Panel\\Desktop", "desktop.reg"), ("HKCU\\Control Panel\\Desktop\\WindowMetrics", "windowmetrics.reg"));
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VisualEffects", "VisualFXSetting", 2);
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "EnableTransparency", 0);
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarAnimations", 0);
			SetHkcuString("Control Panel\\Desktop", "DragFullWindows", "0");
			SetHkcuString("Control Panel\\Desktop", "MenuShowDelay", "0");
			SetHkcuBinary("Control Panel\\Desktop", "UserPreferencesMask", new byte[] { 0x90, 0x12, 0x03, 0x80, 0x10, 0x00, 0x00, 0x00 });
			SetHkcuString("Control Panel\\Desktop\\WindowMetrics", "MinAnimate", "0");
			break;
		case "BACKGROUND_APPS":
			Backup(backupDirectory, ("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications", "bgapps.reg"), ("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "contentdelivery.reg"), ("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppPrivacy", "appprivacy-policy.reg"), ("HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent", "cloudcontent-policy.reg"));
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications", "GlobalUserDisabled", 1);
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0);
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338388Enabled", 0);
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0);
			SetHkcuDword("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SoftLandingEnabled", 0);
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				$appPrivacy = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy'
				if (-not (Test-Path $appPrivacy)) { New-Item -Path $appPrivacy -Force | Out-Null }
				New-ItemProperty -Path $appPrivacy -Name 'LetAppsRunInBackground' -Value 2 -PropertyType DWord -Force | Out-Null
				$cloud = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent'
				if (-not (Test-Path $cloud)) { New-Item -Path $cloud -Force | Out-Null }
				New-ItemProperty -Path $cloud -Name 'DisableWindowsConsumerFeatures' -Value 1 -PropertyType DWord -Force | Out-Null
				""");
			break;
		case "POWER_THROTTLING":
			Backup(backupDirectory, ("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Power\\PowerThrottling", "powerthrottling.reg"));
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				$p = 'HKLM:\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling'
				if (-not (Test-Path $p)) { New-Item -Path $p -Force | Out-Null }
				New-ItemProperty -Path $p -Name 'PowerThrottlingOff' -Value 1 -PropertyType DWord -Force | Out-Null
				""");
			break;
		case "CPU_SCHEDULING":
			Backup(backupDirectory, ("HKLM\\SYSTEM\\CurrentControlSet\\Control\\PriorityControl", "prioritycontrol.reg"));
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				New-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\PriorityControl' -Name 'Win32PrioritySeparation' -Value 38 -PropertyType DWord -Force | Out-Null
				""");
			break;
		case "MMCSS_GAMES":
			Backup(backupDirectory, ("HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile", "systemprofile.reg"), ("HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games", "systemprofile-games.reg"));
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				$games = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games'
				if (-not (Test-Path $games)) { New-Item -Path $games -Force | Out-Null }
				New-ItemProperty -Path $games -Name 'GPU Priority' -Value 8 -PropertyType DWord -Force | Out-Null
				New-ItemProperty -Path $games -Name 'Priority' -Value 6 -PropertyType DWord -Force | Out-Null
				New-ItemProperty -Path $games -Name 'Scheduling Category' -Value 'High' -PropertyType String -Force | Out-Null
				New-ItemProperty -Path $games -Name 'SFIO Priority' -Value 'High' -PropertyType String -Force | Out-Null
				$sp = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile'
				New-ItemProperty -Path $sp -Name 'SystemResponsiveness' -Value 0 -PropertyType DWord -Force | Out-Null
				New-ItemProperty -Path $sp -Name 'NetworkThrottlingIndex' -Value -1 -PropertyType DWord -Force | Out-Null
				""");
			break;
		case "HAGS_OFF":
			Backup(backupDirectory, ("HKLM\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", "graphicsdrivers.reg"));
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				New-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' -Name 'HwSchMode' -Value 1 -PropertyType DWord -Force | Out-Null
				""");
			break;
		case "CORE_PARKING":
			SaveActivePowerPlan(backupDirectory);
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				powercfg /setacvalueindex scheme_current sub_processor CPMINCORES 100
				if ($LASTEXITCODE -ne 0) { exit 1 }
				powercfg /setactive scheme_current
				exit $LASTEXITCODE
				""");
			break;
		case "USB_SUSPEND":
			SaveActivePowerPlan(backupDirectory);
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				powercfg /setacvalueindex scheme_current 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0
				if ($LASTEXITCODE -ne 0) { exit 1 }
				powercfg /setactive scheme_current
				exit $LASTEXITCODE
				""");
			break;
		case "PCIE_ASPM":
			SaveActivePowerPlan(backupDirectory);
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				powercfg /setacvalueindex scheme_current 501a4d13-42af-4429-9fd1-a8218c268e20 ee12f906-d277-404b-b6da-e5fa1a576df5 0
				if ($LASTEXITCODE -ne 0) { exit 1 }
				powercfg /setactive scheme_current
				exit $LASTEXITCODE
				""");
			break;
		case "ULTIMATE_PERF":
			SaveActivePowerPlan(backupDirectory);
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				$guid = 'e9a42b02-d5df-448d-aa00-03f14749eb61'
				$existing = powercfg /list | Select-String -SimpleMatch $guid
				if ($existing) {
					powercfg /setactive $guid
					exit $LASTEXITCODE
				}
				$out = (powercfg -duplicatescheme $guid) -join "`n"
				if ($out -match '([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})') {
					powercfg /setactive $Matches[1]
					exit $LASTEXITCODE
				}
				exit 1
				""");
			break;
		case "TCP_NODELAY":
			Backup(backupDirectory, ("HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces", "tcpip-interfaces.reg"));
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				$base = 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces'
				$count = 0
				Get-ChildItem -Path $base -ErrorAction Stop | ForEach-Object {
					New-ItemProperty -Path $_.PSPath -Name 'TcpAckFrequency' -Value 1 -PropertyType DWord -Force | Out-Null
					New-ItemProperty -Path $_.PSPath -Name 'TCPNoDelay' -Value 1 -PropertyType DWord -Force | Out-Null
					New-ItemProperty -Path $_.PSPath -Name 'TcpDelAckTicks' -Value 0 -PropertyType DWord -Force | Out-Null
					$count++
				}
				if ($count -eq 0) { exit 1 }
				""");
			break;
		case "TCP_GLOBAL":
			SaveCommandOutput("netsh.exe", "int tcp show global", Path.Combine(backupDirectory, "tcp-global-before.txt"));
			RunElevatedPowerShell("""
				$commands = @(
					@('int','tcp','set','heuristics','disabled'),
					@('int','tcp','set','global','ecncapability=disabled'),
					@('int','tcp','set','global','autotuninglevel=normal'),
					@('int','tcp','set','global','timestamps=disabled')
				)
				$ok = 0
				foreach ($c in $commands) {
					& netsh @c | Out-Null
					if ($LASTEXITCODE -eq 0) { $ok++ }
				}
				if ($ok -eq 0) { exit 1 }
				exit 0
				""");
			break;
		case "NIC_PROFILE":
			Backup(backupDirectory, ("HKLM\\SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}", "nic-class.reg"));
			RunElevatedPowerShell("""
				$ErrorActionPreference = 'Stop'
				$adapters = @(Get-NetAdapter -Physical -ErrorAction SilentlyContinue | Where-Object { $_.Status -eq 'Up' })
				if ($adapters.Count -eq 0) { exit 1 }
				foreach ($a in $adapters) {
					$n = $a.Name
					try { Disable-NetAdapterPowerManagement -Name $n -NoRestart -ErrorAction SilentlyContinue | Out-Null } catch { }
					foreach ($d in @('Energy Efficient Ethernet','Energy-Efficient Ethernet','Green Ethernet','Ultra Low Power Mode','Interrupt Moderation')) {
						try { Set-NetAdapterAdvancedProperty -Name $n -DisplayName $d -DisplayValue 'Disabled' -NoRestart -ErrorAction SilentlyContinue | Out-Null } catch { }
					}
				}
				exit 0
				""", 90000);
			break;
		case "DNS_FLUSH":
			RunHiddenCommand("ipconfig.exe", "/flushdns");
			RunHiddenCommand("netsh.exe", "interface ip delete arpcache");
			RunHiddenCommand("arp.exe", "-d *");
			break;
		default:
			throw new InvalidOperationException("Unknown tweak action: " + tweakId);
		}
	}

	private static void SetHkcuString(string subKey, string name, string value)
	{
		using RegistryKey key = Registry.CurrentUser.CreateSubKey(subKey, writable: true) ?? throw new InvalidOperationException("Could not open HKCU\\" + subKey);
		key.SetValue(name, value, RegistryValueKind.String);
	}

	private static void SetHkcuDword(string subKey, string name, int value)
	{
		using RegistryKey key = Registry.CurrentUser.CreateSubKey(subKey, writable: true) ?? throw new InvalidOperationException("Could not open HKCU\\" + subKey);
		key.SetValue(name, value, RegistryValueKind.DWord);
	}

	private static void SetHkcuBinary(string subKey, string name, byte[] value)
	{
		using RegistryKey key = Registry.CurrentUser.CreateSubKey(subKey, writable: true) ?? throw new InvalidOperationException("Could not open HKCU\\" + subKey);
		key.SetValue(name, value, RegistryValueKind.Binary);
	}

	private static void Backup(string backupDirectory, params (string Key, string FileName)[] entries)
	{
		foreach ((string key, string fileName) in entries)
		{
			ExportRegistry(key, Path.Combine(backupDirectory, fileName));
		}
	}

	private static void ExportRegistry(string key, string destination)
	{
		try
		{
			using Process? process = Process.Start(new ProcessStartInfo("reg.exe", "export \"" + key + "\" \"" + destination + "\" /y")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				WindowStyle = ProcessWindowStyle.Hidden
			});
			if (process != null && !process.WaitForExit(10000))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
			}
		}
		catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
		{
			Program.RecordRecoverableException(exception, "Exporting registry backup");
		}
	}

	private static void SaveActivePowerPlan(string backupDirectory)
	{
		SaveCommandOutput("powercfg.exe", "/getactivescheme", Path.Combine(backupDirectory, "powerplan.txt"));
	}

	private static void SaveCommandOutput(string fileName, string arguments, string outputPath)
	{
		try
		{
			using Process? process = Process.Start(new ProcessStartInfo(fileName, arguments)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			});
			if (process == null)
			{
				return;
			}
			string text = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
			if (!process.WaitForExit(10000))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
			}
			File.WriteAllText(outputPath, text);
		}
		catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
		{
			Program.RecordRecoverableException(exception, "Saving tweak backup output");
		}
	}

	private static void RunHiddenCommand(string fileName, string arguments)
	{
		try
		{
			using Process? process = Process.Start(new ProcessStartInfo(fileName, arguments)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				WindowStyle = ProcessWindowStyle.Hidden
			});
			if (process != null && !process.WaitForExit(10000))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
			}
		}
		catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
		{
			Program.RecordRecoverableException(exception, "Running tweak helper command");
		}
	}

	private static void RunElevatedPowerShell(string script, int timeoutMs = 60000)
	{
		string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
		ProcessStartInfo startInfo = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded)
		{
			UseShellExecute = true,
			Verb = "runas",
			WindowStyle = ProcessWindowStyle.Hidden,
			CreateNoWindow = true
		};
		using Process? process = Process.Start(startInfo) ?? throw new InvalidOperationException("The administrator helper could not be started.");
		if (!process.WaitForExit(timeoutMs))
		{
			try
			{
				process.Kill();
			}
			catch
			{
			}
			throw new TimeoutException("The administrator helper did not finish in time.");
		}
		if (process.ExitCode != 0)
		{
			throw new InvalidOperationException("The administrator helper failed (exit code " + process.ExitCode + ").");
		}
	}
}
