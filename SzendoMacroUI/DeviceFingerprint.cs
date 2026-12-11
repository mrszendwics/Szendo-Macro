using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace SzendoMacroUI;

internal static class DeviceFingerprint
{
	public static Task<string> GetForEnforcementAsync()
	{
		return Task.Run(CreateFingerprint);
	}

	private static string CreateFingerprint()
	{
		string identifier = ReadHardwareUuid();
		if (string.IsNullOrWhiteSpace(identifier))
		{
			using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
			identifier = key?.GetValue("MachineGuid") as string ?? string.Empty;
		}
		if (string.IsNullOrWhiteSpace(identifier))
		{
			throw new InvalidOperationException("Could not read a stable device identifier. Contact support to verify this computer.");
		}

		byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes("SZENDO-MACRO-DEVICE-V1:" + identifier.Trim().ToUpperInvariant()));
		return Convert.ToHexString(hash).ToLowerInvariant();
	}

	private static string ReadHardwareUuid()
	{
		object? locator = null;
		object? services = null;
		object? results = null;
		try
		{
			Type? locatorType = Type.GetTypeFromProgID("WbemScripting.SWbemLocator");
			if (locatorType == null)
			{
				return string.Empty;
			}
			locator = Activator.CreateInstance(locatorType);
			if (locator == null)
			{
				return string.Empty;
			}
			dynamic locatorObject = locator;
			services = locatorObject.ConnectServer(".", @"root\cimv2");
			dynamic servicesObject = services;
			results = servicesObject.ExecQuery("SELECT UUID FROM Win32_ComputerSystemProduct");
			foreach (object item in (IEnumerable)results!)
			{
				try
				{
					dynamic product = item;
					string value = Convert.ToString(product.UUID) ?? string.Empty;
					if (IsUsableUuid(value))
					{
						return value;
					}
				}
				finally
				{
					ReleaseComObject(item);
				}
			}
		}
		catch
		{
		}
		finally
		{
			ReleaseComObject(results);
			ReleaseComObject(services);
			ReleaseComObject(locator);
		}
		return string.Empty;
	}

	private static bool IsUsableUuid(string value)
	{
		string compact = value.Replace("-", string.Empty, StringComparison.Ordinal).Trim();
		return compact.Length >= 16 && compact.Trim('0').Length > 0 && compact.Trim('F', 'f').Length > 0;
	}

	private static void ReleaseComObject(object? value)
	{
		if (value != null && Marshal.IsComObject(value))
		{
			try
			{
				Marshal.FinalReleaseComObject(value);
			}
			catch
			{
			}
		}
	}
}
