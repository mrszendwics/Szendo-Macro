using System;
using System.Drawing;

namespace SzendoMacroUI;

internal enum ButtonSurfaceMode
{
	Solid = 0,
	Neon = 2
}

internal static class Palette
{
	private static readonly string[] SupportedFontFamilies = new string[] { "Segoe UI", "Arial", "Tahoma", "Verdana", "Trebuchet MS", "Consolas" };
	private static readonly Color DefaultBackground = Color.FromArgb(5, 8, 6);
	private static readonly Color DefaultCard = Color.FromArgb(16, 25, 18);
	private static readonly Color DefaultAccent = Color.FromArgb(54, 230, 112);
	private static readonly Color DefaultText = Color.FromArgb(242, 247, 244);
	private static readonly Color DefaultMuted = Color.FromArgb(145, 164, 158);

	public static Color Background { get; private set; } = DefaultBackground;
	public static Color Sidebar { get; private set; } = Color.FromArgb(8, 13, 9);
	public static Color CardSolid { get; private set; } = Color.FromArgb(12, 19, 13);
	public static Color Card { get; private set; } = DefaultCard;
	public static Color CardAlt { get; private set; } = Color.FromArgb(21, 32, 23);
	public static Color Border { get; private set; } = Color.FromArgb(39, 57, 42);
	public static Color Green { get; private set; } = DefaultAccent;
	public static Color GreenHover { get; private set; } = Color.FromArgb(41, 217, 99);
	public static Color Teal { get; private set; } = Color.FromArgb(112, 218, 132);
	public static Color White { get; private set; } = DefaultText;
	public static Color Muted { get; private set; } = DefaultMuted;
	public static Color Header { get; private set; } = Color.FromArgb(7, 11, 8);
	public static string FontFamily { get; private set; } = "Segoe UI";
	public static BackgroundEffectMode BackgroundEffect { get; private set; } = BackgroundEffectMode.MovingGlow;
	public static bool AmbientLightingEnabled => BackgroundEffect != BackgroundEffectMode.None;
	public static int BackgroundEffectIntensityPercent { get; private set; } = 100;
	public static bool AnimationsEnabled { get; private set; } = true;
	public static bool ButtonHoverGlowEnabled { get; private set; } = true;
	public static ButtonSurfaceMode ButtonSurface { get; private set; } = ButtonSurfaceMode.Solid;
	public static int BorderContrastPercent { get; private set; } = 100;
	public static int AnimationSpeedPercent { get; private set; } = 100;
	public static int CornerScalePercent { get; private set; } = 100;

	public static string AccentHex => ToHex(Green);
	public static string BackgroundHex => ToHex(Background);
	public static string CardHex => ToHex(Card);
	public static string TextHex => ToHex(White);
	public static string MutedHex => ToHex(Muted);

	public static void ResetTheme()
	{
		ApplyTheme(DefaultAccent, DefaultBackground, DefaultCard, DefaultText, DefaultMuted);
	}

	public static void ApplyThemeFromHex(string? accent, string? background, string? card, string? text, string? muted)
	{
		ApplyTheme(ParseHex(accent, DefaultAccent), ParseHex(background, DefaultBackground), ParseHex(card, DefaultCard), ParseHex(text, DefaultText), ParseHex(muted, DefaultMuted));
	}

	public static void ApplyTheme(Color accent, Color background, Color card, Color text, Color muted)
	{
		Green = Opaque(accent);
		Background = Opaque(background);
		Card = Opaque(card);
		White = Opaque(text);
		Muted = Opaque(muted);
		Sidebar = Blend(Background, Card, 0.28f);
		CardSolid = Blend(Background, Card, 0.58f);
		CardAlt = Blend(Card, White, 0.035f);
		Border = Blend(Card, Muted, 0.30f);
		GreenHover = Shade(Green, -13);
		Teal = Blend(Green, White, 0.34f);
		Header = Shade(Background, 2);
	}

	public static void SetFontFamily(string? fontFamily)
	{
		if (fontFamily == null)
		{
			FontFamily = "Segoe UI";
			return;
		}
		foreach (string supportedFontFamily in SupportedFontFamilies)
		{
			if (string.Equals(supportedFontFamily, fontFamily.Trim(), StringComparison.OrdinalIgnoreCase))
			{
				FontFamily = supportedFontFamily;
				return;
			}
		}
		FontFamily = "Segoe UI";
	}


	public static string[] GetSupportedFontFamilies()
	{
		return (string[])SupportedFontFamilies.Clone();
	}

	public static void ApplyAppearanceOptions(BackgroundEffectMode backgroundEffect, int backgroundEffectIntensityPercent, bool animationsEnabled, bool buttonHoverGlowEnabled, int animationSpeedPercent, int cornerScalePercent, ButtonSurfaceMode buttonSurface = ButtonSurfaceMode.Solid, int borderContrastPercent = 100)
	{
		BackgroundEffect = Enum.IsDefined(backgroundEffect) ? backgroundEffect : BackgroundEffectMode.MovingGlow;
		BackgroundEffectIntensityPercent = backgroundEffectIntensityPercent is 25 or 50 or 75 or 100 or 125 or 150 ? backgroundEffectIntensityPercent : 100;
		AnimationsEnabled = animationsEnabled;
		ButtonHoverGlowEnabled = buttonHoverGlowEnabled;
		ButtonSurface = Enum.IsDefined(buttonSurface) ? buttonSurface : ButtonSurfaceMode.Solid;
		BorderContrastPercent = borderContrastPercent is 50 or 75 or 100 or 125 or 150 ? borderContrastPercent : 100;
		AnimationSpeedPercent = animationSpeedPercent is 60 or 80 or 100 or 125 or 150 ? animationSpeedPercent : 100;
		CornerScalePercent = cornerScalePercent is 60 or 80 or 100 or 125 or 150 ? cornerScalePercent : 100;
	}

	public static int ScaleCornerRadius(int radius)
	{
		return Math.Max(2, (int)Math.Round(radius * CornerScalePercent / 100.0));
	}

	public static Color Shade(Color color, int amount)
	{
		return Color.FromArgb(color.A, Math.Clamp(color.R + amount, 0, 255), Math.Clamp(color.G + amount, 0, 255), Math.Clamp(color.B + amount, 0, 255));
	}

	private static Color ParseHex(string? value, Color fallback)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return fallback;
		}

		try
		{
			return Opaque(ColorTranslator.FromHtml(value));
		}
		catch (Exception exception) when (exception is ArgumentException || exception is FormatException)
		{
			return fallback;
		}
	}

	private static string ToHex(Color color)
	{
		return "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
	}

	private static Color Opaque(Color color)
	{
		return Color.FromArgb(color.R, color.G, color.B);
	}

	private static Color Blend(Color from, Color to, float amount)
	{
		return Color.FromArgb(
			(int)(from.R + (to.R - from.R) * amount),
			(int)(from.G + (to.G - from.G) * amount),
			(int)(from.B + (to.B - from.B) * amount));
	}
}
