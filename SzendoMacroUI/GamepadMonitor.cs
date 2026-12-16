using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace SzendoMacroUI;

internal sealed class GamepadMonitor : IDisposable
{
	private struct XInputState
	{
		public uint PacketNumber;

		public XInputGamepad Gamepad;
	}

	private struct XInputGamepad
	{
		public ushort Buttons;

		public byte LeftTrigger;

		public byte RightTrigger;

		public short ThumbLX;

		public short ThumbLY;

		public short ThumbRX;

		public short ThumbRY;
	}

	private const uint ErrorDeviceNotConnected = 1167u;

	private const int ActivePollIntervalMs = 20;

	private const int IdlePollIntervalMs = 100;

	private const int DisconnectedProbeCycles = 5;

	private const ushort DpadUpMask = 1;

	private const ushort DpadDownMask = 2;

	private const ushort DpadLeftMask = 4;

	private const ushort DpadRightMask = 8;

	private const ushort StartMask = 16;

	private const ushort BackMask = 32;

	private const ushort LeftStickMask = 64;

	private const ushort RightStickMask = 128;

	private const ushort LeftBumperMask = 256;

	private const ushort RightBumperMask = 512;

	private const ushort AButtonMask = 4096;

	private const ushort BButtonMask = 8192;

	private const ushort XButtonMask = 16384;

	private const ushort YButtonMask = 32768;

	private static readonly (ushort Mask, GamepadButton Button)[] ButtonMasks = new(ushort, GamepadButton)[14]
	{
		(1, GamepadButton.DpadUp),
		(2, GamepadButton.DpadDown),
		(4, GamepadButton.DpadLeft),
		(8, GamepadButton.DpadRight),
		(16, GamepadButton.Start),
		(32, GamepadButton.Back),
		(64, GamepadButton.LeftStick),
		(128, GamepadButton.RightStick),
		(256, GamepadButton.LeftBumper),
		(512, GamepadButton.RightBumper),
		(4096, GamepadButton.A),
		(8192, GamepadButton.B),
		(16384, GamepadButton.X),
		(32768, GamepadButton.Y)
	};

	private readonly Timer _timer;

	private readonly XInputGetStateDelegate _getState;

	private static readonly XInputGetStateDelegate? XInputGetState = ResolveXInputGetState();

	private static IntPtr _xinputLibrary;

	private readonly bool[] _connected = new bool[4];

	private HashSet<TriggerBind> _pressed = new HashSet<TriggerBind>();

	private volatile bool _disposed;

	private int _pollCycle;

	private int _pollIntervalMs = IdlePollIntervalMs;

	private int _polling;

	public event Action<TriggerBind, bool>? InputChanged;

	public event Action<Exception>? Failed;

	public GamepadMonitor()
	{
		_getState = XInputGetState ?? throw new DllNotFoundException("Windows does not provide a compatible XInput library. Keyboard and mouse input can still be used; controller bindings are unavailable.");
		_timer = new Timer(PollTimerTick, null, Timeout.Infinite, Timeout.Infinite);
		XInputState state;
		uint num = _getState(0u, out state);
		if (num != 0 && num != 1167)
		{
			throw new Win32Exception((int)num);
		}
	}

	public void Start()
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("GamepadMonitor");
		}
		Poll(notify: false);
		_timer.Change(_pollIntervalMs, _pollIntervalMs);
	}

	private void PollTimerTick(object? state)
	{
		if (_disposed || Interlocked.Exchange(ref _polling, 1) != 0)
		{
			return;
		}
		try
		{
			Poll(notify: true);
		}
		catch (Exception exception)
		{
			_pollIntervalMs = Timeout.Infinite;
			_timer.Change(Timeout.Infinite, Timeout.Infinite);
			try
			{
				this.Failed?.Invoke(exception);
			}
			catch
			{
				// A polling failure must stop controller input without crashing the UI loop.
			}
		}
		finally
		{
			Volatile.Write(ref _polling, 0);
			if (!_disposed && _pollIntervalMs != Timeout.Infinite)
			{
				_timer.Change(_pollIntervalMs, _pollIntervalMs);
			}
		}
	}

	private void Poll(bool notify)
	{
		HashSet<TriggerBind> hashSet = new HashSet<TriggerBind>();
		bool anyControllerConnected = _connected.Any(static connected => connected);
		for (int i = 0; i < 4; i++)
		{
			if (anyControllerConnected && !_connected[i] && _pollCycle % DisconnectedProbeCycles != 0)
			{
				continue;
			}
			XInputState state;
			uint num = _getState((uint)i, out state);
			switch (num)
			{
			default:
				throw new Win32Exception((int)num);
			case 0u:
			{
				_connected[i] = true;
				(ushort, GamepadButton)[] buttonMasks = ButtonMasks;
				for (int j = 0; j < buttonMasks.Length; j++)
				{
					var (num2, button) = buttonMasks[j];
					if ((state.Gamepad.Buttons & num2) != 0)
					{
						hashSet.Add(TriggerBind.Gamepad(i, button));
					}
				}
				if (state.Gamepad.LeftTrigger >= 128)
				{
					hashSet.Add(TriggerBind.Gamepad(i, GamepadButton.LeftTrigger));
				}
				if (state.Gamepad.RightTrigger >= 128)
				{
					hashSet.Add(TriggerBind.Gamepad(i, GamepadButton.RightTrigger));
				}
				break;
			}
			case 1167u:
				_connected[i] = false;
				break;
			}
		}
		_pollCycle++;
		anyControllerConnected = _connected.Any(static connected => connected);
		_pollIntervalMs = anyControllerConnected ? ActivePollIntervalMs : IdlePollIntervalMs;
		if (notify)
		{
			TriggerBind[] array = _pressed.Except(hashSet).ToArray();
			foreach (TriggerBind arg in array)
			{
				this.InputChanged?.Invoke(arg, arg2: false);
			}
			array = hashSet.Except(_pressed).ToArray();
			foreach (TriggerBind arg2 in array)
			{
				this.InputChanged?.Invoke(arg2, arg2: true);
			}
		}
		_pressed = hashSet;
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_disposed = true;
			_timer.Dispose();
		}
	}

	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	private delegate uint XInputGetStateDelegate(uint userIndex, out XInputState state);

	private static XInputGetStateDelegate? ResolveXInputGetState()
	{
		// Windows versions and some trimmed installations expose different
		// XInput DLL versions. Try the in-box variants so users do not need to
		// install a separate DirectX runtime just for controller polling.
		foreach (string libraryName in new[] { "xinput1_4.dll", "xinput1_3.dll", "xinput9_1_0.dll" })
		{
			if (!NativeLibrary.TryLoad(libraryName, out IntPtr library))
			{
				continue;
			}

			try
			{
				IntPtr entryPoint = NativeLibrary.GetExport(library, "XInputGetState");
				_xinputLibrary = library;
				return Marshal.GetDelegateForFunctionPointer<XInputGetStateDelegate>(entryPoint);
			}
			catch (Exception exception) when (exception is EntryPointNotFoundException or ArgumentException)
			{
				NativeLibrary.Free(library);
			}
		}

		return null;
	}
}
