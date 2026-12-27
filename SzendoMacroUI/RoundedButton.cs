using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class RoundedButton : Button
{
	private bool _selectionEnabled = true;

	private readonly Timer _hoverAnimation = new Timer
	{
		Interval = 15
	};

	private int _cornerRadius = Palette.ScaleCornerRadius(8);

	private bool _hover;

	private bool _macroSelected;

	private bool _selectionMouseDown;

	private bool _suppressNavigationClick;

	private bool _navigationLocked;

	private float _hoverProgress;

	public Color FillColor { get; set; } = Palette.Green;

	public Color HoverColor { get; set; } = Palette.GreenHover;

	public Color TextColor { get; set; } = Palette.White;

	public Color GlowColor { get; set; } = Palette.Green;

	public bool NavigationStyle { get; set; }

	public bool Selected { get; set; }

	public string NavigationGlyph { get; set; } = "";

	public string BadgeText { get; set; } = "";

	public bool NavigationLocked
	{
		get => _navigationLocked;
		set
		{
			if (_navigationLocked != value)
			{
				_navigationLocked = value;
				Invalidate();
			}
		}
	}

	public bool MacroSelectable { get; set; }

	public bool MacroSelected
	{
		get
		{
			return _macroSelected;
		}
		set
		{
			if (_macroSelected != value)
			{
				_macroSelected = value;
				Invalidate();
			}
		}
	}

	public bool SelectionEnabled
	{
		get
		{
			return _selectionEnabled;
		}
		set
		{
			if (_selectionEnabled != value)
			{
				_selectionEnabled = value;
				Invalidate();
			}
		}
	}

	public int CornerRadius
	{
		get
		{
			return _cornerRadius;
		}
		set
		{
			_cornerRadius = Palette.ScaleCornerRadius(Math.Max(2, value));
			UpdateCornerRegion();
			Invalidate();
		}
	}

	private Rectangle SelectionBounds => new Rectangle(base.Width - 29, (base.Height - 14) / 2, 14, 14);

	public event EventHandler? MacroSelectionChanged;

	public RoundedButton()
	{
		base.FlatStyle = FlatStyle.Flat;
		base.FlatAppearance.BorderSize = 0;
		base.UseVisualStyleBackColor = false;
		Cursor = Cursors.Hand;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
		_hoverAnimation.Tick += delegate
		{
			try
			{
				float num = (_hover ? 1f : 0f);
				_hoverProgress += (num - _hoverProgress) * (0.32f * Palette.AnimationSpeedPercent / 100f);
				if (MathF.Abs(num - _hoverProgress) < 0.025f)
				{
					_hoverProgress = num;
				}
				if (_hoverProgress == num)
				{
					_hoverAnimation.Stop();
				}
				Invalidate();
			}
			catch (Exception)
			{
				_hoverAnimation.Stop();
			}
		};
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		_hover = true;
		SetHoverState();
		base.OnMouseEnter(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		_hover = false;
		SetHoverState();
		base.OnMouseLeave(e);
	}

	private void SetHoverState()
	{
		if (Palette.AnimationsEnabled)
		{
			_hoverAnimation.Start();
			return;
		}
		_hoverAnimation.Stop();
		_hoverProgress = _hover ? 1f : 0f;
		Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		_selectionMouseDown = NavigationStyle && MacroSelectable && e.Button == MouseButtons.Left && SelectionBounds.Contains(e.Location);
		base.OnMouseDown(e);
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		if ((_suppressNavigationClick = _selectionMouseDown) && e.Button == MouseButtons.Left && SelectionBounds.Contains(e.Location) && SelectionEnabled)
		{
			ToggleMacroSelection();
		}
		base.OnMouseUp(e);
		_selectionMouseDown = false;
		_suppressNavigationClick = false;
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (MacroSelectable && SelectionEnabled && e.Control && e.KeyCode == Keys.Space && !e.Handled)
		{
			ToggleMacroSelection();
			e.Handled = true;
			e.SuppressKeyPress = true;
		}
		base.OnKeyDown(e);
	}

	protected override void OnClick(EventArgs e)
	{
		if (!_suppressNavigationClick)
		{
			base.OnClick(e);
		}
	}

	private void ToggleMacroSelection()
	{
		MacroSelected = !MacroSelected;
		this.MacroSelectionChanged?.Invoke(this, EventArgs.Empty);
	}

	protected override void OnEnabledChanged(EventArgs e)
	{
		Invalidate();
		base.OnEnabledChanged(e);
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		UpdateCornerRegion();
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		// The rounded control region clips the corners and OnPaint fills the whole
		// surface, so painting the background here only wastes time. Keeping this
		// empty makes lists of buttons (e.g. the Tweaks page) scroll smoothly.
		if (base.Region == null)
		{
			base.OnPaintBackground(e);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_hoverAnimation.Stop();
			_hoverAnimation.Dispose();
		}
		base.Dispose(disposing);
	}

	private static Color Blend(Color from, Color to, float amount)
	{
		amount = Math.Clamp(amount, 0f, 1f);
		return Color.FromArgb((int)((float)(int)from.A + (float)(to.A - from.A) * amount), (int)((float)(int)from.R + (float)(to.R - from.R) * amount), (int)((float)(int)from.G + (float)(to.G - from.G) * amount), (int)((float)(int)from.B + (float)(to.B - from.B) * amount));
	}

	private static void DrawLockGlyph(Graphics graphics, Rectangle bounds, Color color)
	{
		float scale = Math.Min(bounds.Width / 28f, bounds.Height / 26f);
		float left = bounds.Left + (bounds.Width - 12f * scale) / 2f;
		float top = bounds.Top + (bounds.Height - 18f * scale) / 2f;
		using Pen shackle = new Pen(color, 1.7f * scale)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round
		};
		using GraphicsPath arc = new GraphicsPath();
		arc.AddArc(left + 2f * scale, top, 8f * scale, 11f * scale, 180f, 180f);
		graphics.DrawPath(shackle, arc);
		graphics.DrawLine(shackle, left + 2f * scale, top + 5.5f * scale, left + 2f * scale, top + 10f * scale);
		graphics.DrawLine(shackle, left + 10f * scale, top + 5.5f * scale, left + 10f * scale, top + 10f * scale);
		RectangleF body = new RectangleF(left, top + 8f * scale, 12f * scale, 10f * scale);
		using GraphicsPath bodyPath = RoundedGeometry.CreatePath(Rectangle.Round(body), Math.Max(2, (int)(2f * scale)));
		using SolidBrush fill = new SolidBrush(Color.FromArgb(28, color));
		using Pen outline = new Pen(color, 1.4f * scale);
		graphics.FillPath(fill, bodyPath);
		graphics.DrawPath(outline, bodyPath);
		using SolidBrush keyhole = new SolidBrush(color);
		graphics.FillEllipse(keyhole, left + 5f * scale, top + 11f * scale, 2f * scale, 2f * scale);
		graphics.FillRectangle(keyhole, left + 5.6f * scale, top + 12.5f * scale, 0.8f * scale, 2.4f * scale);
	}

	private void UpdateCornerRegion()
	{
		if (base.Width >= 3 && base.Height >= 3)
		{
			RoundedGeometry.UpdateRegion(this, CornerRadius);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
		e.Graphics.CompositingQuality = CompositingQuality.HighQuality;
		using GraphicsPath graphicsPath = RoundedGeometry.CreatePath(base.ClientRectangle, CornerRadius);
		if (NavigationStyle)
		{
			Color color = (Selected ? Color.FromArgb(20, 34, 30) : FillColor);
			Color to = (Selected ? Palette.Shade(color, 5) : Color.FromArgb(24, 38, 29));
			Color color2 = ((!base.Enabled) ? Palette.Sidebar : Blend(color, to, _hoverProgress));
			using LinearGradientBrush brush = new LinearGradientBrush(graphicsPath.GetBounds(), Palette.Shade(color2, 3), Palette.Shade(color2, -2), 90f);
			e.Graphics.FillPath(brush, graphicsPath);
			if (base.Enabled && Palette.ButtonHoverGlowEnabled && _hoverProgress > 0.01f)
			{
				PremiumEffects.DrawGlow(e.Graphics, Rectangle.Inflate(base.ClientRectangle, 8, 6), Color.FromArgb((int)(24f * _hoverProgress), GlowColor));
			}
			int navBorderAlpha = Math.Clamp((int)Math.Round((Selected ? (100f + 50f * _hoverProgress) : (42f + 90f * _hoverProgress)) * Palette.BorderContrastPercent / 100.0), 0, 255);
			Color navBorderColor = Palette.ButtonSurface == ButtonSurfaceMode.Neon ? Palette.Teal : ((Selected || _hoverProgress > 0.01f) ? Palette.Green : Palette.Border);
			using Pen pen = new Pen(Color.FromArgb(navBorderAlpha, navBorderColor), Palette.ButtonSurface == ButtonSurfaceMode.Neon ? 1.4f : 1f);
			e.Graphics.DrawPath(pen, graphicsPath);
			if (Selected)
			{
				int accentHeight = base.Height - 20;
				if (accentHeight > 0)
				{
					using LinearGradientBrush brush2 = new LinearGradientBrush(new Rectangle(4, 10, 4, accentHeight), Palette.Teal, Palette.Green, 90f);
					RoundedGeometry.FillRoundedRectangle(e.Graphics, brush2, new Rectangle(4, 10, 4, accentHeight), 2);
				}
			}
			Rectangle rectangle = new Rectangle(12, (base.Height - 26) / 2, 28, 26);
			using (GraphicsPath path = RoundedGeometry.CreatePath(rectangle, 8))
			{
				using LinearGradientBrush brush3 = new LinearGradientBrush(rectangle, Selected ? Color.FromArgb(53, 78, 48) : Color.FromArgb(24, 36, 36), Selected ? Color.FromArgb(35, 57, 48) : Color.FromArgb(20, 30, 32), 90f);
				using Pen pen2 = new Pen(Color.FromArgb((int)(Selected ? 150f : (60f + 75f * _hoverProgress)), Palette.Teal), 1f);
				if (Palette.ButtonHoverGlowEnabled && (Selected || _hoverProgress > 0.01f))
				{
					PremiumEffects.DrawGlow(e.Graphics, Rectangle.Inflate(rectangle, 5, 4), Color.FromArgb((int)(Selected ? 24f : (12f * _hoverProgress)), Palette.Green));
				}
				e.Graphics.FillPath(brush3, path);
				e.Graphics.DrawPath(pen2, path);
				if (NavigationLocked)
				{
					DrawLockGlyph(e.Graphics, rectangle, Selected ? Palette.Green : Palette.Muted);
				}
				else
				{
					using Font font = new Font((NavigationGlyph.Length == 2) ? "Segoe UI" : "Segoe UI Symbol", (NavigationGlyph.Length == 2) ? 8f : 10f, FontStyle.Bold);
					TextRenderer.DrawText(e.Graphics, NavigationGlyph, font, rectangle, Selected ? Palette.Green : Palette.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
				}
			}
			int textLeft = MacroSelectable ? 44 : 42;
			int width = Math.Max(1, (MacroSelectable ? (base.Width - 83) : (base.Width - textLeft - 6)));
			Rectangle navigationTextBounds = new Rectangle(textLeft, 0, width, base.Height);
			if (MacroSelectable)
			{
				TextRenderer.DrawText(e.Graphics, Text, Font, navigationTextBounds, Selected ? Palette.White : TextColor, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
			}
			else
			{
				// Footer/header navigation labels must remain readable at compact UI
				// scales. Fit the complete label instead of rendering an ellipsis.
				float fittedSize = Font.Size;
				while (fittedSize > 5f && TextRenderer.MeasureText(Text, Font).Width > width)
				{
					fittedSize -= 0.5f;
					using Font probe = new Font(Font.FontFamily, fittedSize, Font.Style, Font.Unit);
					if (TextRenderer.MeasureText(Text, probe).Width <= width)
					{
						break;
					}
				}
				using Font fittedFont = new Font(Font.FontFamily, fittedSize, Font.Style, Font.Unit);
				TextRenderer.DrawText(e.Graphics, Text, fittedFont, navigationTextBounds, Selected ? Palette.White : TextColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
			}
			if (!MacroSelectable)
			{
				return;
			}
			Rectangle selectionBounds = SelectionBounds;
			using GraphicsPath path2 = RoundedGeometry.CreatePath(selectionBounds, 4);
			using (SolidBrush brush4 = new SolidBrush(MacroSelected ? Palette.Green : Color.FromArgb(20, 31, 31)))
			{
				e.Graphics.FillPath(brush4, path2);
			}
			using (Pen pen3 = new Pen((!SelectionEnabled) ? Palette.Border : ((MacroSelected || _hoverProgress > 0.01f) ? Palette.Green : Color.FromArgb(105, Palette.Green)), 1f))
			{
				e.Graphics.DrawPath(pen3, path2);
			}
			if (MacroSelected)
			{
				using (Pen pen4 = new Pen(Color.FromArgb(8, 24, 12), 1.6f)
				{
					StartCap = LineCap.Round,
					EndCap = LineCap.Round,
					LineJoin = LineJoin.Round
				})
				{
					e.Graphics.DrawLines(pen4, new PointF[3]
					{
						new PointF((float)selectionBounds.Left + 3f, (float)selectionBounds.Top + 7f),
						new PointF((float)selectionBounds.Left + 5.5f, (float)selectionBounds.Top + 9.5f),
						new PointF((float)selectionBounds.Left + 10.5f, (float)selectionBounds.Top + 4f)
					});
					return;
				}
			}
			return;
		}
		Color color3 = ((!base.Enabled) ? Palette.CardAlt : Blend(FillColor, HoverColor, _hoverProgress));
		using LinearGradientBrush brush5 = new LinearGradientBrush(graphicsPath.GetBounds(), Palette.Shade(color3, 9), Palette.Shade(color3, -6), 90f);
		e.Graphics.FillPath(brush5, graphicsPath);
		if (base.Enabled && Palette.ButtonHoverGlowEnabled && _hoverProgress > 0.01f)
		{
			PremiumEffects.DrawGlow(e.Graphics, Rectangle.Inflate(base.ClientRectangle, 8, 6), Color.FromArgb((int)(30f * _hoverProgress), GlowColor));
		}
		int borderBase = (int)((float)((FillColor == Palette.Green) ? 100 : 185) + (float)(((FillColor == Palette.Green) ? 145 : 65) - ((FillColor == Palette.Green) ? 100 : 185)) * _hoverProgress);
		int borderAlpha = Math.Clamp((int)Math.Round(borderBase * Palette.BorderContrastPercent / 100.0), 0, 255);
		Color buttonBorderColor = Palette.ButtonSurface == ButtonSurfaceMode.Neon ? Palette.Teal : ((FillColor == Palette.Green || _hoverProgress > 0.01f) ? Palette.Green : Palette.Border);
		using Pen pen5 = new Pen(Color.FromArgb(borderAlpha, buttonBorderColor), Palette.ButtonSurface == ButtonSurfaceMode.Neon ? 1.5f : 1f);
		e.Graphics.DrawPath(pen5, graphicsPath);
		if (Palette.ButtonSurface == ButtonSurfaceMode.Neon && base.Enabled && Palette.ButtonHoverGlowEnabled)
		{
			PremiumEffects.DrawGlow(e.Graphics, Rectangle.Inflate(base.ClientRectangle, 5, 4), Color.FromArgb((int)(12f + 18f * _hoverProgress), Palette.Teal));
		}
		DrawFocusRing(e.Graphics, graphicsPath);
		bool hasBadge = !string.IsNullOrWhiteSpace(BadgeText);
		Rectangle textBounds = hasBadge
			? new Rectangle(1, 0, Math.Max(1, base.Width - 2), Math.Max(1, base.Height - 10))
			: base.ClientRectangle;
		TextRenderer.DrawText(e.Graphics, Text, Font, textBounds, base.Enabled ? TextColor : Palette.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		if (hasBadge)
		{
			Rectangle badgeBounds = new Rectangle(2, base.Height - 10, Math.Max(1, base.Width - 4), 9);
			using GraphicsPath badgePath = RoundedGeometry.CreatePath(badgeBounds, 3);
			using SolidBrush badgeFill = new SolidBrush(Color.FromArgb(235, Palette.CardSolid));
			using Pen badgeBorder = new Pen(Color.FromArgb(185, Palette.Green), 1f);
			e.Graphics.FillPath(badgeFill, badgePath);
			e.Graphics.DrawPath(badgeBorder, badgePath);
			using Font badgeFont = new Font(Palette.FontFamily, 5f, FontStyle.Bold, GraphicsUnit.Point);
			TextRenderer.DrawText(e.Graphics, BadgeText, badgeFont, badgeBounds, Palette.Green, TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		}
	}

	private void DrawFocusRing(Graphics graphics, GraphicsPath path)
	{
		if (!Focused || !ShowFocusCues || Palette.BorderContrastPercent < 50)
		{
			return;
		}
		using Pen focusPen = new Pen(Palette.White, 1f) { DashPattern = new float[] { 2f, 2f } };
		using GraphicsPath focusPath = RoundedGeometry.CreatePath(Rectangle.Inflate(base.ClientRectangle, -4, -4), Math.Max(2, CornerRadius - 3));
		graphics.DrawPath(focusPen, focusPath);
	}
}
