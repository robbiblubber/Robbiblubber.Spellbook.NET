namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements the strip at an edge of a dock panel that shows the tabs of the panes hidden at that edge.</summary>
/// <remarks>Pointing at a tab slides the pane out, clicking it slides it out and activates it. The tabs of the left and right edge are
///          drawn vertically.</remarks>
internal sealed class _DockAutoHideStrip: Drawable, _IAccessibleControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Padding of a tab along the strip.</summary>
	private const int _TAB_PADDING = 8;

	/// <summary>Padding across the strip.</summary>
	private const int _PADDING = 5;

	/// <summary>Size of an icon.</summary>
	private const int _ICON_SIZE = 16;

	/// <summary>Gap between the icon and the title.</summary>
	private const int _GAP = 5;

	/// <summary>Gap between the tabs of two groups.</summary>
	private const int _GROUP_GAP = 12;

	/// <summary>Space before the first tab.</summary>
	private const int _START = 4;

	/// <summary>Thickness of the marker of a tab.</summary>
	private const int _MARKER = 3;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Tabs, as calculated by the last layout.</summary>
	private readonly List<(_DockItem Item, RectangleF Bounds)> _Tabs = new();

	/// <summary>Item under the mouse, NULL if there is none.</summary>
	private _DockItem? _HotItem = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="dock">Dock panel.</param>
	/// <param name="edge">Edge.</param>
	internal _DockAutoHideStrip(DockPanel dock, DockArea edge): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		_Dock = dock;
		_Edge = edge;
		Visible = false;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the font of the tabs.</summary>
	private static Font _Font
	{
		get { return SystemFonts.Default(); }
	}


	/// <summary>Gets if the tabs run from top to bottom.</summary>
	private bool _Vertical
	{
		get { return ((_Edge == DockArea.LEFT) || (_Edge == DockArea.RIGHT)); }
	}


	/// <summary>Gets if the strip is mirrored.</summary>
	/// <remarks>Horizontal strips run from right to left if the strip is displayed from right to left; vertical strips are not
	///          mirrored.</remarks>
	private bool _Mirrored
	{
		get { return (!_Vertical && TextDirection.IsRightToLeft(this)); }
	}


	/// <summary>Gets the thickness of the strip.</summary>
	private int _Thickness
	{
		get { return (int) Math.Ceiling(Math.Max(_Font.LineHeight, _ICON_SIZE)) + (_PADDING * 2); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Calculates the bounds of the tabs.</summary>
	private void _Layout()
	{
		_Tabs.Clear();
		float position = _START;
		float thickness = _Thickness;

		foreach(_DockGroup i in _Dock._GetAutoHidden(_Edge))
		{
			foreach(_DockItem j in i._Items)
			{
				float length = (float) Math.Ceiling((_TAB_PADDING * 2) + _ControlRenderer._MeasureText(_Font, j._Title).Width + ((j._Form.Icon is null) ? 0 : (_ICON_SIZE + _GAP)));
				_Tabs.Add((j, _Vertical ? new RectangleF(0f, position, thickness, length) : new RectangleF(position, 0f, length, thickness)));
				position += length;
			}
			position += _GROUP_GAP;
		}
	}


	/// <summary>Returns the item at a position.</summary>
	/// <param name="location">Position.</param>
	/// <returns>Returns the item, NULL if there is none.</returns>
	private _DockItem? _HitTest(PointF location)
	{
		foreach((_DockItem Item, RectangleF Bounds) i in _Tabs)
		{
			if(i.Bounds.Contains(location)) { return i.Item; }
		}
		return null;
	}


	/// <summary>Sets the item under the mouse.</summary>
	/// <param name="item">Item, NULL for none.</param>
	private void _SetHot(_DockItem? item)
	{
		if(item == _HotItem) { return; }

		_HotItem = item;
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the dock panel.</summary>
	internal DockPanel _Dock
	{
		get;
	}


	/// <summary>Gets the edge.</summary>
	internal DockArea _Edge
	{
		get;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Updates the strip after panes have been hidden or restored.</summary>
	internal void _Update()
	{
		bool visible = _Dock._GetAutoHidden(_Edge).Any();
		if(visible)
		{
			Size size = (_Vertical ? new Size(_Thickness, -1) : new Size(-1, _Thickness));
			if(Size != size) { Size = size; }
		}
		if(Visible != visible) { Visible = visible; }

		_Layout();
		Invalidate();
	}


	/// <summary>Returns the bounds of the tab of an item in screen coordinates.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns the bounds, NULL if the strip does not show the item.</returns>
	internal RectangleF? _GetScreenBounds(_DockItem item)
	{
		if(!Visible) { return null; }

		foreach((_DockItem Item, RectangleF Bounds) i in _Tabs)
		{
			if(i.Item == item)
			{
				RectangleF bounds = _Mirroring._Rectangle(i.Bounds, Width, _Mirrored);
				return new RectangleF(PointToScreen(bounds.Location), bounds.Size);
			}
		}
		return null;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Drawable                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		DockPanelColors colors = _Dock.Colors;
		_DockItem? shown = _Dock._SlideItem;
		bool mirrored = _Mirrored;

		_Layout();
		g.Clear(colors._Get(DockPanelColors._Slot.BACK_COLOR));
		_Mirroring._Begin(g, Width, mirrored);

		foreach((_DockItem Item, RectangleF Bounds) i in _Tabs)
		{
			RectangleF tab = i.Bounds;
			bool active = (i.Item == shown);

			if(active || (i.Item == _HotItem)) { g.FillRectangle(colors._Get(DockPanelColors._Slot.HOT_TAB_BACK_COLOR), tab); }

			Color marker = colors._Get(active ? DockPanelColors._Slot.ACCENT_COLOR : DockPanelColors._Slot.BORDER_COLOR);
			switch(_Edge)
			{
				case DockArea.LEFT: g.FillRectangle(marker, tab.Right - _MARKER, tab.Top + 1f, _MARKER, tab.Height - 2f); break;
				case DockArea.RIGHT: g.FillRectangle(marker, tab.Left, tab.Top + 1f, _MARKER, tab.Height - 2f); break;
				case DockArea.TOP: g.FillRectangle(marker, tab.Left + 1f, tab.Bottom - _MARKER, tab.Width - 2f, _MARKER); break;
				default: g.FillRectangle(marker, tab.Left + 1f, tab.Top, tab.Width - 2f, _MARKER); break;
			}

			Color text = colors._Get(active ? DockPanelColors._Slot.ACTIVE_TAB_TEXT_COLOR : DockPanelColors._Slot.TAB_TEXT_COLOR);
			SizeF size = _ControlRenderer._MeasureText(_Font, i.Item._Title);
			float along = _TAB_PADDING;

			if(i.Item._Form.Icon is Icon icon)
			{
				Image image = ThemeImages.Resolve(icon, colors.EffectiveTheme, i.Item._Form);
				if(_Vertical)
				{
					g.DrawImage(image, tab.Left + ((tab.Width - _ICON_SIZE) / 2f), tab.Top + along, _ICON_SIZE, _ICON_SIZE);
				}
				else { _Mirroring._DrawImage(g, mirrored, image, new RectangleF(tab.Left + along, tab.Top + ((tab.Height - _ICON_SIZE) / 2f), _ICON_SIZE, _ICON_SIZE)); }
				along += _ICON_SIZE + _GAP;
			}

			if(_Vertical)
			{
				g.SaveTransform();
				g.TranslateTransform(tab.Left + ((tab.Width + size.Height) / 2f), tab.Top + along);
				g.RotateTransform(90f);
				g.DrawText(_Font, text, 0f, 0f, i.Item._Title);
				g.RestoreTransform();
			}
			else { _Mirroring._DrawText(g, mirrored, _Font, text, tab.Left + along, tab.Top + ((tab.Height - size.Height) / 2f), i.Item._Title); }
		}
		_Mirroring._End(g, mirrored);

		Accessibility._Update(this);
	}


	/// <inheritdoc/>
	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);

		_DockItem? item = _HitTest(_Mirroring._Point(e.Location, Width, _Mirrored));
		_SetHot(item);
		if(item is not null) { _Dock._HoverAutoHide(item); }
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if(e.Buttons != MouseButtons.Primary) { return; }
		if(_HitTest(_Mirroring._Point(e.Location, Width, _Mirrored)) is not _DockItem item)
		{
			_Dock._CloseSlide();
			return;
		}

		_Dock._ClickAutoHide(item);
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseLeave(MouseEventArgs e)
	{
		base.OnMouseLeave(e);
		_SetHot(null);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] _IAccessibleControl                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>The strip exposes the tabs of the hidden contents; a tab is selected while its content slides in.</remarks>
	_AccessibleElement _IAccessibleControl._GetAccessibleElement()
	{
		bool mirrored = _Mirrored;
		_DockItem? shown = _Dock._SlideItem;
		_AccessibleElement rval = new(this, _AccessibleRole.TAB_LIST, null) { _Enabled = Enabled, _Bounds = new RectangleF(0f, 0f, Width, Height) };

		_Layout();
		foreach((_DockItem Item, RectangleF Bounds) i in _Tabs)
		{
			_DockItem item = i.Item;
			rval._Children.Add(new _AccessibleElement(item, _AccessibleRole.TAB, item._Title)
							   {
								   _Selectable = true, _Selected = (item == shown), _Bounds = _Mirroring._Rectangle(i.Bounds, Width, mirrored), _Select = () => _Dock._ClickAutoHide(item)
							   });
		}

		return rval;
	}
}
