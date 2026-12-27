using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class PremiumHeaderPanel : Panel
{
	private const int BaseAnimationIntervalMs = 100;

	private readonly Timer _animation = new Timer
	{
		Interval = BaseAnimationIntervalMs
	};

	private Form? _hostForm;

	private float _phase;

	public PremiumHeaderPanel()
	{
		_animation.Interval = Math.Clamp((int)Math.Round(BaseAnimationIntervalMs * 100.0 / Palette.AnimationSpeedPercent), 66, 167);
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		_animation.Tick += delegate
		{
			try
			{
				float elapsedScale = (float)_animation.Interval / 60f;
				_phase = (_phase + 0.018f * Palette.AnimationSpeedPercent / 100f * elapsedScale) % ((float)Math.PI * 2f);
				Invalidate();
			}
			catch (Exception)
			{
				_animation.Stop();
			}
		};
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		WatchHostForm();
	}

	protected override void OnVisibleChanged(EventArgs e)
	{
		base.OnVisibleChanged(e);
		UpdateAnimation();
	}

	protected override void OnParentChanged(EventArgs e)
	{
		base.OnParentChanged(e);
		WatchHostForm();
	}

	private void WatchHostForm()
	{
		Form? host = FindForm();
		if (!ReferenceEquals(host, _hostForm))
		{
			if (_hostForm != null)
			{
				_hostForm.Activated -= HostFormStateChanged;
				_hostForm.Deactivate -= HostFormStateChanged;
				_hostForm.Resize -= HostFormStateChanged;
				_hostForm.VisibleChanged -= HostFormStateChanged;
			}
			_hostForm = host;
			if (_hostForm != null)
			{
				_hostForm.Activated += HostFormStateChanged;
				_hostForm.Deactivate += HostFormStateChanged;
				_hostForm.Resize += HostFormStateChanged;
				_hostForm.VisibleChanged += HostFormStateChanged;
			}
		}
		UpdateAnimation();
	}

	private void HostFormStateChanged(object? sender, EventArgs e)
	{
		UpdateAnimation();
	}

	internal void StopAmbientAnimation()
	{
		_animation.Stop();
	}

	private void UpdateAnimation()
	{
		bool shouldAnimate = base.Visible && base.IsHandleCreated && _hostForm != null && _hostForm.Visible && _hostForm.WindowState != FormWindowState.Minimized && _hostForm.ContainsFocus && Palette.AnimationsEnabled && Palette.BackgroundEffect == BackgroundEffectMode.MovingGlow;
		if (shouldAnimate)
		{
			_animation.Start();
		}
		else
		{
			_animation.Stop();
		}
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		Rectangle clientRectangle = base.ClientRectangle;
		if (clientRectangle.Width < 1 || clientRectangle.Height < 1)
		{
			return;
		}
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (LinearGradientBrush brush = new LinearGradientBrush(clientRectangle, Palette.Header, Palette.Background, 0f))
		{
			e.Graphics.FillRectangle(brush, clientRectangle);
		}
		if (Palette.AmbientLightingEnabled)
		{
			int x = (int)((float)clientRectangle.Width * 0.65f + ((Palette.BackgroundEffect == BackgroundEffectMode.MovingGlow && Palette.AnimationsEnabled) ? MathF.Sin(_phase) * 55f : 0f));
			PremiumEffects.DrawGlow(e.Graphics, new Rectangle(x, -112, 390, 205), Color.FromArgb(28, Palette.Green));
			PremiumEffects.DrawGlow(e.Graphics, new Rectangle(clientRectangle.Width - 340, -132, 330, 210), Color.FromArgb(17, Palette.Teal));
		}
		using Pen pen = new Pen(Color.FromArgb(68, Palette.Green), 1f);
		e.Graphics.DrawLine(pen, 0, clientRectangle.Height - 1, clientRectangle.Width, clientRectangle.Height - 1);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			if (_hostForm != null)
			{
				_hostForm.Activated -= HostFormStateChanged;
				_hostForm.Deactivate -= HostFormStateChanged;
				_hostForm.Resize -= HostFormStateChanged;
				_hostForm.VisibleChanged -= HostFormStateChanged;
				_hostForm = null;
			}
			_animation.Stop();
			_animation.Dispose();
		}
		base.Dispose(disposing);
	}
}
