using System;
using System.Drawing;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class PlaceBindCaptureForm : Form
{
	private readonly Panel _surface = new Panel();

	public OutputBind CapturedBind { get; private set; } = OutputBind.LeftMouse;

	public PlaceBindCaptureForm()
	{
		Text = "Place bind";
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.None;
		base.MinimizeBox = false;
		base.MaximizeBox = false;
		base.ShowInTaskbar = false;
		base.ClientSize = new Size(480, 250);
		base.Padding = new Padding(1);
		BackColor = Palette.Border;
		_surface.Dock = DockStyle.Fill;
		_surface.BackColor = Palette.Background;
		base.Controls.Add(_surface);
		_surface.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 20),
			Text = "PLACE BIND",
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 13f, FontStyle.Bold)
		});
		_surface.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 57),
			Text = "Choose a mouse button or keyboard key for placement.",
			ForeColor = Palette.Muted
		});
		AddChoice("MOUSE 1  ·  LEFT CLICK", 24, 96, delegate
		{
			Finish(OutputBind.LeftMouse);
		});
		AddChoice("MOUSE 2  ·  RIGHT CLICK", 254, 96, delegate
		{
			Finish(OutputBind.RightMouse);
		});
		AddChoice("MOUSE 3  ·  MIDDLE CLICK", 24, 158, delegate
		{
			Finish(OutputBind.MiddleMouse);
		});
		AddChoice("KEYBOARD KEY", 254, 158, CaptureKeyboard);
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		RoundedGeometry.UpdateRegion(this, Palette.ScaleCornerRadius(12));
	}

	private void AddChoice(string text, int x, int y, Action action)
	{
		RoundedButton roundedButton = new RoundedButton
		{
			Location = new Point(x, y),
			Size = new Size(202, 44),
			Text = text,
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 7.2f, FontStyle.Bold)
		};
		roundedButton.Click += delegate
		{
			action();
		};
		_surface.Controls.Add(roundedButton);
	}

	private void CaptureKeyboard()
	{
		using KeyCaptureForm keyCaptureForm = new KeyCaptureForm("Place keyboard key");
		if (keyCaptureForm.ShowDialog(this) == DialogResult.OK)
		{
			Finish(OutputBind.Keyboard(keyCaptureForm.CapturedKey));
		}
	}

	private void Finish(OutputBind bind)
	{
		CapturedBind = bind;
		base.DialogResult = DialogResult.OK;
		Close();
	}
}
