using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class PremiumPagePanel : Panel
{
	public PremiumPagePanel()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		Rectangle clientRectangle = base.ClientRectangle;
		if (clientRectangle.Width >= 1 && clientRectangle.Height >= 1)
		{
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using (LinearGradientBrush brush = new LinearGradientBrush(clientRectangle, Palette.Background, Palette.Header, 45f))
			{
				e.Graphics.FillRectangle(brush, clientRectangle);
			}
			if (Palette.AmbientLightingEnabled)
			{
				PremiumEffects.DrawGlow(e.Graphics, new Rectangle(clientRectangle.Width - 410, -120, 470, 340), Color.FromArgb(21, Palette.Teal));
				PremiumEffects.DrawGlow(e.Graphics, new Rectangle(-170, clientRectangle.Height - 230, 370, 270), Color.FromArgb(12, Palette.Green));
			}
		}
	}
}
