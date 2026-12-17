namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Docking;
using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.ThemedTabControlColors._Slot;



/// <summary>This class implements the tab strip of a <see cref="ThemedTabControl"/>.</summary>
/// <remarks>The strip lays out its tabs from the leading edge. When the tabs do not fit, it shows as many tabs as fit, always including
///          the selected one, and a button that lists all tabs.</remarks>
internal sealed class _ThemedTabStrip: Drawable, _IAccessibleControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Horizontal padding of a tab.</summary>
	private const float _PADDING_X = 12f;

	/// <summary>Vertical padding of a tab.</summary>
	private const float _PADDING_Y = 6f;

	/// <summary>Size of the tab images.</summary>
	private const float _IMAGE_SIZE = 16f;

	/// <summary>Gap between image and text.</summary>
	private const float _IMAGE_GAP = 4f;

	/// <summary>Gap between buttons.</summary>
	private const float _BUTTON_GAP = 2f;

	/// <summary>Space between the buttons and the page area.</summary>
	private const float _BUTTON_MARGIN = 4f;

	/// <summary>Width of the accent line of the selected tab.</summary>
	private const float _ACCENT = 2f;

	/// <summary>Size of the button that lists all tabs.</summary>
	private const float _LIST_SIZE = 22f;

	/// <summary>Corner radius of the buttons.</summary>
	private const float _RADIUS = 4f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Owner.</summary>
	private readonly ThemedTabControl _Owner;

	/// <summary>Key of the accessible element of the list button.</summary>
	private readonly object _ListKey = new();

	/// <summary>Bounds of the tabs in left-to-right layout, empty for tabs that are not shown.</summary>
	private readonly List<RectangleF> _Tabs = new();

	/// <summary>Index of the first tab shown.</summary>
	private int _FirstTab = 0;

	/// <summary>Bounds of the list button, NULL if all tabs fit.</summary>
	private RectangleF? _ListBounds = null;

	/// <summary>Index of the tab under the mouse, -1 for none.</summary>
	private int _HotTab = -1;

	/// <summary>Determines if the mouse is over the list button.</summary>
	private bool _HotList = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="owner">Owner.</param>
	internal _ThemedTabStrip(ThemedTabControl owner): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		_Owner = owner;
		CanFocus = true;
		_UpdateSize();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if the tabs are drawn as buttons.</summary>
	private bool _Buttons
	{
		get { return (_Owner.Appearance != ThemedTabAppearance.TABS); }
	}


	/// <summary>Gets the color table.</summary>
	private ThemedTabControlColors _Colors
	{
		get { return _Owner.Colors; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the text of a page as it is drawn.</summary>
	/// <param name="page">Page.</param>
	/// <returns>Returns the text without mnemonic markers.</returns>
	private static string _GetText(ThemedTabPage page)
	{
		return _ControlRenderer._StripMnemonic(page.Text);
	}


	/// <summary>Returns the width a tab needs.</summary>
	/// <param name="page">Page.</param>
	/// <returns>Returns the width.</returns>
	private float _GetTabWidth(ThemedTabPage page)
	{
		string text = _GetText(page);
		float rval = _PADDING_X * 2f;

		if(page.Image is not null) { rval += _IMAGE_SIZE + ((text.Length > 0) ? _IMAGE_GAP : 0f); }
		if(text.Length > 0) { rval += _ControlRenderer._MeasureText(_Owner.Font, text).Width; }

		return (float) Math.Ceiling(rval);
	}


	/// <summary>Gets the bounds of the tab faces.</summary>
	/// <returns>Returns the top and the height of the tabs.</returns>
	private (float Top, float Height) _GetBand()
	{
		if(!_Buttons) { return (0f, Height); }

		return ((_Owner.Alignment == ThemedTabAlignment.BOTTOM) ? (_BUTTON_MARGIN, Height - _BUTTON_MARGIN) : (0f, Height - _BUTTON_MARGIN));
	}


	/// <summary>Calculates the bounds of the tabs.</summary>
	private void _Layout()
	{
		IList<ThemedTabPage> pages = _Owner.Pages;
		(float top, float height) = _GetBand();
		float gap = (_Buttons ? _BUTTON_GAP : 0f);
		float available = Width;
		float[] widths = pages.Select(m => _GetTabWidth(m)).ToArray();
		float total = widths.Sum() + (gap * Math.Max(0, widths.Length - 1));
		float x = 0f;
		int first = 0;

		_Tabs.Clear();
		_ListBounds = null;

		if(total > available)
		{
			_ListBounds = new RectangleF(available - _LIST_SIZE, top + ((height - _LIST_SIZE) / 2f), _LIST_SIZE, _LIST_SIZE);
			available -= _LIST_SIZE + 4f;

			int current = Math.Max(0, _Owner.SelectedIndex);
			float _Sum(int from, int to) { return widths[from..to].Sum() + (gap * Math.Max(0, to - from - 1)); }

			first = Math.Clamp(_FirstTab, 0, Math.Max(0, pages.Count - 1));
			if(current < first) { first = current; }
			while((first < current) && (_Sum(first, current + 1) > available)) { first++; }
			while((first > 0) && (_Sum(first - 1, pages.Count) <= available)) { first--; }
		}
		_FirstTab = first;

		for(int i = 0; i < pages.Count; i++)
		{
			float w = widths[i];

			if(i < first)
			{
				_Tabs.Add(RectangleF.Empty);
				continue;
			}

			if((x + w) > available)
			{
				if(i == first)
				{
					w = Math.Max(1f, available - x);
				}
				else
				{
					_Tabs.Add(RectangleF.Empty);
					x = available;
					continue;
				}
			}

			_Tabs.Add(new RectangleF(x, top, w, height));
			x += w + gap;
		}
	}


	/// <summary>Returns the tab at a position.</summary>
	/// <param name="location">Position in left-to-right layout.</param>
	/// <returns>Returns the index of the tab, -1 if there is none.</returns>
	private int _HitTest(PointF location)
	{
		for(int i = 0; i < _Tabs.Count; i++)
		{
			if(_Tabs[i].Contains(location)) { return i; }
		}
		return -1;
	}


	/// <summary>Converts a position of a mouse event to left-to-right layout.</summary>
	/// <param name="location">Position.</param>
	/// <returns>Returns the position.</returns>
	private PointF _ToLayout(PointF location)
	{
		return (TextDirection.IsRightToLeft(this) ? new PointF(Width - location.X, location.Y) : location);
	}


	/// <summary>Sets the tab under the mouse.</summary>
	/// <param name="tab">Index of the tab, -1 for none.</param>
	/// <param name="list">Determines if the mouse is over the list button.</param>
	private void _SetHot(int tab, bool list)
	{
		if((tab == _HotTab) && (list == _HotList)) { return; }

		_HotTab = tab;
		_HotList = list;
		ToolTip = (((tab >= 0) && (tab < _Owner.Pages.Count)) ? _Owner.Pages[tab].ToolTip : (list ? "Show all tabs" : null));
		Invalidate();
	}


	/// <summary>Shows the list of all tabs.</summary>
	private void _ShowList()
	{
		if(_ListBounds is not RectangleF bounds) { return; }

		ContextMenu menu = new();
		for(int i = 0; i < _Owner.Pages.Count; i++)
		{
			int index = i;
			ThemedTabPage page = _Owner.Pages[i];
			menu.Items.Add(new ButtonMenuItem((m, n) => _Owner.SelectedIndex = index) { Text = page.Text, Image = page.Image });
		}

		ThemeManager.Apply(menu, this);
		menu.Show(this, new PointF(_Mirroring._Rectangle(bounds, Width, TextDirection.IsRightToLeft(this)).Left, bounds.Bottom));
	}


	/// <summary>Draws the image and the text of a tab.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="page">Page.</param>
	/// <param name="tab">Bounds of the tab.</param>
	/// <param name="color">Text color.</param>
	/// <param name="rightToLeft">Determines if the graphics are mirrored.</param>
	private void _DrawContent(Graphics g, ThemedTabPage page, RectangleF tab, Color color, bool rightToLeft)
	{
		Font font = _Owner.Font;
		string text = _GetText(page);
		float x = tab.Left + _PADDING_X;
		float width = tab.Width - (2f * _PADDING_X);

		if(page.Image is Image image)
		{
			Image resolved = ThemeImages.Resolve(image, _Colors.EffectiveTheme, page);
			_Mirroring._DrawImage(g, rightToLeft, resolved, new RectangleF(x, tab.Top + ((tab.Height - _IMAGE_SIZE) / 2f), _IMAGE_SIZE, _IMAGE_SIZE));
			x += _IMAGE_SIZE + _IMAGE_GAP;
			width -= _IMAGE_SIZE + _IMAGE_GAP;
		}

		text = _ListPopup._Fit(text, font, width + 1f);
		if(text.Length == 0) { return; }

		SizeF size = _ControlRenderer._MeasureText(font, text);
		_Mirroring._DrawText(g, rightToLeft, font, color, x, (float) Math.Round(tab.Top + ((tab.Height - size.Height) / 2f)), text);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Updates the height of the strip.</summary>
	internal void _UpdateSize()
	{
		bool images = _Owner.Pages.Any(m => m.Image is not null);
		float content = Math.Max(_Owner.Font.LineHeight, (images ? _IMAGE_SIZE : 0f));
		int h = (int) Math.Ceiling(content + (2f * _PADDING_Y) + (_Buttons ? _BUTTON_MARGIN : 0f));

		if(Height != h) { Height = h; }
		Invalidate();
	}


	/// <summary>Selects the tab next to the selected tab.</summary>
	/// <param name="offset">Offset, negative for previous tabs.</param>
	/// <param name="wrap">Determines if the selection wraps around at the ends.</param>
	internal void _SelectNext(int offset, bool wrap)
	{
		int count = _Owner.Pages.Count;
		if(count == 0) { return; }

		int index = _Owner.SelectedIndex + offset;
		index = (wrap ? (((index % count) + count) % count) : Math.Clamp(index, 0, count - 1));
		_Owner.SelectedIndex = index;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		ThemedTabControlColors colors = _Colors;
		bool enabled = _Owner.Enabled;
		bool rightToLeft = TextDirection.IsRightToLeft(this);
		bool bottom = (_Owner.Alignment == ThemedTabAlignment.BOTTOM);
		int selected = _Owner.SelectedIndex;
		Color parentBack = _Owner._GetParentBack();
		Color pageBack = colors._Get(Slot.PAGE_BACK_COLOR);
		Color border = colors._Get(enabled ? Slot.BORDER_COLOR : Slot.DISABLED_BORDER_COLOR);
		Color text = colors._Get(enabled ? Slot.TEXT_COLOR : Slot.DISABLED_TEXT_COLOR);

		_Layout();
		g.Clear(parentBack);
		_Mirroring._Begin(g, Width, rightToLeft);

		if(!_Buttons) { g.FillRectangle(border, 0f, (bottom ? 0f : (Height - 1f)), Width, 1f); }

		for(int i = 0; i < _Tabs.Count; i++)
		{
			RectangleF tab = _Tabs[i];
			if(tab.Width <= 0f) { continue; }

			ThemedTabPage page = _Owner.Pages[i];
			bool isSelected = (i == selected);
			bool isHot = (enabled && (i == _HotTab));
			Color color = text;

			if(_Buttons)
			{
				Color back = colors._Get(Slot.BUTTON_BACK_COLOR);
				Color face = colors._Get(Slot.BUTTON_BORDER_COLOR);

				if(!enabled) { face = border; }
				else if(isSelected)
				{
					back = face = colors._Get(Slot.ACCENT_COLOR);
					color = colors._Get(Slot.ACCENT_TEXT_COLOR);
				}
				else if(isHot) { back = colors._Get(Slot.HOT_BACK_COLOR); }

				if((_Owner.Appearance == ThemedTabAppearance.FLAT_BUTTONS) && !isSelected && !isHot) { back = face = parentBack; }

				RectangleF bounds = new(tab.Left + 0.5f, tab.Top + 0.5f, tab.Width - 1f, tab.Height - 1f);
				_ControlRenderer._Smooth(g, () =>
				{
					IGraphicsPath path = _ControlRenderer._RoundedRect(bounds, _RADIUS);
					g.FillPath(back, path);
					g.DrawPath(face, path);
				});
			}
			else if(isSelected)
			{
				g.FillRectangle(pageBack, tab);
				g.FillRectangle(border, tab.Left, tab.Top, 1f, tab.Height);
				g.FillRectangle(border, tab.Right - 1f, tab.Top, 1f, tab.Height);
				g.FillRectangle(border, tab.Left, (bottom ? (tab.Bottom - 1f) : tab.Top), tab.Width, 1f);
				g.FillRectangle((enabled ? colors._Get(Slot.ACCENT_COLOR) : border), tab.Left + 1f, (bottom ? (tab.Bottom - _ACCENT) : tab.Top), tab.Width - 2f, _ACCENT);
			}
			else if(isHot)
			{
				g.FillRectangle(colors._Get(Slot.HOT_BACK_COLOR), tab.Left + 1f, tab.Top + 1f, tab.Width - 2f, tab.Height - 2f);
			}

			_DrawContent(g, page, tab, color, rightToLeft);

			if(isSelected && HasFocus)
			{
				RectangleF focus = new(tab.Left + 3.5f, tab.Top + 3.5f, tab.Width - 7f, tab.Height - 7f);
				if((focus.Width > 1f) && (focus.Height > 1f)) { g.DrawRectangle(colors._Get(Slot.FOCUS_COLOR), focus); }
			}
		}

		if(_ListBounds is RectangleF list)
		{
			g.FillRectangle(parentBack, list.Left - 4f, list.Top, Width - list.Left + 4f, list.Height);
			if(_HotList && enabled) { g.FillRectangle(colors._Get(Slot.HOT_BACK_COLOR), list); }
			_DockGlyphs._Draw(g, DockGlyph.DROP_DOWN, list.Left + ((_LIST_SIZE - _DockGlyphs._SIZE) / 2f), list.Top + ((_LIST_SIZE - _DockGlyphs._SIZE) / 2f), text);
		}
		_Mirroring._End(g, rightToLeft);

		base.OnPaint(e);
		Accessibility._Update(this);
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if(!_Owner.Enabled || (e.Buttons != MouseButtons.Primary)) { return; }

		PointF location = _ToLayout(e.Location);
		if((_ListBounds is RectangleF list) && list.Contains(location))
		{
			_ShowList();
			e.Handled = true;
			return;
		}

		int tab = _HitTest(location);
		if(tab < 0) { return; }

		Focus();
		_Owner.SelectedIndex = tab;
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if(!_Owner.Enabled) { return; }

		PointF location = _ToLayout(e.Location);
		_SetHot(_HitTest(location), ((_ListBounds is RectangleF list) && list.Contains(location)));
	}


	/// <inheritdoc/>
	protected override void OnMouseLeave(MouseEventArgs e)
	{
		base.OnMouseLeave(e);
		_SetHot(-1, false);
	}


	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if(e.Handled || !_Owner.Enabled) { return; }

		bool rightToLeft = TextDirection.IsRightToLeft(this);
		switch(e.KeyData)
		{
			case Keys.Left:
				_SelectNext((rightToLeft ? 1 : -1), false);
				break;
			case Keys.Right:
				_SelectNext((rightToLeft ? -1 : 1), false);
				break;
			case Keys.Home:
				if(_Owner.Pages.Count > 0) { _Owner.SelectedIndex = 0; }
				break;
			case Keys.End:
				if(_Owner.Pages.Count > 0) { _Owner.SelectedIndex = _Owner.Pages.Count - 1; }
				break;
			default:
				return;
		}
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnGotFocus(EventArgs e)
	{
		base.OnGotFocus(e);
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnLostFocus(EventArgs e)
	{
		base.OnLostFocus(e);
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] _IAccessibleControl                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>The strip exposes its tabs and the button that lists all tabs.</remarks>
	_AccessibleElement _IAccessibleControl._GetAccessibleElement()
	{
		bool rightToLeft = TextDirection.IsRightToLeft(this);
		_AccessibleElement rval = new(this, _AccessibleRole.TAB_LIST, null) { _Enabled = _Owner.Enabled, _Bounds = new RectangleF(0f, 0f, Width, Height) };

		_Layout();
		for(int i = 0; (i < _Tabs.Count) && (i < _Owner.Pages.Count); i++)
		{
			int index = i;
			ThemedTabPage page = _Owner.Pages[i];

			rval._Children.Add(new _AccessibleElement(page, _AccessibleRole.TAB, _GetText(page))
							   {
								   _Enabled = _Owner.Enabled,
								   _Selectable = true,
								   _Selected = (i == _Owner.SelectedIndex),
								   _Focused = (HasFocus && (i == _Owner.SelectedIndex)),
								   _Showing = (_Tabs[i].Width > 0f),
								   _Bounds = _Mirroring._Rectangle(_Tabs[i], Width, rightToLeft),
								   _Select = () => _Owner.SelectedIndex = index
							   });
		}

		if(_ListBounds is RectangleF list)
		{
			rval._Children.Add(new _AccessibleElement(_ListKey, _AccessibleRole.BUTTON, "Show all tabs") { _Bounds = _Mirroring._Rectangle(list, Width, rightToLeft), _Invoke = _ShowList });
		}

		return rval;
	}
}
