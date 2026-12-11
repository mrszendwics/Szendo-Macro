using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class RankGradientLabel : Label
{
	private Color _startColor = Color.FromArgb(210, 217, 220);
	private Color _endColor = Color.FromArgb(125, 136, 142);

	public RankGradientLabel()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, value: true);
		BackColor = Color.Transparent;
	}

	public void SetTier(LicenseTier tier)
	{
		Text = tier switch
		{
			LicenseTier.Owner => "OWNER",
			LicenseTier.Booster => "BOOSTER",
			LicenseTier.Vip => "VIP",
			LicenseTier.Dev => "DEV",
			_ => "FREE"
		};
		(_startColor, _endColor) = tier switch
		{
			LicenseTier.Owner => (Color.FromArgb(139, 255, 142), Color.FromArgb(34, 196, 100)),
			LicenseTier.Booster => (Color.FromArgb(222, 179, 255), Color.FromArgb(135, 82, 225)),
			LicenseTier.Vip => (Color.FromArgb(255, 235, 151), Color.FromArgb(219, 155, 43)),
			LicenseTier.Dev => (Color.FromArgb(145, 255, 228), Color.FromArgb(39, 190, 171)),
			_ => (Color.FromArgb(218, 224, 228), Color.FromArgb(121, 132, 138))
		};
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaintBackground(e);
		if (string.IsNullOrEmpty(Text) || ClientSize.Width < 1 || ClientSize.Height < 1)
		{
			return;
		}
		e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
		using LinearGradientBrush brush = new LinearGradientBrush(ClientRectangle, _startColor, _endColor, 0f);
		using StringFormat format = new StringFormat
		{
			Alignment = StringAlignment.Near,
			LineAlignment = StringAlignment.Center,
			Trimming = StringTrimming.EllipsisCharacter
		};
		e.Graphics.DrawString(Text, Font, brush, new RectangleF(ClientRectangle.X, ClientRectangle.Y, ClientRectangle.Width, ClientRectangle.Height), format);
	}
}
