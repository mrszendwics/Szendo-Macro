using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class AppearanceDialog : Form
{
	private const int WmNcLButtonDown = 161;
	private const int HtCaption = 2;
	private readonly Panel _content;
	private Color _accent = Palette.Green;
	private Color _background = Palette.Background;
	private Color _card = Palette.Card;
	private Color _text = Palette.White;
	private Color _muted = Palette.Muted;
	private readonly RoundedButton _accentButton;
	private readonly RoundedButton _backgroundButton;
	private readonly RoundedButton _cardButton;
	private readonly RoundedButton _textButton;
	private readonly RoundedButton _mutedButton;
	private readonly SettingsCheckBox _animationsCheck;
	private readonly SettingsCheckBox _buttonHoverGlowCheck;
	private readonly ComboBox _fontFamilyCombo;
	private readonly ComboBox _backgroundEffectCombo;
	private readonly ComboBox _backgroundEffectIntensityCombo;
	private readonly ComboBox _animationSpeedCombo;
	private readonly ComboBox _cornerStyleCombo;
	private readonly ComboBox _presetCombo;
	private readonly ComboBox _buttonSurfaceCombo;
	private readonly ComboBox _borderContrastCombo;
	private readonly Panel _previewPanel;

	public Color AccentColor => _accent;
	public Color BackgroundColor => _background;
	public Color CardColor => _card;
	public Color TextColor => _text;
	public Color MutedColor => _muted;
	public string SelectedFontFamily => _fontFamilyCombo.SelectedItem?.ToString() ?? "Segoe UI";
	public BackgroundEffectMode SelectedBackgroundEffect => ReadBackgroundEffect(_backgroundEffectCombo);
	public int BackgroundEffectIntensityPercent => ReadPercent(_backgroundEffectIntensityCombo, 100);
	public bool AnimationsEnabled => _animationsCheck.Checked;
	public bool ButtonHoverGlowEnabled => _buttonHoverGlowCheck.Checked;
	public int AnimationSpeedPercent => ReadPercent(_animationSpeedCombo, 100);
	public int CornerScalePercent => ReadPercent(_cornerStyleCombo, 100);
	public ButtonSurfaceMode SelectedButtonSurface => _buttonSurfaceCombo.SelectedItem?.ToString() == "NEON EDGE"
		? ButtonSurfaceMode.Neon
		: ButtonSurfaceMode.Solid;
	public int BorderContrastPercent => ReadPercent(_borderContrastCombo, 100);

	public AppearanceDialog()
	{
		Text = "Customize Appearance";
		StartPosition = FormStartPosition.CenterParent;
		FormBorderStyle = FormBorderStyle.None;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = false;
		ClientSize = new Size(760, 920);
		BackColor = Palette.Border;
		ForeColor = Palette.White;
		Font = new Font(Palette.FontFamily, 9f);
		Icon = SystemIcons.Application;
		SizeChanged += delegate { RoundedGeometry.UpdateRegion(this, 14); };
		Shown += delegate { RoundedGeometry.UpdateRegion(this, 14); };

		PremiumHeaderPanel titleBar = new PremiumHeaderPanel
		{
			Location = new Point(1, 1),
			Size = new Size(758, 42),
			BackColor = Palette.Header
		};
		Label titleBarLabel = new Label
		{
			AutoSize = true,
			Location = new Point(16, 13),
			Text = "SZENDO MACRO  /  APPEARANCE",
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		};
		titleBar.Controls.Add(titleBarLabel);
		RoundedButton titleCloseButton = new RoundedButton
		{
			Location = new Point(718, 7),
			Size = new Size(28, 28),
			Text = "×",
			FillColor = Palette.Card,
			HoverColor = Color.FromArgb(168, 57, 57),
			GlowColor = Color.FromArgb(255, 95, 88),
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 13f),
			CornerRadius = 8,
			DialogResult = DialogResult.Cancel
		};
		titleCloseButton.Click += delegate { Close(); };
		titleBar.Controls.Add(titleCloseButton);
		void BeginWindowDrag(object? _, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				ReleaseCapture();
				SendMessage(Handle, WmNcLButtonDown, new IntPtr(HtCaption), IntPtr.Zero);
			}
		}
		titleBar.MouseDown += BeginWindowDrag;
		titleBarLabel.MouseDown += BeginWindowDrag;
		Controls.Add(titleBar);

		_content = new Panel
		{
			Location = new Point(1, 44),
			Size = new Size(758, 790),
			BackColor = Palette.Background,
			AutoScroll = true
		};
		Controls.Add(_content);
		Panel footer = new Panel
		{
			Location = new Point(1, 835),
			Size = new Size(758, 84),
			BackColor = Palette.Background
		};
		Controls.Add(footer);

		_content.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 20),
			Text = "CUSTOMIZE YOUR THEME",
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 13f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_content.Controls.Add(new Label
		{
			AutoSize = false,
			Location = new Point(24, 54),
			Size = new Size(520, 38),
			Text = "Pick a color preset, fine-tune each surface and preview the result before saving.",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 8.5f),
			BackColor = Color.Transparent
		});

		_content.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 104),
			Text = "COLOR PRESET",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_presetCombo = AddOptionCombo(new Point(335, 94), new string[] { "SZENDO GREEN", "CUSTOM COLORS" }, DetectCurrentPreset(), 330);
		_presetCombo.SelectedIndexChanged += delegate { ApplySelectedPreset(); };
		_accentButton = AddColorRow("ACCENT COLOR", 146, _accent);
		_backgroundButton = AddColorRow("BACKGROUND", 212, _background);
		_cardButton = AddColorRow("CARD SURFACE", 278, _card);
		_textButton = AddColorRow("PRIMARY TEXT", 344, _text);
		_mutedButton = AddColorRow("SECONDARY TEXT", 410, _muted);
		_previewPanel = new Panel
		{
			Location = new Point(498, 146),
			Size = new Size(234, 320),
			BackColor = Palette.Background
		};
		_previewPanel.Paint += DrawPreview;
		_content.Controls.Add(_previewPanel);
		_content.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(513, 154),
			Text = "LIVE PREVIEW",
			ForeColor = Palette.Teal,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_content.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 480),
			Text = "FONT FAMILY",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_fontFamilyCombo = AddOptionCombo(new Point(420, 472), Palette.GetSupportedFontFamilies(), Palette.FontFamily, 312);
		_fontFamilyCombo.SelectedIndexChanged += delegate { _previewPanel.Invalidate(); };
		_content.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 516),
			Text = "BACKGROUND EFFECT",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_backgroundEffectCombo = AddOptionCombo(new Point(420, 508), new string[] { "NONE", "SOFT GLOW", "MOVING GLOW" }, BackgroundEffectText(Palette.BackgroundEffect), 312);
		_backgroundEffectCombo.SelectedIndexChanged += delegate { _previewPanel.Invalidate(); };
		_content.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 554),
			Text = "BACKGROUND INTENSITY",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_backgroundEffectIntensityCombo = AddOptionCombo(new Point(420, 546), new string[] { "25%", "50%", "75%", "100%", "125%", "150%" }, Palette.BackgroundEffectIntensityPercent + "%", 312);
		_animationsCheck = AddCheckOption("Animated transitions", Palette.AnimationsEnabled, 24, 586);
		_buttonHoverGlowCheck = AddCheckOption("Button hover glow", Palette.ButtonHoverGlowEnabled, 24, 618);
		_animationsCheck.CheckedChanged += delegate { _previewPanel.Invalidate(); };
		_buttonHoverGlowCheck.CheckedChanged += delegate { _previewPanel.Invalidate(); };
		_content.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 662),
			Text = "ANIMATION SPEED",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_animationSpeedCombo = AddOptionCombo(new Point(24, 684), new string[] { "60%", "80%", "100%", "125%", "150%" }, Palette.AnimationSpeedPercent + "%", 330);
		_content.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(386, 662),
			Text = "CORNER ROUNDING",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_cornerStyleCombo = AddOptionCombo(new Point(386, 684), new string[] { "60% · SHARP", "80% · SUBTLE", "100% · STANDARD", "125% · SOFT", "150% · ROUND" }, CornerStyleText(Palette.CornerScalePercent), 346);
		_content.Controls.Add(CreateOptionLabel("BUTTON STYLE", new Point(24, 738)));
		_content.Controls.Add(CreateOptionLabel("BORDER CONTRAST", new Point(386, 738)));
		_buttonSurfaceCombo = AddOptionCombo(new Point(24, 760), new string[] { "SOLID", "NEON EDGE" }, ButtonSurfaceText(Palette.ButtonSurface), 330);
		_borderContrastCombo = AddOptionCombo(new Point(386, 760), new string[] { "50% · SOFT", "75% · BALANCED", "100% · STANDARD", "125% · CRISP", "150% · BOLD" }, BorderContrastText(Palette.BorderContrastPercent), 346);
		_buttonSurfaceCombo.SelectedIndexChanged += delegate { _previewPanel.Invalidate(); };
		_borderContrastCombo.SelectedIndexChanged += delegate { _previewPanel.Invalidate(); };
		var resetButton = new RoundedButton
		{
			Location = new Point(24, 20),
			Size = new Size(158, 44),
			Text = "RESET DEFAULTS",
			FillColor = Palette.CardAlt,
			HoverColor = Palette.Border,
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			CornerRadius = 8
		};
		resetButton.Click += delegate
		{
			_accent = Color.FromArgb(61, 187, 85);
			_background = Color.FromArgb(5, 8, 6);
			_card = Color.FromArgb(16, 25, 18);
			_text = Color.FromArgb(242, 247, 244);
			_muted = Color.FromArgb(145, 164, 158);
			RefreshSwatches();
			_fontFamilyCombo.SelectedItem = "Segoe UI";
			_backgroundEffectCombo.SelectedItem = "MOVING GLOW";
			_backgroundEffectIntensityCombo.SelectedItem = "100%";
			_animationsCheck.Checked = true;
			_buttonHoverGlowCheck.Checked = true;
			_buttonSurfaceCombo.SelectedItem = "SOLID";
			_borderContrastCombo.SelectedItem = "100% · STANDARD";
			_animationSpeedCombo.SelectedItem = "100%";
			_cornerStyleCombo.SelectedItem = "100% · STANDARD";
			_presetCombo.SelectedItem = "SZENDO GREEN";
		};
		footer.Controls.Add(resetButton);

		var saveButton = new RoundedButton
		{
			Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
			Location = new Point(478, 20),
			Size = new Size(154, 44),
			Text = "SAVE & RESTART",
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold),
			CornerRadius = 8,
			DialogResult = DialogResult.OK
		};
		footer.Controls.Add(saveButton);
		AcceptButton = saveButton;

		var cancelButton = new RoundedButton
		{
			Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
			Location = new Point(644, 20),
			Size = new Size(92, 44),
			Text = "CANCEL",
			FillColor = Palette.CardAlt,
			HoverColor = Palette.Border,
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold),
			CornerRadius = 8,
			DialogResult = DialogResult.Cancel
		};
		footer.Controls.Add(cancelButton);
		CancelButton = cancelButton;
	}

	private RoundedButton AddColorRow(string title, int y, Color color)
	{
		var row = new RoundedPanel
		{
			Location = new Point(24, y),
			Size = new Size(450, 56),
			FillColor = Palette.Card,
			BorderColor = Palette.Border,
			Radius = 10
		};
		row.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(15, 19),
			Text = title,
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		var button = new RoundedButton
		{
			Anchor = AnchorStyles.Top | AnchorStyles.Right,
			Location = new Point(270, 10),
			Size = new Size(165, 36),
			Text = ToHex(color),
			FillColor = color,
			HoverColor = Palette.Shade(color, -12),
			TextColor = BestTextColor(color),
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold),
			CornerRadius = 8
		};
		button.Click += delegate
		{
			using var colorDialog = new ColorDialog
			{
				Color = button.FillColor,
				FullOpen = true,
				AnyColor = true
			};
			if (colorDialog.ShowDialog(this) == DialogResult.OK)
			{
				SetColor(button, colorDialog.Color);
				SyncColorFromButton(button);
				_presetCombo.SelectedItem = "CUSTOM COLORS";
				_previewPanel.Invalidate();
			}
		};
		row.Controls.Add(button);
		_content.Controls.Add(row);
		return button;
	}

	private SettingsCheckBox AddCheckOption(string title, bool initialValue, int x, int y)
	{
		SettingsCheckBox checkBox = new SettingsCheckBox
		{
			Location = new Point(x, y),
			Text = title,
			Checked = initialValue,
			ForeColor = Palette.White,
			BackColor = Palette.Background,
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold)
		};
		_content.Controls.Add(checkBox);
		return checkBox;
	}

	private Label CreateOptionLabel(string text, Point location)
	{
		return new Label
		{
			AutoSize = true,
			Location = location,
			Text = text,
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		};
	}

	private static string ButtonSurfaceText(ButtonSurfaceMode mode)
	{
		return mode switch
		{
			ButtonSurfaceMode.Solid => "SOLID",
			ButtonSurfaceMode.Neon => "NEON EDGE",
			_ => "SOLID"
		};
	}

	private static string BorderContrastText(int percent)
	{
		return percent switch
		{
			50 => "50% · SOFT",
			75 => "75% · BALANCED",
			125 => "125% · CRISP",
			150 => "150% · BOLD",
			_ => "100% · STANDARD"
		};
	}

	private static (Color Accent, Color Background, Color Card, Color Text, Color Muted) GetPresetColors(string preset)
	{
		return preset switch
		{
			"ARCTIC BLUE" => (Color.FromArgb(70, 190, 235), Color.FromArgb(6, 10, 18), Color.FromArgb(17, 27, 43), Color.FromArgb(239, 246, 255), Color.FromArgb(150, 167, 193)),
			"VIOLET NIGHT" => (Color.FromArgb(167, 124, 255), Color.FromArgb(9, 7, 19), Color.FromArgb(26, 21, 40), Color.FromArgb(246, 241, 255), Color.FromArgb(172, 160, 193)),
			"EMBER AMBER" => (Color.FromArgb(255, 173, 85), Color.FromArgb(16, 9, 6), Color.FromArgb(36, 23, 15), Color.FromArgb(255, 244, 234), Color.FromArgb(184, 163, 150)),
			"CRIMSON NIGHT" => (Color.FromArgb(240, 99, 122), Color.FromArgb(16, 7, 11), Color.FromArgb(35, 18, 26), Color.FromArgb(255, 243, 245), Color.FromArgb(190, 158, 170)),
			_ => (Color.FromArgb(61, 187, 85), Color.FromArgb(5, 8, 6), Color.FromArgb(16, 25, 18), Color.FromArgb(242, 247, 244), Color.FromArgb(145, 164, 158))
		};
	}

	private string DetectCurrentPreset()
	{
		string[] presets = { "SZENDO GREEN" };
		foreach (string preset in presets)
		{
			var colors = GetPresetColors(preset);
			if (_accent.ToArgb() == colors.Accent.ToArgb()
				&& _background.ToArgb() == colors.Background.ToArgb()
				&& _card.ToArgb() == colors.Card.ToArgb()
				&& _text.ToArgb() == colors.Text.ToArgb()
				&& _muted.ToArgb() == colors.Muted.ToArgb())
			{
				return preset;
			}
		}
		return "CUSTOM COLORS";
	}

	private void ApplySelectedPreset()
	{
		string? preset = _presetCombo.SelectedItem?.ToString();
		if (string.IsNullOrEmpty(preset) || preset == "CUSTOM COLORS")
		{
			return;
		}
		var colors = GetPresetColors(preset);
		_accent = colors.Accent;
		_background = colors.Background;
		_card = colors.Card;
		_text = colors.Text;
		_muted = colors.Muted;
		RefreshSwatches();
		_previewPanel.Invalidate();
	}

	private void DrawPreview(object? sender, PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		if (_previewPanel.Width <= 72 || _previewPanel.Height <= 48)
		{
			return;
		}
		graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
		graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
		Rectangle outer = new Rectangle(1, 1, _previewPanel.Width - 3, _previewPanel.Height - 3);
		using GraphicsPath outerPath = RoundedGeometry.CreatePath(outer, 14);
		using SolidBrush backgroundBrush = new SolidBrush(_background);
		graphics.FillPath(backgroundBrush, outerPath);
		Rectangle card = new Rectangle(12, 36, _previewPanel.Width - 24, _previewPanel.Height - 48);
		using GraphicsPath cardPath = RoundedGeometry.CreatePath(card, 12);
		using LinearGradientBrush cardBrush = new LinearGradientBrush(card, Palette.Shade(_card, 3), Palette.Shade(_card, -5), 90f);
		graphics.FillPath(cardBrush, cardPath);
		int borderAlpha = Math.Clamp((int)Math.Round(150 * BorderContrastPercent / 100.0), 0, 255);
		if (borderAlpha > 0)
		{
			using Pen border = new Pen(Color.FromArgb(borderAlpha, _muted), 1f);
			graphics.DrawPath(border, cardPath);
		}
		using Font eyebrow = new Font(Palette.FontFamily, 7f, FontStyle.Bold);
		using Font heading = new Font(Palette.FontFamily, 11f, FontStyle.Bold);
		using Font detail = new Font(Palette.FontFamily, 7.3f, FontStyle.Regular);
		TextRenderer.DrawText(graphics, "CONTROL CENTER", eyebrow, new Rectangle(24, 48, card.Width - 24, 18), _muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		TextRenderer.DrawText(graphics, "Macro ready", heading, new Rectangle(24, 72, card.Width - 30, 23), _text, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		TextRenderer.DrawText(graphics, "Your setup at a glance", detail, new Rectangle(24, 96, card.Width - 30, 18), _muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		Rectangle primary = new Rectangle(24, 132, card.Width - 48, 38);
		using GraphicsPath primaryPath = RoundedGeometry.CreatePath(primary, Palette.ScaleCornerRadius(8));
		using LinearGradientBrush primaryBrush = new LinearGradientBrush(primary, Palette.Shade(_accent, 9), Palette.Shade(_accent, -9), 90f);
		graphics.FillPath(primaryBrush, primaryPath);
		Color primaryEdge = SelectedButtonSurface == ButtonSurfaceMode.Neon ? _accent : Color.FromArgb(Math.Clamp(185 * BorderContrastPercent / 100, 0, 255), _accent);
		using (Pen edge = new Pen(primaryEdge, SelectedButtonSurface == ButtonSurfaceMode.Neon ? 1.5f : 1f))
		{
			graphics.DrawPath(edge, primaryPath);
		}
		if (SelectedButtonSurface == ButtonSurfaceMode.Neon && _buttonHoverGlowCheck.Checked)
		{
			PremiumEffects.DrawGlow(graphics, Rectangle.Inflate(primary, 5, 4), Color.FromArgb(24, _accent));
		}
		TextRenderer.DrawText(graphics, "START MACRO", eyebrow, primary, BestTextColor(_accent), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		Rectangle secondary = new Rectangle(24, 184, card.Width - 48, 32);
		using GraphicsPath secondaryPath = RoundedGeometry.CreatePath(secondary, Palette.ScaleCornerRadius(7));
		using SolidBrush secondaryBrush = new SolidBrush(Palette.Shade(_card, 5));
		graphics.FillPath(secondaryBrush, secondaryPath);
		if (_buttonHoverGlowCheck.Checked)
		{
			using Pen secondaryEdge = new Pen(Color.FromArgb(Math.Clamp(135 * BorderContrastPercent / 100, 0, 255), _accent), 1f);
			graphics.DrawPath(secondaryEdge, secondaryPath);
		}
		TextRenderer.DrawText(graphics, "SETTINGS", eyebrow, secondary, _text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		using (SolidBrush dot = new SolidBrush(_accent))
		{
			graphics.FillEllipse(dot, 24, 238, 8, 8);
		}
		TextRenderer.DrawText(graphics, "Theme preview", detail, new Rectangle(39, 232, card.Width - 48, 20), _muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}

	private ComboBox AddOptionCombo(Point location, string[] items, string selectedItem, int width = 200)
	{
		ComboBox comboBox = new ComboBox
		{
			Location = location,
			Size = new Size(width, 30),
			DropDownStyle = ComboBoxStyle.DropDownList,
			FlatStyle = FlatStyle.Flat,
			DrawMode = DrawMode.OwnerDrawFixed,
			ItemHeight = 22,
			BackColor = Palette.CardSolid,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold),
			IntegralHeight = false
		};
		comboBox.Items.AddRange(items);
		comboBox.SelectedItem = selectedItem;
		comboBox.DrawItem += delegate(object? sender, DrawItemEventArgs e)
		{
			Color surface = (e.State & DrawItemState.Selected) != DrawItemState.None && e.Index >= 0 ? Palette.CardAlt : Palette.CardSolid;
			using (SolidBrush brush = new SolidBrush(surface))
			{
				e.Graphics.FillRectangle(brush, e.Bounds);
			}
			string itemText = e.Index >= 0 ? comboBox.Items[e.Index]?.ToString() ?? string.Empty : comboBox.SelectedItem?.ToString() ?? string.Empty;
			Rectangle textBounds = Rectangle.Inflate(e.Bounds, -9, 0);
			if (e.Index < 0)
			{
				textBounds.Width = Math.Max(0, textBounds.Width - 18);
			}
			TextRenderer.DrawText(e.Graphics, itemText, comboBox.Font, textBounds, Palette.White, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
			if (e.Index >= 0)
			{
				e.DrawFocusRectangle();
			}
		};
		_content.Controls.Add(comboBox);
		AddDarkComboArrow(comboBox, _content);
		return comboBox;
	}

	private static void AddDarkComboArrow(ComboBox comboBox, Control parent)
	{
		Panel arrow = new Panel
		{
			Size = new Size(22, Math.Max(18, comboBox.Height - 2)),
			BackColor = Palette.CardSolid,
			Cursor = Cursors.Hand,
			AccessibleRole = AccessibleRole.PushButton,
			AccessibleName = "Open list",
			TabStop = false
		};
		bool hovered = false;
		void UpdateBounds(object? _, EventArgs __)
		{
			arrow.Location = new Point(comboBox.Right - arrow.Width - 2, comboBox.Top + Math.Max(1, (comboBox.Height - arrow.Height) / 2));
			arrow.Enabled = comboBox.Enabled;
		}
		arrow.Paint += delegate(object? _, PaintEventArgs e)
		{
			using SolidBrush brush = new SolidBrush(hovered ? Palette.CardAlt : Palette.CardSolid);
			e.Graphics.FillRectangle(brush, arrow.ClientRectangle);
			e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			float cx = arrow.ClientSize.Width / 2f;
			float cy = arrow.ClientSize.Height / 2f;
			using Pen pen = new Pen(arrow.Enabled ? Palette.Teal : Palette.Muted, 1.8f)
			{
				StartCap = System.Drawing.Drawing2D.LineCap.Round,
				EndCap = System.Drawing.Drawing2D.LineCap.Round
			};
			e.Graphics.DrawLines(pen, new[] { new PointF(cx - 4, cy - 1), new PointF(cx, cy + 3), new PointF(cx + 4, cy - 1) });
		};
		arrow.MouseEnter += delegate { hovered = true; arrow.Invalidate(); };
		arrow.MouseLeave += delegate { hovered = false; arrow.Invalidate(); };
		arrow.Click += delegate
		{
			if (comboBox.Enabled)
			{
				comboBox.Focus();
				comboBox.DroppedDown = !comboBox.DroppedDown;
			}
		};
		comboBox.LocationChanged += UpdateBounds;
		comboBox.SizeChanged += UpdateBounds;
		comboBox.EnabledChanged += UpdateBounds;
		parent.Controls.Add(arrow);
		arrow.BringToFront();
		UpdateBounds(null, EventArgs.Empty);
	}

	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	private static int ReadPercent(ComboBox comboBox, int fallback)
	{
		string value = comboBox.SelectedItem?.ToString()?.Split('·')[0].Trim().TrimEnd('%') ?? string.Empty;
		return int.TryParse(value, out int percent) ? percent : fallback;
	}

	private static BackgroundEffectMode ReadBackgroundEffect(ComboBox comboBox)
	{
		return comboBox.SelectedItem?.ToString() switch
		{
			"SOFT GLOW" => BackgroundEffectMode.SoftGlow,
			"MOVING GLOW" => BackgroundEffectMode.MovingGlow,
			_ => BackgroundEffectMode.None
		};
	}

	private static string BackgroundEffectText(BackgroundEffectMode effectMode)
	{
		return effectMode switch
		{
			BackgroundEffectMode.SoftGlow => "SOFT GLOW",
			BackgroundEffectMode.MovingGlow => "MOVING GLOW",
			_ => "NONE"
		};
	}

	private static string CornerStyleText(int percent)
	{
		return percent switch
		{
			60 => "60% · SHARP",
			80 => "80% · SUBTLE",
			125 => "125% · SOFT",
			150 => "150% · ROUND",
			_ => "100% · STANDARD"
		};
	}

	private void SyncColorFromButton(RoundedButton button)
	{
		if (ReferenceEquals(button, _accentButton)) _accent = button.FillColor;
		else if (ReferenceEquals(button, _backgroundButton)) _background = button.FillColor;
		else if (ReferenceEquals(button, _cardButton)) _card = button.FillColor;
		else if (ReferenceEquals(button, _textButton)) _text = button.FillColor;
		else if (ReferenceEquals(button, _mutedButton)) _muted = button.FillColor;
	}

	private void RefreshSwatches()
	{
		SetColor(_accentButton, _accent);
		SetColor(_backgroundButton, _background);
		SetColor(_cardButton, _card);
		SetColor(_textButton, _text);
		SetColor(_mutedButton, _muted);
	}

	private static void SetColor(RoundedButton button, Color color)
	{
		button.FillColor = color;
		button.HoverColor = Palette.Shade(color, -12);
		button.TextColor = BestTextColor(color);
		button.Text = ToHex(color);
		button.Invalidate();
	}

	private static Color BestTextColor(Color color)
	{
		return (color.R * 299 + color.G * 587 + color.B * 114) / 1000 >= 145 ? Color.Black : Color.White;
	}

	private static string ToHex(Color color)
	{
		return "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
	}
}
