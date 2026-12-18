using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class SettingsCheckBox : Control
{
	private bool _hover;

	private bool _checked;
	private bool _mouseTogglePending;

	public bool Circular { get; set; }

	public bool Checked
	{
		get
		{
			return _checked;
		}
		set
		{
			if (_checked != value)
			{
				_checked = value;
				Invalidate();
				this.CheckedChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public event EventHandler? CheckedChanged;

	public SettingsCheckBox()
	{
		AutoSize = true;
		Cursor = Cursors.Hand;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		base.TabStop = true;
	}

	public override Size GetPreferredSize(Size proposedSize)
	{
		Size size = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
		return new Size(26 + size.Width, Math.Max(22, size.Height));
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		_hover = true;
		Invalidate();
		base.OnMouseEnter(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		_hover = false;
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnClick(EventArgs e)
	{
		if (_mouseTogglePending)
		{
			_mouseTogglePending = false;
		}
		else if (base.Enabled)
		{
			Checked = !Checked;
		}
		base.OnClick(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left && base.Enabled)
		{
			Checked = !Checked;
			_mouseTogglePending = true;
		}
		base.OnMouseDown(e);
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Space && !e.Handled)
		{
			Checked = !Checked;
			e.Handled = true;
			e.SuppressKeyPress = true;
		}
		base.OnKeyDown(e);
	}

	protected override void OnGotFocus(EventArgs e)
	{
		Invalidate();
		base.OnGotFocus(e);
	}

	protected override void OnLostFocus(EventArgs e)
	{
		Invalidate();
		base.OnLostFocus(e);
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		using SolidBrush brush = new SolidBrush(BackColor);
		e.Graphics.FillRectangle(brush, base.ClientRectangle);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
		int num = Math.Min(base.Height - 4, 16);
		Rectangle rect = new Rectangle(1, (base.Height - num) / 2, num, num);
		Color color = (Circular ? (BackColor == Color.Transparent ? Palette.Card : BackColor) : (Checked ? Color.White : Palette.CardSolid));
		Color color2 = ((!base.Enabled) ? Palette.Border : (_hover ? Palette.GreenHover : Palette.Green));
		using (SolidBrush brush = new SolidBrush(color))
		{
			if (Circular) graphics.FillEllipse(brush, rect);
			else graphics.FillRectangle(brush, rect);
		}
		using (Pen pen = new Pen(color2, 1.5f))
		{
			if (Circular) graphics.DrawEllipse(pen, rect);
			else graphics.DrawRectangle(pen, rect);
		}
		if (Circular)
		{
			if (Checked)
			{
				Rectangle dot = Rectangle.Inflate(rect, -3, -3);
				using SolidBrush dotBrush = new SolidBrush(Palette.Green);
				graphics.FillEllipse(dotBrush, dot);
			}
		}
		else if (Checked)
		{
			float width = Math.Max(2f, (float)num / 7f);
			using Pen pen2 = new Pen(Color.Black, width)
			{
				StartCap = LineCap.Round,
				EndCap = LineCap.Round,
				LineJoin = LineJoin.Round
			};
			graphics.DrawLines(pen2, new PointF[3]
			{
				new PointF((float)rect.Left + (float)num * 0.2f, (float)rect.Top + (float)num * 0.52f),
				new PointF((float)rect.Left + (float)num * 0.43f, (float)rect.Top + (float)num * 0.75f),
				new PointF((float)rect.Left + (float)num * 0.82f, (float)rect.Top + (float)num * 0.27f)
			});
		}
		int num2 = rect.Right + 9;
		Rectangle rectangle = new Rectangle(num2, 0, Math.Max(0, base.Width - num2), base.Height);
		TextRenderer.DrawText(graphics, Text, Font, rectangle, base.Enabled ? ForeColor : Palette.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		if (Focused && ShowFocusCues && rectangle.Width > 4)
		{
			ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(rectangle, -2, -3), ForeColor, BackColor);
		}
	}
}
