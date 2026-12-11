using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal static class RoundedGeometry
{
	public static void FillRoundedRectangle(Graphics graphics, Brush brush, Rectangle bounds, int radius)
	{
		using GraphicsPath path = CreatePath(bounds, radius);
		graphics.FillPath(brush, path);
	}

	public static GraphicsPath CreatePath(Rectangle bounds, int radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		RectangleF rect = new RectangleF((float)bounds.X + 0.5f, (float)bounds.Y + 0.5f, Math.Max(1f, (float)bounds.Width - 1f), Math.Max(1f, (float)bounds.Height - 1f));
		float num = Math.Max(1f, Math.Min((float)radius * 2f, Math.Min(rect.Width, rect.Height)));
		if (num <= 1f)
		{
			graphicsPath.AddRectangle(rect);
			return graphicsPath;
		}
		graphicsPath.AddArc(rect.X, rect.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(rect.Right - num, rect.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(rect.Right - num, rect.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(rect.X, rect.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static void UpdateRegion(Control control, int radius)
	{
		if (control.Width < 3 || control.Height < 3)
		{
			return;
		}
		using GraphicsPath path = CreatePath(new Rectangle(0, 0, control.Width, control.Height), radius);
		Region region = new Region(path);
		Region? region2 = control.Region;
		control.Region = region;
		region2?.Dispose();
	}
}
