namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;
using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Spellbook.Controls.ThemedTreeViewColors._Slot;



public partial class ThemedTreeView
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Data format that marks nodes dragged from a tree view.</summary>
	private const string _DRAG_FORMAT = "application/x-robbiblubber-spellbook-tree-nodes";

	/// <summary>Distance the mouse has to move before a drag starts.</summary>
	private const float _DRAG_DISTANCE = 5f;

	/// <summary>Time a collapsed node has to be hovered during a drag before it expands.</summary>
	private const double _DRAG_EXPAND_DELAY = 0.8;

	/// <summary>Interval of the automatic scrolling during a drag.</summary>
	private const double _DRAG_SCROLL_INTERVAL = 0.12;

	/// <summary>Width of the drop line.</summary>
	private const float _DROP_LINE = 2f;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Determines if the user can drag nodes.</summary>
	private bool _AllowNodeDrag = false;

	/// <summary>Position where the mouse button has been pressed on a node, NULL if no drag can start.</summary>
	private PointF? _DragStart = null;

	/// <summary>Node the mouse button has been pressed on.</summary>
	private ThemedTreeNode? _DragNode = null;

	/// <summary>Nodes of the running drag operation started by this tree view, NULL if there is none.</summary>
	private IReadOnlyList<ThemedTreeNode>? _DragNodes = null;

	/// <summary>Drag effects allowed by the running drag operation started by this tree view.</summary>
	private DragEffects _DragEffects = DragEffects.None;

	/// <summary>Mouse button that has been pressed on a node.</summary>
	private MouseButtons _DragButton = MouseButtons.None;

	/// <summary>Determines if the running drag operation started by this tree view shows the drop menu.</summary>
	/// <remarks>Dragging with the right mouse button shows a menu on the target that asks whether the nodes are moved or copied.</remarks>
	private bool _DragMenu = false;

	/// <summary>Text of the drop menu item that moves the nodes.</summary>
	private string _DropMoveText = "&Move here";

	/// <summary>Text of the drop menu item that copies the nodes.</summary>
	private string _DropCopyText = "&Copy here";

	/// <summary>Text of the drop menu item that cancels the drop.</summary>
	private string _DropCancelText = "Cancel";

	/// <summary>Determines if a drop position is shown.</summary>
	private bool _DropShown = false;

	/// <summary>Target node of the shown drop position.</summary>
	private ThemedTreeNode? _DropTarget = null;

	/// <summary>Shown drop position.</summary>
	private ThemedTreeDropPosition _DropPosition = ThemedTreeDropPosition.INSIDE;

	/// <summary>Position of the mouse during a drag over the tree view.</summary>
	private PointF _DragLocation = PointF.Empty;

	/// <summary>Node that expands when the expand timer elapses, NULL for none.</summary>
	private ThemedTreeNode? _ExpandCandidate = null;

	/// <summary>Timer that expands a hovered node during a drag, NULL if it has not been created yet.</summary>
	private UITimer? _ExpandTimer = null;

	/// <summary>Timer that scrolls during a drag near the top or bottom edge, NULL if it has not been created yet.</summary>
	private UITimer? _DragScrollTimer = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Removes nodes whose ancestors are in a list.</summary>
	/// <param name="nodes">Nodes.</param>
	/// <returns>Returns the nodes that have no ancestor in the list.</returns>
	private static List<ThemedTreeNode> _TopLevel(IEnumerable<ThemedTreeNode> nodes)
	{
		HashSet<ThemedTreeNode> set = new(nodes);
		return set.Where(m =>
		{
			for(ThemedTreeNode? i = m.Parent; i is not null; i = i.Parent)
			{
				if(set.Contains(i)) { return false; }
			}
			return true;
		}).ToList();
	}


	/// <summary>Returns the collection that contains a node.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns the collection, NULL if the node is not in a collection.</returns>
	private static ThemedTreeNodeCollection? _CollectionOf(ThemedTreeNode node)
	{
		return (node.Parent?.Nodes ?? node._RootTree?.Nodes);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Starts dragging the selected nodes.</summary>
	private void _StartDrag()
	{
		ThemedTreeNode? node = _DragNode;
		MouseButtons button = _DragButton;

		_EndPress();
		_DragNode = null;
		if((node is null) || (node.TreeView != this)) { return; }

		List<ThemedTreeNode> nodes = (_SelectedSet.Contains(node) ? _TopLevel(_SelectedNodes) : new List<ThemedTreeNode>() { node });
		nodes.Sort((m, n) => _CompareTreeOrder(m, n));

		DataObject data = new() { Text = string.Join(Environment.NewLine, nodes.Select(m => m.Text)) };
		data.SetString(string.Join("\n", nodes.Select(m => m.GetPath())), _DRAG_FORMAT);

		ThemedTreeNodeDragEventArgs e = new(nodes, data);
		_OnNodeDrag(e);
		if(e.Cancel || (e.AllowedEffects == DragEffects.None)) { return; }

		_PendingSelect = null;
		_PendingToggle = false;
		_CancelScheduledEdit();
		_DragNodes = nodes;
		_DragEffects = e.AllowedEffects;
		_DragMenu = (button == MouseButtons.Alternate);
		DoDragDrop(data, e.AllowedEffects);
	}


	/// <summary>Compares two nodes by their position in the tree.</summary>
	/// <param name="a">First node.</param>
	/// <param name="b">Second node.</param>
	/// <returns>Returns a negative value if the first node comes first, a positive value if the second node comes first, otherwise 0.</returns>
	private static int _CompareTreeOrder(ThemedTreeNode a, ThemedTreeNode b)
	{
		List<int> pa = _IndexPath(a), pb = _IndexPath(b);

		for(int i = 0; i < Math.Min(pa.Count, pb.Count); i++)
		{
			if(pa[i] != pb[i]) { return pa[i].CompareTo(pb[i]); }
		}
		return pa.Count.CompareTo(pb.Count);
	}


	/// <summary>Returns the indices of a node and its parents.</summary>
	/// <param name="node">Node.</param>
	/// <returns>Returns the indices from the root node to the node.</returns>
	private static List<int> _IndexPath(ThemedTreeNode node)
	{
		List<int> rval = new();
		for(ThemedTreeNode? i = node; i is not null; i = i.Parent) { rval.Insert(0, i.Index); }

		return rval;
	}


	/// <summary>Determines the drop target at a position.</summary>
	/// <param name="location">Position in the control.</param>
	/// <param name="target">Returns the target node, NULL for the end of the root nodes.</param>
	/// <param name="position">Returns the drop position.</param>
	private void _GetDropTarget(PointF location, out ThemedTreeNode? target, out ThemedTreeDropPosition position)
	{
		int row = _RowAt(location);

		target = null;
		position = ThemedTreeDropPosition.INSIDE;
		if(row < 0) { return; }

		_Row hit = _GetRows()[row];
		target = hit.Node;
		if(hit.Loading) { return; }

		_Layout(out RectangleF view, out _, out _);
		float height = _RowHeight;
		float offset = (location.Y - view.Y - ((row - _TopRow) * height)) / height;

		if(offset < 0.25f)
		{
			position = ThemedTreeDropPosition.BEFORE;
		}
		else if(offset > 0.75f)
		{
			if(hit.Node._Expanded && (hit.Node.Nodes.Count > 0))
			{
				target = hit.Node.Nodes[0];
				position = ThemedTreeDropPosition.BEFORE;
			}
			else { position = ThemedTreeDropPosition.AFTER; }
		}
	}


	/// <summary>Returns if nodes can be dropped at a position.</summary>
	/// <param name="nodes">Nodes.</param>
	/// <param name="target">Target node, NULL for the end of the root nodes.</param>
	/// <param name="position">Drop position.</param>
	/// <returns>Returns TRUE if no node would be dropped into itself, otherwise returns FALSE.</returns>
	private static bool _CanDrop(IReadOnlyList<ThemedTreeNode> nodes, ThemedTreeNode? target, ThemedTreeDropPosition position)
	{
		if(nodes.Count == 0) { return false; }
		if(target is null) { return true; }

		foreach(ThemedTreeNode i in nodes)
		{
			if(target == i) { return false; }
			if(_IsWithin(target, i)) { return false; }
		}
		return true;
	}


	/// <summary>Returns the drag effects allowed by the source of a drag operation.</summary>
	/// <param name="e">Drag event arguments.</param>
	/// <returns>Returns the allowed effects; the effects of a tree view source are taken from the source, as some platforms only report
	///          the current effect or none at all.</returns>
	private static DragEffects _GetAllowedEffects(DragEventArgs e)
	{
		if((e.Source is ThemedTreeView source) && (source._DragNodes is not null)) { return source._DragEffects; }
		return ((e.AllowedEffects != DragEffects.None) ? e.AllowedEffects : DragEffects.All);
	}


	/// <summary>Creates the arguments of a drag event.</summary>
	/// <param name="e">Drag event arguments.</param>
	/// <returns>Returns the arguments with the proposed effect.</returns>
	private ThemedTreeNodeDropEventArgs _CreateDropArgs(DragEventArgs e)
	{
		ThemedTreeView? source = (e.Source as ThemedTreeView);
		IReadOnlyList<ThemedTreeNode> nodes = (((source is not null) && e.Data.Contains(_DRAG_FORMAT)) ? (source._DragNodes ?? Array.Empty<ThemedTreeNode>()) : Array.Empty<ThemedTreeNode>());
		if(nodes.Count == 0) { source = null; }

		_GetDropTarget(_Mirroring._Point(e.Location, Width, TextDirection.IsRightToLeft(this)), out ThemedTreeNode? target, out ThemedTreeDropPosition position);
		DragEffects allowed = _GetAllowedEffects(e);
		Keys modifiers = (e.Modifiers | Keyboard.Modifiers);
		ThemedTreeNodeDropEventArgs rval = new(source, nodes, e.Data, target, position, modifiers, allowed);

		if(_CanDrop(nodes, target, position))
		{
			bool copy = (modifiers.HasFlag(Keys.Control) && !modifiers.HasFlag(Keys.Shift) && allowed.HasFlag(DragEffects.Copy) && !(source?._DragMenu ?? false));
			rval.Effect = (copy ? DragEffects.Copy : (allowed.HasFlag(DragEffects.Move) ? DragEffects.Move : (allowed.HasFlag(DragEffects.Copy) ? DragEffects.Copy : DragEffects.None)));
		}
		else { rval.Effect = DragEffects.None; }

		return rval;
	}


	/// <summary>Shows or hides the drop position.</summary>
	/// <param name="show">Determines if the position is shown.</param>
	/// <param name="target">Target node.</param>
	/// <param name="position">Drop position.</param>
	private void _ShowDrop(bool show, ThemedTreeNode? target, ThemedTreeDropPosition position)
	{
		if((show == _DropShown) && (target == _DropTarget) && (position == _DropPosition)) { return; }

		_DropShown = show;
		_DropTarget = target;
		_DropPosition = position;
		Invalidate();
	}


	/// <summary>Ends the drag feedback.</summary>
	private void _EndDragFeedback()
	{
		_ShowDrop(false, null, ThemedTreeDropPosition.INSIDE);
		_ExpandCandidate = null;
		_ExpandTimer?.Stop();
		_DragScrollTimer?.Stop();
	}


	/// <summary>Updates the timer that expands a hovered node.</summary>
	/// <param name="target">Target node.</param>
	/// <param name="position">Drop position.</param>
	private void _UpdateExpandTimer(ThemedTreeNode? target, ThemedTreeDropPosition position)
	{
		ThemedTreeNode? candidate = (((target is not null) && (position == ThemedTreeDropPosition.INSIDE) && !target._Expanded && target.HasChildren) ? target : null);
		if(candidate == _ExpandCandidate) { return; }

		_ExpandCandidate = candidate;
		_ExpandTimer?.Stop();
		if(candidate is null) { return; }

		if(_ExpandTimer is null)
		{
			_ExpandTimer = new UITimer() { Interval = _DRAG_EXPAND_DELAY };
			_ExpandTimer.Elapsed += _ExpandTimer_Elapsed;
		}
		_ExpandTimer.Start();
	}


	/// <summary>Draws the drop position.</summary>
	/// <param name="g">Graphics.</param>
	/// <param name="view">Bounds of the area that shows the rows.</param>
	private void _DrawDrop(Graphics g, RectangleF view)
	{
		if(!_DropShown) { return; }

		Color color = Colors._Get(Slot.HIGHLIGHT_COLOR);
		List<_Row> rows = _GetRows();
		float height = _RowHeight;

		if(_DropTarget is null)
		{
			float bottom = view.Y + ((rows.Count - _TopRow) * height);
			g.FillRectangle(color, view.X, Math.Min(bottom, view.Bottom - _DROP_LINE), view.Width, _DROP_LINE);
			return;
		}

		int index = _IndexOf(_DropTarget);
		if(index < 0) { return; }

		float y = view.Y + ((index - _TopRow) * height);
		float x = _TextLeft(view, rows[index]);

		switch(_DropPosition)
		{
			case ThemedTreeDropPosition.INSIDE:
				g.DrawRectangle(new Pen(color, _DROP_LINE), view.X + 1f, y + 1f, view.Width - 2f, height - 2f);
				break;
			case ThemedTreeDropPosition.BEFORE:
				g.FillRectangle(color, x, y - (_DROP_LINE / 2f), view.Right - x, _DROP_LINE);
				break;
			default:
				int last = index;
				while(((last + 1) < rows.Count) && (rows[last + 1].Level > rows[index].Level)) { last++; }
				g.FillRectangle(color, x, view.Y + ((last + 1 - _TopRow) * height) - (_DROP_LINE / 2f), view.Right - x, _DROP_LINE);
				break;
		}
	}


	/// <summary>Moves or copies nodes to a drop position.</summary>
	/// <param name="nodes">Nodes.</param>
	/// <param name="target">Target node, NULL for the end of the root nodes.</param>
	/// <param name="position">Drop position.</param>
	/// <param name="move">Determines if the nodes are moved; otherwise copies of the nodes are inserted.</param>
	private void _InsertNodes(IReadOnlyList<ThemedTreeNode> nodes, ThemedTreeNode? target, ThemedTreeDropPosition position, bool move)
	{
		ThemedTreeNodeCollection? destination;
		int index;

		if((target is null) || (position == ThemedTreeDropPosition.INSIDE))
		{
			destination = ((target is null) ? Nodes : target.Nodes);
			index = destination.Count;
		}
		else
		{
			destination = _CollectionOf(target);
			index = target.Index + ((position == ThemedTreeDropPosition.AFTER) ? 1 : 0);
		}
		if(destination is null) { return; }

		List<ThemedTreeNode> inserted = (move ? nodes.ToList() : nodes.Select(m => m.Clone()).ToList());
		List<ThemedTreeView> trees = nodes.Select(m => m.TreeView).OfType<ThemedTreeView>().Append(this).Distinct().ToList();
		foreach(ThemedTreeView i in trees) { i.BeginUpdate(); }
		try
		{
			if(move)
			{
				foreach(ThemedTreeNode i in nodes)
				{
					ThemedTreeNodeCollection? collection = _CollectionOf(i);
					if(collection is null) { continue; }

					if((collection == destination) && (i.Index < index)) { index--; }
					collection.Remove(i);
				}
			}

			foreach(ThemedTreeNode i in inserted) { destination.Insert(index++, i); }
			if((target is not null) && (position == ThemedTreeDropPosition.INSIDE)) { target.Expand(); }
		}
		finally
		{
			foreach(ThemedTreeView i in trees) { i.EndUpdate(); }
		}

		if(inserted.Count > 0) { _ApplySelection(_MultiSelect ? inserted : new List<ThemedTreeNode>() { inserted[0] }, inserted[0], inserted[0], true); }
	}


	/// <summary>Completes a drop: raises <see cref="NodeDrop"/> and moves or copies the nodes unless the event has been handled.</summary>
	/// <param name="e">Event arguments.</param>
	private void _CompleteDrop(ThemedTreeNodeDropEventArgs e)
	{
		_OnNodeDrop(e);
		if(e.Handled || !_CanDrop(e.Nodes, e.Target, e.Position) || ((e.Target is not null) && (e.Target.TreeView != this))) { return; }

		if(e.Effect == DragEffects.Move)
		{
			_InsertNodes(e.Nodes, e.Target, e.Position, true);
		}
		else if(e.Effect == DragEffects.Copy) { _InsertNodes(e.Nodes, e.Target, e.Position, false); }
	}


	/// <summary>Shows the menu that asks whether dropped nodes are moved or copied.</summary>
	/// <param name="e">Event arguments of the drop.</param>
	/// <param name="location">Drop position in the control.</param>
	private void _ShowDropMenu(ThemedTreeNodeDropEventArgs e, PointF location)
	{
		ButtonMenuItem move = new() { Text = _DropMoveText, Enabled = e.AllowedEffects.HasFlag(DragEffects.Move) };
		ButtonMenuItem copy = new() { Text = _DropCopyText, Enabled = e.AllowedEffects.HasFlag(DragEffects.Copy) };
		ContextMenu menu = new(move, copy, new SeparatorMenuItem(), new ButtonMenuItem() { Text = _DropCancelText });

		move.Click += (_, __) =>
		{
			e.Effect = DragEffects.Move;
			_CompleteDrop(e);
		};
		copy.Click += (_, __) =>
		{
			e.Effect = DragEffects.Copy;
			_CompleteDrop(e);
		};

		_ShowDrop(true, e.Target, e.Position);
		menu.Closed += (_, __) => Application.Instance.AsyncInvoke(() => _ShowDrop(false, null, ThemedTreeDropPosition.INSIDE));
		ThemeManager.Apply(menu, this);
		menu.Show(this, location);
	}


	/// <summary>Ends a press of a mouse button on a node.</summary>
	private void _EndPress()
	{
		_DragStart = null;
		_DragNode = null;
		_DragButton = MouseButtons.None;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="NodeDrag"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnNodeDrag(ThemedTreeNodeDragEventArgs e)
	{
		NodeDrag?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="NodeDragOver"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnNodeDragOver(ThemedTreeNodeDropEventArgs e)
	{
		NodeDragOver?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="NodeDrop"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnNodeDrop(ThemedTreeNodeDropEventArgs e)
	{
		NodeDrop?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the user starts dragging nodes; the event handler can add data or cancel the drag.</summary>
	public event EventHandler<ThemedTreeNodeDragEventArgs>? NodeDrag;

	/// <summary>Occurs while nodes or other data are dragged over the tree view; the event handler can change the effect.</summary>
	/// <remarks>The event is raised if <see cref="Control.AllowDrop"/> is set.</remarks>
	public event EventHandler<ThemedTreeNodeDropEventArgs>? NodeDragOver;

	/// <summary>Occurs when nodes or other data are dropped on the tree view.</summary>
	/// <remarks>If the event handler does not set <see cref="ThemedTreeNodeDropEventArgs.Handled"/>, the tree view moves the dragged
	///          nodes to the drop position for <see cref="DragEffects.Move"/>, also from another tree view, and inserts copies made with
	///          <see cref="ThemedTreeNode.Clone"/> for <see cref="DragEffects.Copy"/>.</remarks>
	public event EventHandler<ThemedTreeNodeDropEventArgs>? NodeDrop;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the text of the drop menu item that moves the nodes.</summary>
	/// <remarks>The drop menu is shown when nodes are dragged with the right mouse button.</remarks>
	public string DropMoveText
	{
		get { return _DropMoveText; }
		set { _DropMoveText = (value ?? string.Empty); }
	}


	/// <summary>Gets or sets the text of the drop menu item that copies the nodes.</summary>
	public string DropCopyText
	{
		get { return _DropCopyText; }
		set { _DropCopyText = (value ?? string.Empty); }
	}


	/// <summary>Gets or sets the text of the drop menu item that cancels the drop.</summary>
	public string DropCancelText
	{
		get { return _DropCancelText; }
		set { _DropCancelText = (value ?? string.Empty); }
	}


	/// <summary>Gets or sets if the user can drag nodes.</summary>
	/// <remarks>Dragged nodes can be dropped on tree views that set <see cref="Control.AllowDrop"/>, including this one, and on other
	///          controls that accept text. Dropping moves the nodes, the control key copies them. Dragging with the right mouse button
	///          shows a menu on drop that asks whether the nodes are moved or copied. The default is FALSE.</remarks>
	public bool AllowNodeDrag
	{
		get { return _AllowNodeDrag; }
		set { _AllowNodeDrag = value; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Elapsed event of the expand timer.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ExpandTimer_Elapsed(object? sender, EventArgs e)
	{
		_ExpandTimer?.Stop();

		ThemedTreeNode? node = _ExpandCandidate;
		_ExpandCandidate = null;
		if((node is not null) && _DropShown && (_DropTarget == node)) { node.Expand(); }
	}


	/// <summary>Handles the Elapsed event of the drag scroll timer.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _DragScrollTimer_Elapsed(object? sender, EventArgs e)
	{
		_Layout(out RectangleF view, out _, out _);
		float edge = _RowHeight;

		if(_DragLocation.Y < (view.Y + edge))
		{
			_SetTopRow(_TopRow - 1);
		}
		else if(_DragLocation.Y > (view.Bottom - edge))
		{
			_SetTopRow(_TopRow + 1);
		}
		else { _DragScrollTimer?.Stop(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnDragEnter(DragEventArgs e)
	{
		base.OnDragEnter(e);
		OnDragOver(e);
	}


	/// <inheritdoc/>
	protected override void OnDragOver(DragEventArgs e)
	{
		base.OnDragOver(e);

		ThemedTreeNodeDropEventArgs args = _CreateDropArgs(e);
		_OnNodeDragOver(args);

		e.Effects = (args.Effect & args.AllowedEffects);
		_ShowDrop((e.Effects != DragEffects.None), args.Target, args.Position);
		_UpdateExpandTimer(((e.Effects != DragEffects.None) ? args.Target : null), args.Position);

		_DragLocation = e.Location;
		_Layout(out RectangleF view, out _, out _);
		if((e.Location.Y < (view.Y + _RowHeight)) || (e.Location.Y > (view.Bottom - _RowHeight)))
		{
			if(_DragScrollTimer is null)
			{
				_DragScrollTimer = new UITimer() { Interval = _DRAG_SCROLL_INTERVAL };
				_DragScrollTimer.Elapsed += _DragScrollTimer_Elapsed;
			}
			if(!_DragScrollTimer.Started) { _DragScrollTimer.Start(); }
		}
	}


	/// <inheritdoc/>
	protected override void OnDragLeave(DragEventArgs e)
	{
		base.OnDragLeave(e);
		_EndDragFeedback();
	}


	/// <inheritdoc/>
	protected override void OnDragDrop(DragEventArgs e)
	{
		base.OnDragDrop(e);

		ThemedTreeNodeDropEventArgs args = _CreateDropArgs(e);
		bool menu = ((args.Source?._DragMenu ?? false) && (args.Effect != DragEffects.None));

		_EndDragFeedback();
		if(args.Source is not null) { args.Source._DragNodes = null; }
		e.Effects = (args.Effect & args.AllowedEffects);

		if(menu)
		{
			PointF location = e.Location;
			Application.Instance.AsyncInvoke(() => _ShowDropMenu(args, location));
		}
		else { _CompleteDrop(args); }
	}
}
