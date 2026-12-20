using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
#if SZENDO_CONTROLLER_BUILD
using SDL3;
#endif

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

	private readonly XInputGetStateDelegate? _getState;

	private static readonly XInputGetStateDelegate? XInputGetState = ResolveXInputGetState();

	private static IntPtr _xinputLibrary;

	private readonly bool[] _connected = new bool[4];

	private HashSet<TriggerBind> _pressed = new HashSet<TriggerBind>();

	private volatile bool _disposed;

	private int _pollCycle;

	private int _pollIntervalMs = IdlePollIntervalMs;

	private int _polling;

#if SZENDO_CONTROLLER_BUILD
	private readonly Dictionary<uint, IntPtr> _sdlPads = new();
	private readonly Dictionary<uint, int> _sdlSlots = new();
	private bool _sdlInitialized;
#endif

	public event Action<TriggerBind, bool>? InputChanged;

	public event Action<Exception>? Failed;

#if SZENDO_CONTROLLER_BUILD
	public event Action? DevicesChanged;
#endif

#if SZENDO_CONTROLLER_BUILD
	public string ConnectedControllerNames
	{
		get
		{
			string[] names = _sdlPads.Values
				.Select(SDL.GetGamepadName)
				.Where(name => !string.IsNullOrWhiteSpace(name))
				.Select(name => name!)
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.ToArray();
			return names.Length == 0 ? "No controller detected" : string.Join(" · ", names);
		}
	}
#endif

	public GamepadMonitor()
	{
		_timer = new Timer(PollTimerTick, null, Timeout.Infinite, Timeout.Infinite);
	#if SZENDO_CONTROLLER_BUILD
		if (!SDL.Init(SDL.InitFlags.Gamepad))
		{
			throw new DllNotFoundException("SDL3 could not initialize its gamepad backend.");
		}
		_sdlInitialized = true;
		_getState = null;
	#else
		_getState = XInputGetState ?? throw new DllNotFoundException("Windows does not provide a compatible XInput library. Keyboard and mouse input can still be used; controller bindings are unavailable.");
		// Probe without failing startup: some controller drivers report transient
		// XInput errors even though the app and keyboard/mouse input work fine.
		try
		{
			_getState(0u, out _);
		}
		catch
		{
			// Polling retries on the next tick.
		}
	#endif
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
			try
			{
				_timer.Change(Timeout.Infinite, Timeout.Infinite);
			}
			catch (ObjectDisposedException)
			{
			}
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
				try
				{
					_timer.Change(_pollIntervalMs, _pollIntervalMs);
				}
				catch (ObjectDisposedException)
				{
				}
			}
		}
	}

	private void Poll(bool notify)
	{
#if SZENDO_CONTROLLER_BUILD
		PollSdl(notify);
		return;
#else
		HashSet<TriggerBind> hashSet = new HashSet<TriggerBind>();
		bool anyControllerConnected = _connected.Any(static connected => connected);
		for (int i = 0; i < 4; i++)
		{
			if (anyControllerConnected && !_connected[i] && _pollCycle % DisconnectedProbeCycles != 0)
			{
				continue;
			}
			XInputState state;
			uint num;
			try
			{
				num = _getState!((uint)i, out state);
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				// A flaky controller driver must not permanently stop polling.
				_connected[i] = false;
				continue;
			}
			switch (num)
			{
			default:
				// Treat every non-zero XInput result as "no controller in this slot"
				// instead of failing the whole input listener.
				_connected[i] = false;
				break;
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
#endif
	}

#if SZENDO_CONTROLLER_BUILD
	private void PollSdl(bool notify)
	{
		SDL.PumpEvents();
		HashSet<TriggerBind> current = new();
		HashSet<uint> previousIds = _sdlPads.Keys.ToHashSet();
		int count;
		uint[] ids = SDL.GetGamepads(out count) ?? Array.Empty<uint>();
		HashSet<uint> present = ids.Take(Math.Min(count, ids.Length)).ToHashSet();
		foreach (uint id in present)
		{
			if (!_sdlPads.TryGetValue(id, out IntPtr pad) || pad == IntPtr.Zero)
			{
				pad = SDL.OpenGamepad(id);
				if (pad == IntPtr.Zero) continue;
				_sdlPads[id] = pad;
				if (!_sdlSlots.ContainsKey(id)) _sdlSlots[id] = NextSlot();
			}
			int slot = _sdlSlots[id];
			foreach ((SDL.GamepadButton source, GamepadButton target) in SdlButtons)
			{
				if (SDL.GetGamepadButton(pad, source)) current.Add(TriggerBind.Gamepad(slot, target));
			}
			if (SDL.GetGamepadAxis(pad, SDL.GamepadAxis.LeftTrigger) >= 8000) current.Add(TriggerBind.Gamepad(slot, GamepadButton.LeftTrigger));
			if (SDL.GetGamepadAxis(pad, SDL.GamepadAxis.RightTrigger) >= 8000) current.Add(TriggerBind.Gamepad(slot, GamepadButton.RightTrigger));
		}
		foreach (uint id in _sdlPads.Keys.Where(id => !present.Contains(id)).ToArray())
		{
			SDL.CloseGamepad(_sdlPads[id]);
			_sdlPads.Remove(id);
		}
		if (!previousIds.SetEquals(_sdlPads.Keys)) DevicesChanged?.Invoke();
		_pollIntervalMs = current.Count > 0 || present.Count > 0 ? ActivePollIntervalMs : IdlePollIntervalMs;
		if (notify)
		{
			foreach (TriggerBind bind in _pressed.Except(current)) InputChanged?.Invoke(bind, false);
			foreach (TriggerBind bind in current.Except(_pressed)) InputChanged?.Invoke(bind, true);
		}
		_pressed = current;
	}

	private int NextSlot()
	{
		int slot = 0;
		while (_sdlSlots.Values.Contains(slot)) slot++;
		return slot;
	}

	private static readonly (SDL.GamepadButton Source, GamepadButton Target)[] SdlButtons =
	{
		(SDL.GamepadButton.DPadUp, GamepadButton.DpadUp),
		(SDL.GamepadButton.DPadDown, GamepadButton.DpadDown),
		(SDL.GamepadButton.DPadLeft, GamepadButton.DpadLeft),
		(SDL.GamepadButton.DPadRight, GamepadButton.DpadRight),
		(SDL.GamepadButton.Start, GamepadButton.Start),
		(SDL.GamepadButton.Back, GamepadButton.Back),
		(SDL.GamepadButton.LeftStick, GamepadButton.LeftStick),
		(SDL.GamepadButton.RightStick, GamepadButton.RightStick),
		(SDL.GamepadButton.LeftShoulder, GamepadButton.LeftBumper),
		(SDL.GamepadButton.RightShoulder, GamepadButton.RightBumper),
		(SDL.GamepadButton.South, GamepadButton.A),
		(SDL.GamepadButton.East, GamepadButton.B),
		(SDL.GamepadButton.West, GamepadButton.X),
		(SDL.GamepadButton.North, GamepadButton.Y)
	};
#endif

	public void Dispose()
	{
		if (!_disposed)
		{
			_disposed = true;
			_timer.Dispose();
#if SZENDO_CONTROLLER_BUILD
			foreach (IntPtr pad in _sdlPads.Values) SDL.CloseGamepad(pad);
			_sdlPads.Clear();
			if (_sdlInitialized)
			{
				SDL.QuitSubSystem(SDL.InitFlags.Gamepad);
				_sdlInitialized = false;
			}
#endif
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
