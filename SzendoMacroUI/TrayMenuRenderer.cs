using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class TrayMenuRenderer : ToolStripProfessionalRenderer
{
	private readonly Image? _brandLogo;

	public TrayMenuRenderer(Image? brandLogo)
		: base(new ProfileMenuColorTable())
	{
		_brandLogo = brandLogo;
	}

	protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
	{
		GraphicsState gstate = e.Graphics.Save();
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (GraphicsPath path = RoundedGeometry.CreatePath(Rectangle.Inflate(e.AffectedBounds, -1, -1), 12))
		{
			using SolidBrush brush = new SolidBrush(Palette.CardSolid);
			using Pen pen = new Pen(Palette.Border);
			e.Graphics.FillPath(brush, path);
			e.Graphics.DrawPath(pen, path);
		}
		e.Graphics.Restore(gstate);
	}

	protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
	{
	}

	protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
	{
		if (!(e.Item.Tag as string == "brand"))
		{
			base.OnRenderMenuItemBackground(e);
		}
	}

	protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
	{
		if (e.Item.Tag as string == "brand")
		{
			GraphicsState gstate = e.Graphics.Save();
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			DrawBrand(e.Graphics, e.Item.Bounds, _brandLogo);
			e.Graphics.Restore(gstate);
			return;
		}
		bool flag;
		switch (e.Item.Tag as string)
		{
		case "status":
		case "section":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			using (Font font = new Font(e.TextFont ?? e.Item.Font, (e.Item.Tag as string == "section") ? FontStyle.Bold : FontStyle.Regular))
			{
				TextRenderer.DrawText(e.Graphics, e.Text, font, e.TextRectangle, (e.Item.Tag as string == "section") ? Palette.Muted : Palette.White, e.TextFormat | TextFormatFlags.EndEllipsis);
				return;
			}
		}
		base.OnRenderItemText(e);
	}

	protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
	{
		ToolStripItem item = e.Item;
		if (item == null)
		{
			return;
		}
		ToolStrip toolStrip = e.ToolStrip;
		if (toolStrip == null)
		{
			return;
		}
		int num = item.ContentRectangle.Top + item.ContentRectangle.Height / 2;
		using Pen pen = new Pen(Palette.Border);
		e.Graphics.DrawLine(pen, 18, num, toolStrip.Width - 18, num);
	}

	private static void DrawBrand(Graphics graphics, Rectangle bounds, Image? logo)
	{
		Rectangle rect = new Rectangle(bounds.Left + 14, bounds.Top + 7, 115, bounds.Height - 14);
		if (logo != null)
		{
			graphics.DrawImage(logo, rect);
			return;
		}
		using Font font = new Font(Palette.FontFamily, 10f, FontStyle.Bold);
		Rectangle bounds2 = new Rectangle(bounds.Left + 16, bounds.Top + (bounds.Height - 34) / 2, 34, 34);
		using GraphicsPath path = RoundedGeometry.CreatePath(bounds2, 10);
		using SolidBrush brush = new SolidBrush(Color.FromArgb(24, 50, 31));
		using Pen pen = new Pen(Color.FromArgb(100, Palette.Green));
		graphics.FillPath(brush, path);
		graphics.DrawPath(pen, path);
		TextRenderer.DrawText(graphics, "ST", font, bounds2, Palette.Green, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}
}
