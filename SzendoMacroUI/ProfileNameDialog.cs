using System;
using System.Drawing;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class ProfileNameDialog : Form
{
	private readonly TextBox _nameInput = new TextBox();

	public string ProfileName => _nameInput.Text;

	public ProfileNameDialog(string heading = "CREATE PROFILE", string description = "Choose a name for this set of binds and selections.", string actionText = "CREATE", string initialValue = "")
	{
		Text = heading;
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.None;
		base.MinimizeBox = false;
		base.MaximizeBox = false;
		base.ShowInTaskbar = false;
		base.ClientSize = new Size(390, 188);
		base.Padding = new Padding(1);
		BackColor = Palette.Border;
		Panel panel = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = Palette.Background,
			Padding = new Padding(22)
		};
		base.Controls.Add(panel);
		panel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 18),
			Text = heading,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 12f, FontStyle.Bold)
		});
		panel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 53),
			Text = description,
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 8.5f)
		});
		_nameInput.Location = new Point(24, 83);
		_nameInput.Size = new Size(342, 30);
		_nameInput.BackColor = Palette.CardSolid;
		_nameInput.ForeColor = Palette.White;
		_nameInput.BorderStyle = BorderStyle.FixedSingle;
		_nameInput.Font = new Font(Palette.FontFamily, 9f);
		_nameInput.Text = initialValue;
		_nameInput.SelectAll();
		panel.Controls.Add(_nameInput);
		RoundedButton roundedButton = new RoundedButton
		{
			Location = new Point(190, 130),
			Size = new Size(82, 34),
			Text = "CANCEL",
			FillColor = Palette.CardAlt,
			HoverColor = Palette.Border,
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			CornerRadius = 7
		};
		roundedButton.Click += delegate
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
		};
		panel.Controls.Add(roundedButton);
		RoundedButton roundedButton2 = new RoundedButton
		{
			Location = new Point(282, 130),
			Size = new Size(84, 34),
			Text = actionText,
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			CornerRadius = 7
		};
		roundedButton2.Click += delegate
		{
			base.DialogResult = DialogResult.OK;
			Close();
		};
		panel.Controls.Add(roundedButton2);
		base.AcceptButton = roundedButton2;
		base.CancelButton = roundedButton;
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		RoundedGeometry.UpdateRegion(this, Palette.ScaleCornerRadius(12));
	}
}
