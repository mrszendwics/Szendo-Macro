using System.Runtime.InteropServices;

namespace SzendoMacroUI;

internal static class Native
{
	public delegate nint HookProc(int code, nint wParam, nint lParam);

	public struct KBDLLHOOKSTRUCT
	{
		public uint vkCode;

		public uint scanCode;

		public uint flags;

		public uint time;

		public nint dwExtraInfo;
	}

	public struct MSLLHOOKSTRUCT
	{
		public POINT pt;

		public uint mouseData;

		public uint flags;

		public uint time;

		public nint dwExtraInfo;
	}

	public struct POINT
	{
		public int x;

		public int y;
	}

	public struct INPUT
	{
		public uint type;

		public InputUnion U;
	}

	[StructLayout(LayoutKind.Explicit)]
	public struct InputUnion
	{
		[FieldOffset(0)]
		public MOUSEINPUT mi;

		[FieldOffset(0)]
		public KEYBDINPUT ki;
	}

	public struct MOUSEINPUT
	{
		public int dx;

		public int dy;

		public uint mouseData;

		public uint dwFlags;

		public uint time;

		public nint dwExtraInfo;
	}

	public struct KEYBDINPUT
	{
		public ushort wVk;

		public ushort wScan;

		public uint dwFlags;

		public uint time;

		public nint dwExtraInfo;
	}

	public const uint INPUT_MOUSE = 0u;

	public const uint INPUT_KEYBOARD = 1u;

	public const uint KEYEVENTF_EXTENDEDKEY = 1u;

	public const uint KEYEVENTF_KEYUP = 2u;

	public const uint MOUSEEVENTF_LEFTDOWN = 2u;

	public const uint MOUSEEVENTF_LEFTUP = 4u;

	public const uint MOUSEEVENTF_RIGHTDOWN = 8u;

	public const uint MOUSEEVENTF_RIGHTUP = 16u;

	public const uint MOUSEEVENTF_MIDDLEDOWN = 32u;

	public const uint MOUSEEVENTF_MIDDLEUP = 64u;

	public const uint MOUSEEVENTF_XDOWN = 128u;

	public const uint MOUSEEVENTF_XUP = 256u;

	public const uint MOUSEEVENTF_WHEEL = 2048u;

	public const uint XBUTTON1 = 1u;

	public const uint XBUTTON2 = 2u;

	public const uint LLKHF_INJECTED = 16u;

	public const uint LLKHF_LOWER_IL_INJECTED = 2u;

	public const uint LLMHF_INJECTED = 1u;

	public const uint LLMHF_LOWER_IL_INJECTED = 2u;

	// Marker written into dwExtraInfo for every synthetic event we send. The
	// low-level hooks ignore it so a macro output can never re-enter the macro
	// engine, even if Windows reports the injected flag differently.
	public const nint InjectedSignature = 0x5A454E44;

	[DllImport("user32.dll", SetLastError = true)]
	public static extern nint SetWindowsHookEx(int idHook, HookProc callback, nint module, uint threadId);

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool UnhookWindowsHookEx(nint hook);

	[DllImport("user32.dll")]
	public static extern nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern nint GetModuleHandle(string? moduleName);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern uint SendInput(uint inputCount, ref INPUT inputs, int size);

	[DllImport("user32.dll")]
	public static extern short GetAsyncKeyState(int vKey);

	[DllImport("user32.dll")]
	public static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	public static extern nint SendMessage(nint hWnd, int message, nint wParam, nint lParam);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool ScrollWindowEx(nint hWnd, int dx, int dy, nint prcScroll, nint prcClip, nint hrgnUpdate, nint prcUpdate, uint flags);
}
