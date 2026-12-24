using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class KeyboardHook : IDisposable
{
	private const int WH_KEYBOARD_LL = 13;

	private const int WH_MOUSE_LL = 14;

	private const int WM_KEYDOWN = 256;

	private const int WM_KEYUP = 257;

	private const int WM_SYSKEYDOWN = 260;

	private const int WM_SYSKEYUP = 261;

	private const int WM_LBUTTONDOWN = 513;

	private const int WM_LBUTTONUP = 514;

	private const int WM_RBUTTONDOWN = 516;

	private const int WM_RBUTTONUP = 517;

	private const int WM_MBUTTONDOWN = 519;

	private const int WM_MBUTTONUP = 520;

	private const int WM_XBUTTONDOWN = 523;

	private const int WM_XBUTTONUP = 524;

	private const int WM_MOUSEWHEEL = 522;

	private const uint KeyboardInjectedMask = 18u;

	private const uint MouseInjectedMask = 3u;

	private readonly Native.HookProc _keyboardCallback;

	private readonly Native.HookProc _mouseCallback;

	private readonly nint _keyboardHook;

	private readonly nint _mouseHook;

	private bool _disposed;

	private bool _faultReported;

	private readonly HashSet<int> _pressedKeys = new HashSet<int>();

	private readonly HashSet<Keys> _pressedMouseButtons = new HashSet<Keys>();

	public event Action<TriggerBind, bool>? InputChanged;

	public event Action<Exception>? Failed;

	public KeyboardHook()
	{
		_keyboardCallback = KeyboardHookCallback;
		_mouseCallback = MouseHookCallback;
		_keyboardHook = Native.SetWindowsHookEx(13, _keyboardCallback, Native.GetModuleHandle(null), 0u);
		if (_keyboardHook == IntPtr.Zero)
		{
			throw new Win32Exception(Marshal.GetLastWin32Error());
		}
		_mouseHook = Native.SetWindowsHookEx(14, _mouseCallback, Native.GetModuleHandle(null), 0u);
		if (_mouseHook == IntPtr.Zero)
		{
			int lastWin32Error = Marshal.GetLastWin32Error();
			Native.UnhookWindowsHookEx(_keyboardHook);
			throw new Win32Exception(lastWin32Error);
		}
	}

	private nint KeyboardHookCallback(int code, nint wParam, nint lParam)
	{
		try
		{
			if (code >= 0)
			{
				int num = ((IntPtr)wParam).ToInt32();
				bool flag = ((num == 256 || num == 260) ? true : false);
				bool flag2 = flag;
				flag = ((num == 257 || num == 261) ? true : false);
				bool flag3 = flag;
				if (flag2 || flag3)
				{
					Native.KBDLLHOOKSTRUCT kBDLLHOOKSTRUCT = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
					if ((kBDLLHOOKSTRUCT.flags & KeyboardInjectedMask) == 0 && kBDLLHOOKSTRUCT.dwExtraInfo != Native.InjectedSignature)
					{
						bool changed = flag2
							? _pressedKeys.Add(unchecked((int)kBDLLHOOKSTRUCT.vkCode))
							: _pressedKeys.Remove(unchecked((int)kBDLLHOOKSTRUCT.vkCode));
						if (changed)
						{
							this.InputChanged?.Invoke(TriggerBind.Keyboard((Keys)kBDLLHOOKSTRUCT.vkCode), flag2);
						}
					}
				}
			}
		}
		catch (Exception exception)
		{
			ReportFailure(exception);
		}
		return ContinueHook(_keyboardHook, code, wParam, lParam);
	}

	private nint MouseHookCallback(int code, nint wParam, nint lParam)
	{
		try
		{
			if (code >= 0)
			{
				int num = ((IntPtr)wParam).ToInt32();
				Keys keys;
				switch (num)
				{
				case 513:
				case 514:
					keys = Keys.LButton;
					break;
				case 516:
				case 517:
					keys = Keys.RButton;
					break;
				case 519:
				case 520:
					keys = Keys.MButton;
					break;
				case 523:
				case 524:
					keys = GetXButton(lParam);
					break;
				default:
					keys = Keys.None;
					break;
				}
				Keys keys2 = keys;
				if (keys2 != Keys.None)
				{
					Native.MSLLHOOKSTRUCT buttonHookData = Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam);
					if ((buttonHookData.flags & MouseInjectedMask) == 0 && buttonHookData.dwExtraInfo != Native.InjectedSignature)
					{
						bool flag;
						switch (num)
						{
						case 513:
						case 516:
						case 519:
						case 523:
							flag = true;
							break;
						default:
							flag = false;
							break;
						}
						bool changed = flag ? _pressedMouseButtons.Add(keys2) : _pressedMouseButtons.Remove(keys2);
						if (changed)
						{
							this.InputChanged?.Invoke(TriggerBind.Keyboard(keys2), flag);
						}
					}
				}
				else if (num == 522)
				{
					Native.MSLLHOOKSTRUCT mSLLHOOKSTRUCT = Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam);
					if ((mSLLHOOKSTRUCT.flags & MouseInjectedMask) == 0 && mSLLHOOKSTRUCT.dwExtraInfo != Native.InjectedSignature)
					{
						short num2 = (short)(mSLLHOOKSTRUCT.mouseData >> 16);
						if (num2 != 0)
						{
							TriggerBind arg2 = ((num2 > 0) ? TriggerBind.MouseWheelUp : TriggerBind.MouseWheelDown);
							this.InputChanged?.Invoke(arg2, arg2: true);
						}
					}
				}
			}
		}
		catch (Exception exception)
		{
			ReportFailure(exception);
		}
		return ContinueHook(_mouseHook, code, wParam, lParam);
	}

	private static nint ContinueHook(nint hook, int code, nint wParam, nint lParam)
	{
		try
		{
			return Native.CallNextHookEx(hook, code, wParam, lParam);
		}
		catch
		{
			// Nothing may escape a native hook callback into Windows.
			return IntPtr.Zero;
		}
	}

	private void ReportFailure(Exception exception)
	{
		if (_faultReported)
		{
			return;
		}
		_faultReported = true;
		try
		{
			Failed?.Invoke(exception);
		}
		catch
		{
			// A hook callback must never allow managed exceptions to cross into Windows.
		}
	}

	private static Keys GetXButton(nint lParam)
	{
		return ((Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam).mouseData >> 16) & 0xFFFF) switch
		{
			1u => Keys.XButton1, 
			2u => Keys.XButton2, 
			_ => Keys.None, 
		};
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_disposed = true;
			Native.UnhookWindowsHookEx(_keyboardHook);
			Native.UnhookWindowsHookEx(_mouseHook);
			_pressedKeys.Clear();
			_pressedMouseButtons.Clear();
			GC.KeepAlive(_keyboardCallback);
			GC.KeepAlive(_mouseCallback);
		}
	}
}
