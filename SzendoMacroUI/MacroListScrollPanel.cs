using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class MacroListScrollPanel : Panel, IMessageFilter
{
	private const int ScrollbarWidth = 12;

	private const int ScrollStep = 56;

	private const int WmMouseWheel = 0x020A;

	private readonly Dictionary<Control, int> _itemTopPositions = new Dictionary<Control, int>();

	private int _contentHeight;

	private int _scrollOffset;

	private bool _draggingThumb;

	private int _dragStartY;

	private int _dragStartOffset;

	private bool HasOverflow => _contentHeight > base.ClientSize.Height;

	private int MaxScrollOffset => Math.Max(0, _contentHeight - base.ClientSize.Height);

	public MacroListScrollPanel()
	{
		DoubleBuffered = true;
		base.TabStop = true;
		BackColor = Palette.Sidebar;
		base.AccessibleName = "Scrollable macro list";
	}

	public void SetContentHeight(int height)
	{
		_contentHeight = Math.Max(0, height);
		UpdateScrollPosition();
	}

	public void BeginLayout()
	{
		if (_scrollOffset != 0)
		{
			foreach (Control control in base.Controls)
			{
				control.Top += _scrollOffset;
			}
		}
		_scrollOffset = 0;
		_itemTopPositions.Clear();
	}

	public void CaptureLayout(int height)
	{
		_itemTopPositions.Clear();
		foreach (Control control in base.Controls)
		{
			_itemTopPositions[control] = control.Top;
		}
		_contentHeight = Math.Max(0, height);
		Invalidate();
	}

	protected override void OnControlAdded(ControlEventArgs e)
	{
		base.OnControlAdded(e);
		Control control = e.Control;
		if (control != null)
		{
			_itemTopPositions[control] = control.Top;
			control.MouseWheel += HandleMouseWheel;
			control.PreviewKeyDown += HandlePreviewKeyDown;
			control.KeyDown += HandleKeyDown;
		}
	}

	protected override void OnControlRemoved(ControlEventArgs e)
	{
		Control control = e.Control;
		if (control != null)
		{
			control.MouseWheel -= HandleMouseWheel;
			control.PreviewKeyDown -= HandlePreviewKeyDown;
			control.KeyDown -= HandleKeyDown;
			_itemTopPositions.Remove(control);
		}
		base.OnControlRemoved(e);
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		UpdateScrollPosition();
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		// WinForms sends mouse-wheel messages to the focused control, so after
		// clicking a nav/filter button the list did not scroll until the user
		// first clicked inside it. The message filter routes the wheel to the
		// list under the cursor, no matter which control currently has focus.
		Application.AddMessageFilter(this);
	}

	protected override void OnHandleDestroyed(EventArgs e)
	{
		Application.RemoveMessageFilter(this);
		base.OnHandleDestroyed(e);
	}

	public bool PreFilterMessage(ref Message m)
	{
		if (m.Msg != WmMouseWheel || !Visible || !HasOverflow || !IsHandleCreated)
		{
			return false;
		}
		if (!RectangleToScreen(ClientRectangle).Contains(Cursor.Position))
		{
			return false;
		}
		int delta = (short)((long)m.WParam >> 16);
		if (delta == 0)
		{
			return false;
		}
		ScrollBy(-(delta / 120) * ScrollStep);
		return true;
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		ScrollBy(-(e.Delta / 120) * ScrollStep);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button != MouseButtons.Left || !HasOverflow)
		{
			return;
		}
		var (rectangle, rectangle2) = GetScrollGeometry();
		if (rectangle.Contains(e.Location))
		{
			if (rectangle2.Contains(e.Location))
			{
				_draggingThumb = true;
				_dragStartY = e.Y;
				_dragStartOffset = _scrollOffset;
				base.Capture = true;
			}
			else
			{
				ScrollBy((e.Y < rectangle2.Top) ? (-base.ClientSize.Height) : base.ClientSize.Height);
			}
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (_draggingThumb)
		{
			(Rectangle Track, Rectangle Thumb) scrollGeometry = GetScrollGeometry();
			Rectangle item = scrollGeometry.Track;
			Rectangle item2 = scrollGeometry.Thumb;
			int num = item.Height - item2.Height;
			if (num > 0)
			{
				int num2 = (int)Math.Round((double)(e.Y - _dragStartY) * (double)MaxScrollOffset / (double)num);
				SetScrollOffset(_dragStartOffset + num2);
			}
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if (e.Button == MouseButtons.Left)
		{
			_draggingThumb = false;
			base.Capture = false;
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		if (!HasOverflow)
		{
			return;
		}
		var (bounds, bounds2) = GetScrollGeometry();
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (GraphicsPath path = RoundedGeometry.CreatePath(bounds, bounds.Width / 2))
		{
			using SolidBrush brush = new SolidBrush(Palette.CardSolid);
			e.Graphics.FillPath(brush, path);
		}
		Color color = (_draggingThumb ? Palette.Green : Palette.Border);
		using GraphicsPath path2 = RoundedGeometry.CreatePath(bounds2, bounds2.Width / 2);
		using SolidBrush brush2 = new SolidBrush(color);
		e.Graphics.FillPath(brush2, path2);
		if (!_draggingThumb)
		{
			using (Pen pen = new Pen(Color.FromArgb(110, Palette.Green), 1f))
			{
				e.Graphics.DrawPath(pen, path2);
				return;
			}
		}
	}

	protected override bool IsInputKey(Keys keyData)
	{
		if (((uint)(keyData - 33) > 1u && keyData != Keys.Up && keyData != Keys.Down) || 1 == 0)
		{
			return base.IsInputKey(keyData);
		}
		return true;
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (HandleScrollKey(e.KeyCode))
		{
			e.Handled = true;
		}
	}

	private bool HandleScrollKey(Keys key)
	{
		int num = key switch
		{
			Keys.Up => -56, 
			Keys.Down => 56, 
			Keys.Prior => -base.ClientSize.Height, 
			Keys.Next => base.ClientSize.Height, 
			_ => 0, 
		};
		if (num == 0)
		{
			return false;
		}
		ScrollBy(num);
		return true;
	}

	private void HandlePreviewKeyDown(object? sender, PreviewKeyDownEventArgs e)
	{
		Keys keyCode = e.KeyCode;
		if (((uint)(keyCode - 33) <= 1u || keyCode == Keys.Up || keyCode == Keys.Down) ? true : false)
		{
			e.IsInputKey = true;
		}
	}

	private void HandleKeyDown(object? sender, KeyEventArgs e)
	{
		if (HandleScrollKey(e.KeyCode))
		{
			e.Handled = true;
		}
	}

	private void HandleMouseWheel(object? sender, MouseEventArgs e)
	{
		ScrollBy(-(e.Delta / 120) * ScrollStep);
	}

	private void ScrollBy(int amount)
	{
		SetScrollOffset(_scrollOffset + amount);
	}

	private void SetScrollOffset(int offset)
	{
		int num = Math.Clamp(offset, 0, MaxScrollOffset);
		if (_scrollOffset == num)
		{
			return;
		}
		int previousOffset = _scrollOffset;
		_scrollOffset = num;
		if (base.IsHandleCreated)
		{
			// Let Windows scroll the child cards natively. Moving each control
			// through WinForms forced a full repaint of every visible card on
			// each wheel tick, which is what made long lists (the Tweaks tab)
			// crawl. ScrollWindowEx keeps the child windows' pixels and only
			// invalidates the exposed strips.
			int delta = num - previousOffset;
			Native.ScrollWindowEx(base.Handle, 0, -delta, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0x0001u | 0x0002u);
			// The panel itself only draws the scrollbar; repaint it fully while
			// WS_CLIPCHILDREN keeps the moved cards untouched.
			base.Invalidate();
			base.Update();
		}
		else
		{
			foreach (KeyValuePair<Control, int> itemTopPosition in _itemTopPositions)
			{
				if (!itemTopPosition.Key.IsDisposed)
				{
					itemTopPosition.Key.Location = new Point(itemTopPosition.Key.Left, itemTopPosition.Value - _scrollOffset);
				}
			}
			Invalidate();
		}
	}

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			// Clip children while painting the scroll surface and scrollbar.
			createParams.Style |= 0x02000000;
			return createParams;
		}
	}

	private void UpdateScrollPosition()
	{
		SetScrollOffset(_scrollOffset);
		Invalidate();
	}

	private (Rectangle Track, Rectangle Thumb) GetScrollGeometry()
	{
		Rectangle item = new Rectangle(Math.Max(0, base.ClientSize.Width - 12 + 4), 8, 4, Math.Max(0, base.ClientSize.Height - 16));
		if (!HasOverflow || item.Height == 0)
		{
			return (Track: item, Thumb: Rectangle.Empty);
		}
		int num = Math.Clamp((int)Math.Round((double)item.Height * (double)base.ClientSize.Height / (double)_contentHeight), 28, item.Height);
		int num2 = item.Height - num;
		int y = item.Top + ((MaxScrollOffset != 0) ? ((int)Math.Round((double)num2 * (double)_scrollOffset / (double)MaxScrollOffset)) : 0);
		return (Track: item, Thumb: new Rectangle(item.Left - 1, y, item.Width + 2, num));
	}
}
