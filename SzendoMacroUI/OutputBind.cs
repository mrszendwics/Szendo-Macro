using System.Windows.Forms;

namespace SzendoMacroUI;

internal readonly record struct OutputBind(OutputKind Kind, Keys Key = Keys.None)
{
	public static OutputBind LeftMouse => new OutputBind(OutputKind.MouseLeft);

	public static OutputBind RightMouse => new OutputBind(OutputKind.MouseRight);

	public static OutputBind MiddleMouse => new OutputBind(OutputKind.MouseMiddle);

	public static OutputBind X1Mouse => new OutputBind(OutputKind.MouseX1);

	public static OutputBind X2Mouse => new OutputBind(OutputKind.MouseX2);

	public string DisplayName => Kind switch
	{
		OutputKind.Keyboard => KeyNames.Display(Key), 
		OutputKind.MouseLeft => "MOUSE 1", 
		OutputKind.MouseRight => "MOUSE 2", 
		OutputKind.MouseMiddle => "MOUSE 3", 
		OutputKind.MouseX1 => "MOUSE 4", 
		OutputKind.MouseX2 => "MOUSE 5", 
		OutputKind.MouseWheelUp => "WHEEL UP", 
		OutputKind.MouseWheelDown => "WHEEL DOWN", 
		_ => "BIND", 
	};

	public static OutputBind Keyboard(Keys key)
	{
		return new OutputBind(OutputKind.Keyboard, key);
	}
}
