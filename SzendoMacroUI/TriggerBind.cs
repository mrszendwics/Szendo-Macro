using System.Windows.Forms;

namespace SzendoMacroUI;

internal readonly record struct TriggerBind(TriggerKind Kind, Keys Key = Keys.None, int GamepadIndex = 0, GamepadButton Button = GamepadButton.A)
{
	public static TriggerBind MouseWheelUp => new TriggerBind(TriggerKind.MouseWheelUp);

	public static TriggerBind MouseWheelDown => new TriggerBind(TriggerKind.MouseWheelDown);

	public string DisplayName => Kind switch
	{
		TriggerKind.Gamepad => $"PAD {GamepadIndex + 1} · {Button switch
		{
			GamepadButton.DpadUp => "D-PAD UP", 
			GamepadButton.DpadDown => "D-PAD DOWN", 
			GamepadButton.DpadLeft => "D-PAD LEFT", 
			GamepadButton.DpadRight => "D-PAD RIGHT", 
			GamepadButton.LeftStick => "LEFT STICK", 
			GamepadButton.RightStick => "RIGHT STICK", 
			GamepadButton.LeftBumper => "LEFT BUMPER", 
			GamepadButton.RightBumper => "RIGHT BUMPER", 
			GamepadButton.LeftTrigger => "LEFT TRIGGER", 
			GamepadButton.RightTrigger => "RIGHT TRIGGER", 
			_ => Button.ToString().ToUpperInvariant(), 
		}}", 
		TriggerKind.MouseWheelUp => "WHEEL UP", 
		TriggerKind.MouseWheelDown => "WHEEL DOWN", 
		_ => KeyNames.Display(Key), 
	};

	public static TriggerBind Keyboard(Keys key)
	{
		return new TriggerBind(TriggerKind.Keyboard, key);
	}

	public static TriggerBind Gamepad(int index, GamepadButton button)
	{
		return new TriggerBind(TriggerKind.Gamepad, Keys.None, index, button);
	}
}
