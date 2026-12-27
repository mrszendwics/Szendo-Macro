using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class PremiumSidebarPanel : Panel
{
	private const int BaseAnimationIntervalMs = 100;

	private readonly Timer _animation = new Timer
	{
		Interval = BaseAnimationIntervalMs
	};

	private Form? _hostForm;

	private float _phase;

	public PremiumSidebarPanel()
	{
		_animation.Interval = Math.Clamp((int)Math.Round(BaseAnimationIntervalMs * 100.0 / Palette.AnimationSpeedPercent), 66, 167);
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		_animation.Tick += delegate
		{
			try
			{
				float elapsedScale = (float)_animation.Interval / 60f;
				_phase = (_phase + 0.012f * Palette.AnimationSpeedPercent / 100f * elapsedScale) % ((float)Math.PI * 2f);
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
		using (LinearGradientBrush brush = new LinearGradientBrush(clientRectangle, Palette.Sidebar, Palette.Header, 90f))
		{
			e.Graphics.FillRectangle(brush, clientRectangle);
		}
		int y = (int)((float)clientRectangle.Height * 0.2f + ((Palette.BackgroundEffect == BackgroundEffectMode.MovingGlow && Palette.AnimationsEnabled) ? MathF.Sin(_phase) * 70f : 0f));
		PremiumEffects.DrawGlow(e.Graphics, new Rectangle(-165, y, 340, 280), Color.FromArgb(17, Palette.Green));
		PremiumEffects.DrawGlow(e.Graphics, new Rectangle(95, clientRectangle.Height - 250, 230, 250), Color.FromArgb(9, Palette.Teal));
		using LinearGradientBrush brush2 = new LinearGradientBrush(new Rectangle(Math.Max(0, clientRectangle.Width - 1), 0, 1, clientRectangle.Height), Color.FromArgb(25, Palette.Green), Color.FromArgb(75, Palette.Green), 90f);
		e.Graphics.FillRectangle(brush2, clientRectangle.Width - 1, 0, 1, clientRectangle.Height);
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
