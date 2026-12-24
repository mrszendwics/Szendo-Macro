using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class RoundedPanel : Panel
{
	private int _radius = Palette.ScaleCornerRadius(14);

	public Color FillColor { get; set; } = Palette.Card;

	public Color BorderColor { get; set; } = Palette.Border;

	public int Radius
	{
		get
		{
			return _radius;
		}
		set
		{
			_radius = Palette.ScaleCornerRadius(Math.Max(1, value));
			Invalidate();
		}
	}

	public RoundedPanel()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
	}

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			// Do not let the card's own background painting bleed over its child
			// labels and buttons; this cuts flicker and work while lists scroll.
			createParams.Style |= 0x02000000;
			return createParams;
		}
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		base.OnPaintBackground(e);
		if (base.ClientRectangle.Width < 1 || base.ClientRectangle.Height < 1)
		{
			return;
		}
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
		e.Graphics.CompositingQuality = CompositingQuality.HighQuality;
		using GraphicsPath path = RoundedGeometry.CreatePath(base.ClientRectangle, Radius);
		using LinearGradientBrush brush = new LinearGradientBrush(base.ClientRectangle, Palette.Shade(FillColor, 3), Palette.Shade(FillColor, -3), 90f);
		e.Graphics.FillPath(brush, path);
		int borderAlpha = Math.Clamp((int)Math.Round(185 * Palette.BorderContrastPercent / 100.0), 0, 255);
		if (borderAlpha > 0)
		{
			using Pen pen = new Pen(Color.FromArgb(borderAlpha, BorderColor), 1f);
			e.Graphics.DrawPath(pen, path);
		}
		using Pen pen2 = new Pen(Color.FromArgb(Math.Clamp(18 * Palette.BorderContrastPercent / 100, 0, 255), Palette.White), 1f);
		e.Graphics.DrawLine(pen2, Radius, 1, Math.Max(Radius, base.Width - Radius), 1);
	}
}
