using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Microsoft.Win32;

namespace SzendoMacroUI;

internal static class InputDeviceCatalog
{
	private const uint RawMouse = 0;
	private const uint RawKeyboard = 1;
	private const uint DeviceNameCommand = 0x20000007;
	private const uint ShareRead = 1;
	private const uint ShareWrite = 2;
	private const uint OpenExisting = 3;

	[StructLayout(LayoutKind.Sequential)]
	private struct RawInputDeviceList
	{
		public IntPtr Device;
		public uint Type;
	}

	[DllImport("user32.dll", EntryPoint = "GetRawInputDeviceList", SetLastError = true)]
	private static extern uint GetRawInputDeviceList(IntPtr devices, ref uint count, uint structureSize);

	[DllImport("user32.dll", EntryPoint = "GetRawInputDeviceList", SetLastError = true)]
	private static extern uint GetRawInputDeviceList([Out] RawInputDeviceList[] devices, ref uint count, uint structureSize);

	[DllImport("user32.dll", EntryPoint = "GetRawInputDeviceInfoW", SetLastError = true)]
	private static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, IntPtr data, ref uint size);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

	[DllImport("hid.dll", EntryPoint = "HidD_GetProductString", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetHidProductString(SafeFileHandle device, IntPtr buffer, int bufferLength);

	public static string GetKeyboardSummary()
	{
		try
		{
			return GetRegistryKnownDeviceName(RawKeyboard) ?? GetSummary(RawKeyboard, "Keyboard");
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			return "Keyboard not detected";
		}
	}

	public static string GetMouseSummary()
	{
		try
		{
			return GetSummary(RawMouse, "Mouse");
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			return "Mouse not detected";
		}
	}

	private static string GetSummary(uint type, string fallback)
	{
		try
		{
			uint count = 0;
			uint result = GetRawInputDeviceList(IntPtr.Zero, ref count, (uint)Marshal.SizeOf<RawInputDeviceList>());
			if (result == uint.MaxValue || count == 0)
			{
				return fallback + " not detected";
			}

			RawInputDeviceList[] devices = new RawInputDeviceList[count];
			uint capacity = count;
			result = GetRawInputDeviceList(devices, ref capacity, (uint)Marshal.SizeOf<RawInputDeviceList>());
			if (result == uint.MaxValue)
			{
				return fallback + " not detected";
			}

			HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < Math.Min((int)result, devices.Length); i++)
			{
				if (devices[i].Type != type)
				{
					continue;
				}

				string? path = GetDevicePath(devices[i].Device);
				string? categoryName = path == null ? null : GetCategoryName(path, type);
				if (string.IsNullOrWhiteSpace(categoryName))
				{
					categoryName = type == RawKeyboard ? "HID keyboard" : "HID mouse";
				}
				names.Add(categoryName.Trim());
			}

			if (names.Count == 0)
			{
				string? registryKnownName = GetRegistryKnownDeviceName(type);
				if (!string.IsNullOrWhiteSpace(registryKnownName))
				{
					return registryKnownName;
				}
				return fallback + " not detected";
			}

			if (type == RawKeyboard && names.All(name => name.StartsWith("HID", StringComparison.OrdinalIgnoreCase)))
			{
				string? registryKnownName = GetRegistryKnownDeviceName(type);
				if (!string.IsNullOrWhiteSpace(registryKnownName))
				{
					return registryKnownName;
				}
			}

			// A single physical device can expose several HID interfaces. Show the
			// best matching name for this row instead of mixing keyboard and mouse
			// names together (for example, a keyboard's HID interface in the mouse row).
			IEnumerable<string> preferred = type == RawMouse
				? names.Where(name => name.Contains("mouse", StringComparison.OrdinalIgnoreCase)
					|| name.Contains("trackpad", StringComparison.OrdinalIgnoreCase)
					|| name.Contains("trackball", StringComparison.OrdinalIgnoreCase)
					|| name.Contains("pointer", StringComparison.OrdinalIgnoreCase))
				: names.Where(name => name.Contains("keyboard", StringComparison.OrdinalIgnoreCase)
					|| name.Contains("keypad", StringComparison.OrdinalIgnoreCase));
			return preferred.FirstOrDefault() ?? names.First();
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			// Device discovery can fail on unusual HID stacks; never let it stop the app from starting.
			return fallback + " not detected";
		}
	}

	private static string? GetCategoryName(string devicePath, uint type)
	{
		try
		{
			string? knownName = GetKnownDeviceName(devicePath, type);
			if (!string.IsNullOrWhiteSpace(knownName))
			{
				return knownName;
			}

			string? productName = GetProductName(devicePath);
			if (IsUsableDeviceName(productName, type))
			{
				return productName;
			}

			string? registryName = GetRegistryDeviceName(devicePath);
			if (IsUsableDeviceName(registryName, type))
			{
				return registryName;
			}

			string? parentName = GetParentUsbDeviceName(devicePath, type);
			return IsUsableDeviceName(parentName, type) ? parentName : null;
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			return null;
		}
	}

	private static string? GetKnownDeviceName(string devicePath, uint type)
	{
		if (type != RawKeyboard)
		{
			return null;
		}

		string id = devicePath.ToUpperInvariant();
		// SteelSeries Apex Pro Mini Wireless exposes a generic HID keyboard
		// interface on Windows, so the product name is not returned by HID.
		if (id.Contains("VID_1038&PID_1626", StringComparison.Ordinal))
		{
			return "SteelSeries Apex Pro Mini Wireless";
		}

		return null;
	}

	private static string? GetRegistryKnownDeviceName(uint type)
	{
		if (type != RawKeyboard)
		{
			return null;
		}

		try
		{
			using RegistryKey? hidRoot = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\HID", writable: false);
			if (hidRoot == null)
			{
				return null;
			}

			if (hidRoot.GetSubKeyNames().Any(name => name.StartsWith("VID_1038&PID_1626", StringComparison.OrdinalIgnoreCase)))
			{
				return "SteelSeries Apex Pro Mini Wireless";
			}
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			// Keep the generic HID fallback when the device registry cannot be read.
		}

		return null;
	}

	private static bool IsUsableDeviceName(string? name, uint type)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return false;
		}

		string value = name.ToLowerInvariant();
		bool genericHidName = value.Contains("hid-compliant", StringComparison.Ordinal)
			|| value.StartsWith("hid keyboard", StringComparison.Ordinal)
			|| value.StartsWith("hid mouse", StringComparison.Ordinal)
			|| value is "usb composite device" or "usb input device"
			|| value is "hid keyboard device" or "hid mouse device" or "hid-compliant device";
		if (genericHidName)
		{
			return false;
		}

		// The raw-input list has already classified this exact device as a keyboard or mouse.
		// Reject only names that explicitly identify the opposite class; manufacturers often
		// omit the words "keyboard" and "mouse" from their product names.
		bool identifiesKeyboard = value.Contains("keyboard", StringComparison.Ordinal)
			|| value.Contains("keypad", StringComparison.Ordinal);
		bool identifiesMouse = value.Contains("mouse", StringComparison.Ordinal)
			|| value.Contains("trackpad", StringComparison.Ordinal)
			|| value.Contains("trackball", StringComparison.Ordinal)
			|| value.Contains("touchpad", StringComparison.Ordinal)
			|| value.Contains("pointer", StringComparison.Ordinal);
		return type == RawKeyboard ? !identifiesMouse : !identifiesKeyboard;
	}

	private static string? GetDevicePath(IntPtr device)
	{
		uint characters = 0;
		if (GetRawInputDeviceInfo(device, DeviceNameCommand, IntPtr.Zero, ref characters) == uint.MaxValue || characters == 0)
		{
			return null;
		}

		IntPtr buffer = Marshal.AllocHGlobal(checked((int)characters * 2));
		try
		{
			if (GetRawInputDeviceInfo(device, DeviceNameCommand, buffer, ref characters) == uint.MaxValue)
			{
				return null;
			}
			return Marshal.PtrToStringUni(buffer);
		}
		finally
		{
			Marshal.FreeHGlobal(buffer);
		}
	}

	private static string? GetProductName(string devicePath)
	{
		using SafeFileHandle handle = CreateFile(devicePath, 0, ShareRead | ShareWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
		if (handle.IsInvalid)
		{
			return null;
		}

		IntPtr buffer = Marshal.AllocHGlobal(512);
		try
		{
			if (!GetHidProductString(handle, buffer, 512))
			{
				return null;
			}
			return Marshal.PtrToStringUni(buffer)?.Trim('\0', ' ');
		}
		finally
		{
			Marshal.FreeHGlobal(buffer);
		}
	}

	private static string? GetRegistryDeviceName(string devicePath)
	{
		try
		{
			string[] parts = devicePath.Split('#');
			if (parts.Length < 3 || !parts[0].EndsWith("HID", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}

			using RegistryKey? device = Registry.LocalMachine.OpenSubKey(
				$@"SYSTEM\CurrentControlSet\Enum\HID\{parts[1]}\{parts[2]}", writable: false);
			if (device == null)
			{
				return null;
			}

			foreach (string property in new[] { "FriendlyName", "DeviceDesc" })
			{
				if (device.GetValue(property) is not string value || string.IsNullOrWhiteSpace(value))
				{
					continue;
				}

				int separator = value.LastIndexOf(';');
				string name = (separator >= 0 ? value[(separator + 1)..] : value).Trim();
				if (!string.IsNullOrWhiteSpace(name))
				{
					return name;
				}
			}
		}
		catch (Exception exception) when (exception is UnauthorizedAccessException or System.Security.SecurityException or IOException or ArgumentException)
		{
			// Fall back to the generic HID label when Windows does not expose a PnP name.
		}

		return null;
	}

	private static string? GetParentUsbDeviceName(string devicePath, uint type)
	{
		try
		{
			string[] parts = devicePath.Split('#');
			if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
			{
				return null;
			}

			string hardwareId = parts[1];
			string[] hardwareParts = hardwareId.Split('&', StringSplitOptions.RemoveEmptyEntries);
			if (hardwareParts.Length < 2)
			{
				return null;
			}
			string vendorPrefix = hardwareParts[0] + "&" + hardwareParts[1];
			using RegistryKey? usbRoot = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB", writable: false);
			if (usbRoot == null)
			{
				return null;
			}

			foreach (string vendorKeyName in usbRoot.GetSubKeyNames())
			{
				if (!vendorKeyName.StartsWith(vendorPrefix, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}

				using RegistryKey? vendorKey = usbRoot.OpenSubKey(vendorKeyName, writable: false);
				if (vendorKey == null)
				{
					continue;
				}

				foreach (string instanceName in vendorKey.GetSubKeyNames())
				{
					using RegistryKey? instance = vendorKey.OpenSubKey(instanceName, writable: false);
					if (instance == null)
					{
						continue;
					}

					foreach (string property in new[] { "FriendlyName", "DeviceDesc" })
					{
						if (instance.GetValue(property) is string value)
						{
							int separator = value.LastIndexOf(';');
							string name = (separator >= 0 ? value[(separator + 1)..] : value).Trim();
							if (IsUsableDeviceName(name, type))
							{
								return name;
							}
						}
					}
				}
			}
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			// The generic HID label remains the safe fallback.
		}

		return null;
	}
}
