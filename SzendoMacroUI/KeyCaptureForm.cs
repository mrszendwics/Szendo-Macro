using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class KeyCaptureForm : Form
{
	private readonly Panel _surface = new Panel();

	private readonly Label _inputInstructions = new Label();

	private readonly bool _allowMouseWheel;

	private readonly bool _allowMouseButtons;

	private KeyboardHook? _inputHook;

	private GamepadMonitor? _gamepadMonitor;

	public Keys CapturedKey { get; private set; }

	public OutputBind CapturedBind { get; private set; } = OutputBind.Keyboard(Keys.None);

	public TriggerBind CapturedTrigger { get; private set; } = TriggerBind.Keyboard(Keys.None);

	public bool ClearRequested { get; private set; }

	public KeyCaptureForm(string title, bool allowGamepad = false, bool allowMouseWheel = true, bool allowMouseButtons = true)
	{
		_allowMouseWheel = allowMouseWheel;
		_allowMouseButtons = allowMouseButtons;
		Text = title;
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.None;
		base.MinimizeBox = false;
		base.MaximizeBox = false;
		base.ShowInTaskbar = false;
		base.KeyPreview = true;
		base.ClientSize = new Size(430, 205);
		base.Padding = new Padding(1);
		BackColor = Palette.Border;
		Font = new Font(Palette.FontFamily, 9f);
		_surface.Dock = DockStyle.Fill;
		_surface.BackColor = Palette.Background;
		base.Controls.Add(_surface);
		_surface.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 20),
			Text = title.ToUpperInvariant(),
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 13f, FontStyle.Bold)
		});
		_inputInstructions.AutoSize = true;
		_inputInstructions.Location = new Point(24, 57);
		_inputInstructions.Text = (allowGamepad ? "Press any keyboard/mouse input, scroll wheel, or supported gamepad button." : "Press any keyboard/mouse input or scroll the wheel to assign it.");
		_inputInstructions.ForeColor = Palette.Muted;
		_surface.Controls.Add(_inputInstructions);
		RoundedPanel roundedPanel = new RoundedPanel
		{
			Location = new Point(22, 90),
			Size = new Size(386, 66),
			FillColor = Palette.Card,
			BorderColor = Color.FromArgb(58, 106, 68),
			Radius = 16
		};
		roundedPanel.Controls.Add(new Label
		{
			Dock = DockStyle.Fill,
			Text = "WAITING FOR INPUT   ·   ESC TO CANCEL",
			TextAlign = ContentAlignment.MiddleCenter,
			ForeColor = Palette.Green,
			Font = new Font(Palette.FontFamily, 8.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_surface.Controls.Add(roundedPanel);
		RoundedButton roundedButton = new RoundedButton
		{
			Location = new Point(284, 160),
			Size = new Size(124, 32),
			Text = "CLEAR BIND",
			FillColor = Palette.CardAlt,
			HoverColor = Color.FromArgb(128, 51, 48),
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			CornerRadius = 7
		};
		roundedButton.Click += delegate
		{
			ClearRequested = true;
			base.DialogResult = DialogResult.OK;
			Close();
		};
		_surface.Controls.Add(roundedButton);
		base.KeyDown += CaptureKey;
		if (_allowMouseButtons)
		{
			WatchMouseButtons(this);
		}
		if (_allowMouseWheel)
		{
			WatchMouseWheel(this);
		}
		base.Shown += delegate
		{
			try
			{
				_inputHook = new KeyboardHook();
				_inputHook.InputChanged += CaptureGlobalInput;
			}
			catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
			{
				if (!_inputInstructions.IsDisposed)
				{
					_inputInstructions.Text = "Global input capture unavailable: " + ex.Message;
				}
			}
		};
		base.FormClosed += delegate
		{
			if (_inputHook != null)
			{
				_inputHook.InputChanged -= CaptureGlobalInput;
				_inputHook.Dispose();
				_inputHook = null;
			}
		};
		if (!allowGamepad)
		{
			return;
		}
		base.Shown += delegate
		{
			try
			{
				_gamepadMonitor = new GamepadMonitor();
				_gamepadMonitor.InputChanged += CaptureGamepad;
				_gamepadMonitor.Failed += HandleGamepadFailure;
				_gamepadMonitor.Start();
			}
			catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
			{
				if (!_inputInstructions.IsDisposed)
				{
					_inputInstructions.Text = "Controller input unavailable: " + ex.Message;
				}
			}
		};
		base.FormClosed += delegate
		{
			if (_gamepadMonitor != null)
			{
				_gamepadMonitor.InputChanged -= CaptureGamepad;
				_gamepadMonitor.Failed -= HandleGamepadFailure;
				_gamepadMonitor.Dispose();
				_gamepadMonitor = null;
			}
		};
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
			RoundedGeometry.UpdateRegion(this, Palette.ScaleCornerRadius(12));
	}

	private void CaptureKey(object? sender, KeyEventArgs e)
	{
		e.SuppressKeyPress = true;
		e.Handled = true;
		if (e.KeyCode == Keys.Escape)
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
			return;
		}
		Keys keyCode = e.KeyCode;
		if ((uint)(keyCode - 91) > 1u)
		{
			CapturedKey = e.KeyCode;
			CapturedBind = OutputBind.Keyboard(e.KeyCode);
			CapturedTrigger = TriggerBind.Keyboard(e.KeyCode);
			base.DialogResult = DialogResult.OK;
			Close();
		}
	}

	private void MarshalToUi(Action action)
	{
		if (IsDisposed || Disposing || !IsHandleCreated)
		{
			return;
		}
		try
		{
			if (InvokeRequired)
			{
				BeginInvoke(action);
			}
			else
			{
				action();
			}
		}
		catch (InvalidOperationException)
		{
			// The capture dialog can close between an input event and this callback.
		}
	}

	private void CaptureGamepad(TriggerBind bind, bool isDown)
	{
		if (isDown)
		{
			MarshalToUi(delegate
			{
				if (base.IsDisposed || base.DialogResult != DialogResult.None)
				{
					return;
				}
				CapturedTrigger = bind;
				base.DialogResult = DialogResult.OK;
				Close();
			});
		}
	}

	private void CaptureGlobalInput(TriggerBind bind, bool isDown)
	{
		if (isDown)
		{
			MarshalToUi(delegate
			{
				ApplyCapturedInput(bind);
			});
		}
	}

	private void ApplyCapturedInput(TriggerBind bind)
	{
		if (base.IsDisposed || base.DialogResult != DialogResult.None)
		{
			return;
		}
		TriggerKind kind = bind.Kind;
		if ((uint)(kind - 2) <= 1u)
		{
			if (!_allowMouseWheel)
			{
				return;
			}
			CapturedTrigger = bind;
			CapturedBind = new OutputBind((bind.Kind == TriggerKind.MouseWheelUp) ? OutputKind.MouseWheelUp : OutputKind.MouseWheelDown);
		}
		else
		{
			if (bind.Kind != TriggerKind.Keyboard)
			{
				return;
			}
			if (!_allowMouseButtons && bind.Key is Keys.LButton or Keys.RButton or Keys.MButton or Keys.XButton1 or Keys.XButton2)
			{
				return;
			}
			if (bind.Key == Keys.Escape)
			{
				base.DialogResult = DialogResult.Cancel;
				Close();
				return;
			}
			OutputBind capturedBind = bind.Key switch
			{
				Keys.LButton => OutputBind.LeftMouse, 
				Keys.RButton => OutputBind.RightMouse, 
				Keys.MButton => OutputBind.MiddleMouse, 
				Keys.XButton1 => OutputBind.X1Mouse, 
				Keys.XButton2 => OutputBind.X2Mouse, 
				_ => OutputBind.Keyboard(bind.Key), 
			};
			bool flag = capturedBind.Kind == OutputKind.Keyboard;
			if (flag)
			{
				Keys key = bind.Key;
				bool flag2 = (uint)(key - 91) <= 1u;
				flag = flag2;
			}
			if (flag)
			{
				return;
			}
			CapturedKey = bind.Key;
			CapturedBind = capturedBind;
			CapturedTrigger = bind;
		}
		base.DialogResult = DialogResult.OK;
		Close();
	}

	private void HandleGamepadFailure(Exception exception)
	{
		MarshalToUi(delegate
		{
			if (!_inputInstructions.IsDisposed)
			{
				_inputInstructions.Text = "Controller input stopped: " + exception.Message;
			}
		});
	}

	private void WatchMouseButtons(Control control)
	{
		if (!(control is ButtonBase))
		{
			control.MouseDown += CaptureMouse;
		}
		foreach (Control control2 in control.Controls)
		{
			WatchMouseButtons(control2);
		}
	}

	private void WatchMouseWheel(Control control)
	{
		control.MouseWheel += CaptureMouseWheel;
		foreach (Control control2 in control.Controls)
		{
			WatchMouseWheel(control2);
		}
	}

	private void CaptureMouseWheel(object? sender, MouseEventArgs e)
	{
		if (e.Delta != 0)
		{
			CapturedBind = new OutputBind((e.Delta > 0) ? OutputKind.MouseWheelUp : OutputKind.MouseWheelDown);
			CapturedTrigger = ((e.Delta > 0) ? TriggerBind.MouseWheelUp : TriggerBind.MouseWheelDown);
			base.DialogResult = DialogResult.OK;
			Close();
		}
	}

	private void CaptureMouse(object? sender, MouseEventArgs e)
	{
		if (!_allowMouseButtons)
		{
			return;
		}
		CapturedBind = e.Button switch
		{
			MouseButtons.Left => OutputBind.LeftMouse, 
			MouseButtons.Right => OutputBind.RightMouse, 
			MouseButtons.Middle => OutputBind.MiddleMouse, 
			MouseButtons.XButton1 => OutputBind.X1Mouse, 
			MouseButtons.XButton2 => OutputBind.X2Mouse, 
			_ => OutputBind.Keyboard(Keys.None), 
		};
		if (CapturedBind.Kind != OutputKind.Keyboard)
		{
			CapturedKey = CapturedBind.Kind switch
			{
				OutputKind.MouseLeft => Keys.LButton, 
				OutputKind.MouseRight => Keys.RButton, 
				OutputKind.MouseMiddle => Keys.MButton, 
				OutputKind.MouseX1 => Keys.XButton1, 
				OutputKind.MouseX2 => Keys.XButton2, 
				_ => Keys.None, 
			};
			CapturedTrigger = TriggerBind.Keyboard(CapturedKey);
			base.DialogResult = DialogResult.OK;
			Close();
		}
	}
}
