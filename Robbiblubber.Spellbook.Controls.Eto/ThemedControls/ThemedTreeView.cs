namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.ThemedTreeViewColors._Slot;



/// <summary>This class implements a self-drawn tree view with images, detail texts, customizable colors and children that are loaded
///          on demand.</summary>
/// <remarks><para>The tree view draws its nodes and its scroll bars itself, so it looks the same on all platforms and follows the theme
///          of the window or its own theme (<see cref="Colors"/>). Only the visible rows are drawn, so large trees stay fast.</para>
///          <para>Nodes that set <see cref="ThemedTreeNode.LoadOnDemand"/> load their children when they are expanded, synchronously in
///          the <see cref="BeforeExpand"/> event or asynchronously with the <see cref="NodeLoader"/>; while the loader runs, the node
///          shows a loading row.</para>
///          <code>ThemedTreeView tree = new() { NodeLoader = LoadTablesAsync };
///ThemedTreeNode database = tree.Nodes.Add("Sales");
///database.Nodes.Add(new ThemedTreeNode("Tables", folderImage) { LoadOnDemand = true });</code></remarks>
public partial class ThemedTreeView: Drawable, IThemedControl, _IAccessibleControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Horizontal padding of the rows.</summary>
	private const float _PADDING = 4f;

	/// <summary>Vertical padding of a row.</summary>
	private const float _ROW_PADDING = 3f;

	/// <summary>Width of the expander.</summary>
	private const float _EXPANDER_WIDTH = 16f;

	/// <summary>Half size of the expander arrow.</summary>
	private const float _ARROW_SIZE = 3.5f;

	/// <summary>Image size.</summary>
	private const float _IMAGE_SIZE = 16f;

	/// <summary>Size of a check box.</summary>
	private const float _CHECK_SIZE = 13f;

	/// <summary>Spacing between check box and image or text.</summary>
	private const float _CHECK_SPACING = 4f;

	/// <summary>Spacing between image and text.</summary>
	private const float _IMAGE_SPACING = 4f;

	/// <summary>Spacing between text and detail text.</summary>
	private const float _DETAIL_SPACING = 8f;

	/// <summary>Width of the scroll bars.</summary>
	private const float _SCROLLBAR_WIDTH = 10f;

	/// <summary>Minimum length of a scroll bar thumb.</summary>
	private const float _MINIMUM_THUMB = 16f;

	/// <summary>Default indentation of a level.</summary>
	private const int _DEFAULT_INDENT = 16;

	/// <summary>Default text of the loading row.</summary>
	private const string _DEFAULT_LOADING_TEXT = "Loading...";

	/// <summary>Number of rows scrolled by a mouse wheel step.</summary>
	private const int _WHEEL_ROWS = 3;

	/// <summary>Distance scrolled horizontally by a mouse wheel step.</summary>
	private const float _WHEEL_WIDTH = 48f;

	/// <summary>Time after which typed characters start a new search.</summary>
	private static readonly TimeSpan _SEARCH_TIMEOUT = TimeSpan.FromSeconds(1);



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Font, NULL for the default font.</summary>
	private Font? _Font = null;

	/// <summary>Images by key.</summary>
	private readonly Dictionary<string, Image> _Images = new();

	/// <summary>Visible rows.</summary>
	private readonly List<_Row> _Rows = new();

	/// <summary>Determines if the visible rows are valid.</summary>
	private bool _RowsValid = false;

	/// <summary>Width of the content, NULL if it has to be measured.</summary>
	private float? _ContentWidth = null;

	/// <summary>Index of the first visible row.</summary>
	private int _TopRow = 0;

	/// <summary>Horizontal scroll position.</summary>
	private float _ScrollX = 0f;

	/// <summary>Selected node; with multiple selection the focused node.</summary>
	private ThemedTreeNode? _Selected = null;

	/// <summary>Selected nodes in the order they have been selected.</summary>
	private readonly List<ThemedTreeNode> _SelectedNodes = new();

	/// <summary>Selected nodes for fast lookup.</summary>
	private readonly HashSet<ThemedTreeNode> _SelectedSet = new();

	/// <summary>Anchor of range selections, NULL for none.</summary>
	private ThemedTreeNode? _Anchor = null;

	/// <summary>Node that becomes the only selected node when the mouse button is released, NULL for none.</summary>
	/// <remarks>A click on a node of a multiple selection keeps the selection until the button is released, so the selection can be
	///          dragged.</remarks>
	private ThemedTreeNode? _PendingSelect = null;

	/// <summary>Determines if the pending node is toggled instead of selected when the mouse button is released.</summary>
	/// <remarks>A control click on a selected node keeps it selected until the button is released, so the selection can be
	///          dragged and copied.</remarks>
	private bool _PendingToggle = false;

	/// <summary>Determines if several nodes can be selected.</summary>
	private bool _MultiSelect = false;

	/// <summary>Determines if the nodes show check boxes.</summary>
	private bool _CheckBoxes = false;

	/// <summary>Determines if check states are passed on to descendants and parents.</summary>
	private bool _CascadeChecks = false;

	/// <summary>Determines if tool tips are shown.</summary>
	private bool _ShowToolTips = true;

	/// <summary>Index of the row under the mouse, -1 if there is none.</summary>
	private int _HotRow = -1;

	/// <summary>Determines if the border is shown.</summary>
	private bool _ShowBorder = true;

	/// <summary>Indentation of a level.</summary>
	private int _Indent = _DEFAULT_INDENT;

	/// <summary>Text of the loading row.</summary>
	private string _LoadingText = _DEFAULT_LOADING_TEXT;

	/// <summary>Number of pending <see cref="BeginUpdate"/> calls.</summary>
	private int _UpdateCount = 0;

	/// <summary>Position of the mouse on the vertical thumb while it is dragged, NULL if it is not dragged.</summary>
	private float? _VerticalGrip = null;

	/// <summary>Position of the mouse on the horizontal thumb while it is dragged, NULL if it is not dragged.</summary>
	private float? _HorizontalGrip = null;

	/// <summary>Typed search text.</summary>
	private string _SearchText = string.Empty;

	/// <summary>Time of the last typed character.</summary>
	private DateTime _SearchTime = DateTime.MinValue;

	/// <summary>Fonts by style.</summary>
	private readonly Dictionary<FontStyle, Font> _Fonts = new();

	/// <summary>Font the fonts by style have been created for.</summary>
	private Font? _FontsBase = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedTreeView(): base(_PlatformServices._Current._CreateDrawableHandler())
	{
		Colors = new ThemedTreeViewColors();
		Colors.Changed += Colors_Changed;
		Nodes = new ThemedTreeNodeCollection(null, this);
		CanFocus = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the width of the border.</summary>
	private float _BorderWidth
	{
		get { return (_ShowBorder ? 1f : 0f); }
	}


	/// <summary>Gets the height of a row.</summary>
	private float _RowHeight
	{
		get { return (float) Math.Ceiling(Math.Max(Font.LineHeight, _IMAGE_SIZE) + (2f * _ROW_PADDING)); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the visible rows.</summary>
	/// <returns>Returns the rows of all nodes whose parents are expanded, including the loading rows.</returns>
	private List<_Row> _GetRows()
	{
		if(_RowsValid) { return _Rows; }

		_Rows.Clear();
		_AddRows(Nodes, 0);
		_RowsValid = true;

		return _Rows;
	}


	/// <summary>Adds the rows of nodes and their expanded descendants.</summary>
	/// <param name="nodes">Nodes.</param>
	/// <param name="level">Level of the nodes.</param>
	private void _AddRows(ThemedTreeNodeCollection nodes, int level)
	{
		foreach(ThemedTreeNode i in nodes)
		{
			_Rows.Add(new _Row(i, level, false));
			if(!i._Expanded) { continue; }

			if(i.IsLoading) { _Rows.Add(new _Row(i, level + 1, true)); }
			_AddRows(i.Nodes, level + 1);
		}
	}


	/// <summary>Returns the index of the row of a node.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns the row index, -1 if the node is not visible.</returns>
	private int _IndexOf(ThemedTreeNode? node)
	{
		if(node is null) { return -1; }
		return _GetRows().FindIndex(m => (m.Node == node) && !m.Loading);
	}


	/// <summary>Returns the font for a font style.</summary>
	/// <param name="style">Font style.</param>
	/// <returns>Returns the font.</returns>
	private Font _GetFont(FontStyle style)
	{
		if(style == FontStyle.None) { return Font; }
		if(_FontsBase != Font)
		{
			_ClearFonts();
			_FontsBase = Font;
		}

		if(!_Fonts.TryGetValue(style, out Font? rval))
		{
			rval = new Font(Font.Family, Font.Size, style);
			_Fonts.Add(style, rval);
		}
		return rval;
	}


	/// <summary>Clears the font cache.</summary>
	private void _ClearFonts()
	{
		foreach(Font i in _Fonts.Values) { i.Dispose(); }
		_Fonts.Clear();
	}


	/// <summary>Returns the displayed image of a node.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns the expanded image of an expanded node, otherwise the image or the image with the key of the node; NULL if the
	///          node has no image.</returns>
	private Image? _GetImage(ThemedTreeNode node)
	{
		if(node._Expanded && (node.ExpandedImage is not null)) { return node.ExpandedImage; }
		if(node.Image is not null) { return node.Image; }
		if(!string.IsNullOrEmpty(node.ImageKey) && _Images.TryGetValue(node.ImageKey, out Image? rval)) { return rval; }

		return null;
	}


	/// <summary>Returns the width of the content of a node without indentation.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns the width of expander, image, text and detail text.</returns>
	private float _MeasureNode(ThemedTreeNode node)
	{
		if(node._Width is float rval) { return rval; }

		rval = _EXPANDER_WIDTH + _TextMetrics._Measure(_GetFont(node.FontStyle), node.Text).Width;
		if(_HasCheckBox(node)) { rval += _CHECK_SIZE + _CHECK_SPACING; }
		if(_GetImage(node) is not null) { rval += _IMAGE_SIZE + _IMAGE_SPACING; }
		if(!string.IsNullOrEmpty(node.Detail)) { rval += _DETAIL_SPACING + _TextMetrics._Measure(Font, node.Detail).Width; }

		node._Width = rval;
		return rval;
	}


	/// <summary>Returns the width of the content.</summary>
	/// <returns>Returns the width of the widest visible row.</returns>
	private float _GetContentWidth()
	{
		if(_ContentWidth is float rval) { return rval; }

		rval = 0f;
		foreach(_Row i in _GetRows())
		{
			float width = (i.Loading ? (_EXPANDER_WIDTH + _TextMetrics._Measure(_GetFont(FontStyle.Italic), _LoadingText).Width) : _MeasureNode(i.Node));
			rval = Math.Max(rval, (i.Level * _Indent) + width);
		}
		rval += 2f * _PADDING;

		_ContentWidth = rval;
		return rval;
	}


	/// <summary>Clears the cached widths of nodes and their descendants.</summary>
	/// <param name="nodes">Nodes.</param>
	private static void _ClearWidths(ThemedTreeNodeCollection nodes)
	{
		foreach(ThemedTreeNode i in nodes)
		{
			i._Width = null;
			_ClearWidths(i.Nodes);
		}
	}


	/// <summary>Calculates the layout of the control.</summary>
	/// <param name="view">Returns the bounds of the area that shows the rows.</param>
	/// <param name="vertical">Returns if the vertical scroll bar is shown.</param>
	/// <param name="horizontal">Returns if the horizontal scroll bar is shown.</param>
	private void _Layout(out RectangleF view, out bool vertical, out bool horizontal)
	{
		float border = _BorderWidth;
		float width = Math.Max(0f, Width - (2f * border));
		float height = Math.Max(0f, Height - (2f * border));
		float rows = _GetRows().Count * _RowHeight;
		float content = _GetContentWidth();

		vertical = (rows > height);
		horizontal = (content > (width - (vertical ? _SCROLLBAR_WIDTH : 0f)));
		if(horizontal && !vertical) { vertical = (rows > (height - _SCROLLBAR_WIDTH)); }

		view = new RectangleF(border, border, Math.Max(0f, width - (vertical ? _SCROLLBAR_WIDTH : 0f)), Math.Max(0f, height - (horizontal ? _SCROLLBAR_WIDTH : 0f)));
	}


	/// <summary>Returns the number of rows that are completely visible.</summary>
	/// <param name="view">Bounds of the area that shows the rows.</param>
	/// <returns>Returns the number of rows, at least 1.</returns>
	private int _FullRows(RectangleF view)
	{
		return Math.Max(1, (int) Math.Floor(view.Height / _RowHeight));
	}


	/// <summary>Limits the scroll positions to the content.</summary>
	private void _ClampScroll()
	{
		_Layout(out RectangleF view, out _, out _);

		_TopRow = Math.Clamp(_TopRow, 0, Math.Max(0, _GetRows().Count - _FullRows(view)));
		_ScrollX = Math.Clamp(_ScrollX, 0f, Math.Max(0f, _GetContentWidth() - view.Width));
	}


	/// <summary>Sets the first visible row.</summary>
	/// <param name="row">Row index.</param>
	private void _SetTopRow(int row)
	{
		int old = _TopRow;

		_TopRow = row;
		_ClampScroll();
		if(_TopRow == old) { return; }

		_Invalidate();
		_UpdateEditor();
	}


	/// <summary>Sets the horizontal scroll position.</summary>
	/// <param name="x">Scroll position.</param>
	private void _SetScrollX(float x)
	{
		float old = _ScrollX;

		_ScrollX = x;
		_ClampScroll();
		if(_ScrollX == old) { return; }

		_Invalidate();
		_UpdateEditor();
	}


	/// <summary>Scrolls the tree so that a row is completely visible.</summary>
	/// <param name="row">Row index.</param>
	private void _ScrollTo(int row)
	{
		if(row < 0) { return; }

		_Layout(out RectangleF view, out _, out _);
		int full = _FullRows(view);

		if(row < _TopRow)
		{
			_SetTopRow(row);
		}
		else if(row >= (_TopRow + full)) { _SetTopRow(row - full + 1); }
	}


	/// <summary>Returns the row at a position.</summary>
	/// <param name="location">Position in the control.</param>
	/// <returns>Returns the row index, -1 if there is no row at the position.</returns>
	private int _RowAt(PointF location)
	{
		_Layout(out RectangleF view, out _, out _);
		if(!view.Contains(location)) { return -1; }

		int rval = _TopRow + (int) Math.Floor((location.Y - view.Y) / _RowHeight);
		return ((rval < _GetRows().Count) ? rval : -1);
	}


	/// <summary>Returns the left position of the expander of a row.</summary>
	/// <param name="view">Bounds of the area that shows the rows.</param>
	/// <param name="level">Level of the row.</param>
	/// <returns>Returns the position.</returns>
	private float _RowLeft(RectangleF view, int level)
	{
		return view.X + _PADDING - _ScrollX + (level * _Indent);
	}


	/// <summary>Repaints the control unless it is being updated.</summary>
	private void _Invalidate()
	{
		if(_UpdateCount == 0) { Invalidate(); }
	}


	/// <summary>Marks the rows as outdated and repaints the control.</summary>
	private void _InvalidateRows()
	{
		_RowsValid = false;
		_ContentWidth = null;
		_HotRow = -1;
		if(_UpdateCount > 0) { return; }

		_ClampScroll();
		Invalidate();
	}


	/// <summary>Sets the selection.</summary>
	/// <param name="nodes">Selected nodes.</param>
	/// <param name="focus">Focused node, NULL for none.</param>
	/// <param name="anchor">Anchor of range selections, NULL for none.</param>
	/// <param name="scroll">Determines if the tree scrolls to the focused node.</param>
	private void _ApplySelection(IEnumerable<ThemedTreeNode> nodes, ThemedTreeNode? focus, ThemedTreeNode? anchor, bool scroll)
	{
		List<ThemedTreeNode> list = nodes.Distinct().ToList();
		bool changed = ((list.Count != _SelectedNodes.Count) || list.Any(m => !_SelectedSet.Contains(m)));
		bool focusChanged = (focus != _Selected);

		if(changed)
		{
			_SelectedNodes.Clear();
			_SelectedNodes.AddRange(list);
			_SelectedSet.Clear();
			_SelectedSet.UnionWith(list);
		}
		_Selected = focus;
		_Anchor = anchor;

		if(scroll && (focus is not null)) { _EnsureVisible(focus); }
		if(changed || focusChanged) { _Invalidate(); }
		if(focusChanged) { _OnSelectedNodeChanged(EventArgs.Empty); }
		if(changed) { _OnSelectionChanged(EventArgs.Empty); }
	}


	/// <summary>Selects a single node.</summary>
	/// <param name="node">Node, NULL for no selection.</param>
	/// <param name="scroll">Determines if the tree scrolls to the node.</param>
	private void _Select(ThemedTreeNode? node, bool scroll)
	{
		_ApplySelection(((node is null) ? Array.Empty<ThemedTreeNode>() : new[] { node }), node, node, scroll);
	}


	/// <summary>Moves the focus to a node without changing the selection.</summary>
	/// <param name="node">Node.</param>
	private void _SetFocus(ThemedTreeNode node)
	{
		_ApplySelection(_SelectedNodes.ToList(), node, (_Anchor ?? node), true);
	}


	/// <summary>Adds a node to the selection or removes it.</summary>
	/// <param name="node">Node.</param>
	private void _ToggleSelected(ThemedTreeNode node)
	{
		List<ThemedTreeNode> nodes = _SelectedNodes.ToList();
		if(!nodes.Remove(node)) { nodes.Add(node); }

		_ApplySelection(nodes, node, node, true);
	}


	/// <summary>Selects the visible nodes between the anchor and a node.</summary>
	/// <param name="node">Node.</param>
	/// <param name="additive">Determines if the range is added to the selection.</param>
	private void _SelectRange(ThemedTreeNode node, bool additive)
	{
		ThemedTreeNode anchor = ((_Anchor?.TreeView == this) ? _Anchor : node);
		List<_Row> rows = _GetRows();
		int from = _IndexOf(anchor), to = _IndexOf(node);
		if(from < 0) { from = to; }

		List<ThemedTreeNode> nodes = (additive ? _SelectedNodes.ToList() : new List<ThemedTreeNode>());
		for(int i = Math.Min(from, to); i <= Math.Max(from, to); i++)
		{
			if(!rows[i].Loading) { nodes.Add(rows[i].Node); }
		}

		_ApplySelection(nodes, node, anchor, true);
	}


	/// <summary>Returns the node of a row.</summary>
	/// <param name="row">Row index; it is limited to the rows.</param>
	/// <param name="direction">Direction in which loading rows are skipped.</param>
	/// <returns>Returns the node, NULL if there are no rows.</returns>
	private ThemedTreeNode? _RowNode(int row, int direction)
	{
		List<_Row> rows = _GetRows();
		if(rows.Count == 0) { return null; }

		row = Math.Clamp(row, 0, rows.Count - 1);
		while(rows[row].Loading)
		{
			int next = row + ((direction < 0) ? -1 : 1);
			if((next < 0) || (next >= rows.Count)) { return null; }
			row = next;
		}
		return rows[row].Node;
	}


	/// <summary>Returns if a node shows a check box.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns TRUE if the tree view shows check boxes and the node has one, otherwise returns FALSE.</returns>
	private bool _HasCheckBox(ThemedTreeNode node)
	{
		return (_CheckBoxes && node.ShowCheckBox);
	}


	/// <summary>Sets the check state of the descendants of a node.</summary>
	/// <param name="node">Node.</param>
	/// <param name="value">Check state.</param>
	private static void _CheckDescendants(ThemedTreeNode node, bool value)
	{
		foreach(ThemedTreeNode i in node.Nodes)
		{
			if(!i.ShowCheckBox) { continue; }

			i._Checked = value;
			_CheckDescendants(i, value);
		}
	}


	/// <summary>Updates the check state of a node and its parents from their children.</summary>
	/// <param name="node">Node, NULL for none.</param>
	/// <remarks>A node is checked if all its children are checked, unchecked if none is checked, otherwise indeterminate. Nodes without
	///          children with check boxes keep their state.</remarks>
	private static void _UpdateCheckStates(ThemedTreeNode? node)
	{
		for(ThemedTreeNode? i = node; (i is not null) && i.ShowCheckBox; i = i.Parent)
		{
			List<ThemedTreeNode> children = i.Nodes.Where(m => m.ShowCheckBox).ToList();
			if(children.Count == 0) { return; }

			bool? state = (children.All(m => m._Checked == true) ? true : (children.All(m => m._Checked == false) ? false : null));
			if((state == i._Checked) && (i != node)) { return; }
			i._Checked = state;
		}
	}


	/// <summary>Toggles the check state of the selected nodes.</summary>
	private void _ToggleChecks()
	{
		List<ThemedTreeNode> nodes = _SelectedNodes.Where(_HasCheckBox).ToList();
		if((_Selected is not null) && _HasCheckBox(_Selected) && !nodes.Contains(_Selected)) { nodes.Add(_Selected); }
		if(nodes.Count == 0) { return; }

		bool value = !(((_Selected is not null) && _HasCheckBox(_Selected)) ? (_Selected._Checked == true) : (nodes[0]._Checked == true));
		foreach(ThemedTreeNode i in nodes) { _SetChecked(i, value, true); }
	}


	/// <summary>Updates the tool tip for the row under the mouse.</summary>
	/// <param name="view">Bounds of the area that shows the rows.</param>
	/// <param name="row">Row index, -1 for none.</param>
	private void _UpdateToolTip(RectangleF view, int row)
	{
		string? tip = null;

		if(_ShowToolTips && (row >= 0) && !_GetRows()[row].Loading)
		{
			_Row hit = _GetRows()[row];
			tip = hit.Node.ToolTip;

			if(tip is null)
			{
				float left = _RowLeft(view, hit.Level);
				if(((left + _EXPANDER_WIDTH) < view.X) || ((left + _MeasureNode(hit.Node)) > view.Right)) { tip = hit.Node.Text; }
			}
		}

		if(ToolTip != tip) { ToolTip = tip; }
	}


	/// <summary>Returns if a node is a node or a descendant of another node.</summary>
	/// <param name="node">Node.</param>
	/// <param name="ancestor">Possible ancestor.</param>
	/// <returns>Returns TRUE if the node is the ancestor or one of its descendants, otherwise returns FALSE.</returns>
	private static bool _IsWithin(ThemedTreeNode? node, ThemedTreeNode ancestor)
	{
		for(ThemedTreeNode? i = node; i is not null; i = i.Parent)
		{
			if(i == ancestor) { return true; }
		}
		return false;
	}


	/// <summary>Adds checked nodes and their checked descendants to a list.</summary>
	/// <param name="nodes">Nodes.</param>
	/// <param name="list">List.</param>
	private static void _AddChecked(ThemedTreeNodeCollection nodes, List<ThemedTreeNode> list)
	{
		foreach(ThemedTreeNode i in nodes)
		{
			if(i._Checked == true) { list.Add(i); }
			_AddChecked(i.Nodes, list);
		}
	}


	/// <summary>Cancels the loading of the children of a node and its descendants.</summary>
	/// <param name="node">Node.</param>
	private static void _CancelLoading(ThemedTreeNode node)
	{
		if(node._Loading is not null)
		{
			node._Loading.Cancel();
			node._Loading = null;
		}
		foreach(ThemedTreeNode i in node.Nodes) { _CancelLoading(i); }
	}


	/// <summary>Loads the children of a node with the node loader.</summary>
	/// <param name="node">Node.</param>
	/// <param name="loader">Node loader.</param>
	private async void _LoadChildren(ThemedTreeNode node, Func<ThemedTreeNode, CancellationToken, Task<IEnumerable<ThemedTreeNode>>> loader)
	{
		CancellationTokenSource cancellation = new();
		IEnumerable<ThemedTreeNode>? children = null;
		Exception? error = null;

		node._Loading = cancellation;
		_InvalidateRows();

		try
		{
			children = (await loader(node, cancellation.Token)).ToList();
		}
		catch(OperationCanceledException) {}
		catch(Exception ex) { error = ex; }

		Application.Instance.AsyncInvoke(() =>
		{
			bool current = (node._Loading == cancellation);
			cancellation.Dispose();
			if(!current) { return; }

			node._Loading = null;
			if(error is not null)
			{
				node._Expanded = false;
				_InvalidateRows();
				_OnNodeLoadFailed(new ThemedTreeNodeErrorEventArgs(node, error));
				return;
			}

			bool? state = node._Checked;
			BeginUpdate();
			try
			{
				if(children is not null) { node.Nodes.AddRange(children); }
				node.LoadOnDemand = false;
				if(_CascadeChecks && (state is bool value))
				{
					_CheckDescendants(node, value);
					_UpdateCheckStates(node);
				}
				_RowsValid = false;
			}
			finally { EndUpdate(); }

			_OnAfterExpand(new ThemedTreeNodeEventArgs(node));
		});
	}


	/// <summary>Selects the next visible node whose text starts with the typed text.</summary>
	/// <param name="c">Typed character.</param>
	private void _Search(char c)
	{
		DateTime now = DateTime.Now;
		if((now - _SearchTime) > _SEARCH_TIMEOUT) { _SearchText = string.Empty; }
		_SearchTime = now;

		bool repeat = ((_SearchText.Length == 1) && (_SearchText[0] == c));
		_SearchText = (repeat ? _SearchText : (_SearchText + c));

		List<_Row> rows = _GetRows();
		int current = _IndexOf(_Selected);
		int start = ((repeat || (_SearchText.Length == 1)) ? (current + 1) : Math.Max(0, current));

		for(int i = 0; i < rows.Count; i++)
		{
			int k = (start + i) % rows.Count;
			if(!rows[k].Loading && rows[k].Node.Text.StartsWith(_SearchText, StringComparison.CurrentCultureIgnoreCase))
			{
				_Select(rows[k].Node, true);
				return;
			}
		}
	}


	/// <summary>Draws the expander of a node.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="x">Left position of the expander.</param>
	/// <param name="y">Top position of the row.</param>
	/// <param name="height">Row height.</param>
	/// <param name="expanded">Determines if the node is expanded.</param>
	/// <param name="color">Color.</param>
	private static void _DrawExpander(Graphics g, float x, float y, float height, bool expanded, Color color)
	{
		float cx = x + (_EXPANDER_WIDTH / 2f), cy = y + (height / 2f);
		Pen pen = new(color, 1.4f);

		g.AntiAlias = true;
		if(expanded)
		{
			g.DrawLines(pen, new PointF(cx - _ARROW_SIZE, cy - (_ARROW_SIZE / 2f)), new PointF(cx, cy + (_ARROW_SIZE / 2f)), new PointF(cx + _ARROW_SIZE, cy - (_ARROW_SIZE / 2f)));
		}
		else { g.DrawLines(pen, new PointF(cx - (_ARROW_SIZE / 2f), cy - _ARROW_SIZE), new PointF(cx + (_ARROW_SIZE / 2f), cy), new PointF(cx - (_ARROW_SIZE / 2f), cy + _ARROW_SIZE)); }
		g.AntiAlias = false;
	}


	/// <summary>Draws a row.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="view">Bounds of the area that shows the rows.</param>
	/// <param name="row">Row.</param>
	/// <param name="index">Row index.</param>
	/// <param name="y">Top position of the row.</param>
	/// <param name="rightToLeft">Determines if the graphics are mirrored.</param>
	/// <remarks>In mirrored graphics, texts, images and check marks are flipped back so they stay readable.</remarks>
	private void _DrawRow(Graphics g, RectangleF view, _Row row, int index, float y, bool rightToLeft)
	{
		bool enabled = Enabled;
		float height = _RowHeight;
		float x = _RowLeft(view, row.Level);
		ThemedTreeNode node = row.Node;

		if(row.Loading)
		{
			Font italic = _GetFont(FontStyle.Italic);
			_Mirroring._DrawText(g, rightToLeft, italic, Colors._Get(Slot.DETAIL_FORE_COLOR), x + _EXPANDER_WIDTH, y + ((height - italic.LineHeight) / 2f), _LoadingText);
			return;
		}

		bool selected = _SelectedSet.Contains(node);
		bool focused = HasFocus;
		Color fore = (!enabled ? Colors._Get(Slot.DISABLED_FORE_COLOR) : (node.ForeColor ?? Colors._Get(Slot.FORE_COLOR)));
		Color detail = (enabled ? Colors._Get(Slot.DETAIL_FORE_COLOR) : fore);
		Color glyph = (enabled ? Colors._Get(Slot.GLYPH_COLOR) : fore);

		if(selected)
		{
			g.FillRectangle(Colors._Get(focused ? Slot.SELECTION_BACK_COLOR : Slot.INACTIVE_SELECTION_BACK_COLOR), view.X, y, view.Width, height);
			if(enabled) { fore = detail = glyph = Colors._Get(focused ? Slot.SELECTION_FORE_COLOR : Slot.INACTIVE_SELECTION_FORE_COLOR); }
		}
		else if((index == _HotRow) && enabled) { g.FillRectangle(Colors._Get(Slot.HOT_BACK_COLOR), view.X, y, view.Width, height); }

		if(focused && _MultiSelect && (node == _Selected))
		{
			g.DrawRectangle(Colors._Get(Slot.HIGHLIGHT_COLOR), view.X, y, view.Width - 1f, height - 1f);
		}

		if(node.HasChildren && !(node._Expanded && (node.Nodes.Count == 0) && !node.IsLoading)) { _DrawExpander(g, x, y, height, node._Expanded, glyph); }
		x += _EXPANDER_WIDTH;

		if(_HasCheckBox(node))
		{
			RectangleF box = new(x, (float) Math.Round(y + ((height - _CHECK_SIZE) / 2f)), _CHECK_SIZE, _CHECK_SIZE);
			Color checkedBack = (enabled ? Colors._Get(Slot.HIGHLIGHT_COLOR) : Colors._Get(Slot.DISABLED_FORE_COLOR));
			bool isChecked = (node._Checked != false);

			if(rightToLeft)
			{
				g.SaveTransform();
				g.TranslateTransform((2f * box.X) + box.Width, 0f);
				g.ScaleTransform(-1f, 1f);
			}
			_ControlRenderer._DrawGlyph(g, box, node._Checked, false, (isChecked ? checkedBack : Colors._Get(Slot.BACK_COLOR)), (isChecked ? checkedBack : (enabled ? Colors._Get(Slot.GLYPH_COLOR) : checkedBack)), Colors._Get(enabled ? Slot.CHECK_MARK_COLOR : Slot.DISABLED_BACK_COLOR));
			if(rightToLeft) { g.RestoreTransform(); }
			x += _CHECK_SIZE + _CHECK_SPACING;
		}

		Image? image = _GetImage(node);
		if(image is not null)
		{
			RectangleF bounds = new(x, y + ((height - _IMAGE_SIZE) / 2f), _IMAGE_SIZE, _IMAGE_SIZE);

			_Mirroring._DrawImage(g, rightToLeft, ThemeImages.Resolve(image, Colors.EffectiveTheme, node), bounds);
			if(!enabled) { g.FillRectangle(new Color(Colors._Get(Slot.DISABLED_BACK_COLOR), 0.55f), bounds); }
			x += _IMAGE_SIZE + _IMAGE_SPACING;
		}

		Font font = _GetFont(node.FontStyle);
		x += _Mirroring._DrawText(g, rightToLeft, font, fore, x, y + ((height - font.LineHeight) / 2f), node.Text);

		if(!string.IsNullOrEmpty(node.Detail))
		{
			x += _DETAIL_SPACING;
			_Mirroring._DrawText(g, rightToLeft, Font, detail, x, y + ((height - Font.LineHeight) / 2f), node.Detail);
		}
	}


	/// <summary>Returns the bounds of the vertical scroll bar thumb.</summary>
	/// <param name="view">Bounds of the area that shows the rows.</param>
	/// <returns>Returns the bounds.</returns>
	private RectangleF _VerticalThumb(RectangleF view)
	{
		int rows = _GetRows().Count;
		int full = _FullRows(view);
		float track = view.Height;
		float height = Math.Min(track, Math.Max(_MINIMUM_THUMB, track * full / Math.Max(1, rows)));
		float top = view.Y + ((rows <= full) ? 0f : ((track - height) * _TopRow / (rows - full)));

		return new RectangleF(view.Right, top, _SCROLLBAR_WIDTH, height);
	}


	/// <summary>Returns the bounds of the horizontal scroll bar thumb.</summary>
	/// <param name="view">Bounds of the area that shows the rows.</param>
	/// <returns>Returns the bounds.</returns>
	private RectangleF _HorizontalThumb(RectangleF view)
	{
		float content = _GetContentWidth();
		float track = view.Width;
		float width = Math.Min(track, Math.Max(_MINIMUM_THUMB, track * view.Width / Math.Max(1f, content)));
		float range = Math.Max(1f, content - view.Width);
		float left = view.X + ((track - width) * Math.Clamp(_ScrollX / range, 0f, 1f));

		return new RectangleF(left, view.Bottom, width, _SCROLLBAR_WIDTH);
	}


	/// <summary>Draws a scroll bar.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="track">Bounds of the track.</param>
	/// <param name="thumb">Bounds of the thumb.</param>
	/// <param name="dragged">Determines if the thumb is dragged.</param>
	private void _DrawScrollBar(Graphics g, RectangleF track, RectangleF thumb, bool dragged)
	{
		Color fore = Colors._Get(Slot.FORE_COLOR);

		g.FillRectangle(_GetBackColor(), track);
		g.FillRectangle(new Color(fore, 0.06f), track);
		g.FillRectangle(new Color(fore, dragged ? 0.55f : 0.3f), thumb.X + 2f, thumb.Y + 2f, Math.Max(0f, thumb.Width - 4f), Math.Max(0f, thumb.Height - 4f));
	}


	/// <summary>Returns the back color of the control.</summary>
	/// <returns>Returns the back color for the current state.</returns>
	private Color _GetBackColor()
	{
		return Colors._Get(Enabled ? Slot.BACK_COLOR : Slot.DISABLED_BACK_COLOR);
	}


	/// <summary>Handles a key.</summary>
	/// <param name="e">Event arguments; <see cref="KeyEventArgs.Handled"/> is set if the key has been handled.</param>
	private void _HandleKey(KeyEventArgs e)
	{
		List<_Row> rows = _GetRows();
		int current = _IndexOf(_Selected);
		_Layout(out RectangleF view, out _, out _);
		int page = Math.Max(1, _FullRows(view) - 1);
		Keys modifiers = e.Modifiers;
		bool shift = (_MultiSelect && modifiers.HasFlag(Keys.Shift));
		bool control = (_MultiSelect && modifiers.HasFlag(Keys.Control));

		int? target = null;
		int direction = 1;
		if((modifiers & ~(Keys.Shift | Keys.Control)) == Keys.None)
		{
			switch(e.Key)
			{
				case Keys.Down:
					target = current + 1;
					break;
				case Keys.Up:
					target = ((current < 0) ? 0 : (current - 1));
					direction = -1;
					break;
				case Keys.PageDown:
					target = current + page;
					break;
				case Keys.PageUp:
					target = current - page;
					direction = -1;
					break;
				case Keys.Home:
					target = 0;
					break;
				case Keys.End:
					target = rows.Count - 1;
					direction = -1;
					break;
			}
		}

		if(target is int row)
		{
			if(_RowNode(row, direction) is ThemedTreeNode node)
			{
				if(shift)
				{
					_SelectRange(node, control);
				}
				else if(control)
				{
					_SetFocus(node);
				}
				else { _Select(node, true); }
			}
			e.Handled = true;
			return;
		}

		if(control && (e.Key == Keys.A) && !modifiers.HasFlag(Keys.Shift))
		{
			SelectAll();
			e.Handled = true;
			return;
		}

		if(e.KeyData == (Keys.Control | Keys.Space))
		{
			if(_MultiSelect && (_Selected is not null)) { _ToggleSelected(_Selected); }
			e.Handled = true;
			return;
		}

		if((modifiers & (Keys.Control | Keys.Alt)) != Keys.None) { return; }

		switch(e.Key)
		{
			case Keys.Space:
				if(!_CheckBoxes) { return; }
				_ToggleChecks();
				break;
			case Keys.Left:
				if(_Selected is null) { return; }
				if(_Selected._Expanded && _Selected.HasChildren)
				{
					_Selected.Collapse();
				}
				else if(_Selected.Parent is not null) { _Select(_Selected.Parent, true); }
				break;
			case Keys.Right:
				if(_Selected is null) { return; }
				if(!_Selected._Expanded && _Selected.HasChildren)
				{
					_Selected.Expand();
				}
				else if(_Selected._Expanded && (_Selected.Nodes.Count > 0)) { _Select(_Selected.Nodes[0], true); }
				break;
			case Keys.Add:
				_Selected?.Expand();
				break;
			case Keys.Subtract:
				_Selected?.Collapse();
				break;
			case Keys.Multiply:
				_Selected?.ExpandAll();
				break;
			case Keys.F2:
				if((_Selected is null) || !_LabelEdit) { return; }
				BeginEdit(_Selected);
				break;
			case Keys.Enter:
				if(_Selected is null) { return; }
				_OnNodeActivated(new ThemedTreeNodeEventArgs(_Selected));
				break;
			default:
				if(!e.IsChar || char.IsControl(e.KeyChar)) { return; }

				switch(e.KeyChar)
				{
					case '+':
						_Selected?.Expand();
						break;
					case '-':
						_Selected?.Collapse();
						break;
					case '*':
						_Selected?.ExpandAll();
						break;
					default:
						_Search(e.KeyChar);
						break;
				}
				break;
		}
		e.Handled = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Expands a node.</summary>
	/// <param name="node">Node.</param>
	internal void _Expand(ThemedTreeNode node)
	{
		if(node._Expanded || !node.HasChildren) { return; }

		bool? state = node._Checked;
		ThemedTreeNodeCancelEventArgs e = new(node);
		_OnBeforeExpand(e);
		if(e.Cancel) { return; }

		if(node.LoadOnDemand && (node.Nodes.Count > 0))
		{
			node.LoadOnDemand = false;
			if(_CascadeChecks && (state is bool value))
			{
				_CheckDescendants(node, value);
				_UpdateCheckStates(node);
			}
		}
		node._Expanded = true;
		node._Width = null;

		if(node.LoadOnDemand)
		{
			if(NodeLoader is Func<ThemedTreeNode, CancellationToken, Task<IEnumerable<ThemedTreeNode>>> loader)
			{
				_LoadChildren(node, loader);
				return;
			}
			node.LoadOnDemand = false;
		}

		_InvalidateRows();
		_OnAfterExpand(new ThemedTreeNodeEventArgs(node));
	}


	/// <summary>Collapses a node.</summary>
	/// <param name="node">Node.</param>
	internal void _Collapse(ThemedTreeNode node)
	{
		if(!node._Expanded) { return; }

		ThemedTreeNodeCancelEventArgs e = new(node);
		_OnBeforeCollapse(e);
		if(e.Cancel) { return; }

		if(node._Loading is not null)
		{
			node._Loading.Cancel();
			node._Loading = null;
		}
		node._Expanded = false;
		node._Width = null;

		if(_SelectedNodes.Any(m => (m != node) && _IsWithin(m, node)) || ((_Selected != node) && _IsWithin(_Selected, node)))
		{
			List<ThemedTreeNode> keep = _SelectedNodes.Where(m => (m == node) || !_IsWithin(m, node)).ToList();
			ThemedTreeNode? focus = _Selected;

			if((focus is not null) && (focus != node) && _IsWithin(focus, node))
			{
				focus = node;
				if(!keep.Contains(node)) { keep.Add(node); }
			}
			_ApplySelection(keep, focus, (((_Anchor is not null) && (_Anchor != node) && _IsWithin(_Anchor, node)) ? node : _Anchor), false);
		}
		_InvalidateRows();
		if((_EditNode is not null) && (_EditNode != node) && _IsWithin(_EditNode, node)) { EndEdit(false); }
		_OnAfterCollapse(new ThemedTreeNodeEventArgs(node));
	}


	/// <summary>Expands the parents of a node and scrolls the tree so that the node is visible.</summary>
	/// <param name="node">Node.</param>
	internal void _EnsureVisible(ThemedTreeNode node)
	{
		Stack<ThemedTreeNode> parents = new();
		for(ThemedTreeNode? i = node.Parent; i is not null; i = i.Parent) { parents.Push(i); }

		BeginUpdate();
		try
		{
			while(parents.Count > 0) { _Expand(parents.Pop()); }
		}
		finally { EndUpdate(); }

		_ScrollTo(_IndexOf(node));
	}


	/// <summary>Called when a node has changed.</summary>
	/// <param name="node">Node.</param>
	/// <param name="measure">Determines if the size of the node content has changed.</param>
	internal void _OnNodeChanged(ThemedTreeNode node, bool measure)
	{
		if(measure) { _ContentWidth = null; }
		_Invalidate();
	}


	/// <summary>Called when the children of a node or the root nodes have changed.</summary>
	/// <param name="owner">Node whose children have changed, NULL for the root nodes.</param>
	/// <remarks>With <see cref="CascadeChecks"/>, the check state of the node is updated from its children.</remarks>
	internal void _OnStructureChanged(ThemedTreeNode? owner)
	{
		if(_CascadeChecks && (owner is not null)) { _UpdateCheckStates(owner); }
		_InvalidateRows();
	}


	/// <summary>Returns if a node is selected.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns TRUE if the node is selected, otherwise returns FALSE.</returns>
	internal bool _IsSelected(ThemedTreeNode node)
	{
		return _SelectedSet.Contains(node);
	}


	/// <summary>Sets the check state of a node.</summary>
	/// <param name="node">Node.</param>
	/// <param name="value">Check state.</param>
	/// <param name="user">Determines if the user has changed the state; then <see cref="BeforeCheck"/> can cancel the change.</param>
	internal void _SetChecked(ThemedTreeNode node, bool? value, bool user)
	{
		if(value == node._Checked) { return; }

		if(user)
		{
			ThemedTreeNodeCancelEventArgs e = new(node);
			_OnBeforeCheck(e);
			if(e.Cancel) { return; }
		}

		node._Checked = value;
		if(_CascadeChecks)
		{
			if(value is bool state) { _CheckDescendants(node, state); }
			_UpdateCheckStates(node.Parent);
		}

		_Invalidate();
		_OnAfterCheck(new ThemedTreeNodeEventArgs(node));
	}


	/// <summary>Called when a node has been removed.</summary>
	/// <param name="node">Node.</param>
	internal void _OnNodeRemoved(ThemedTreeNode node)
	{
		_CancelLoading(node);
		if(_IsWithin(_EditNode, node)) { EndEdit(true); }
		if(_IsWithin(_DragNode, node)) { _EndPress(); }
		if(_PendingSelect is not null && _IsWithin(_PendingSelect, node)) { _PendingSelect = null; }

		if(_IsWithin(_Selected, node) || _IsWithin(_Anchor, node) || _SelectedNodes.Any(m => _IsWithin(m, node)))
		{
			_ApplySelection(_SelectedNodes.Where(m => !_IsWithin(m, node)).ToList(), (_IsWithin(_Selected, node) ? null : _Selected), (_IsWithin(_Anchor, node) ? null : _Anchor), false);
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="SelectedNodeChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSelectedNodeChanged(EventArgs e)
	{
		SelectedNodeChanged?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="SelectionChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSelectionChanged(EventArgs e)
	{
		SelectionChanged?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="BeforeCheck"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnBeforeCheck(ThemedTreeNodeCancelEventArgs e)
	{
		BeforeCheck?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="AfterCheck"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnAfterCheck(ThemedTreeNodeEventArgs e)
	{
		AfterCheck?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="NodeActivated"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnNodeActivated(ThemedTreeNodeEventArgs e)
	{
		NodeActivated?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="BeforeExpand"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnBeforeExpand(ThemedTreeNodeCancelEventArgs e)
	{
		BeforeExpand?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="AfterExpand"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnAfterExpand(ThemedTreeNodeEventArgs e)
	{
		AfterExpand?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="BeforeCollapse"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnBeforeCollapse(ThemedTreeNodeCancelEventArgs e)
	{
		BeforeCollapse?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="AfterCollapse"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnAfterCollapse(ThemedTreeNodeEventArgs e)
	{
		AfterCollapse?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="NodeLoadFailed"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnNodeLoadFailed(ThemedTreeNodeErrorEventArgs e)
	{
		NodeLoadFailed?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the selected node has changed.</summary>
	/// <remarks>With <see cref="MultiSelect"/>, the selected node is the focused node.</remarks>
	public event EventHandler? SelectedNodeChanged;

	/// <summary>Occurs when the selected nodes have changed.</summary>
	public event EventHandler? SelectionChanged;

	/// <summary>Occurs before the user checks or unchecks a node; the event handler can cancel it.</summary>
	public event EventHandler<ThemedTreeNodeCancelEventArgs>? BeforeCheck;

	/// <summary>Occurs after the check state of a node has changed.</summary>
	/// <remarks>With <see cref="CascadeChecks"/>, the event is raised for the changed node only, not for its descendants and parents.</remarks>
	public event EventHandler<ThemedTreeNodeEventArgs>? AfterCheck;

	/// <summary>Occurs when a node is activated with a double click or the Enter key.</summary>
	public event EventHandler<ThemedTreeNodeEventArgs>? NodeActivated;

	/// <summary>Occurs before a node is expanded; the event handler can cancel the expansion or add the children of a node that loads
	///          them on demand.</summary>
	public event EventHandler<ThemedTreeNodeCancelEventArgs>? BeforeExpand;

	/// <summary>Occurs after a node has been expanded and its children have been loaded.</summary>
	public event EventHandler<ThemedTreeNodeEventArgs>? AfterExpand;

	/// <summary>Occurs before a node is collapsed; the event handler can cancel it.</summary>
	public event EventHandler<ThemedTreeNodeCancelEventArgs>? BeforeCollapse;

	/// <summary>Occurs after a node has been collapsed.</summary>
	public event EventHandler<ThemedTreeNodeEventArgs>? AfterCollapse;

	/// <summary>Occurs when the <see cref="NodeLoader"/> has failed to load the children of a node.</summary>
	/// <remarks>The node is collapsed and keeps <see cref="ThemedTreeNode.LoadOnDemand"/>, so expanding it tries again.</remarks>
	public event EventHandler<ThemedTreeNodeErrorEventArgs>? NodeLoadFailed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the color table.</summary>
	public ThemedTreeViewColors Colors
	{
		get;
	}


	/// <summary>Gets the root nodes.</summary>
	public ThemedTreeNodeCollection Nodes
	{
		get;
	}


	/// <summary>Gets the images by key.</summary>
	/// <remarks>Nodes with an <see cref="ThemedTreeNode.ImageKey"/> show the image with this key.</remarks>
	public IDictionary<string, Image> Images
	{
		get { return _Images; }
	}


	/// <summary>Gets or sets the font.</summary>
	public Font Font
	{
		get { return (_Font ?? SystemFonts.Default()); }
		set
		{
			if(value == _Font) { return; }

			_Font = value;
			_ClearWidths(Nodes);
			_InvalidateRows();
		}
	}


	/// <summary>Gets or sets if several nodes can be selected.</summary>
	/// <remarks>With multiple selection, Ctrl+click adds or removes nodes, Shift+click selects ranges, Ctrl+A selects all visible
	///          nodes, and Ctrl+arrow keys move the focus without changing the selection. The default is FALSE.</remarks>
	public bool MultiSelect
	{
		get { return _MultiSelect; }
		set
		{
			if(value == _MultiSelect) { return; }

			_MultiSelect = value;
			if(!value) { _Select(_Selected, false); }
			Invalidate();
		}
	}


	/// <summary>Gets the selected nodes.</summary>
	/// <remarks>The nodes are returned in the order they have been selected. Without <see cref="MultiSelect"/>, the list contains
	///          <see cref="SelectedNode"/> only.</remarks>
	public IReadOnlyList<ThemedTreeNode> SelectedNodes
	{
		get { return _SelectedNodes.ToArray(); }
	}


	/// <summary>Gets or sets if the nodes show check boxes.</summary>
	/// <remarks>Single nodes can hide their check box with <see cref="ThemedTreeNode.ShowCheckBox"/>. The space key toggles the check
	///          boxes of the selected nodes. The default is FALSE.</remarks>
	public bool CheckBoxes
	{
		get { return _CheckBoxes; }
		set
		{
			if(value == _CheckBoxes) { return; }

			_CheckBoxes = value;
			_ClearWidths(Nodes);
			_InvalidateRows();
		}
	}


	/// <summary>Gets or sets if check states are passed on to descendants and parents.</summary>
	/// <remarks>If set, checking a node checks or unchecks all its descendants, and a parent is checked if all its children are checked,
	///          unchecked if none is checked and indeterminate otherwise. Children loaded on demand take the state of a checked or
	///          unchecked parent. The default is FALSE.</remarks>
	public bool CascadeChecks
	{
		get { return _CascadeChecks; }
		set
		{
			_CascadeChecks = value;
			Invalidate();
		}
	}


	/// <summary>Gets or sets if tool tips are shown.</summary>
	/// <remarks>A node shows its <see cref="ThemedTreeNode.ToolTip"/>, or its text if the text does not fit. The default is TRUE.</remarks>
	public bool ShowToolTips
	{
		get { return _ShowToolTips; }
		set
		{
			_ShowToolTips = value;
			if(!value) { ToolTip = null; }
		}
	}


	/// <summary>Gets or sets the selected node.</summary>
	/// <remarks>Selecting a node expands its parents and scrolls it into view. Setting the node selects only this node; with
	///          <see cref="MultiSelect"/>, the selected node is the focused node.</remarks>
	/// <exception cref="ArgumentException">Thrown when the node is not in this tree view.</exception>
	public ThemedTreeNode? SelectedNode
	{
		get { return _Selected; }
		set
		{
			if((value is not null) && (value.TreeView != this)) { throw new ArgumentException("The node is not in this tree view.", nameof(value)); }
			_Select(value, true);
		}
	}


	/// <summary>Gets or sets if the border is shown.</summary>
	/// <remarks>Tree views in docked panes usually have no border. The default is TRUE.</remarks>
	public bool ShowBorder
	{
		get { return _ShowBorder; }
		set
		{
			if(value == _ShowBorder) { return; }

			_ShowBorder = value;
			_ClampScroll();
			Invalidate();
		}
	}


	/// <summary>Gets or sets the indentation of a level.</summary>
	/// <remarks>The default is 16.</remarks>
	public int Indent
	{
		get { return _Indent; }
		set
		{
			value = Math.Max(0, value);
			if(value == _Indent) { return; }

			_Indent = value;
			_InvalidateRows();
		}
	}


	/// <summary>Gets or sets the text of the row that is shown while the children of a node are loaded.</summary>
	public string LoadingText
	{
		get { return _LoadingText; }
		set
		{
			_LoadingText = (value ?? string.Empty);
			_InvalidateRows();
		}
	}


	/// <summary>Gets or sets the function that loads the children of nodes with <see cref="ThemedTreeNode.LoadOnDemand"/>.</summary>
	/// <remarks>The function is called when such a node is expanded and has no children yet; it returns the children, which the tree
	///          view adds to the node. While it runs, the node shows a loading row. Collapsing the node cancels the loading. If the
	///          function is NULL, the children are added in the <see cref="BeforeExpand"/> event.</remarks>
	public Func<ThemedTreeNode, CancellationToken, Task<IEnumerable<ThemedTreeNode>>>? NodeLoader
	{
		get; set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Suspends drawing while many nodes are changed.</summary>
	/// <remarks>Every call has to be followed by a call of <see cref="EndUpdate"/>.</remarks>
	public void BeginUpdate()
	{
		_UpdateCount++;
	}


	/// <summary>Resumes drawing after <see cref="BeginUpdate"/>.</summary>
	public void EndUpdate()
	{
		if(_UpdateCount == 0) { return; }

		_UpdateCount--;
		if(_UpdateCount > 0) { return; }

		_ClampScroll();
		Invalidate();
	}


	/// <summary>Expands all nodes.</summary>
	/// <remarks>Nodes that load their children on demand are expanded, but their children are not expanded after loading.</remarks>
	public void ExpandAll()
	{
		BeginUpdate();
		try
		{
			foreach(ThemedTreeNode i in Nodes) { i.ExpandAll(); }
		}
		finally { EndUpdate(); }
	}


	/// <summary>Collapses all nodes.</summary>
	public void CollapseAll()
	{
		BeginUpdate();
		try
		{
			foreach(ThemedTreeNode i in Nodes) { i.CollapseAll(); }
		}
		finally { EndUpdate(); }
	}


	/// <summary>Selects all visible nodes.</summary>
	/// <remarks>Without <see cref="MultiSelect"/>, the method does nothing.</remarks>
	public void SelectAll()
	{
		if(!_MultiSelect) { return; }

		List<ThemedTreeNode> nodes = _GetRows().Where(m => !m.Loading).Select(m => m.Node).ToList();
		_ApplySelection(nodes, (_Selected ?? nodes.FirstOrDefault()), (_Anchor ?? nodes.FirstOrDefault()), false);
	}


	/// <summary>Inverts the selection of the visible nodes.</summary>
	/// <remarks>Without <see cref="MultiSelect"/>, the method does nothing. Selected nodes in collapsed branches are deselected.</remarks>
	public void InvertSelection()
	{
		if(!_MultiSelect) { return; }

		List<ThemedTreeNode> nodes = _GetRows().Where(m => (!m.Loading) && (!_SelectedSet.Contains(m.Node))).Select(m => m.Node).ToList();
		_ApplySelection(nodes, nodes.FirstOrDefault(), nodes.FirstOrDefault(), false);
	}


	/// <summary>Clears the selection.</summary>
	public void ClearSelection()
	{
		_ApplySelection(Array.Empty<ThemedTreeNode>(), null, null, false);
	}


	/// <summary>Returns the checked nodes.</summary>
	/// <returns>Returns all nodes whose check state is TRUE, in tree order.</returns>
	public IReadOnlyList<ThemedTreeNode> GetCheckedNodes()
	{
		List<ThemedTreeNode> rval = new();
		_AddChecked(Nodes, rval);

		return rval;
	}


	/// <summary>Returns the node at a position.</summary>
	/// <param name="location">Position in the control.</param>
	/// <returns>Returns the node, NULL if there is no node at the position.</returns>
	public ThemedTreeNode? GetNodeAt(PointF location)
	{
		int row = _RowAt(_Mirroring._Point(location, Width, TextDirection.IsRightToLeft(this)));
		return (((row < 0) || _GetRows()[row].Loading) ? null : _GetRows()[row].Node);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Changed event of the color table.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void Colors_Changed(object? sender, EventArgs e)
	{
		Invalidate();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		List<_Row> rows = _GetRows();
		float height = _RowHeight;

		bool rightToLeft = TextDirection.IsRightToLeft(this);

		_ClampScroll();
		_Layout(out RectangleF view, out bool vertical, out bool horizontal);

		g.Clear(_GetBackColor());
		_Mirroring._Begin(g, Width, rightToLeft);

		for(int i = _TopRow; i < rows.Count; i++)
		{
			float y = view.Y + ((i - _TopRow) * height);
			if(y >= view.Bottom) { break; }

			_DrawRow(g, view, rows[i], i, y, rightToLeft);
		}

		_DrawDrop(g, view);

		if(vertical) { _DrawScrollBar(g, new RectangleF(view.Right, view.Y, _SCROLLBAR_WIDTH, view.Height), _VerticalThumb(view), (_VerticalGrip is not null)); }
		if(horizontal) { _DrawScrollBar(g, new RectangleF(view.X, view.Bottom, view.Width, _SCROLLBAR_WIDTH), _HorizontalThumb(view), (_HorizontalGrip is not null)); }
		if(vertical && horizontal) { g.FillRectangle(_GetBackColor(), view.Right, view.Bottom, _SCROLLBAR_WIDTH, _SCROLLBAR_WIDTH); }

		float border = _BorderWidth;
		if(border > 0f)
		{
			Color color = Colors._Get(!Enabled ? Slot.DISABLED_BORDER_COLOR : (HasFocus ? Slot.FOCUS_COLOR : Slot.BORDER_COLOR));

			g.FillRectangle(_GetBackColor(), 0f, 0f, border, Height);
			g.DrawRectangle(color, 0f, 0f, Width - 1f, Height - 1f);
		}
		_Mirroring._End(g, rightToLeft);

		Accessibility._Update(this);
	}


	/// <inheritdoc/>
	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		PointF location = _Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this));
		if(e.Handled || !Enabled) { return; }

		bool hadFocus = HasFocus;
		EndEdit(false);
		_CancelScheduledEdit();
		_EndPress();
		_PendingSelect = null;
		_PendingToggle = false;

		Focus();
		_Layout(out RectangleF view, out bool vertical, out bool horizontal);

		if(vertical && (location.X >= view.Right) && (location.Y < view.Bottom))
		{
			RectangleF thumb = _VerticalThumb(view);
			if(thumb.Contains(location))
			{
				_VerticalGrip = location.Y - thumb.Y;
				CaptureMouse();
			}
			else { _SetTopRow(_TopRow + ((location.Y < thumb.Y) ? -_FullRows(view) : _FullRows(view))); }

			Invalidate();
			e.Handled = true;
			return;
		}

		if(horizontal && (location.Y >= view.Bottom) && (location.X < view.Right))
		{
			RectangleF thumb = _HorizontalThumb(view);
			if(thumb.Contains(location))
			{
				_HorizontalGrip = location.X - thumb.X;
				CaptureMouse();
			}
			else { _SetScrollX(_ScrollX + ((location.X < thumb.X) ? -view.Width : view.Width)); }

			Invalidate();
			e.Handled = true;
			return;
		}

		int row = _RowAt(location);
		if((row < 0) || _GetRows()[row].Loading)
		{
			e.Handled = true;
			return;
		}

		_Row hit = _GetRows()[row];
		ThemedTreeNode node = hit.Node;
		float x = _RowLeft(view, hit.Level) + _EXPANDER_WIDTH;
		bool primary = (e.Buttons == MouseButtons.Primary);
		e.Handled = true;

		if(primary && node.HasChildren && (location.X >= (x - _EXPANDER_WIDTH)) && (location.X < x))
		{
			node.Toggle();
			return;
		}

		if(primary && _HasCheckBox(node) && (location.X >= x) && (location.X < (x + _CHECK_SIZE + _CHECK_SPACING)))
		{
			_SetChecked(node, (node._Checked != true), true);
			return;
		}

		bool shift = (_MultiSelect && e.Modifiers.HasFlag(Keys.Shift));
		bool control = (_MultiSelect && e.Modifiers.HasFlag(Keys.Control));
		bool wasSelected = (hadFocus && (_Selected == node) && (_SelectedNodes.Count == 1));

		bool secondary = (e.Buttons == MouseButtons.Alternate);

		if((primary || secondary) && !shift)
		{
			_DragStart = location;
			_DragNode = node;
			_DragButton = e.Buttons;
		}
		if(primary && !shift && !control)
		{
			if(_LabelEdit && wasSelected && (e.Modifiers == Keys.None) && (location.X >= _TextLeft(view, hit))) { _ScheduleEdit(node); }
		}

		if(shift)
		{
			_SelectRange(node, control);
		}
		else if(control)
		{
			if(primary && _SelectedSet.Contains(node))
			{
				_SetFocus(node);
				_Anchor = node;
				_PendingSelect = node;
				_PendingToggle = true;
			}
			else if(primary)
			{
				_ToggleSelected(node);
			}
			else { _SetFocus(node); }
		}
		else if(_MultiSelect && _SelectedSet.Contains(node) && (_SelectedNodes.Count > 1))
		{
			_SetFocus(node);
			_Anchor = node;
			_PendingSelect = (primary ? node : null);
		}
		else { _Select(node, true); }
	}


	/// <inheritdoc/>
	protected override void OnMouseDoubleClick(MouseEventArgs e)
	{
		base.OnMouseDoubleClick(e);
		PointF location = _Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this));
		_CancelScheduledEdit();
		if(e.Handled || !Enabled || (e.Buttons != MouseButtons.Primary)) { return; }

		int row = _RowAt(location);
		if((row < 0) || _GetRows()[row].Loading) { return; }

		_Layout(out RectangleF view, out _, out _);
		_Row hit = _GetRows()[row];
		float x = _RowLeft(view, hit.Level);
		if((location.X >= x) && (location.X < (x + _EXPANDER_WIDTH))) { return; }

		if(hit.Node.HasChildren) { hit.Node.Toggle(); }
		_OnNodeActivated(new ThemedTreeNodeEventArgs(hit.Node));
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		PointF location = _Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this));

		if((_DragStart is PointF start) && (e.Buttons == _DragButton) && _AllowNodeDrag)
		{
			if((Math.Abs(location.X - start.X) + Math.Abs(location.Y - start.Y)) >= _DRAG_DISTANCE) { _StartDrag(); }
			return;
		}

		_Layout(out RectangleF view, out _, out _);

		if(_VerticalGrip is float vertical)
		{
			int rows = _GetRows().Count;
			int full = _FullRows(view);
			float track = view.Height - _VerticalThumb(view).Height;

			if(track > 0f) { _SetTopRow((int) Math.Round((location.Y - vertical - view.Y) / track * (rows - full))); }
			return;
		}

		if(_HorizontalGrip is float horizontal)
		{
			float track = view.Width - _HorizontalThumb(view).Width;
			if(track > 0f) { _SetScrollX((location.X - horizontal - view.X) / track * (_GetContentWidth() - view.Width)); }
			return;
		}

		int row = _RowAt(location);
		if((row >= 0) && _GetRows()[row].Loading) { row = -1; }
		if(row == _HotRow) { return; }

		_HotRow = row;
		_UpdateToolTip(view, row);
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);

		// GTK shows the context menu only for unhandled mouse events; it is shown here because the right button can also drag nodes.
		bool menu = (Eto.Platform.Instance.IsGtk && (e.Buttons == MouseButtons.Alternate) && (_DragNode is ThemedTreeNode pressed) && (GetNodeAt(e.Location) == pressed));
		_EndPress();
		if(menu && (ContextMenu is not null))
		{
			ContextMenu.Show();
			e.Handled = true;
			return;
		}

		if(_PendingSelect is ThemedTreeNode pending)
		{
			bool toggle = _PendingToggle;

			_PendingSelect = null;
			_PendingToggle = false;
			if(GetNodeAt(e.Location) == pending)
			{
				if(toggle)
				{
					_ToggleSelected(pending);
				}
				else { _Select(pending, true); }
			}
		}

		if((_VerticalGrip is null) && (_HorizontalGrip is null)) { return; }

		_VerticalGrip = _HorizontalGrip = null;
		ReleaseMouseCapture();
		Invalidate();
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnMouseLeave(MouseEventArgs e)
	{
		base.OnMouseLeave(e);
		if(_HotRow < 0) { return; }

		_HotRow = -1;
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		if(e.Handled) { return; }

		int direction = ((e.Delta.Height > 0f) ? -1 : 1);
		if(e.Modifiers.HasFlag(Keys.Shift) || ((e.Delta.Height == 0f) && (e.Delta.Width != 0f)))
		{
			direction = (((e.Delta.Height != 0f) ? e.Delta.Height : e.Delta.Width) > 0f) ? -1 : 1;
			_SetScrollX(_ScrollX + (direction * _WHEEL_WIDTH));
		}
		else { _SetTopRow(_TopRow + (direction * _WHEEL_ROWS)); }
		e.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if(e.Handled || !Enabled) { return; }

		_HandleKey(e);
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
	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		_HotRow = -1;
		Invalidate();
	}


	/// <inheritdoc/>
	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		_ClampScroll();
		Invalidate();
		_UpdateEditor();
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing)
		{
			Colors.Changed -= Colors_Changed;
			foreach(ThemedTreeNode i in Nodes) { _CancelLoading(i); }
			_ClearFonts();
			_EditTimer?.Dispose();
			_ExpandTimer?.Dispose();
			_DragScrollTimer?.Dispose();
		}
		base.Dispose(disposing);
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
		get { return false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] _IAccessibleControl                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>The tree exposes its visible rows as a flat list of items with levels, like native tree views do. The item of the
	///          focused node has the keyboard focus while the tree has the focus.</remarks>
	_AccessibleElement _IAccessibleControl._GetAccessibleElement()
	{
		bool focused = HasFocus;
		bool rightToLeft = TextDirection.IsRightToLeft(this);
		List<_Row> rows = _GetRows();
		float height = _RowHeight;
		_Layout(out RectangleF view, out _, out _);

		_AccessibleElement rval = new(this, _AccessibleRole.TREE, null) { _Focused = (focused && (_Selected is null)), _Enabled = Enabled, _Bounds = new RectangleF(0f, 0f, Width, Height) };

		for(int i = 0; i < rows.Count; i++)
		{
			if(rows[i].Loading) { continue; }

			ThemedTreeNode node = rows[i].Node;
			RectangleF bounds = new(view.X, view.Y + ((i - _TopRow) * height), view.Width, height);
			bool checkable = _HasCheckBox(node);

			rval._Children.Add(new _AccessibleElement(node, _AccessibleRole.TREE_ITEM, node.Text)
							   {
								   _Description = (node.Detail ?? node.ToolTip),
								   _Level = rows[i].Level + 1,
								   _Expanded = (node.HasChildren ? node._Expanded : null),
								   _Checkable = checkable,
								   _Checked = (checkable ? node._Checked : false),
								   _Selectable = true,
								   _Selected = _SelectedSet.Contains(node),
								   _Focused = (focused && (node == _Selected)),
								   _Enabled = Enabled,
								   _Showing = ((bounds.Bottom > view.Y) && (bounds.Y < view.Bottom)),
								   _Bounds = _Mirroring._Rectangle(bounds, Width, rightToLeft),
								   _Select = () => _Select(node, true),
								   _Expand = (node.HasChildren ? (m => { if(m) { node.Expand(); } else { node.Collapse(); } }) : null),
								   _Toggle = (checkable ? () => _SetChecked(node, (node._Checked != true), true) : null),
								   _Invoke = () => _OnNodeActivated(new ThemedTreeNodeEventArgs(node))
							   });
		}

		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [struct] _Row                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This structure describes a visible row.</summary>
	/// <param name="Node">Node of the row; for a loading row the node whose children are loaded.</param>
	/// <param name="Level">Level of the row.</param>
	/// <param name="Loading">Determines if the row is the loading row of a node.</param>
	private readonly record struct _Row(ThemedTreeNode Node, int Level, bool Loading);
}
