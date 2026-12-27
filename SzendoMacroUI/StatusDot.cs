using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class StatusDot : Control
{
	internal sealed class MacroActiveToast : Control
	{
		private readonly Timer _lifetime = new Timer
		{
			Interval = 33
		};

		private readonly Font _titleFont = new Font(Palette.FontFamily, 9f, FontStyle.Bold);

		private readonly Font _detailFont = new Font(Palette.FontFamily, 7.5f, FontStyle.Regular);

		private string _activeMacros = "";

		private int _elapsed;

		private int _targetLeft;

		private int _targetTop;

		public MacroActiveToast()
		{
			base.Size = new Size(356, 82);
			SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
			BackColor = Color.Transparent;
			base.Visible = false;
			base.Enabled = false;
			_lifetime.Tick += AdvanceLifetime;
		}

		protected override void OnSizeChanged(EventArgs e)
		{
			base.OnSizeChanged(e);
			RoundedGeometry.UpdateRegion(this, 18);
		}

		public void ShowActive(string activeMacros)
		{
			_activeMacros = activeMacros;
			_elapsed = 0;
			Rectangle rectangle = base.Parent?.ClientRectangle ?? Rectangle.Empty;
			_targetLeft = rectangle.Right - base.Width - 28;
			_targetTop = rectangle.Bottom - base.Height - 28;
			if (!base.Visible)
			{
				base.Location = new Point(_targetLeft + 28, _targetTop);
				base.Visible = true;
				BringToFront();
			}
			_lifetime.Stop();
			_lifetime.Start();
			Invalidate();
		}

		public void HideActive()
		{
			_lifetime.Stop();
			_elapsed = 0;
			base.Visible = false;
		}

		private void AdvanceLifetime(object? sender, EventArgs e)
		{
			try
			{
				_elapsed += _lifetime.Interval;
				if (_elapsed < 220)
				{
					float num = (float)_elapsed / 220f;
					float num2 = 1f - MathF.Pow(1f - num, 3f);
					base.Left = _targetLeft + (int)MathF.Round(28f * (1f - num2));
					Invalidate();
					return;
				}
				if (_elapsed < 2720)
				{
					base.Left = _targetLeft;
					Invalidate();
					return;
				}
				float num3 = Math.Min(1f, (float)(_elapsed - 220 - 2500) / 260f);
				base.Left = _targetLeft + (int)MathF.Round(14f * num3);
				Invalidate();
				if (!(num3 < 1f))
				{
					_lifetime.Stop();
					base.Visible = false;
				}
			}
			catch (Exception)
			{
				_lifetime.Stop();
				base.Visible = false;
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			if (base.Width < 4 || base.Height < 4)
			{
				return;
			}
			base.OnPaint(e);
			_ = base.ClientRectangle;
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
			Rectangle rectangle = new Rectangle(1, 1, base.Width - 3, base.Height - 3);
			using GraphicsPath graphicsPath = RoundedGeometry.CreatePath(rectangle, 18);
			GraphicsState gstate = e.Graphics.Save();
			e.Graphics.SetClip(graphicsPath);
			using (LinearGradientBrush brush = new LinearGradientBrush(rectangle, Palette.CardAlt, Palette.CardSolid, 45f))
			{
				e.Graphics.FillPath(brush, graphicsPath);
			}
			PremiumEffects.DrawGlow(e.Graphics, new Rectangle(-42, 16, 160, 112), Color.FromArgb(42, Palette.Green));
			e.Graphics.Restore(gstate);
			using (Pen pen = new Pen(Color.FromArgb(205, Palette.Green), 1f))
			{
				e.Graphics.DrawPath(pen, graphicsPath);
			}
			using (Pen pen2 = new Pen(Color.FromArgb(48, Palette.White), 1f))
			{
				e.Graphics.DrawLine(pen2, 20, 2, base.Width - 20, 2);
			}
			float num = 0.84f + 0.16f * MathF.Sin((float)_elapsed * 0.012f);
			int num2 = 9;
			Rectangle rect = new Rectangle(20, 22, num2, num2);
			PremiumEffects.DrawGlow(e.Graphics, Rectangle.Inflate(rect, 7, 7), Color.FromArgb((int)(42f * num), Palette.Green));
			using (SolidBrush brush2 = new SolidBrush(Palette.Green))
			{
				e.Graphics.FillEllipse(brush2, rect);
			}
			TextRenderer.DrawText(e.Graphics, "MACRO ACTIVE", _titleFont, new Rectangle(40, 13, base.Width - 58, 21), Palette.Green, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			TextRenderer.DrawText(e.Graphics, _activeMacros, _detailFont, new Rectangle(40, 38, base.Width - 58, 23), Palette.White, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				_lifetime.Stop();
				_lifetime.Dispose();
				_titleFont.Dispose();
				_detailFont.Dispose();
			}
			base.Dispose(disposing);
		}
	}

	private Color _dotColor = Palette.Green;

	private readonly Timer _pulseTimer = new Timer
	{
		Interval = 66
	};

	private bool _pulse;

	private float _pulsePhase;

	public Color DotColor
	{
		get
		{
			return _dotColor;
		}
		set
		{
			_dotColor = value;
			UpdatePulseAnimation();
			Invalidate();
		}
	}

	public bool Pulse
	{
		get
		{
			return _pulse;
		}
		set
		{
			if (_pulse != value)
			{
				_pulse = value;
				UpdatePulseAnimation();
				Invalidate();
			}
		}
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		UpdatePulseAnimation();
	}

	protected override void OnVisibleChanged(EventArgs e)
	{
		base.OnVisibleChanged(e);
		UpdatePulseAnimation();
	}

	private void UpdatePulseAnimation()
	{
		if (_pulse && DotColor == Palette.Green && base.Visible && base.IsHandleCreated)
		{
			_pulseTimer.Start();
		}
		else
		{
			_pulseTimer.Stop();
		}
	}

	public StatusDot()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
		_pulseTimer.Tick += delegate
		{
			try
			{
				_pulsePhase = (_pulsePhase + 0.16f) % ((float)Math.PI * 2f);
				Invalidate();
			}
			catch (Exception)
			{
				_pulseTimer.Stop();
			}
		};
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_pulseTimer.Stop();
			_pulseTimer.Dispose();
		}
		base.Dispose(disposing);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
		int num = Math.Max(2, Math.Min(base.Width, base.Height) - 2);
		Rectangle rect = new Rectangle((base.Width - num) / 2, (base.Height - num) / 2, num, num);
		if (_pulse && DotColor == Palette.Green)
		{
			int alpha = (int)(18f + 22f * (0.5f + 0.5f * MathF.Sin(_pulsePhase)));
			PremiumEffects.DrawGlow(e.Graphics, Rectangle.Inflate(rect, 5, 5), Color.FromArgb(alpha, DotColor));
		}
		using SolidBrush brush = new SolidBrush(DotColor);
		e.Graphics.FillEllipse(brush, rect);
	}
}
