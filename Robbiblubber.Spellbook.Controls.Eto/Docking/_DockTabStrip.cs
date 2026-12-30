namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements the tab strip of a dock group.</summary>
/// <remarks>A click selects a tab, the close button closes the form, a double click shows it in a floating window and dragging a tab
///          moves the form to another place of the dock panel. The context menu offers the same actions.</remarks>
internal sealed class _DockTabStrip: Drawable, _IAccessibleControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Horizontal padding of a tab.</summary>
	private const int _TAB_PADDING = 10;

	/// <summary>Vertical padding of the strip.</summary>
	private const int _STRIP_PADDING = 7;

	/// <summary>Size of an icon.</summary>
	private const int _ICON_SIZE = 16;

	/// <summary>Size of a close button.</summary>
	private const int _CLOSE_SIZE = 16;

	/// <summary>Gap between the parts of a tab.</summary>
	private const int _GAP = 6;

	/// <summary>Height of the marker of the selected tab.</summary>
	private const int _MARKER = 2;

	/// <summary>Distance the mouse has to move before a tab is dragged.</summary>
	private const float _DRAG_DISTANCE = 6f;

	/// <summary>Size of a pane button.</summary>
	private const float _BUTTON_SIZE = 22f;

	/// <summary>Gap between pane buttons.</summary>
	private const float _BUTTON_GAP = 1f;

	/// <summary>Width of the text that a shrunk tab keeps at least.</summary>
	private const int _MIN_TEXT = 28;

	/// <summary>Text that marks a shortened title.</summary>
	private const string _ELLIPSIS = "\u2026";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Key of the accessible element of the button that lists all tabs.</summary>
	private readonly object _ListKey = new();

	/// <summary>Bounds of the tabs, as calculated by the last layout; tabs that do not fit have empty bounds.</summary>
	private readonly List<RectangleF> _Tabs = new();

	/// <summary>Titles of the tabs as they are shown, shortened if a tab is narrower than its title.</summary>
	private readonly List<string> _Texts = new();

	/// <summary>Index of the first tab that is shown when the tabs do not fit.</summary>
	private int _FirstTab = 0;

	/// <summary>Bounds of the button that lists all tabs, NULL if all tabs fit.</summary>
	private RectangleF? _ListBounds = null;

	/// <summary>Determines if the mouse is over the button that lists all tabs.</summary>
	private bool _HotList = false;

	/// <summary>Button that hides the group at its edge or restores it.</summary>
	private readonly DockButton _PinButton = new("auto-hide", DockGlyph.PIN, "Auto Hide");

	/// <summary>Bounds of the visible pane buttons of the selected tab, as calculated by the last layout.</summary>
	private readonly List<(DockButton Button, RectangleF Bounds)> _Buttons = new();

	/// <summary>Pane button under the mouse, NULL if there is none.</summary>
	private DockButton? _HotButton = null;

	/// <summary>Pane button that has been pressed, NULL if there is none.</summary>
	private DockButton? _PressedButton = null;

	/// <summary>Index of the tab under the mouse, -1 if there is none.</summary>
	private int _HotTab = -1;

	/// <summary>Determines if the mouse is over the close button of the hot tab.</summary>
	private bool _HotClose = false;

	/// <summary>Index of the tab that has been pressed, -1 if there is none.</summary>
	private int _PressedTab = -1;

	/// <summary>Determines if the close button of the pressed tab has been pressed.</summary>
	private bool _PressedClose = false;

	/// <summary>Determines if the tab has been pressed with the middle mouse button, which closes it.</summary>
	private bool _PressedMiddle = false;

	/// <summary>Position where the mouse button has been pressed.</summary>
	private PointF _PressedAt;

	/// <summary>Determines if a tab is being dragged.</summary>
	private bool _Dragging = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="dock">Dock panel.</param>
	/// <param name="group">Group.</param>
	internal _DockTabStrip(DockPanel dock, _DockGroup group): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		_Dock = dock;
		_Group = group;
		_UpdateSize();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the font of the tabs.</summary>
	private static Font _Font
	{
		get { return SystemFonts.Default(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the width a tab needs for its full title.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns the width.</returns>
	private static float _GetTabWidth(_DockItem item)
	{
		return (float) Math.Ceiling(_GetChromeWidth(item) + _ControlRenderer._MeasureText(_Font, item._Title).Width);
	}


	/// <summary>Returns the width of a tab without its title.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns the width of the padding, the icon and the close button.</returns>
	private static float _GetChromeWidth(_DockItem item)
	{
		float rval = _TAB_PADDING * 2;
		if(item._Form.Icon is not null) { rval += _ICON_SIZE + _GAP; }
		if(item._Settings.Closeable) { rval += _CLOSE_SIZE + _GAP; }

		return rval;
	}


	/// <summary>Shortens a title to a width.</summary>
	/// <param name="text">Title.</param>
	/// <param name="width">Available width.</param>
	/// <returns>Returns the title, shortened with an ellipsis if it is wider.</returns>
	private static string _Shorten(string text, float width)
	{
		if(_ControlRenderer._MeasureText(_Font, text).Width <= width) { return text; }

		int low = 0, high = text.Length;
		while(low < high)
		{
			int mid = (low + high + 1) / 2;
			if(_ControlRenderer._MeasureText(_Font, text[..mid].TrimEnd() + _ELLIPSIS).Width <= width)
			{
				low = mid;
			}
			else { high = mid - 1; }
		}
		return ((low == 0) ? _ELLIPSIS : (text[..low].TrimEnd() + _ELLIPSIS));
	}


	/// <summary>Shows the list of all tabs.</summary>
	private void _ShowList()
	{
		if(_ListBounds is not RectangleF bounds) { return; }

		ContextMenu menu = new();
		foreach(_DockItem i in _Group._Items)
		{
			_DockItem item = i;
			menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._Select(item)) { Text = item._Title.Replace("&", "&&"), Image = item._Form.Icon });
		}

		ThemeManager.Apply(menu, this);
		menu.Show(this, new PointF(_Mirroring._Rectangle(bounds, Width, TextDirection.IsRightToLeft(this)).Left, bounds.Bottom));
	}


	/// <summary>Calculates the bounds of the tabs.</summary>
	/// <remarks>Tabs that do not fit are shrunk in tool groups, so their titles are shortened. Document tabs keep their width; the
	///          strip then shows as many tabs as fit, always including the selected one, and a button that lists all tabs.</remarks>
	private void _Layout()
	{
		_Tabs.Clear();
		_Texts.Clear();
		_Buttons.Clear();
		_ListBounds = null;
		float x = 0f;

		if(_Group._Selected is _DockItem selected)
		{
			float right = Width - 4f;
			if(_Group._AutoHide || _Group._CanAutoHide)
			{
				_PinButton.ToolTip = (_Group._AutoHide ? DockPanelTexts.Dock : DockPanelTexts.AutoHide);
				right -= _BUTTON_SIZE;
				_Buttons.Add((_PinButton, new RectangleF(right, (Height - _BUTTON_SIZE) / 2f, _BUTTON_SIZE, _BUTTON_SIZE)));
				right -= _BUTTON_GAP;
			}

			foreach(DockButton i in Enumerable.Reverse(selected._Buttons))
			{
				if(!i.Visible) { continue; }

				right -= _BUTTON_SIZE;
				_Buttons.Insert(0, (i, new RectangleF(right, (Height - _BUTTON_SIZE) / 2f, _BUTTON_SIZE, _BUTTON_SIZE)));
				right -= _BUTTON_GAP;
			}
		}

		if((_Group._Float is not null) && (_Group._Items.Count == 1)) { return; }

		List<_DockItem> items = _Group._Items;
		float available = ((_Buttons.Count > 0) ? (_Buttons[0].Bounds.Left - 4f) : Width);
		float[] widths = items.Select(m => _GetTabWidth(m)).ToArray();
		float[] minimum = items.Select(m => Math.Min(_GetChromeWidth(m) + _MIN_TEXT, _GetTabWidth(m))).ToArray();
		float total = widths.Sum();

		if((total > available) && !_Group._IsDocument && (minimum.Sum() <= available))
		{
			float factor = ((total > minimum.Sum()) ? ((available - minimum.Sum()) / (total - minimum.Sum())) : 0f);
			for(int i = 0; i < widths.Length; i++) { widths[i] = (float) Math.Floor(minimum[i] + ((widths[i] - minimum[i]) * factor)); }
			total = widths.Sum();
		}

		int first = 0;
		if(total > available)
		{
			_ListBounds = new RectangleF(available - _BUTTON_SIZE, (Height - _BUTTON_SIZE) / 2f, _BUTTON_SIZE, _BUTTON_SIZE);
			available -= _BUTTON_SIZE + 4f;

			int current = Math.Max(0, items.IndexOf(_Group._Selected!));
			first = Math.Clamp(_FirstTab, 0, items.Count - 1);
			if(current < first) { first = current; }
			while((first < current) && (widths[first..(current + 1)].Sum() > available)) { first++; }
			while((first > 0) && (widths[(first - 1)..].Sum() <= available)) { first--; }
			_FirstTab = first;
		}
		else { _FirstTab = 0; }

		for(int i = 0; i < items.Count; i++)
		{
			float w = widths[i];
			if((x + w) > available)
			{
				if(i == first)
				{
					w = Math.Max(available - x, minimum[i]);
				}
				else { x = available; }
			}

			if((i < first) || (x >= available))
			{
				_Tabs.Add(RectangleF.Empty);
				_Texts.Add(items[i]._Title);
				continue;
			}

			_Tabs.Add(new RectangleF(x, 0f, w, Height));
			_Texts.Add(_Shorten(items[i]._Title, w - _GetChromeWidth(items[i])));
			x += w;
		}
	}


	/// <summary>Returns the bounds of the close button of a tab.</summary>
	/// <param name="tab">Bounds of the tab.</param>
	/// <returns>Returns the bounds of the close button.</returns>
	private static RectangleF _GetCloseBounds(RectangleF tab)
	{
		return new RectangleF(tab.Right - _TAB_PADDING - _CLOSE_SIZE + 4f, tab.Top + ((tab.Height - _CLOSE_SIZE) / 2f), _CLOSE_SIZE, _CLOSE_SIZE);
	}


	/// <summary>Returns the tab at a position.</summary>
	/// <param name="location">Position.</param>
	/// <param name="close">Returns if the position is over the close button of the tab.</param>
	/// <returns>Returns the index of the tab, -1 if there is none.</returns>
	private int _HitTest(PointF location, out bool close)
	{
		close = false;

		for(int i = 0; i < _Tabs.Count; i++)
		{
			if(!_Tabs[i].Contains(location)) { continue; }

			close = (_Group._Items[i]._Settings.Closeable && _GetCloseBounds(_Tabs[i]).Contains(location));
			return i;
		}
		return -1;
	}


	/// <summary>Returns the pane button at a position.</summary>
	/// <param name="location">Position.</param>
	/// <returns>Returns the button, NULL if there is none.</returns>
	private DockButton? _HitTestButton(PointF location)
	{
		foreach((DockButton Button, RectangleF Bounds) i in _Buttons)
		{
			if(i.Bounds.Contains(location)) { return i.Button; }
		}
		return null;
	}


	/// <summary>Sets the hot pane button.</summary>
	/// <param name="button">Button, NULL for none.</param>
	private void _SetHotButton(DockButton? button)
	{
		if(button == _HotButton) { return; }

		_HotButton = button;
		ToolTip = button?.ToolTip;
		Invalidate();
	}


	/// <summary>Sets the hot tab.</summary>
	/// <param name="tab">Index of the tab, -1 for none.</param>
	/// <param name="close">Determines if the mouse is over the close button.</param>
	private void _SetHot(int tab, bool close)
	{
		if((tab == _HotTab) && (close == _HotClose)) { return; }

		_HotTab = tab;
		_HotClose = close;
		Invalidate();
	}


	/// <summary>Adds a dock entry to a context menu if the item allows the area.</summary>
	/// <param name="menu">Menu.</param>
	/// <param name="item">Item.</param>
	/// <param name="area">Area.</param>
	/// <param name="text">Text.</param>
	private void _AddDockEntry(ContextMenu menu, _DockItem item, DockArea area, string text)
	{
		if(item._Allows(area))
		{
			menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._MoveToEdge(item, area)) { Text = text });
		}
	}


	/// <summary>Adds the entries that close tabs to a context menu.</summary>
	/// <param name="menu">Menu.</param>
	/// <param name="item">Item.</param>
	private void _AddCloseEntries(ContextMenu menu, _DockItem item)
	{
		List<_DockItem> items = _Group._Items;
		bool several = (_Group._IsDocument || (items.Count > 1));

		if(!item._Settings.Closeable && !(several && items.Any(m => m._Settings.Closeable))) { return; }

		menu.Items.Add(new SeparatorMenuItem());
		if(item._Settings.Closeable) { menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._CloseItem(item)) { Text = DockPanelTexts.Close }); }
		if(!several) { return; }

		menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._CloseAll(item)) { Text = DockPanelTexts.CloseAll });
		menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._CloseOthers(item)) { Text = DockPanelTexts.CloseOthers, Enabled = items.Any(m => (m != item) && m._Settings.Closeable) });
		menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._CloseRight(item)) { Text = DockPanelTexts.CloseRight, Enabled = items.Skip(items.IndexOf(item) + 1).Any(m => m._Settings.Closeable) });
	}


	/// <summary>Shows the context menu of a tab.</summary>
	/// <param name="item">Item.</param>
	/// <param name="location">Position.</param>
	private void _ShowMenu(_DockItem item, PointF location)
	{
		ContextMenu menu = new();

		if(item._Floating)
		{
			menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._Dock(item)) { Text = DockPanelTexts.Dock });
			if(item._Allows(DockArea.FLOAT) && (_Group._Items.Count > 1)) { menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._Float(item, null)) { Text = DockPanelTexts.Float }); }
			menu.Items.Add(new SeparatorMenuItem());
		}
		else if(item._Allows(DockArea.FLOAT))
		{
			menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._Float(item, null)) { Text = DockPanelTexts.Float });
			menu.Items.Add(new SeparatorMenuItem());
		}
		_AddDockEntry(menu, item, DockArea.LEFT, DockPanelTexts.DockLeft);
		_AddDockEntry(menu, item, DockArea.RIGHT, DockPanelTexts.DockRight);
		_AddDockEntry(menu, item, DockArea.TOP, DockPanelTexts.DockTop);
		_AddDockEntry(menu, item, DockArea.BOTTOM, DockPanelTexts.DockBottom);
		_AddDockEntry(menu, item, DockArea.DOCUMENT, DockPanelTexts.DockDocument);
		if(_Group._AutoHide || _Group._CanAutoHide)
		{
			menu.Items.Add(new SeparatorMenuItem());
			menu.Items.Add(new ButtonMenuItem((m, n) => _Dock._ToggleAutoHide(_Group)) { Text = (_Group._AutoHide ? DockPanelTexts.Dock : DockPanelTexts.AutoHide) });
		}
		_AddCloseEntries(menu, item);

		ThemeManager.Apply(menu, this);
		menu.Show(this, location);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the dock panel.</summary>
	internal DockPanel _Dock
	{
		get;
	}


	/// <summary>Gets the group.</summary>
	internal _DockGroup _Group
	{
		get;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Updates the height of the strip.</summary>
	internal void _UpdateSize()
	{
		int h = (int) Math.Ceiling(Math.Max(_Font.LineHeight, _ICON_SIZE)) + (_STRIP_PADDING * 2);
		if(Height != h) { Height = h; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Drawable                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		DockPanelColors colors = _Dock.Colors;
		bool active = (_Dock._ActiveGroup == _Group);

		bool rightToLeft = TextDirection.IsRightToLeft(this);

		_Layout();
		g.Clear(colors._Get(DockPanelColors._Slot.BACK_COLOR));
		_Mirroring._Begin(g, Width, rightToLeft);
		g.FillRectangle(colors._Get(DockPanelColors._Slot.BORDER_COLOR), 0f, Height - 1f, Width, 1f);

		float tabsRight = ((_Buttons.Count > 0) ? (_Buttons[0].Bounds.Left - 4f) : Width);

		for(int i = 0; i < _Tabs.Count; i++)
		{
			_DockItem item = _Group._Items[i];
			RectangleF tab = _Tabs[i];
			if(tab.Width <= 0f) { continue; }

			bool selected = (item == _Group._Selected);
			float x = tab.Left + _TAB_PADDING;

			if(selected)
			{
				g.FillRectangle(colors._Get(DockPanelColors._Slot.ACTIVE_TAB_BACK_COLOR), tab.Left, tab.Top, tab.Width, tab.Height - 1f);
				g.FillRectangle(colors._Get(active ? DockPanelColors._Slot.ACCENT_COLOR : DockPanelColors._Slot.INACTIVE_MARKER_COLOR), tab.Left, tab.Bottom - _MARKER, tab.Width, _MARKER);
			}
			else if(i == _HotTab)
			{
				g.FillRectangle(colors._Get(DockPanelColors._Slot.HOT_TAB_BACK_COLOR), tab.Left, tab.Top, tab.Width, tab.Height - 1f);
			}

			if(item._Form.Icon is Icon icon)
			{
				_Mirroring._DrawImage(g, rightToLeft, ThemeImages.Resolve(icon, colors.EffectiveTheme, item._Form), new RectangleF(x, tab.Top + ((tab.Height - _ICON_SIZE) / 2f), _ICON_SIZE, _ICON_SIZE));
				x += _ICON_SIZE + _GAP;
			}

			SizeF text = _ControlRenderer._MeasureText(_Font, _Texts[i]);
			_Mirroring._DrawText(g, rightToLeft, _Font, colors._Get(selected ? DockPanelColors._Slot.ACTIVE_TAB_TEXT_COLOR : DockPanelColors._Slot.TAB_TEXT_COLOR), x, tab.Top + ((tab.Height - text.Height) / 2f), _Texts[i]);

			if(item._Settings.Closeable && (selected || (i == _HotTab)))
			{
				RectangleF close = _GetCloseBounds(tab);
				if((i == _HotTab) && _HotClose)
				{
					g.FillRectangle(colors._Get(DockPanelColors._Slot.HOT_TAB_BACK_COLOR), close);
				}

				g.AntiAlias = true;
				Pen pen = new(colors._Get(DockPanelColors._Slot.GLYPH_COLOR), 1.2f);
				g.DrawLine(pen, close.Left + 4.5f, close.Top + 4.5f, close.Right - 4.5f, close.Bottom - 4.5f);
				g.DrawLine(pen, close.Right - 4.5f, close.Top + 4.5f, close.Left + 4.5f, close.Bottom - 4.5f);
				g.AntiAlias = false;
			}
		}

		if((_Buttons.Count > 0) && (_Tabs.Count > 0) && (_Tabs.Max(m => m.Right) > tabsRight))
		{
			g.FillRectangle(colors._Get(DockPanelColors._Slot.BACK_COLOR), tabsRight, 0f, Width - tabsRight, Height - 1f);
		}

		if(_ListBounds is RectangleF list)
		{
			if(_HotList) { g.FillRectangle(colors._Get(DockPanelColors._Slot.HOT_TAB_BACK_COLOR), list); }
			_DockGlyphs._Draw(g, DockGlyph.DROP_DOWN, list.Left + ((_BUTTON_SIZE - _DockGlyphs._SIZE) / 2f), list.Top + ((_BUTTON_SIZE - _DockGlyphs._SIZE) / 2f), colors._Get(DockPanelColors._Slot.GLYPH_COLOR));
		}

		foreach((DockButton Button, RectangleF Bounds) i in _Buttons)
		{
			bool hot = ((i.Button == _HotButton) && i.Button.Enabled);
			bool pressed = (hot && (i.Button == _PressedButton));

			if(hot || i.Button.Checked)
			{
				g.FillRectangle(colors._Get(pressed ? DockPanelColors._Slot.BORDER_COLOR : DockPanelColors._Slot.HOT_TAB_BACK_COLOR), i.Bounds);
			}

			float gx = i.Bounds.Left + ((_BUTTON_SIZE - _DockGlyphs._SIZE) / 2f);
			float gy = i.Bounds.Top + ((_BUTTON_SIZE - _DockGlyphs._SIZE) / 2f);
			if(i.Button.Image is Image image)
			{
				_Mirroring._DrawImage(g, rightToLeft, ThemeImages.Resolve(image, colors.EffectiveTheme, i.Button), new RectangleF(gx, gy, _DockGlyphs._SIZE, _DockGlyphs._SIZE));
			}
			else
			{
				DockPanelColors._Slot slot = (!i.Button.Enabled ? DockPanelColors._Slot.DISABLED_GLYPH_COLOR : (i.Button.Checked ? DockPanelColors._Slot.CHECKED_GLYPH_COLOR : DockPanelColors._Slot.GLYPH_COLOR));
				_DockGlyphs._Draw(g, i.Button.Glyph, gx, gy, colors._Get(slot), ((i.Button == _PinButton) && _Group._AutoHide));
			}
		}
		_Mirroring._End(g, rightToLeft);

		Accessibility._Update(this);
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		PointF location = _Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this));

		if(_HitTestButton(location) is DockButton button)
		{
			if((e.Buttons == MouseButtons.Primary) && button.Enabled)
			{
				_PressedButton = button;
				Invalidate();
			}
			_Dock._SetActiveGroup(_Group);
			e.Handled = true;
			return;
		}

		if((_ListBounds is RectangleF list) && list.Contains(location))
		{
			_Dock._SetActiveGroup(_Group);
			if(e.Buttons == MouseButtons.Primary) { _ShowList(); }
			e.Handled = true;
			return;
		}

		int tab = _HitTest(location, out bool close);
		if(tab < 0)
		{
			_Dock._SetActiveGroup(_Group);
			return;
		}

		_DockItem item = _Group._Items[tab];
		if(e.Buttons == MouseButtons.Alternate)
		{
			_Dock._Select(item);
			_ShowMenu(item, e.Location);
			e.Handled = true;
			return;
		}
		if((e.Buttons == MouseButtons.Middle) && item._Settings.Closeable)
		{
			_PressedTab = tab;
			_PressedMiddle = true;
			e.Handled = true;
			return;
		}
		if(e.Buttons != MouseButtons.Primary) { return; }

		_PressedTab = tab;
		_PressedClose = close;
		_PressedAt = location;
		if(!close) { _Dock._Select(item); }
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		PointF location = _Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this));

		if(_Dragging)
		{
			_Dock._UpdateDrag(PointToScreen(e.Location));
			return;
		}

		if((_PressedTab >= 0) && !_PressedClose && (e.Buttons == MouseButtons.Primary))
		{
			if(Math.Abs(location.X - _PressedAt.X) + Math.Abs(location.Y - _PressedAt.Y) >= _DRAG_DISTANCE)
			{
				_Dragging = true;
				CaptureMouse();
				_Dock._BeginDrag(_Group._Items[_PressedTab]);
				_Dock._UpdateDrag(PointToScreen(e.Location));
			}
			return;
		}

		_SetHotButton(_HitTestButton(location));
		bool hotList = ((_ListBounds is RectangleF list) && list.Contains(location));
		if(hotList != _HotList)
		{
			_HotList = hotList;
			Invalidate();
		}

		bool close = false;
		int tab = (((_HotButton is null) && !hotList) ? _HitTest(location, out close) : -1);
		_SetHot(tab, close);

		if(_HotButton is null)
		{
			string? tip = (hotList ? DockPanelTexts.ShowAll : (((tab >= 0) && (tab < _Texts.Count) && (_Texts[tab] != _Group._Items[tab]._Title)) ? _Group._Items[tab]._Title : null));
			if(ToolTip != tip) { ToolTip = tip; }
		}
	}


	/// <inheritdoc/>
	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		PointF location = _Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this));

		if(_PressedButton is DockButton button)
		{
			_PressedButton = null;
			Invalidate();
			if(_HitTestButton(location) != button) { return; }

			if(button == _PinButton)
			{
				_Dock._ToggleAutoHide(_Group);
			}
			else if(_Group._Selected is _DockItem item) { _Dock._ClickButton(item, button); }
			return;
		}

		int pressed = _PressedTab;
		bool pressedClose = _PressedClose;
		bool pressedMiddle = _PressedMiddle;
		_PressedTab = -1;
		_PressedClose = false;
		_PressedMiddle = false;

		if(_Dragging)
		{
			_Dragging = false;
			ReleaseMouseCapture();
			_Dock._EndDrag(PointToScreen(e.Location));
			return;
		}

		if((pressedClose || pressedMiddle) && (pressed >= 0) && (pressed < _Group._Items.Count))
		{
			int tab = _HitTest(location, out bool close);
			if((tab == pressed) && (close || pressedMiddle)) { _Dock._CloseItem(_Group._Items[tab]); }
		}
	}


	/// <inheritdoc/>
	protected override void OnMouseDoubleClick(MouseEventArgs e)
	{
		base.OnMouseDoubleClick(e);
		PointF location = _Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this));
		if(_HitTestButton(location) is not null) { return; }

		int tab = _HitTest(location, out bool close);
		if((tab < 0) || close) { return; }

		_DockItem item = _Group._Items[tab];
		_PressedTab = -1;
		if(item._Floating)
		{
			_Dock._Dock(item);
		}
		else if(item._Allows(DockArea.FLOAT))
		{
			_Dock._Float(item, null);
		}
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnMouseLeave(MouseEventArgs e)
	{
		base.OnMouseLeave(e);
		_SetHot(-1, false);
		_SetHotButton(null);
		if(_HotList)
		{
			_HotList = false;
			Invalidate();
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] _IAccessibleControl                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>The strip exposes its tabs, the button that lists all tabs and the buttons of the selected content.</remarks>
	_AccessibleElement _IAccessibleControl._GetAccessibleElement()
	{
		bool rightToLeft = TextDirection.IsRightToLeft(this);
		_AccessibleElement rval = new(this, _AccessibleRole.TAB_LIST, null) { _Enabled = Enabled, _Bounds = new RectangleF(0f, 0f, Width, Height) };

		_Layout();
		for(int i = 0; (i < _Tabs.Count) && (i < _Group._Items.Count); i++)
		{
			_DockItem item = _Group._Items[i];
			rval._Children.Add(new _AccessibleElement(item, _AccessibleRole.TAB, item._Title)
							   {
								   _Selectable = true,
								   _Selected = (item == _Group._Selected),
								   _Showing = (_Tabs[i].Width > 0f),
								   _Bounds = _Mirroring._Rectangle(_Tabs[i], Width, rightToLeft),
								   _Select = () => _Dock._Select(item)
							   });
		}

		if(_ListBounds is RectangleF list)
		{
			rval._Children.Add(new _AccessibleElement(_ListKey, _AccessibleRole.BUTTON, DockPanelTexts.ShowAll) { _Bounds = _Mirroring._Rectangle(list, Width, rightToLeft), _Invoke = _ShowList });
		}

		foreach((DockButton Button, RectangleF Bounds) i in _Buttons)
		{
			DockButton button = i.Button;
			Action click = ((button == _PinButton) ? () => _Dock._ToggleAutoHide(_Group) : () => { if(_Group._Selected is _DockItem item) { _Dock._ClickButton(item, button); } });

			rval._Children.Add(new _AccessibleElement(button, (button.Checkable ? _AccessibleRole.CHECK_BOX : _AccessibleRole.BUTTON), (button.ToolTip ?? button.Id))
							   {
								   _Enabled = button.Enabled,
								   _Checkable = button.Checkable,
								   _Checked = button.Checked,
								   _Bounds = _Mirroring._Rectangle(i.Bounds, Width, rightToLeft),
								   _Invoke = (button.Checkable ? null : click),
								   _Toggle = (button.Checkable ? click : null)
							   });
		}

		return rval;
	}
}
