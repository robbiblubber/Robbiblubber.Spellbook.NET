namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements a panel that arranges forms in docked panes, document tabs and floating windows.</summary>
/// <remarks><para>Any <see cref="Form"/> can be shown in a dock panel. The panel takes the content of the form and shows it in a tab;
///          the tab uses the title and the icon of the form. An optional <see cref="DockableAttribute"/> on the form class defines
///          where the form is shown by default and how the user can handle it.</para>
///          <para>The user can drag tabs to the edges of the panel, to the sides of other panes, into other tab groups and out of the
///          panel into floating windows; a floating window is the form itself. Dragging a floating window over the panel docks it
///          again.</para>
///          <code>DockPanel dock = new();
///dock.Show(new ExplorerPane());                       // [Dockable(DockArea.LEFT)]
///dock.Show(new EditorForm("readme.md"));              // document
///dock.Show(new OutputPane(), DockArea.BOTTOM);</code></remarks>
public class DockPanel: Panel, IThemedControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Default size of a pane at an edge.</summary>
	private const int _DEFAULT_SIZE = 240;

	/// <summary>Minimum size of a group that slides out.</summary>
	private const int _MIN_SLIDE = 80;

	/// <summary>Number of timer ticks before a group slides out when the mouse points at its tab.</summary>
	private const int _HOVER_TICKS = 6;

	/// <summary>Number of timer ticks before a group slides back when the mouse has left it.</summary>
	private const int _AWAY_TICKS = 12;

	/// <summary>Number of timer ticks before a group that has been slid out by a click slides back when its window has lost the
	///          focus.</summary>
	private const int _LOST_TICKS = 4;

	/// <summary>Width of the zones at the edges of the panel that dock a pane at the edge.</summary>
	private const float _EDGE_ZONE = 28f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Items.</summary>
	private readonly List<_DockItem> _Items = new();

	/// <summary>Splitters of the current layout and their nodes.</summary>
	private readonly List<(Splitter Control, _DockSplit Node)> _Splitters = new();

	/// <summary>Root node of the layout tree.</summary>
	private _DockNode _Root;

	/// <summary>Active item.</summary>
	private _DockItem? _Active = null;

	/// <summary>Item that is being dragged.</summary>
	private _DockItem? _Dragged = null;

	/// <summary>Current drop target.</summary>
	private _DockTarget? _Target = null;

	/// <summary>Preview window.</summary>
	private _DockHint? _Hint = null;

	/// <summary>Timer that watches the mouse while a floating window is moved.</summary>
	private UITimer? _FloatTimer = null;

	/// <summary>Space of the dock panel.</summary>
	private DockSpace? _Space = null;

	/// <summary>Floating windows.</summary>
	private readonly List<_DockFloat> _Floats = new();

	/// <summary>Places of closed panes that are shown there again, by the identifier of the pane.</summary>
	private readonly Dictionary<string, _DockPlace> _Places = new();

	/// <summary>Floating window that is being moved.</summary>
	private _DockFloat? _MovedFloat = null;

	/// <summary>Timer that watches the titles of the forms.</summary>
	private readonly UITimer _TitleTimer;

	/// <summary>Timer that sets the positions of new splitters once they have their size.</summary>
	private readonly UITimer _PositionTimer;

	/// <summary>Number of times the position timer has elapsed since the layout has been built.</summary>
	private int _PositionTicks = 0;

	/// <summary>Determines if a floating window is being moved by the dock panel.</summary>
	private bool _Placing = false;

	/// <summary>Groups that are hidden at the edges.</summary>
	private readonly List<_DockGroup> _AutoHidden = new();

	/// <summary>Strips that show the tabs of the hidden groups, by edge.</summary>
	private readonly Dictionary<DockArea, _DockAutoHideStrip> _Strips = new();

	/// <summary>Panel that holds the docked panes, between the strips.</summary>
	private readonly Panel _MainHost = new();

	/// <summary>Window in which hidden groups slide out, NULL if it has not been created yet.</summary>
	private _DockSlide? _Slide = null;

	/// <summary>Determines if the slid out group stays until the user clicks elsewhere.</summary>
	private bool _SlideSticky = false;

	/// <summary>Number of timer ticks the mouse has been outside the slid out group.</summary>
	private int _SlideAway = 0;

	/// <summary>Number of timer ticks since the slid out group has lost the focus, 0 if it has not.</summary>
	private int _SlideLost = 0;

	/// <summary>Hidden item the mouse points at, NULL if there is none.</summary>
	private _DockItem? _HoverItem = null;

	/// <summary>Number of timer ticks the mouse has pointed at the hidden item.</summary>
	private int _HoverTicks = 0;

	/// <summary>Timer that watches the mouse while a hidden group slides out.</summary>
	private readonly UITimer _SlideTimer;

	/// <summary>Determines if the layout has changed before the dock panel has been loaded.</summary>
	private bool _Deferred = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public DockPanel()
	{
		Colors = new DockPanelColors();
		Colors.Changed += _Colors_Changed;

		_Root = new _DockGroup(DockArea.DOCUMENT);
		_ActiveGroup = (_DockGroup) _Root;

		_TitleTimer = new UITimer() { Interval = 0.5 };
		_TitleTimer.Elapsed += _TitleTimer_Elapsed;

		_PositionTimer = new UITimer() { Interval = 0.02 };
		_PositionTimer.Elapsed += _PositionTimer_Elapsed;

		_SlideTimer = new UITimer() { Interval = 0.05 };
		_SlideTimer.Elapsed += _SlideTimer_Elapsed;

		foreach(DockArea i in new[] { DockArea.LEFT, DockArea.RIGHT, DockArea.TOP, DockArea.BOTTOM }) { _Strips[i] = new _DockAutoHideStrip(this, i); }

		TableLayout middle = new() { Spacing = new Size(0, 0), Padding = new Padding(0) };
		middle.Rows.Add(new TableRow(_Strips[DockArea.LEFT], new TableCell(_MainHost, true), _Strips[DockArea.RIGHT]));

		TableLayout frame = new() { Spacing = new Size(0, 0), Padding = new Padding(0) };
		frame.Rows.Add(new TableRow(_Strips[DockArea.TOP]));
		frame.Rows.Add(new TableRow(middle) { ScaleHeight = true });
		frame.Rows.Add(new TableRow(_Strips[DockArea.BOTTOM]));
		Content = frame;

		_UpdateColors();
		_Rebuild();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the item of a form.</summary>
	/// <param name="form">Form.</param>
	/// <returns>Returns the item, NULL if the form has not been shown in this dock panel.</returns>
	private _DockItem? _GetItem(Form form)
	{
		return _Items.FirstOrDefault(m => m._Form == form);
	}


	/// <summary>Returns the item of a form and creates it if necessary.</summary>
	/// <param name="form">Form.</param>
	/// <returns>Returns the item.</returns>
	private _DockItem _GetOrCreateItem(Form form)
	{
		_DockItem? rval = _GetItem(form);
		if(rval is not null) { return rval; }

		rval = new _DockItem(form) { _Owner = this };
		foreach(DockButton i in rval._Buttons) { i._Changed += _Button_Changed; }
		_Items.Add(rval);

		return rval;
	}


	/// <summary>Returns all groups of the layout tree.</summary>
	/// <param name="node">Node to start with.</param>
	/// <returns>Returns the groups.</returns>
	private static IEnumerable<_DockGroup> _GetGroups(_DockNode node)
	{
		if(node is _DockGroup group)
		{
			yield return group;
		}
		else if(node is _DockSplit split)
		{
			foreach(_DockGroup i in _GetGroups(split._First)) { yield return i; }
			foreach(_DockGroup i in _GetGroups(split._Second)) { yield return i; }
		}
	}


	/// <summary>Returns the document group where new documents are shown.</summary>
	/// <returns>Returns the group.</returns>
	private _DockGroup _GetDocumentGroup()
	{
		if((_ActiveGroup is not null) && _ActiveGroup._IsDocument && (_ActiveGroup._Parent is not null || _ActiveGroup == _Root)) { return _ActiveGroup; }

		_DockGroup? rval = _GetGroups(_Root).FirstOrDefault(m => m._IsDocument);
		if(rval is null)
		{
			rval = new _DockGroup(DockArea.DOCUMENT);
			_InsertAtEdge(rval, DockArea.RIGHT, -1);
		}
		return rval;
	}


	/// <summary>Inserts a group at an edge of the dock panel.</summary>
	/// <param name="group">Group.</param>
	/// <param name="edge">Edge.</param>
	/// <param name="size">Size of the group in pixels, -1 to divide the space equally.</param>
	private void _InsertAtEdge(_DockGroup group, DockArea edge, int size)
	{
		Orientation orientation = (((edge == DockArea.LEFT) || (edge == DockArea.RIGHT)) ? Orientation.Horizontal : Orientation.Vertical);
		bool first = ((edge == DockArea.LEFT) || (edge == DockArea.TOP));
		_DockNode root = _Root;

		_Root = (first ? new _DockSplit(orientation, group, root, ((size < 0) ? -1 : 0), ((size < 0) ? 0.5 : size)) :
						 new _DockSplit(orientation, root, group, ((size < 0) ? -1 : 1), ((size < 0) ? 0.5 : size)));
		_Root._Parent = null;
	}


	/// <summary>Inserts a group at a side of another group.</summary>
	/// <param name="group">Group.</param>
	/// <param name="target">Target group.</param>
	/// <param name="side">Side.</param>
	private void _InsertAtSide(_DockGroup group, _DockGroup target, DockArea side)
	{
		Orientation orientation = (((side == DockArea.LEFT) || (side == DockArea.RIGHT)) ? Orientation.Horizontal : Orientation.Vertical);
		bool first = ((side == DockArea.LEFT) || (side == DockArea.TOP));
		_DockSplit? parent = target._Parent;

		_DockSplit split;
		if(target._IsDocument == group._IsDocument)
		{
			split = new _DockSplit(orientation, (first ? group : target), (first ? target : group), -1, 0.5);
		}
		else
		{
			split = new _DockSplit(orientation, (first ? group : target), (first ? target : group), (first ? 0 : 1), _DEFAULT_SIZE);
		}

		if(parent is null)
		{
			_Root = split;
		}
		else
		{
			parent._Replace(target, split);
			split._Parent = parent;
		}
		target._Parent = split;
	}


	/// <summary>Adds an item to a group.</summary>
	/// <param name="item">Item.</param>
	/// <param name="group">Group.</param>
	private static void _AddToGroup(_DockItem item, _DockGroup group)
	{
		group._Items.Add(item);
		group._Selected = item;
		item._Group = group;
	}


	/// <summary>Removes an item from its group and removes the group from the layout tree when it becomes empty.</summary>
	/// <param name="item">Item.</param>
	private void _RemoveFromGroup(_DockItem item)
	{
		_DockGroup? group = item._Group;
		if(group is null) { return; }

		if(group._View is not null) { item._LastSize = group._View.Size; }
		int index = group._Items.IndexOf(item);
		group._Items.Remove(item);
		item._Group = null;
		if(item._Content.Parent is not null) { item._Content.Detach(); }

		if(group._Selected == item)
		{
			group._Selected = ((group._Items.Count == 0) ? null : group._Items[Math.Min(index, group._Items.Count - 1)]);
		}

		if(group._Float is _DockFloat floating)
		{
			if(group._Items.Count > 0)
			{
				floating._Sync();
			}
			else { _CloseFloat(floating); }
			return;
		}

		if(group._AutoHide)
		{
			if(group._Items.Count == 0)
			{
				if(_Slide?._Group == group) { _HideSlide(); }
				_AutoHidden.Remove(group);
				group._AutoHide = false;
				if(_ActiveGroup == group) { _ActiveGroup = _GetGroups(_Root).FirstOrDefault(m => m._IsDocument); }
			}
			else { group._View?._Update(); }
			_UpdateStrips();
			return;
		}

		if(group._Items.Count > 0) { return; }
		if(group._IsDocument && (_GetGroups(_Root).Count(m => m._IsDocument) == 1)) { return; }

		_RemoveNode(group);
		if(_ActiveGroup == group) { _ActiveGroup = _GetGroups(_Root).FirstOrDefault(m => m._IsDocument); }
	}


	/// <summary>Removes a group from the layout tree.</summary>
	/// <param name="group">Group.</param>
	/// <remarks>The sibling of the group takes the place of their split.</remarks>
	private void _RemoveNode(_DockGroup group)
	{
		_DockSplit? parent = group._Parent;
		if(parent is null)
		{
			if(group == _Root) { _Root = new _DockGroup(DockArea.DOCUMENT); }
			return;
		}

		_DockNode sibling = parent._GetSibling(group);
		if(parent._Parent is null)
		{
			_Root = sibling;
			sibling._Parent = null;
		}
		else
		{
			parent._Parent._Replace(parent, sibling);
		}
		group._Parent = null;
	}


	/// <summary>Returns if a node is part of the layout tree.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns TRUE if the node is part of the tree, otherwise returns FALSE.</returns>
	private bool _InTree(_DockNode node)
	{
		_DockNode current = node;
		while(current._Parent is not null) { current = current._Parent; }

		return (current == _Root);
	}


	/// <summary>Takes over the positions of the splitters into the layout tree.</summary>
	/// <remarks>Splitters that have not been laid out yet are left out, because their position is not valid. GTK reports a size of 1
	///          for them. The same applies to splitters whose positions are still waiting to be set.</remarks>
	private void _SyncPositions()
	{
		if(_PositionTimer.Started) { return; }

		foreach((Splitter Control, _DockSplit Node) i in _Splitters)
		{
			if(i.Control.Loaded && (i.Control.Width > 1) && (i.Control.Height > 1)) { i.Node._Position = i.Control.RelativePosition; }
		}
	}


	/// <summary>Hides a group at its edge.</summary>
	/// <param name="group">Group.</param>
	private void _AutoHideGroup(_DockGroup group)
	{
		if(!group._CanAutoHide || group._AutoHide || (group._Parent is null)) { return; }

		_SyncPositions();
		DockArea edge = group._Area;
		Size size = (group._View?.Size ?? Size.Empty);
		int extent = (((edge == DockArea.LEFT) || (edge == DockArea.RIGHT)) ? size.Width : size.Height);

		_DockSplit parent = group._Parent;
		group._RestoreSibling = parent._GetSibling(group);
		group._RestoreSplit = parent;
		_RemoveNode(group);

		group._AutoHide = true;
		group._HiddenSize = ((extent > 0) ? extent : _DEFAULT_SIZE);
		_AutoHidden.Add(group);
		if(_ActiveGroup == group) { _ActiveGroup = _GetGroups(_Root).FirstOrDefault(m => m._IsDocument); }

		_Rebuild();
		_UpdateStrips();
	}


	/// <summary>Restores a hidden group to the place it has been hidden from, or to its edge.</summary>
	/// <param name="group">Group.</param>
	private void _RestoreGroup(_DockGroup group)
	{
		if(!group._AutoHide) { return; }

		if(_Slide?._Group == group) { _HideSlide(); }
		_AutoHidden.Remove(group);
		group._AutoHide = false;

		if((group._RestoreSibling is _DockNode sibling) && (group._RestoreSplit is _DockSplit old) && _InTree(sibling))
		{
			bool first = (old._First == group);
			_DockSplit? parent = sibling._Parent;
			_DockSplit split = new(old._Orientation, (first ? group : sibling), (first ? sibling : group), old._Fixed, old._Position);

			if(parent is null)
			{
				_Root = split;
			}
			else
			{
				parent._Replace(sibling, split);
				split._Parent = parent;
			}
			sibling._Parent = split;
		}
		else { _InsertAtEdge(group, group._Area, group._HiddenSize); }

		group._RestoreSibling = null;
		group._RestoreSplit = null;

		_Rebuild();
		_UpdateStrips();
		if(group._Selected is _DockItem selected) { _Select(selected); }
	}


	/// <summary>Shows an item hidden at the edge of its area.</summary>
	/// <param name="item">Item.</param>
	/// <param name="area">Edge.</param>
	private void _ShowHidden(_DockItem item, DockArea area)
	{
		_RemoveFromGroup(item);

		_DockGroup group = new(area) { _AutoHide = true, _HiddenSize = _GetSize(item) };
		_AddToGroup(item, group);
		_AutoHidden.Add(group);

		_Rebuild();
		_UpdateStrips();
	}


	/// <summary>Updates the strips of the hidden groups.</summary>
	private void _UpdateStrips()
	{
		foreach(_DockAutoHideStrip i in _Strips.Values) { i._Update(); }
	}


	/// <summary>Returns the bounds of the slid out group in screen coordinates.</summary>
	/// <param name="group">Group.</param>
	/// <returns>Returns the bounds.</returns>
	private Rectangle _GetSlideBounds(_DockGroup group)
	{
		RectangleF center = _GetScreenBounds(_MainHost);
		bool vertical = ((group._Area == DockArea.LEFT) || (group._Area == DockArea.RIGHT));
		float limit = (vertical ? center.Width : center.Height) - 40f;
		float size = Math.Max(Math.Min(group._HiddenSize, limit), Math.Min(_MIN_SLIDE, limit));

		RectangleF rval = group._Area switch
		{
			DockArea.LEFT => new RectangleF(center.Left, center.Top, size, center.Height),
			DockArea.RIGHT => new RectangleF(center.Right - size, center.Top, size, center.Height),
			DockArea.TOP => new RectangleF(center.Left, center.Top, center.Width, size),
			_ => new RectangleF(center.Left, center.Bottom - size, center.Width, size)
		};
		return Rectangle.Round(rval);
	}


	/// <summary>Slides out a hidden group.</summary>
	/// <param name="group">Group.</param>
	/// <param name="item">Item to show.</param>
	/// <param name="sticky">Determines if the group stays until the user clicks elsewhere.</param>
	private void _ShowSlide(_DockGroup group, _DockItem item, bool sticky)
	{
		_HoverItem = null;
		group._Selected = item;

		_DockGroupView view = _GetView(group);
		if(_Slide is null)
		{
			_Slide = new _DockSlide(this);
			_Slide.LostFocus += _Slide_LostFocus;
		}
		bool changed = ((_Slide._Group != group) || !_Slide.Visible);

		if(_Slide._Group != group) { _Slide._SetGroup(group, view); }
		view._Update();
		_SlideSticky = ((changed ? false : _SlideSticky) || sticky);
		_SlideAway = 0;
		_SlideLost = 0;

		_Slide.Bounds = _GetSlideBounds(group);
		if(!_Slide.Visible)
		{
			_Slide.Owner = ParentWindow;
			_Slide.ShowActivated = sticky;
			_Slide.Show();
			if(ThemeManager._IsThemed(this, out Theme? theme)) { ThemeManager.Apply(_Slide, theme); }
		}
		else if(sticky) { _Slide.BringToFront(); }

		_SlideTimer.Start();
		foreach(_DockAutoHideStrip i in _Strips.Values) { i.Invalidate(); }
	}


	/// <summary>Hides the slid out group.</summary>
	private void _HideSlide()
	{
		if(_Slide is null) { return; }

		_DockGroup? group = _Slide._Group;
		if(_Slide.Visible) { _Slide.Visible = false; }
		_SlideSticky = false;
		_SlideAway = 0;
		_SlideLost = 0;
		if(_HoverItem is null) { _SlideTimer.Stop(); }

		if((group is not null) && (_ActiveGroup == group))
		{
			_ActiveGroup = _GetGroups(_Root).FirstOrDefault(m => m._IsDocument);
			_ActiveGroup?._View?._Strip.Invalidate();
		}
		foreach(_DockAutoHideStrip i in _Strips.Values) { i.Invalidate(); }
	}


	/// <summary>Returns if a position is over the slid out group or over the tab of its selected item.</summary>
	/// <param name="location">Position in screen coordinates.</param>
	/// <returns>Returns TRUE if the position is over the group or its tab, otherwise returns FALSE.</returns>
	private bool _IsOverSlide(PointF location)
	{
		if((_Slide is null) || !_Slide.Visible || (_Slide._Group is not _DockGroup group)) { return false; }
		if(((RectangleF) _Slide.Bounds).Contains(location)) { return true; }

		foreach(_DockItem i in group._Items)
		{
			if((_Strips[group._Area]._GetScreenBounds(i) is RectangleF tab) && tab.Contains(location)) { return true; }
		}
		return false;
	}


	/// <summary>Returns the view of a group and creates it if necessary.</summary>
	/// <param name="group">Group.</param>
	/// <returns>Returns the view.</returns>
	private _DockGroupView _GetView(_DockGroup group)
	{
		if(group._View is null)
		{
			group._View = new _DockGroupView(this, group);
			group._View._UpdateColors();
		}
		return group._View;
	}


	/// <summary>Creates the controls for a node of the layout tree.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns the control.</returns>
	private Control _Build(_DockNode node)
	{
		if(node is _DockGroup group) { return _GetView(group); }

		_DockSplit split = (_DockSplit) node;
		Splitter rval = new()
		{
			Orientation = split._Orientation,
			FixedPanel = ((split._Fixed == 0) ? SplitterFixedPanel.Panel1 : ((split._Fixed == 1) ? SplitterFixedPanel.Panel2 : SplitterFixedPanel.None)),
			Panel1 = _Build(split._First),
			Panel2 = _Build(split._Second)
		};
		if(!Loaded) { rval.RelativePosition = split._Position; }

		_Splitters.Add((rval, split));
		return rval;
	}


	/// <summary>Builds the controls of the layout, or defers it until the dock panel is loaded.</summary>
	private void _Rebuild()
	{
		if(Loaded)
		{
			_Layout();
		}
		else { _Deferred = true; }
	}


	/// <summary>Builds the controls of the layout.</summary>
	private void _Layout()
	{
		_Deferred = false;

		_SyncPositions();
		foreach((Splitter Control, _DockSplit Node) i in _Splitters)
		{
			i.Control.Panel1 = null;
			i.Control.Panel2 = null;
		}
		_Splitters.Clear();
		_MainHost.Content = null;

		foreach(_DockGroup i in _GetGroups(_Root))
		{
			_DockGroupView view = _GetView(i);
			if(view.Parent is not null) { view.Detach(); }
		}

		_MainHost.Content = _Build(_Root);
		foreach(_DockGroup i in _GetGroups(_Root)) { _GetView(i)._Update(); }
		_UpdateStrips();

		ThemeManager._Adopt(this);
		_UpdateTimer();

		if(Loaded)
		{
			_PositionTicks = 0;
			_PositionTimer.Start();
		}

	}


	/// <summary>Starts or stops the title timer.</summary>
	private void _UpdateTimer()
	{
		if(_Items.Count > 0)
		{
			_TitleTimer.Start();
		}
		else { _TitleTimer.Stop(); }
	}


	/// <summary>Updates the colors of the panel and its views.</summary>
	private void _UpdateColors()
	{
		BackgroundColor = Colors._Get(DockPanelColors._Slot.BACK_COLOR);
		foreach(_DockGroup i in _GetGroups(_Root)) { i._View?._UpdateColors(); }
		foreach(_DockGroup i in _AutoHidden) { i._View?._UpdateColors(); }
		foreach(_DockFloat i in _Floats) { i._View._UpdateColors(); }
		foreach(_DockAutoHideStrip i in _Strips.Values) { i.Invalidate(); }
		_Slide?._UpdateColors();
	}


	/// <summary>Returns the bounds of a control in screen coordinates.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the bounds.</returns>
	private static RectangleF _GetScreenBounds(Control control)
	{
		return new RectangleF(control.PointToScreen(PointF.Empty), control.Size);
	}


	/// <summary>Returns the drop target at a position.</summary>
	/// <param name="location">Position in screen coordinates.</param>
	/// <param name="item">Dragged item.</param>
	/// <param name="moved">Floating window that is being moved, NULL if a tab is dragged.</param>
	/// <returns>Returns the target, NULL if the position is outside of the dock panel and of its floating windows.</returns>
	private _DockTarget? _HitTest(PointF location, _DockItem item, _DockFloat? moved)
	{
		foreach(_DockFloat i in _Floats)
		{
			if((i == moved) || !i._Window.Visible) { continue; }

			RectangleF window = i._Window.Bounds;
			if(!window.Contains(location)) { continue; }

			if((i._Group == item._Group) && (moved is null)) { return new _DockTarget(this, i._Group, DockArea.FLOAT, RectangleF.Empty); }
			return new _DockTarget(this, i._Group, DockArea.DOCUMENT, window);
		}

		RectangleF bounds = _GetScreenBounds(this);
		if(!bounds.Contains(location)) { return null; }

		// A tab strip belongs to its group even within the edge zones: a tab that is released on the strip of its own group stays where
		// it is, and a tab released on another strip joins that group.
		foreach(_DockGroup i in _GetGroups(_Root))
		{
			if((i._View is null) || !i._View._Strip.Visible) { continue; }

			RectangleF view = _GetScreenBounds(i._View);
			if(!new RectangleF(view.Left, view.Top, view.Width, i._View._Strip.Height).Contains(location)) { continue; }

			if(i == item._Group) { return new _DockTarget(this, i, DockArea.FLOAT, RectangleF.Empty); }
			return new _DockTarget(this, i, DockArea.DOCUMENT, view);
		}

		float w = Math.Min(_DEFAULT_SIZE, bounds.Width / 3f);
		float h = Math.Min(_DEFAULT_SIZE, bounds.Height / 3f);

		if(location.X < bounds.Left + _EDGE_ZONE) { return new _DockTarget(this, null, DockArea.LEFT, new RectangleF(bounds.Left, bounds.Top, w, bounds.Height)); }
		if(location.X > bounds.Right - _EDGE_ZONE) { return new _DockTarget(this, null, DockArea.RIGHT, new RectangleF(bounds.Right - w, bounds.Top, w, bounds.Height)); }
		if(location.Y < bounds.Top + _EDGE_ZONE) { return new _DockTarget(this, null, DockArea.TOP, new RectangleF(bounds.Left, bounds.Top, bounds.Width, h)); }
		if(location.Y > bounds.Bottom - _EDGE_ZONE) { return new _DockTarget(this, null, DockArea.BOTTOM, new RectangleF(bounds.Left, bounds.Bottom - h, bounds.Width, h)); }

		foreach(_DockGroup i in _GetGroups(_Root))
		{
			if(i._View is null) { continue; }

			RectangleF view = _GetScreenBounds(i._View);
			if(!view.Contains(location)) { continue; }

			float strip = i._View._Strip.Height;
			RectangleF body = new(view.Left, view.Top + strip, view.Width, Math.Max(1f, view.Height - strip));
			DockArea side = DockArea.DOCUMENT;

			if(location.Y >= body.Top)
			{
				float fx = (location.X - body.Left) / body.Width;
				float fy = (location.Y - body.Top) / body.Height;
				float edge = Math.Min(Math.Min(fx, 1f - fx), Math.Min(fy, 1f - fy));

				if(edge < 0.25f)
				{
					if(edge == fx) { side = DockArea.LEFT; }
					else if(edge == (1f - fx)) { side = DockArea.RIGHT; }
					else if(edge == fy) { side = DockArea.TOP; }
					else { side = DockArea.BOTTOM; }
				}
			}

			if((i == item._Group) && ((side == DockArea.DOCUMENT) || (i._Items.Count == 1)))
			{
				return new _DockTarget(this, i, DockArea.FLOAT, RectangleF.Empty);
			}

			RectangleF preview = side switch
			{
				DockArea.LEFT => new RectangleF(view.Left, view.Top, view.Width / 2f, view.Height),
				DockArea.RIGHT => new RectangleF(view.Left + (view.Width / 2f), view.Top, view.Width / 2f, view.Height),
				DockArea.TOP => new RectangleF(view.Left, view.Top, view.Width, view.Height / 2f),
				DockArea.BOTTOM => new RectangleF(view.Left, view.Top + (view.Height / 2f), view.Width, view.Height / 2f),
				_ => view
			};
			return new _DockTarget(this, i, side, preview);
		}

		return new _DockTarget(this, null, DockArea.FLOAT, RectangleF.Empty);
	}


	/// <summary>Returns the dock panels that can receive panes from this dock panel.</summary>
	/// <returns>Returns this dock panel, followed by the other dock panels of its space.</returns>
	private IEnumerable<DockPanel> _GetPanels()
	{
		yield return this;
		if(Space is null) { yield break; }

		foreach(DockPanel i in Space.Panels)
		{
			if((i != this) && i.Loaded && i.Visible && !i.IsDisposed) { yield return i; }
		}
	}


	/// <summary>Returns the drop target at a position.</summary>
	/// <param name="location">Position in screen coordinates.</param>
	/// <param name="item">Dragged item.</param>
	/// <param name="moved">Floating window that is being moved, NULL if a tab is dragged.</param>
	/// <returns>Returns the target, NULL if the position is outside of all dock panels and floating windows. Targets that do not
	///          accept the item are returned as targets that do nothing.</returns>
	private _DockTarget? _GetTarget(PointF location, _DockItem item, _DockFloat? moved = null)
	{
		foreach(DockPanel i in _GetPanels())
		{
			_DockTarget? rval = i._HitTest(location, item, moved);
			if(rval is null) { continue; }

			if(rval._Side == DockArea.FLOAT) { return rval; }

			IEnumerable<_DockItem> items = ((moved is null) ? new _DockItem[] { item } : moved._Group._Items);
			if(!items.All(m => i._Accepts(m, rval, this))) { return new _DockTarget(i, rval._Group, DockArea.FLOAT, RectangleF.Empty); }
			return rval;
		}
		return null;
	}


	/// <summary>Returns the area where an item would be shown if it were dropped at a target.</summary>
	/// <param name="item">Item.</param>
	/// <param name="target">Target.</param>
	/// <returns>Returns the area.</returns>
	private static DockArea _GetResultArea(_DockItem item, _DockTarget target)
	{
		if(target._Group is null) { return target._Side; }
		if(target._Group._Float is not null) { return DockArea.FLOAT; }
		if(target._Side == DockArea.DOCUMENT) { return target._Group._Area; }
		if(target._Group._IsDocument && (item._Settings.Area != DockArea.DOCUMENT)) { return target._Side; }

		return target._Group._Area;
	}


	/// <summary>Returns if two scopes match.</summary>
	/// <param name="a">Scope.</param>
	/// <param name="b">Scope.</param>
	/// <returns>Returns TRUE if the scopes match, otherwise returns FALSE.</returns>
	private static bool _ScopesMatch(object? a, object? b)
	{
		return ((a == ANY_SCOPE) || (b == ANY_SCOPE) || Equals(a, b));
	}


	/// <summary>Returns if this dock panel accepts an item at a target.</summary>
	/// <param name="item">Item.</param>
	/// <param name="target">Target in this dock panel.</param>
	/// <param name="source">Dock panel the item comes from.</param>
	/// <returns>Returns TRUE if the target accepts the item, otherwise returns FALSE.</returns>
	private bool _Accepts(_DockItem item, _DockTarget target, DockPanel source)
	{
		DockArea area = _GetResultArea(item, target);
		if(!item._Allows(area)) { return false; }

		List<_DockItem> group = (((target._Group is not null) && ((target._Side == DockArea.DOCUMENT) || (target._Group._Float is not null))) ? target._Group._Items.Where(m => m != item).ToList() : new List<_DockItem>());
		if(!_ScopesMatch(item._EffectiveScope, Scope)) { return false; }
		if(group.Any(m => !_ScopesMatch(item._EffectiveScope, m._EffectiveScope))) { return false; }

		if(CanDrop is null) { return true; }

		DockDropEventArgs e = new(item._Form, source, area, group.Select(m => m._Form).ToList());
		CanDrop.Invoke(this, e);
		return !e.Cancel;
	}


	/// <summary>Releases an item that moves to another dock panel.</summary>
	/// <param name="item">Item.</param>
	private void _Release(_DockItem item)
	{
		_RemoveFromGroup(item);
		_Items.Remove(item);
		foreach(DockButton i in item._Buttons) { i._Changed -= _Button_Changed; }

		_Rebuild();
		if(_Active == item)
		{
			_Active = null;
			ActiveContentChanged?.Invoke(this, new DockContentEventArgs(null));
		}
	}


	/// <summary>Takes over an item from another dock panel.</summary>
	/// <param name="item">Item.</param>
	private void _Adopt(_DockItem item)
	{
		item._Owner = this;
		_Items.Add(item);
		foreach(DockButton i in item._Buttons) { i._Changed += _Button_Changed; }
	}


	/// <summary>Shows the preview of a drop target.</summary>
	/// <param name="location">Position of the mouse in screen coordinates.</param>
	/// <param name="item">Dragged item.</param>
	/// <param name="moved">Floating window that is being moved, NULL if a tab is dragged.</param>
	private void _ShowTarget(PointF location, _DockItem item, _DockFloat? moved)
	{
		_Target = _GetTarget(location, item, moved);
		bool floating = ((moved is not null) || (item._Floating && (item._Group!._Items.Count == 1)));
		_Hint ??= new _DockHint();

		RectangleF bounds;
		if(_Target is null)
		{
			bounds = (floating || !item._Allows(DockArea.FLOAT)) ? RectangleF.Empty : new RectangleF(location.X - 40f, location.Y - 12f, item._LastSize.Width, item._LastSize.Height);
		}
		else { bounds = _Target._Bounds; }

		if(bounds.IsEmpty)
		{
			_Hint._Hide();
		}
		else { _Hint._Show(bounds, Colors._Get(DockPanelColors._Slot.HINT_COLOR), ParentWindow); }
	}


	/// <summary>Docks an item at a target.</summary>
	/// <param name="item">Item.</param>
	/// <param name="target">Target.</param>
	private void _DockAt(_DockItem item, _DockTarget target)
	{
		if(target._Side == DockArea.FLOAT) { return; }
		if(target._Panel != this)
		{
			_Release(item);
			target._Panel._Adopt(item);
			target._Panel._DockAt(item, target);
			return;
		}

		_RemoveFromGroup(item);

		if(target._Group?._Float is _DockFloat floating)
		{
			_AddToGroup(item, target._Group);
			floating._Sync();
			_Rebuild();
			_Select(item);
			return;
		}

		if(target._Group is null)
		{
			_DockGroup group = new(target._Side);
			_AddToGroup(item, group);
			_InsertAtEdge(group, target._Side, _GetSize(item));
		}
		else if((target._Side == DockArea.DOCUMENT) && ((target._Group._Parent is not null) || (target._Group == _Root)))
		{
			_AddToGroup(item, target._Group);
		}
		else if(((target._Group._Parent is not null) || (target._Group == _Root)))
		{
			DockArea area = target._Group._Area;
			if(target._Group._IsDocument && (item._Settings.Area != DockArea.DOCUMENT)) { area = target._Side; }

			_DockGroup group = new(area);
			_AddToGroup(item, group);
			_InsertAtSide(group, target._Group, target._Side);
		}
		else
		{
			_AddToGroup(item, _GetDocumentGroup());
		}

		_Rebuild();
		_Select(item);
	}


	/// <summary>Returns the default size of an item at an edge.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns the size in pixels.</returns>
	private static int _GetSize(_DockItem item)
	{
		return ((item._Settings.Size > 0) ? item._Settings.Size : _DEFAULT_SIZE);
	}


	/// <summary>Shows an item in the area of its settings.</summary>
	/// <param name="item">Item.</param>
	/// <param name="area">Area.</param>
	private void _ShowIn(_DockItem item, DockArea area)
	{
		if(area == DockArea.FLOAT)
		{
			_Float(item, null);
			return;
		}

		_RemoveFromGroup(item);

		if(area == DockArea.DOCUMENT)
		{
			_AddToGroup(item, _GetDocumentGroup());
		}
		else
		{
			_DockGroup? group = _GetGroups(_Root).FirstOrDefault(m => m._Area == area);
			if(group is null)
			{
				group = new _DockGroup(area);
				_AddToGroup(item, group);
				_InsertAtEdge(group, area, _GetSize(item));
			}
			else { _AddToGroup(item, group); }
		}

		_Rebuild();
		_Select(item);
	}


	/// <summary>Returns the place where an item is shown.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns the place, NULL if the item is not shown.</returns>
	private static _DockPlace? _GetPlace(_DockItem item)
	{
		if(item._Group is not _DockGroup group) { return null; }
		if(group._Float is _DockFloat floating) { return new _DockPlace(DockArea.FLOAT) { _Bounds = floating._GetBounds() }; }

		Size size = (group._View?.Size ?? Size.Empty);
		int extent = (group._AutoHide ? group._HiddenSize : (((group._Area == DockArea.LEFT) || (group._Area == DockArea.RIGHT)) ? size.Width : size.Height));
		return new _DockPlace(group._Area) { _Size = ((extent > 1) ? extent : _GetSize(item)), _AutoHide = group._AutoHide };
	}


	/// <summary>Shows an item at a place.</summary>
	/// <param name="item">Item.</param>
	/// <param name="place">Place.</param>
	private void _ShowAt(_DockItem item, _DockPlace place)
	{
		if((place._Area == DockArea.FLOAT) && (place._Bounds.Width > 0) && (place._Bounds.Height > 0))
		{
			Rectangle bounds = WindowLayoutProvider._FitToScreen(place._Bounds, WindowLayoutProvider._GetWorkingAreas());

			item._LastSize = bounds.Size;
			_Float(item, bounds.Location);
			return;
		}
		if((place._Area == DockArea.FLOAT) || (place._Area == DockArea.DOCUMENT) || (!place._AutoHide && _GetGroups(_Root).Any(m => m._Area == place._Area)))
		{
			_ShowIn(item, place._Area);
			return;
		}

		_RemoveFromGroup(item);
		if(place._AutoHide)
		{
			_DockGroup? hidden = _AutoHidden.FirstOrDefault(m => m._Area == place._Area);

			if(hidden is null)
			{
				hidden = new _DockGroup(place._Area) { _AutoHide = true, _HiddenSize = place._Size };
				_AutoHidden.Add(hidden);
			}
			_AddToGroup(item, hidden);
		}
		else
		{
			_DockGroup group = new(place._Area);

			_AddToGroup(item, group);
			_InsertAtEdge(group, place._Area, place._Size);
		}

		_Rebuild();
		_UpdateStrips();
		if(Loaded || !place._AutoHide) { _Select(item); }
	}


	/// <summary>Removes an item from the dock panel.</summary>
	/// <param name="item">Item.</param>
	/// <param name="dispose">Determines if the form is disposed even if it is hidden on close.</param>
	private void _Remove(_DockItem item, bool dispose)
	{
		_DockGroup? group = item._Group;

		if(item._Settings.KeepPlace && (_GetPlace(item) is _DockPlace place)) { _Places[item._Id] = place; }
		_RemoveFromGroup(item);
		if(item._Content.Parent is not null) { item._Content.Detach(); }

		bool keep = (item._Settings.HideOnClose && !dispose);
		if(!keep) { _Items.Remove(item); }
		item._Form.Content = item._Content;

		_Rebuild();
		if(_Active == item)
		{
			_Active = null;
			if(group?._Selected is _DockItem next)
			{
				_Select(next);
			}
			else { ActiveContentChanged?.Invoke(this, new DockContentEventArgs(null)); }
		}

		ContentClosed?.Invoke(this, new DockContentEventArgs(item._Form));
		if(!keep) { item._Form.Dispose(); }
	}


	/// <summary>Writes a node of the layout tree.</summary>
	/// <param name="node">Node.</param>
	/// <param name="target">Target element.</param>
	/// <param name="getId">Function that returns the identifier of a form, NULL to leave the form out.</param>
	private static void _WriteNode(_DockNode node, DdnElement target, Func<_DockItem, string?> getId)
	{
		List<string> ids = new();
		int selected = -1;

		if(node is _DockSplit split)
		{
			target["type"] = "split";
			target["orientation"] = (int) split._Orientation;
			target["fixed"] = split._Fixed;
			target["position"] = split._Position;
			_WriteNode(split._First, target["first"], getId);
			_WriteNode(split._Second, target["second"], getId);
			return;
		}

		_DockGroup group = (_DockGroup) node;
		foreach(_DockItem i in group._Items)
		{
			if(getId(i) is not string id) { continue; }

			if(group._Selected == i) { selected = ids.Count; }
			ids.Add(id);
		}

		target["type"] = "group";
		target["area"] = (int) group._Area;
		target["selected"] = selected;
		target["items/length"] = ids.Count;
		for(int i = 0; i < ids.Count; i++) { target["items/[" + i.ToString() + "]"] = ids[i]; }
	}


	/// <summary>Saves the layout.</summary>
	/// <param name="target">Element that receives the layout.</param>
	/// <param name="getId">Function that returns the identifier of an item, NULL to leave the item out.</param>
	private void _SaveLayout(DdnElement target, Func<_DockItem, string?> getId)
	{
		List<KeyValuePair<string, _DockPlace>> places;

		ArgumentNullException.ThrowIfNull(target);

		_SyncPositions();
		target.Remove("root");
		target.Remove("places");
		target.Remove("floating");
		target.Remove("autohide");
		_WriteNode(_Root, target["root"], getId);

		target["autohide/length"] = _AutoHidden.Count;
		for(int i = 0; i < _AutoHidden.Count; i++)
		{
			DdnElement elm = target["autohide/[" + i.ToString() + "]"];
			elm["size"] = _AutoHidden[i]._HiddenSize;
			_WriteNode(_AutoHidden[i], elm["group"], getId);
		}

		target["floating/length"] = _Floats.Count;
		for(int i = 0; i < _Floats.Count; i++)
		{
			DdnElement elm = target["floating/[" + i.ToString() + "]"];
			Rectangle bounds = _Floats[i]._GetBounds();

			elm["x"] = bounds.X;
			elm["y"] = bounds.Y;
			elm["width"] = bounds.Width;
			elm["height"] = bounds.Height;
			_WriteNode(_Floats[i]._Group, elm["group"], getId);
		}

		/* places of panes that are shown are out of date */
		places = _Places.Where(m => !_Items.Any(n => (n._Id == m.Key) && (n._Group is not null))).OrderBy(m => m.Key, StringComparer.Ordinal).ToList();
		if(places.Count == 0) { return; }

		target["places/length"] = places.Count;
		for(int i = 0; i < places.Count; i++)
		{
			DdnElement elm = target["places/[" + i.ToString() + "]"];

			elm["id"] = places[i].Key;
			places[i].Value._Write(elm);
		}
	}


	/// <summary>Reads a node of the layout tree.</summary>
	/// <param name="source">Source element.</param>
	/// <param name="resolve">Function that returns the form for an identifier.</param>
	/// <returns>Returns the node, NULL if it is empty.</returns>
	private _DockNode? _ReadNode(DdnElement source, Func<string, Form?> resolve)
	{
		if((string) source["type"] == "split")
		{
			_DockNode? first = _ReadNode(source["first"], resolve);
			_DockNode? second = _ReadNode(source["second"], resolve);

			if((first is null) || (second is null)) { return (first ?? second); }
			return new _DockSplit((Orientation) (int) source["orientation"], first, second, source["fixed"], source["position"]);
		}

		_DockGroup group = new((DockArea) (int) source["area"]);
		int length = source["items/length"];
		int index = source["selected"];
		_DockItem? selected = null;

		for(int i = 0; i < length; i++)
		{
			_DockItem? item = _Resolve(source["items/[" + i.ToString() + "]"], resolve);
			if(item is null) { continue; }

			_AddToGroup(item, group);
			if(i == index) { selected = item; }
		}
		group._Selected = (selected ?? group._Items.FirstOrDefault());

		return (((group._Items.Count > 0) || group._IsDocument) ? group : null);
	}


	/// <summary>Returns the item for an identifier from a layout.</summary>
	/// <param name="id">Identifier.</param>
	/// <param name="resolve">Function that returns the form for an identifier.</param>
	/// <returns>Returns the item, NULL if the identifier could not be resolved.</returns>
	private _DockItem? _Resolve(string id, Func<string, Form?> resolve)
	{
		_DockItem? rval = _Items.FirstOrDefault(m => (m._Id == id) && (m._Group is null));
		if(rval is not null) { return rval; }

		Form? form = resolve(id);
		if(form is null) { return null; }

		rval = _GetOrCreateItem(form);
		_RemoveFromGroup(rval);
		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the active group.</summary>
	internal _DockGroup? _ActiveGroup
	{
		get; private set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the active group.</summary>
	/// <param name="group">Group.</param>
	internal void _SetActiveGroup(_DockGroup group)
	{
		if(_ActiveGroup == group) { return; }

		_DockGroup? old = _ActiveGroup;
		_ActiveGroup = group;
		old?._View?._Strip.Invalidate();
		group._View?._Strip.Invalidate();
		if((_Slide?._Group is _DockGroup slid) && (slid != group)) { _HideSlide(); }

		if(group._Selected is not null) { _Select(group._Selected); }
	}


	/// <summary>Selects an item.</summary>
	/// <param name="item">Item.</param>
	internal void _Select(_DockItem item)
	{
		if(item._Group is _DockGroup group)
		{
			if(group._AutoHide)
			{
				if((_Slide?._Group != group) || !_Slide.Visible || (group._Selected != item)) { _ShowSlide(group, item, true); }
			}
			else if((_Slide?._Group is not null) && _Slide.Visible) { _HideSlide(); }

			group._Selected = item;
			if(_ActiveGroup != group)
			{
				_DockGroup? old = _ActiveGroup;
				_ActiveGroup = group;
				old?._View?._Strip.Invalidate();
			}
			group._View?._Update();
			group._Float?._Sync();
		}

		if(_Active != item)
		{
			_Active = item;
			ActiveContentChanged?.Invoke(this, new DockContentEventArgs(item._Form));
		}
	}


	/// <summary>Closes an item if the application does not cancel it.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns TRUE if the item has been closed, otherwise returns FALSE.</returns>
	internal bool _CloseItem(_DockItem item)
	{
		DockContentClosingEventArgs e = new(item._Form);
		ContentClosing?.Invoke(this, e);
		if(e.Cancel) { return false; }

		_Remove(item, false);
		return true;
	}


	/// <summary>Closes the items of a group that the user can close.</summary>
	/// <param name="items">Items to close.</param>
	/// <param name="selected">Item that is selected first, so that it stays selected; NULL to keep the selection as long as possible.</param>
	/// <returns>Returns TRUE if all items have been closed, FALSE if the application has canceled closing one of them; the remaining
	///          items stay open in this case.</returns>
	internal bool _CloseItems(IEnumerable<_DockItem> items, _DockItem? selected)
	{
		List<_DockItem> closing = items.Where(m => m._Settings.Closeable).OrderBy(m => (m._Group?._Selected == m)).ToList();

		if(closing.Count == 0) { return true; }
		if((selected is not null) && closing.Any(m => m._Group?._Selected == m)) { _Select(selected); }

		foreach(_DockItem i in closing)
		{
			/* the application may have closed other panes together with one of them */
			if((i._Group is not null) && !_CloseItem(i)) { return false; }
		}
		return true;
	}


	/// <summary>Closes all items of the group of an item that the user can close.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns TRUE if all of them have been closed, FALSE if the application has canceled it.</returns>
	internal bool _CloseAll(_DockItem item)
	{
		return _CloseItems(item._Group?._Items ?? Enumerable.Empty<_DockItem>(), null);
	}


	/// <summary>Closes all other items of the group of an item that the user can close.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns TRUE if all of them have been closed, FALSE if the application has canceled it.</returns>
	internal bool _CloseOthers(_DockItem item)
	{
		return _CloseItems(item._Group?._Items.Where(m => m != item) ?? Enumerable.Empty<_DockItem>(), item);
	}


	/// <summary>Closes the items after an item in its group that the user can close.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns TRUE if all of them have been closed, FALSE if the application has canceled it.</returns>
	internal bool _CloseRight(_DockItem item)
	{
		return _CloseItems(item._Group?._Items.SkipWhile(m => m != item).Skip(1) ?? Enumerable.Empty<_DockItem>(), item);
	}


	/// <summary>Clicks a pane button.</summary>
	/// <param name="item">Item.</param>
	/// <param name="button">Button.</param>
	internal void _ClickButton(_DockItem item, DockButton button)
	{
		if(!(button.Enabled && button.Visible)) { return; }

		button._PerformClick();
		ButtonClick?.Invoke(this, new DockButtonEventArgs(item._Form, button));
	}


	/// <summary>Docks a floating item in the area of its settings.</summary>
	/// <param name="item">Item.</param>
	internal void _Dock(_DockItem item)
	{
		_ShowIn(item, ((item._Settings.Area == DockArea.FLOAT) ? DockArea.DOCUMENT : item._Settings.Area));
	}


	/// <summary>Moves an item to an edge or to the document area.</summary>
	/// <param name="item">Item.</param>
	/// <param name="area">Area.</param>
	internal void _MoveToEdge(_DockItem item, DockArea area)
	{
		_ShowIn(item, area);
	}


	/// <summary>Shows an item in a new floating window.</summary>
	/// <param name="item">Item.</param>
	/// <param name="location">Position of the window in screen coordinates, NULL to place it near the mouse.</param>
	internal void _Float(_DockItem item, PointF? location)
	{
		if(item._Floating && (item._Group!._Items.Count == 1)) { return; }

		_RemoveFromGroup(item);
		_Rebuild();

		_DockFloat floating = new(this);
		_Floats.Add(floating);
		_AddToGroup(item, floating._Group);

		PointF at = (location ?? (Mouse.Position - new SizeF(40f, 12f)));
		_Placing = true;
		floating._PlacedAt = Point.Round(at);
		floating._Window.Location = Point.Round(at);
		floating._Window.Size = item._LastSize;
		floating._Window.Closing += _FloatWindow_Closing;
		floating._Window.LocationChanged += _FloatWindow_LocationChanged;
		floating._Sync();
		if(Loaded) { _ShowFloat(floating); }
		_Placing = false;

		_Select(item);
	}


	/// <summary>Shows a floating window.</summary>
	/// <param name="floating">Floating window.</param>
	/// <remarks>Floating windows of a layout that is loaded before the window of the dock panel is shown are shown afterwards, because they
	///          need it as owner; otherwise they would disappear behind it.</remarks>
	private void _ShowFloat(_DockFloat floating)
	{
		bool placing = _Placing;

		_Placing = true;
		floating._Window.Owner ??= ParentWindow;
		floating._Window.Show();
		floating._Shown = true;
		_Placing = placing;

		if(ThemeManager._IsThemed(this, out Theme? theme)) { ThemeManager.Apply(floating._Window, theme); }
	}


	/// <summary>Shows the floating windows that have been created before the dock panel has been loaded.</summary>
	private void _ShowFloats()
	{
		if(IsDisposed || !Loaded) { return; }
		foreach(_DockFloat i in _Floats.Where(m => !m._Shown).ToList()) { _ShowFloat(i); }
	}


	/// <summary>Closes a floating window.</summary>
	/// <param name="floating">Floating window.</param>
	private void _CloseFloat(_DockFloat floating)
	{
		_Floats.Remove(floating);
		if(_MovedFloat == floating) { _MovedFloat = null; }

		floating._Window.Closing -= _FloatWindow_Closing;
		floating._Window.LocationChanged -= _FloatWindow_LocationChanged;
		if(floating._Closing) { return; }

		floating._Closing = true;
		floating._Window.Close();
	}


	/// <summary>Starts dragging an item.</summary>
	/// <param name="item">Item.</param>
	internal void _BeginDrag(_DockItem item)
	{
		_Dragged = item;
		if(item._Group?._View is _DockGroupView view) { item._LastSize = view.Size; }
	}


	/// <summary>Updates the drop target while an item is dragged.</summary>
	/// <param name="location">Position of the mouse in screen coordinates.</param>
	internal void _UpdateDrag(PointF location)
	{
		if(_Dragged is not null) { _ShowTarget(location, _Dragged, null); }
	}


	/// <summary>Returns the hidden groups of an edge.</summary>
	/// <param name="edge">Edge.</param>
	/// <returns>Returns the groups.</returns>
	internal IEnumerable<_DockGroup> _GetAutoHidden(DockArea edge)
	{
		return _AutoHidden.Where(m => m._Area == edge);
	}


	/// <summary>Gets the hidden item that is slid out, NULL if there is none.</summary>
	internal _DockItem? _SlideItem
	{
		get { return (((_Slide is not null) && _Slide.Visible) ? _Slide._Group?._Selected : null); }
	}


	/// <summary>Hides a group at its edge or restores it.</summary>
	/// <param name="group">Group.</param>
	internal void _ToggleAutoHide(_DockGroup group)
	{
		if(group._AutoHide)
		{
			_RestoreGroup(group);
		}
		else { _AutoHideGroup(group); }
	}


	/// <summary>Called when the mouse points at the tab of a hidden item.</summary>
	/// <param name="item">Item.</param>
	/// <remarks>The group slides out after a short delay, unless another group has been slid out by a click.</remarks>
	internal void _HoverAutoHide(_DockItem item)
	{
		if((_SlideItem == item) || (_HoverItem == item)) { return; }
		if(_SlideSticky && (_SlideItem is not null)) { return; }

		_HoverItem = item;
		_HoverTicks = 0;
		_SlideTimer.Start();
	}


	/// <summary>Called when the user clicks the tab of a hidden item.</summary>
	/// <param name="item">Item.</param>
	/// <remarks>The group slides out and stays until the user clicks elsewhere; a second click on the tab slides it back.</remarks>
	internal void _ClickAutoHide(_DockItem item)
	{
		if((item._Group is not _DockGroup group) || !group._AutoHide) { return; }

		if((_SlideItem == item) && _SlideSticky)
		{
			_HideSlide();
			return;
		}

		_ShowSlide(group, item, true);
		_Select(item);
	}


	/// <summary>Slides the slid out group back.</summary>
	internal void _CloseSlide()
	{
		_HideSlide();
	}


	/// <summary>Places the slid out group at its edge, after its size or the size of the dock panel has changed.</summary>
	internal void _PlaceSlide()
	{
		if((_Slide is null) || !_Slide.Visible || (_Slide._Group is not _DockGroup group)) { return; }

		Rectangle bounds = _GetSlideBounds(group);
		if(_Slide.Bounds != bounds) { _Slide.Bounds = bounds; }
	}


	/// <summary>Drops the dragged item.</summary>
	/// <param name="location">Position of the mouse in screen coordinates.</param>
	internal void _EndDrag(PointF location)
	{
		_DockItem? item = _Dragged;
		_Dragged = null;
		_Hint?._Hide();
		if(item is null) { return; }

		_DockTarget? target = _GetTarget(location, item);
		if(target is null)
		{
			if(item._Floating && (item._Group!._Items.Count == 1))
			{
				_DockFloat floating = item._Group._Float!;
				_Placing = true;
				floating._PlacedAt = Point.Round(location - new SizeF(40f, 12f));
				floating._Window.Location = floating._PlacedAt.Value;
				_Placing = false;
			}
			else if(item._Allows(DockArea.FLOAT)) { _Float(item, location - new SizeF(40f, 12f)); }
		}
		else { _DockAt(item, target); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static members                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Scope that matches every scope.</summary>
	/// <remarks>Panes with this scope can be combined with all panes and dropped into all dock panels of their space.</remarks>
	public static readonly object ANY_SCOPE = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the space that connects this dock panel with other dock panels, NULL if the panel is isolated.</summary>
	public DockSpace? Space
	{
		get { return _Space; }
		set
		{
			if(value == _Space) { return; }

			_Space?._Remove(this);
			_Space = value;
			_Space?._Add(this);
		}
	}


	/// <summary>Gets or sets the scope of the panes of this dock panel that have no scope of their own.</summary>
	/// <remarks>A pane can only be dropped where the scope matches: into a tab group whose panes have the same scope, or into a dock
	///          panel with the same scope. NULL matches NULL only; <see cref="ANY_SCOPE"/> matches every scope.</remarks>
	public object? Scope
	{
		get; set;
	} = null;


	/// <summary>Gets the colors of the dock panel.</summary>
	public DockPanelColors Colors
	{
		get;
	}


	/// <summary>Gets the forms that are shown in the dock panel.</summary>
	public IEnumerable<Form> Contents
	{
		get { return _Items.Where(m => m._Group is not null).Select(m => m._Form); }
	}


	/// <summary>Gets the forms that are shown in the document area.</summary>
	public IEnumerable<Form> Documents
	{
		get { return _Items.Where(m => m._Group?._IsDocument ?? false).Select(m => m._Form); }
	}


	/// <summary>Gets the active form, NULL if there is none.</summary>
	public Form? ActiveContent
	{
		get { return _Active?._Form; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the active form has changed.</summary>
	public event EventHandler<DockContentEventArgs>? ActiveContentChanged;

	/// <summary>Occurs when the user or the application is about to close a form.</summary>
	public event EventHandler<DockContentClosingEventArgs>? ContentClosing;

	/// <summary>Occurs when a form has been closed.</summary>
	public event EventHandler<DockContentEventArgs>? ContentClosed;

	/// <summary>Occurs while the user drags a pane over a drop position of this dock panel.</summary>
	/// <remarks>The event is raised for positions that the allowed areas and the scopes accept; it allows additional rules. It occurs
	///          often while the mouse moves, so handlers should be fast.</remarks>
	public event EventHandler<DockDropEventArgs>? CanDrop;

	/// <summary>Occurs when the user has clicked a pane button.</summary>
	/// <remarks>The event occurs after the method of the button has been called.</remarks>
	public event EventHandler<DockButtonEventArgs>? ButtonClick;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shows a form in the area that its <see cref="DockableAttribute"/> defines, or in the document area.</summary>
	/// <param name="form">Form.</param>
	/// <remarks>A form that is already shown is activated. A form with <see cref="DockableAttribute.KeepPlace"/> is shown where it has
	///          been closed.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public void Show(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);

		_DockItem? item = _GetItem(form);
		if((item is not null) && (item._Group is not null))
		{
			Activate(form);
			return;
		}

		item ??= _GetOrCreateItem(form);
		if(item._Settings.KeepPlace && _Places.TryGetValue(item._Id, out _DockPlace? place) && item._Allows(place._Area))
		{
			_ShowAt(item, place);
		}
		else if(item._Settings.AutoHide && item._Settings.AutoHidable && (item._Settings.Area is DockArea.LEFT or DockArea.RIGHT or DockArea.TOP or DockArea.BOTTOM))
		{
			_ShowHidden(item, item._Settings.Area);
		}
		else { _ShowIn(item, item._Settings.Area); }
	}


	/// <summary>Shows a form in an area.</summary>
	/// <param name="form">Form.</param>
	/// <param name="area">Area.</param>
	/// <remarks>A form that is already shown is moved to the area.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public void Show(Form form, DockArea area)
	{
		ArgumentNullException.ThrowIfNull(form);
		_ShowIn(_GetOrCreateItem(form), area);
	}


	/// <summary>Activates a form.</summary>
	/// <param name="form">Form.</param>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public void Activate(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);

		_DockItem? item = _GetItem(form);
		if(item is null) { return; }

		item._Group?._Float?._Window.BringToFront();
		_Select(item);
	}


	/// <summary>Closes a form.</summary>
	/// <param name="form">Form.</param>
	/// <returns>Returns TRUE if the form has been closed, FALSE if the application has canceled it.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public bool Close(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);

		_DockItem? item = _GetItem(form);
		return ((item is null) || _CloseItem(item));
	}


	/// <summary>Closes all forms in the tab group of a form.</summary>
	/// <param name="form">Form.</param>
	/// <returns>Returns TRUE if the forms have been closed, FALSE if the application has canceled closing one of them. The remaining
	///          forms stay open in this case.</returns>
	/// <remarks>Forms that the user cannot close (see <see cref="DockableAttribute.Closeable"/>) stay open.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public bool CloseAll(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);
		return ((_GetItem(form) is not _DockItem item) || _CloseAll(item));
	}


	/// <summary>Closes all forms in the tab group of a form except the form itself.</summary>
	/// <param name="form">Form.</param>
	/// <returns>Returns TRUE if the forms have been closed, FALSE if the application has canceled closing one of them. The remaining
	///          forms stay open in this case.</returns>
	/// <remarks>Forms that the user cannot close (see <see cref="DockableAttribute.Closeable"/>) stay open.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public bool CloseOthers(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);
		return ((_GetItem(form) is not _DockItem item) || _CloseOthers(item));
	}


	/// <summary>Closes the forms whose tabs follow the tab of a form.</summary>
	/// <param name="form">Form.</param>
	/// <returns>Returns TRUE if the forms have been closed, FALSE if the application has canceled closing one of them. The remaining
	///          forms stay open in this case.</returns>
	/// <remarks>Forms that the user cannot close (see <see cref="DockableAttribute.Closeable"/>) stay open.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public bool CloseRight(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);
		return ((_GetItem(form) is not _DockItem item) || _CloseRight(item));
	}


	/// <summary>Shows a form in a floating window.</summary>
	/// <param name="form">Form.</param>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public void Float(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);
		_Float(_GetOrCreateItem(form), null);
	}


	/// <summary>Hides the pane group of a form at its edge, or restores it.</summary>
	/// <param name="form">Form.</param>
	/// <param name="autoHide">Determines if the group is hidden at its edge (TRUE) or restored to its place (FALSE).</param>
	/// <remarks>A hidden group appears as tabs at the edge of the dock panel and slides out over the other panes when the user points
	///          at or clicks a tab. The whole group of the form is hidden and restored, as with the pin button of the group. Documents,
	///          floating panes and forms whose <see cref="DockableAttribute.AutoHidable"/> is <c>false</c> are not hidden.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public void SetAutoHide(Form form, bool autoHide)
	{
		ArgumentNullException.ThrowIfNull(form);
		if(_GetItem(form)?._Group is not _DockGroup group) { return; }

		if(autoHide)
		{
			_AutoHideGroup(group);
		}
		else { _RestoreGroup(group); }
	}


	/// <summary>Returns if a form is hidden at an edge.</summary>
	/// <param name="form">Form.</param>
	/// <returns>Returns TRUE if the form is hidden at an edge, otherwise returns FALSE.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public bool IsAutoHidden(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);
		return (_GetItem(form)?._Group?._AutoHide ?? false);
	}


	/// <summary>Sets the scope of a form.</summary>
	/// <param name="form">Form.</param>
	/// <param name="scope">Scope, NULL to use the scope of the dock panel.</param>
	/// <remarks>The form does not have to be shown. Panes can only be combined with panes of a matching scope; use
	///          <see cref="ANY_SCOPE"/> for panes that can go everywhere.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public void SetScope(Form form, object? scope)
	{
		ArgumentNullException.ThrowIfNull(form);
		_GetOrCreateItem(form)._Scope = scope;
	}


	/// <summary>Returns the scope of a form.</summary>
	/// <param name="form">Form.</param>
	/// <returns>Returns the effective scope of the form.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public object? GetScope(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);
		return (_GetItem(form)?._EffectiveScope ?? Scope);
	}


	/// <summary>Returns the pane buttons of a form.</summary>
	/// <param name="form">Form.</param>
	/// <returns>Returns the buttons, an empty list if the form has not been shown in this dock panel.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public IReadOnlyList<DockButton> GetButtons(Form form)
	{
		ArgumentNullException.ThrowIfNull(form);
		return ((IReadOnlyList<DockButton>?) _GetItem(form)?._Buttons.AsReadOnly() ?? Array.Empty<DockButton>());
	}


	/// <summary>Returns a pane button of a form.</summary>
	/// <param name="form">Form.</param>
	/// <param name="id">Identifier of the button.</param>
	/// <returns>Returns the button, NULL if there is none.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public DockButton? GetButton(Form form, string id)
	{
		ArgumentNullException.ThrowIfNull(form);
		return _GetItem(form)?._Buttons.FirstOrDefault(m => m.Id == id);
	}


	/// <summary>Adds a pane button to a form.</summary>
	/// <param name="form">Form.</param>
	/// <param name="button">Button.</param>
	/// <remarks>The form does not have to be shown; the dock panel shows the button once the form is shown. A button with the same
	///          identifier is replaced.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the form or the button is NULL.</exception>
	public void AddButton(Form form, DockButton button)
	{
		ArgumentNullException.ThrowIfNull(form);
		ArgumentNullException.ThrowIfNull(button);

		_DockItem item = _GetOrCreateItem(form);
		RemoveButton(form, button.Id);

		item._Buttons.Add(button);
		item._SortButtons();
		button._Changed += _Button_Changed;
		item._Group?._View?._Update();
	}


	/// <summary>Removes a pane button from a form.</summary>
	/// <param name="form">Form.</param>
	/// <param name="id">Identifier of the button.</param>
	/// <returns>Returns TRUE if the button has been removed, FALSE if there is none.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the form is NULL.</exception>
	public bool RemoveButton(Form form, string id)
	{
		ArgumentNullException.ThrowIfNull(form);

		_DockItem? item = _GetItem(form);
		DockButton? button = item?._Buttons.FirstOrDefault(m => m.Id == id);
		if((item is null) || (button is null)) { return false; }

		item._Buttons.Remove(button);
		button._Changed -= _Button_Changed;
		item._Group?._View?._Update();
		return true;
	}


	/// <summary>Saves the layout.</summary>
	/// <returns>Returns the layout.</returns>
	public DdnElement SaveLayout()
	{
		DdnElement rval = Ddn.Create();
		SaveLayout(rval);
		return rval;
	}


	/// <summary>Saves the layout.</summary>
	/// <param name="target">Element that receives the layout.</param>
	/// <remarks>The forms are identified by <see cref="DockableAttribute.Id"/> or by the full name of their type.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the target is NULL.</exception>
	public void SaveLayout(DdnElement target)
	{
		_SaveLayout(target, m => m._Id);
	}


	/// <summary>Saves the layout with identifiers that the application defines.</summary>
	/// <param name="target">Element that receives the layout.</param>
	/// <param name="getId">Function that returns the identifier of a form, NULL to leave the form out.</param>
	/// <remarks>This way, an application can restore several forms of the same type, for example the open documents with their file
	///          names, or save the arrangement of its tool panes without the documents.
	///          <see cref="LoadLayout(DdnElement, Func{string, Form?})"/> passes the identifiers to its function.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the target or the function is NULL.</exception>
	public void SaveLayout(DdnElement target, Func<Form, string?> getId)
	{
		ArgumentNullException.ThrowIfNull(getId);
		_SaveLayout(target, m => getId(m._Form));
	}


	/// <summary>Loads a layout.</summary>
	/// <param name="source">Element that contains the layout.</param>
	/// <param name="resolve">Function that returns the form for an identifier, NULL to leave the identifier out. Forms that are
	///                       already shown in the dock panel are reused.</param>
	/// <remarks>Forms that are shown in the dock panel and do not appear in the layout are shown in their default areas. Floating
	///          windows whose position is no longer visible, for example because a monitor has been disconnected, are moved onto the
	///          nearest screen.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the source or the function is NULL.</exception>
	public void LoadLayout(DdnElement source, Func<string, Form?> resolve)
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(resolve);

		List<_DockItem> previous = _Items.Where(m => m._Group is not null).ToList();
		foreach(_DockItem i in previous)
		{
			i._Group?._Items.Remove(i);
			i._Group = null;
			if(i._Content.Parent is not null) { i._Content.Detach(); }
		}
		foreach(_DockFloat i in _Floats.ToList()) { _CloseFloat(i); }
		_HideSlide();
		foreach(_DockGroup i in _AutoHidden) { i._AutoHide = false; }
		_AutoHidden.Clear();

		_Places.Clear();
		int places = source["places/length"];
		for(int i = 0; i < places; i++)
		{
			DdnElement elm = source["places/[" + i.ToString() + "]"];
			if(_DockPlace._Read(elm) is _DockPlace place) { _Places[elm["id"]] = place; }
		}

		_Root = (_ReadNode(source["root"], resolve) ?? new _DockGroup(DockArea.DOCUMENT));
		_Root._Parent = null;
		if(!_GetGroups(_Root).Any(m => m._IsDocument)) { _InsertAtEdge(new _DockGroup(DockArea.DOCUMENT), DockArea.RIGHT, -1); }
		_ActiveGroup = _GetGroups(_Root).First(m => m._IsDocument);
		_Rebuild();

		int length = source["floating/length"];
		for(int i = 0; i < length; i++)
		{
			DdnElement elm = source["floating/[" + i.ToString() + "]"];
			if(_ReadNode(elm["group"], resolve) is not _DockGroup group) { continue; }

			List<_DockItem> items = group._Items.ToList();
			_DockItem? selected = group._Selected;
			foreach(_DockItem j in items) { j._Group = null; }

			Rectangle bounds = WindowLayoutProvider._FitToScreen(new Rectangle(elm["x"], elm["y"], elm["width"], elm["height"]), WindowLayoutProvider._GetWorkingAreas());
			items[0]._LastSize = bounds.Size;
			_Float(items[0], bounds.Location);
			for(int k = 1; k < items.Count; k++) { _AddToGroup(items[k], items[0]._Group!); }

			if(selected is not null) { items[0]._Group!._Selected = selected; }
			items[0]._Group!._Float!._Sync();
		}

		int hidden = source["autohide/length"];
		for(int i = 0; i < hidden; i++)
		{
			DdnElement elm = source["autohide/[" + i.ToString() + "]"];
			if((_ReadNode(elm["group"], resolve) is not _DockGroup group) || (group._Items.Count == 0) || group._IsDocument || (group._Area == DockArea.FLOAT)) { continue; }

			group._AutoHide = true;
			group._HiddenSize = elm["size"];
			if(group._HiddenSize <= 0) { group._HiddenSize = _DEFAULT_SIZE; }
			_AutoHidden.Add(group);
		}
		_UpdateStrips();

		foreach(_DockItem i in previous)
		{
			if(i._Group is null) { _ShowIn(i, i._Settings.Area); }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Changed event of the color table.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Colors_Changed(object? sender, EventArgs e)
	{
		_UpdateColors();
	}


	/// <summary>Handles the Changed event of a pane button.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Button_Changed(object? sender, EventArgs e)
	{
		_DockItem? item = _Items.FirstOrDefault(m => m._Buttons.Contains(sender));
		item?._Group?._View?._Update();
	}


	/// <summary>Handles the Elapsed event of the timer that watches the mouse for hidden groups.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>A group that has slid out because the mouse pointed at its tab slides back shortly after the mouse has left it, unless
	///          the user has clicked into it. A group that has been slid out by a click slides back when the user clicks elsewhere,
	///          but not while the menu of the parent window is open.</remarks>
	private void _SlideTimer_Elapsed(object? sender, EventArgs e)
	{
		PointF location = Mouse.Position;
		bool pressed = (Mouse.Buttons != MouseButtons.None);

		if(_HoverItem is _DockItem hover)
		{
			bool over = ((hover._Group is _DockGroup group) && group._AutoHide && (_Strips[group._Area]._GetScreenBounds(hover) is RectangleF tab) && tab.Contains(location));
			if(!over)
			{
				_HoverItem = null;
			}
			else if(++_HoverTicks >= _HOVER_TICKS)
			{
				_HoverItem = null;
				_ShowSlide(hover._Group!, hover, false);
			}
		}

		if((_Slide is null) || !_Slide.Visible)
		{
			if(_HoverItem is null) { _SlideTimer.Stop(); }
			return;
		}

		if((ParentWindow is not Window window) || !window.Visible || (window.WindowState == WindowState.Minimized))
		{
			_HideSlide();
			return;
		}
		_PlaceSlide();

		if(_Slide._Resizing || (_Dragged is not null)) { return; }
		if(_PlatformServices._Current._IsMenuOpen(window))
		{
			_SlideLost = 0;
			return;
		}

		bool inside = _IsOverSlide(location);
		if(_SlideLost > 0)
		{
			if(_Slide.HasFocus || inside)
			{
				_SlideLost = 0;
			}
			else if(++_SlideLost > _LOST_TICKS)
			{
				_HideSlide();
				return;
			}
		}

		if(!_SlideSticky)
		{
			if(inside)
			{
				_SlideAway = 0;
				if(pressed) { _SlideSticky = true; }
			}
			else if(++_SlideAway >= _AWAY_TICKS) { _HideSlide(); }
		}
		else if(pressed && !inside) { _HideSlide(); }
	}


	/// <summary>Handles the LostFocus event of the window in which hidden groups slide out.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>A group that has been slid out by a click slides back when the user activates another window, for example by clicking
	///          into the panes of the dock panel. The timer hides it after a few ticks, unless the window has got the focus back or
	///          the menu of the parent window has been opened, so menu commands such as the edit commands can apply to it.</remarks>
	private void _Slide_LostFocus(object? sender, EventArgs e)
	{
		if((_Slide is null) || !_Slide.Visible || !_SlideSticky) { return; }

		_SlideLost = 1;
		_SlideTimer.Start();
	}


	/// <summary>Handles the Elapsed event of the title timer.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _TitleTimer_Elapsed(object? sender, EventArgs e)
	{
		foreach(_DockItem i in _Items)
		{
			string title = (i._Form.Title ?? string.Empty);
			if(title == i._Title) { continue; }

			i._Title = title;
			i._Strip?.Invalidate();
			i._Group?._Float?._Sync();
		}
	}


	/// <summary>Handles the Closing event of a floating window.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>Closing the window closes its panes; the window stays open if the application cancels closing one of them.</remarks>
	private void _FloatWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
	{
		_DockFloat? floating = _Floats.FirstOrDefault(m => m._Window == sender);
		if((floating is null) || floating._Closing) { return; }

		foreach(_DockItem i in floating._Group._Items)
		{
			DockContentClosingEventArgs args = new(i._Form);
			ContentClosing?.Invoke(this, args);
			if(args.Cancel)
			{
				e.Cancel = true;
				return;
			}
		}

		floating._Closing = true;
		foreach(_DockItem i in floating._Group._Items.ToList()) { _Remove(i, false); }
	}


	/// <summary>Handles the Elapsed event of the position timer.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>Splitters that are added to a loaded panel calculate their position before they have their size, so the positions
	///          are set again as soon as all splitters have been laid out. GTK ignores a position that has not changed even if it
	///          has collapsed the first panel, so the position is moved first in this case.</remarks>
	private void _PositionTimer_Elapsed(object? sender, EventArgs e)
	{
		_PositionTicks++;
		if(_Splitters.Any(m => (m.Control.Width <= 1) || (m.Control.Height <= 1)) && (_PositionTicks < 50)) { return; }

		_PositionTimer.Stop();
		foreach((Splitter Control, _DockSplit Node) i in Enumerable.Reverse(_Splitters))
		{
			Size first = i.Control.Panel1.Size;
			if(((i.Control.Orientation == Orientation.Horizontal) ? first.Width : first.Height) <= 1) { i.Control.Position++; }
			i.Control.RelativePosition = i.Node._Position;
		}
	}


	/// <summary>Handles the LocationChanged event of a floating window.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>When the user moves a floating window, the mouse is watched until the button is released; the panes of the window
	///          dock if it is released over a drop target.</remarks>
	private void _FloatWindow_LocationChanged(object? sender, EventArgs e)
	{
		if(_Placing || (_Floats.FirstOrDefault(m => m._Window == sender) is not _DockFloat floating)) { return; }
		if(floating._Window.Location == floating._PlacedAt) { return; }

		floating._PlacedAt = null;
		if(!Mouse.Buttons.HasFlag(MouseButtons.Primary)) { return; }

		_MovedFloat = floating;
		if(_FloatTimer is null)
		{
			_FloatTimer = new UITimer() { Interval = 0.05 };
			_FloatTimer.Elapsed += _FloatTimer_Elapsed;
		}
		_FloatTimer.Start();
	}


	/// <summary>Handles the Elapsed event of the timer that watches the mouse while a floating window is moved.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _FloatTimer_Elapsed(object? sender, EventArgs e)
	{
		_DockFloat? floating = _MovedFloat;
		_DockItem? item = floating?._Group._Selected;
		if((floating is null) || (item is null))
		{
			_FloatTimer?.Stop();
			_Hint?._Hide();
			return;
		}

		PointF location = Mouse.Position;
		if(Mouse.Buttons.HasFlag(MouseButtons.Primary))
		{
			_ShowTarget(location, item, floating);
			return;
		}

		_FloatTimer?.Stop();
		_MovedFloat = null;
		_Hint?._Hide();

		_DockTarget? target = _GetTarget(location, item, floating);
		if((target is null) || (target._Side == DockArea.FLOAT)) { return; }

		List<_DockItem> items = floating._Group._Items.ToList();
		_DockItem? selected = floating._Group._Selected;
		_DockAt(items[0], target);

		_DockGroup? group = items[0]._Group;
		DockPanel? panel = items[0]._Owner;
		if((group is null) || (panel is null)) { return; }

		for(int i = 1; i < items.Count; i++) { _DockAt(items[i], new _DockTarget(panel, group, DockArea.DOCUMENT, RectangleF.Empty)); }
		if((selected is not null) && (selected._Owner == panel)) { panel._Select(selected); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IThemedControl                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	ControlColorTable IThemedControl.ThemeColors
	{
		get { return Colors; }
	}


	/// <inheritdoc/>
	bool IThemedControl.ThemesChildren
	{
		get { return true; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>Layout changes before the dock panel is loaded are collected and built once, so that the contents are not attached
	///          and detached for every pane that is shown while the window is set up.</remarks>
	protected override void OnPreLoad(EventArgs e)
	{
		base.OnPreLoad(e);
		if(_Deferred) { _Layout(); }
	}


	/// <inheritdoc/>
	/// <remarks>GTK may collapse a splitter that is built before the window has its size, so the positions are set again as soon as
	///          all splitters have been laid out.</remarks>
	protected override void OnLoadComplete(EventArgs e)
	{
		base.OnLoadComplete(e);
		if(_Floats.Any(m => !m._Shown)) { Application.Instance.AsyncInvoke(_ShowFloats); }
		if(_Splitters.Count == 0) { return; }

		_PositionTicks = 0;
		_PositionTimer.Start();
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			Colors.Changed -= _Colors_Changed;
			_TitleTimer.Stop();
			_PositionTimer.Stop();
			_FloatTimer?.Stop();
			_SlideTimer.Stop();
			if(_Slide is not null)
			{
				_Slide.LostFocus -= _Slide_LostFocus;
				_Slide.Close();
			}
			_Hint?.Dispose();
			Space = null;
			foreach(_DockFloat i in _Floats.ToList()) { _CloseFloat(i); }
		}
		base.Dispose(disposing);
	}
}
