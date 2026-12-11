using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SzendoMacroUI;

internal static class PremiumEffects
{
	public static void DrawGlow(Graphics graphics, Rectangle bounds, Color centerColor)
	{
		if (!Palette.AmbientLightingEnabled || bounds.Width < 2 || bounds.Height < 2)
		{
			return;
		}
		int alpha = Math.Clamp((int)Math.Round(centerColor.A * Palette.BackgroundEffectIntensityPercent / 100.0), 0, 255);
		centerColor = Color.FromArgb(alpha, centerColor.R, centerColor.G, centerColor.B);
		using GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddEllipse(bounds);
		PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
		pathGradientBrush.CenterColor = centerColor;
		pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb(0, centerColor) };
		using PathGradientBrush brush = pathGradientBrush;
		graphics.FillEllipse(brush, bounds);
	}
}
