using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace SzendoMacroUI;

internal sealed record SystemTelemetrySnapshot(
	 double CpuPercent,
	 double MemoryPercent,
	 double GpuPercent,
	 double? CpuTemperatureC,
	 double? GpuTemperatureC,
	 string Error = "");

internal static class SystemTelemetry
{
	[StructLayout(LayoutKind.Sequential)]
	private struct MemoryStatus
	{
		public uint Length;
		public uint MemoryLoad;
		public ulong TotalPhysical;
		public ulong AvailablePhysical;
		public ulong TotalPageFile;
		public ulong AvailablePageFile;
		public ulong TotalVirtual;
		public ulong AvailableVirtual;
		public ulong AvailableExtendedVirtual;
	}

	[DllImport("kernel32.dll")]
	private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

	[DllImport("kernel32.dll")]
	private static extern bool GetSystemTimes(out SystemTime idle, out SystemTime kernel, out SystemTime user);

	[StructLayout(LayoutKind.Sequential)]
	private struct SystemTime { public uint Low; public uint High; }

	private static long _lastIdle;
	private static long _lastKernel;
	private static long _lastUser;

	public static SystemTelemetrySnapshot Read()
	{
		try
		{
			double cpuPercent = 0;
			if (GetSystemTimes(out SystemTime idle, out SystemTime kernel, out SystemTime user))
			{
				long idleValue = ToInt64(idle);
				long kernelValue = ToInt64(kernel);
				long userValue = ToInt64(user);
				long idleDelta = idleValue - _lastIdle;
				long totalDelta = (kernelValue - _lastKernel) + (userValue - _lastUser);
				if (_lastKernel != 0 && totalDelta > 0)
				{
					cpuPercent = Math.Clamp((totalDelta - idleDelta) * 100.0 / totalDelta, 0, 100);
				}
				_lastIdle = idleValue; _lastKernel = kernelValue; _lastUser = userValue;
			}

			MemoryStatus memory = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
			double memoryPercent = GlobalMemoryStatusEx(ref memory) ? memory.MemoryLoad : 0;

			// The UI intentionally shows usage only. Do not start a PowerShell temperature
			// probe on every refresh; that would add unnecessary background overhead.
			return new SystemTelemetrySnapshot(cpuPercent, memoryPercent, ReadGpuPercent(), null, null);
		}
		catch (Exception exception)
		{
			return new SystemTelemetrySnapshot(0, 0, 0, null, null, exception.Message);
		}
	}

	private static long ToInt64(SystemTime value) => ((long)value.High << 32) + value.Low;

	private static double ReadGpuPercent()
	{
		string? value = RunNvidiaSmi("--query-gpu=utilization.gpu --format=csv,noheader,nounits");
		return double.TryParse(value, out double result) ? Math.Clamp(result, 0, 100) : 0;
	}

	private static double? ReadTemperature(string kind)
	{
		string? value = kind == "GPU"
			? RunNvidiaSmi("--query-gpu=temperature.gpu --format=csv,noheader,nounits")
			: RunPowerShell("(Get-CimInstance -Namespace root/wmi -ClassName MSAcpi_ThermalZoneTemperature -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty CurrentTemperature)");
		if (kind == "CPU" && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double raw)) value = ((raw / 10.0) - 273.15).ToString(CultureInfo.InvariantCulture);
		return double.TryParse(value, out double result) && result is > 0 and < 130 ? result : null;
	}

	private static string? RunNvidiaSmi(string arguments)
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("nvidia-smi.exe", arguments)
			{
				UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
			})!;
			if (!process.WaitForExit(700)) { try { process.Kill(); } catch { } return null; }
			return process.ExitCode == 0 ? process.StandardOutput.ReadToEnd().Trim().Split('\n')[0].Trim() : null;
		}
		catch { return null; }
	}

	private static string? RunPowerShell(string command)
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -WindowStyle Hidden -Command \"" + command + "\"")
			{
				UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, RedirectStandardOutput = true, RedirectStandardError = true
			})!;
			if (!process.WaitForExit(700)) { try { process.Kill(); } catch { } return null; }
			return process.ExitCode == 0 ? process.StandardOutput.ReadToEnd().Trim() : null;
		}
		catch { return null; }
	}
}
