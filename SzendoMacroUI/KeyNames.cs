using System.Windows.Forms;

namespace SzendoMacroUI;

internal static class KeyNames
{
	public static string Display(Keys key)
	{
		if (key >= Keys.A && key <= Keys.Z)
		{
			return key.ToString().ToUpperInvariant();
		}
		if (key >= Keys.D0 && key <= Keys.D9)
		{
			return ((int)(key - 48)).ToString();
		}
		if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
		{
			return "NUM " + (int)(key - 96);
		}
		if (key >= Keys.F1 && key <= Keys.F24)
		{
			return key.ToString().ToUpperInvariant();
		}
		return key switch
		{
			Keys.LButton => "MOUSE 1", 
			Keys.RButton => "MOUSE 2", 
			Keys.MButton => "MOUSE 3", 
			Keys.XButton1 => "MOUSE 4", 
			Keys.XButton2 => "MOUSE 5", 
			Keys.ShiftKey => "SHIFT", 
			Keys.ControlKey => "CTRL", 
			Keys.Menu => "ALT", 
			Keys.Space => "SPACE", 
			Keys.Return => "ENTER", 
			Keys.Tab => "TAB", 
			Keys.Back => "BACKSPACE", 
			Keys.Escape => "ESC", 
			Keys.Insert => "INSERT", 
			Keys.Delete => "DELETE", 
			Keys.Home => "HOME", 
			Keys.End => "END", 
			Keys.Prior => "PAGE UP", 
			Keys.Next => "PAGE DOWN", 
			Keys.Up => "UP", 
			Keys.Down => "DOWN", 
			Keys.Left => "LEFT", 
			Keys.Right => "RIGHT", 
			Keys.None => "NOT SET", 
			_ => key.ToString().Replace("Oem", "").ToUpperInvariant(), 
		};
	}
}
