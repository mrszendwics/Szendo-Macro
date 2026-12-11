using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class TelemetryRing : Control
{
	private double? _value;
	private string _caption = "USAGE";

	public TelemetryRing()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
		BackColor = Color.Transparent;
		ForeColor = Palette.White;
		Size = new Size(280, 116);
	}

	public void SetValue(double? value, string caption)
	{
		_value = value.HasValue ? Math.Clamp(value.Value, 0, 100) : null;
		_caption = caption;
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle arcBounds = new Rectangle(12, 8, 84, 84);
		using Pen track = new Pen(Palette.Border, 8f);
		e.Graphics.DrawArc(track, arcBounds, 0, 360);
		Color accent = _value.HasValue
			? (_value.Value >= 80 ? Color.FromArgb(229, 75, 75) : _value.Value >= 50 ? Color.FromArgb(242, 188, 58) : Palette.Green)
			: Palette.Muted;
		if (_value.HasValue)
		{
			using Pen progress = new Pen(accent, 8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
			e.Graphics.DrawArc(progress, arcBounds, -90, (float)(_value.Value / 100d * 360d));
		}
		string valueText = _value.HasValue ? _value.Value.ToString("0") + "%" : "N/A";
		using Font valueFont = new Font(Palette.FontFamily, 11f, FontStyle.Bold);
		using Font captionFont = new Font(Palette.FontFamily, 7f, FontStyle.Bold);
		TextRenderer.DrawText(e.Graphics, valueText, valueFont, new Rectangle(12, 37, 84, 26), Palette.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		TextRenderer.DrawText(e.Graphics, _caption, captionFont, new Rectangle(108, 24, Width - 116, 22), Palette.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
		string detail = _value.HasValue ? (_value.Value >= 80 ? "HIGH" : _value.Value >= 50 ? "MEDIUM" : "GOOD") : "UNAVAILABLE";
		TextRenderer.DrawText(e.Graphics, detail, captionFont, new Rectangle(108, 50, Width - 116, 20), accent, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}
}
