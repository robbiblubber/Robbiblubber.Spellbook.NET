namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements the ATK object of a self-drawn control or of one of its items.</summary>
/// <remarks><para>The object of the control takes snapshots of the control (<see cref="_IAccessibleControl"/>) and keeps one object for
///          each item key, so assistive technologies can hold on to items across snapshots. When the control reports a change, the
///          object takes a new snapshot when GTK is idle, compares it with the previous one and emits the ATK notifications for the
///          differences (state changes, added and removed items, the focused item).</para>
///          <para>Native child widgets of the control (for example the text box of an editable combo box) are exposed through the
///          accessible object of the content box after the items.</para></remarks>
internal sealed class _GtkAccessible: Atk.Object, Atk.IActionImplementor, Atk.IComponentImplementor
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Event box of the control.</summary>
	private readonly _GtkAccessibleBox _Box;

	/// <summary>Control.</summary>
	private readonly Control _Control;

	/// <summary>Object of the control, NULL if this is the object of the control.</summary>
	private readonly _GtkAccessible? _Owner;

	/// <summary>Current snapshot of the element.</summary>
	private _AccessibleElement _Element;

	/// <summary>Item objects by key.</summary>
	private readonly Dictionary<object, _GtkAccessible> _Items = new();

	/// <summary>Item objects in their current order.</summary>
	private readonly List<_GtkAccessible> _Children = new();

	/// <summary>Determines if the snapshot is outdated.</summary>
	private bool _Dirty = false;

	/// <summary>Determines if a refresh has been scheduled.</summary>
	private bool _Scheduled = false;

	/// <summary>Determines if the object no longer represents an element.</summary>
	private bool _Defunct = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the object of a control.</summary>
	/// <param name="box">Event box of the control.</param>
	/// <param name="control">Control.</param>
	internal _GtkAccessible(_GtkAccessibleBox box, Control control): base()
	{
		_Box = box;
		_Control = control;
		_Owner = null;
		_Element = new _AccessibleElement(control, _AccessibleRole.NONE, null);

		_Refresh(false);
	}


	/// <summary>Creates the object of an item.</summary>
	/// <param name="owner">Object of the control.</param>
	/// <param name="element">Element of the item.</param>
	private _GtkAccessible(_GtkAccessible owner, _AccessibleElement element): base()
	{
		_Box = owner._Box;
		_Control = owner._Control;
		_Owner = owner;
		_Element = element;

		_Apply(element, false);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the object of the control.</summary>
	private _GtkAccessible _Root
	{
		get { return (_Owner ?? this); }
	}


	/// <summary>Gets the number of children that are native widgets: 1 if the content box of the control holds a widget, otherwise
	///          0.</summary>
	/// <remarks>The content box comes before the items, as GTK counts it as the first child of the event box.</remarks>
	private int _NativeCount
	{
		get { return (((_Owner is null) && _HasWidgets(_Box.Child)) ? 1 : 0); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the ATK role of an element.</summary>
	/// <param name="role">Role.</param>
	/// <returns>Returns the ATK role.</returns>
	private static Atk.Role _GetRole(_AccessibleRole role)
	{
		return role switch
		{
			_AccessibleRole.BUTTON => Atk.Role.PushButton,
			_AccessibleRole.CHECK_BOX => Atk.Role.CheckBox,
			_AccessibleRole.RADIO_BUTTON => Atk.Role.RadioButton,
			_AccessibleRole.SWITCH => Atk.Role.ToggleButton,
			_AccessibleRole.COMBO_BOX => Atk.Role.ComboBox,
			_AccessibleRole.TREE => Atk.Role.Tree,
			_AccessibleRole.TREE_ITEM => Atk.Role.TreeItem,
			_AccessibleRole.TAB_LIST => Atk.Role.PageTabList,
			_AccessibleRole.TAB => Atk.Role.PageTab,
			_AccessibleRole.PROGRESS_BAR => Atk.Role.ProgressBar,
			_AccessibleRole.LEVEL_BAR => Atk.Role.LevelBar,
			_AccessibleRole.SLIDER => Atk.Role.Slider,
			_AccessibleRole.LIST => Atk.Role.List,
			_AccessibleRole.LIST_ITEM => Atk.Role.ListItem,
			_ => Atk.Role.Panel
		};
	}


	/// <summary>Returns if a widget is or contains a visible control.</summary>
	/// <param name="widget">Widget.</param>
	/// <returns>Returns TRUE if the widget holds content, otherwise returns FALSE.</returns>
	/// <remarks>Widgets that are not containers and event boxes, which Eto uses for drawables, are controls; other containers only
	///          lay out their children.</remarks>
	private static bool _HasWidgets(Gtk.Widget? widget)
	{
		if((widget is null) || !widget.Visible) { return false; }
		if((widget is not Gtk.Container container) || (widget is Gtk.EventBox)) { return true; }

		return container.Children.Any(_HasWidgets);
	}


	/// <summary>Runs an action when GTK is idle.</summary>
	/// <param name="action">Action.</param>
	/// <remarks>Assistive technologies call actions from the main loop; the action runs after the call has returned.</remarks>
	private static void _Post(Action action)
	{
		GLib.Idle.Add(() => { action(); return false; });
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Takes a new snapshot if the current one is outdated.</summary>
	private void _Ensure()
	{
		if(_Root._Dirty) { _Root._Refresh(true); }
	}


	/// <summary>Takes a new snapshot of the control and its items.</summary>
	/// <param name="notify">Determines if changes are notified.</param>
	private void _Refresh(bool notify)
	{
		_Dirty = false;
		if(_Control.IsDisposed || (_Control is not _IAccessibleControl control)) { return; }

		_AccessibleElement element = control._GetAccessibleElement();
		_Apply(element, notify);

		List<_GtkAccessible> old = new(_Children);
		HashSet<object> keys = new();
		_Children.Clear();

		foreach(_AccessibleElement i in element._Children)
		{
			if(!keys.Add(i._Key)) { continue; }

			if(_Items.TryGetValue(i._Key, out _GtkAccessible? item))
			{
				item._Apply(i, notify);
			}
			else
			{
				item = new _GtkAccessible(this, i);
				_Items.Add(i._Key, item);
			}
			_Children.Add(item);
		}

		for(int i = old.Count - 1; i >= 0; i--)
		{
			if(keys.Contains(old[i]._Element._Key)) { continue; }

			_Items.Remove(old[i]._Element._Key);
			old[i]._Defunct = true;
			if(notify)
			{
				old[i].NotifyStateChange(Atk.StateType.Defunct, true);
				GLib.Signal.Emit(this, "children-changed::remove", (uint) (_NativeCount + i), old[i].Handle);
			}
		}

		if(notify)
		{
			for(int i = 0; i < _Children.Count; i++)
			{
				if(!old.Contains(_Children[i])) { GLib.Signal.Emit(this, "children-changed::add", (uint) (_NativeCount + i), _Children[i].Handle); }
			}
		}
	}


	/// <summary>Applies a new snapshot of the element.</summary>
	/// <param name="element">Element.</param>
	/// <param name="notify">Determines if changes are notified.</param>
	private void _Apply(_AccessibleElement element, bool notify)
	{
		_AccessibleElement old = _Element;
		_Element = element;

		string name = _GetName() ?? string.Empty;
		string description = _GetDescription() ?? string.Empty;
		if(Name != name) { Name = name; }
		if(Description != description) { Description = description; }

		if(!notify) { return; }

		if((old._Checked == true) != (element._Checked == true)) { NotifyStateChange(Atk.StateType.Checked, (element._Checked == true)); }
		if((old._Checked is null) != (element._Checked is null)) { NotifyStateChange(Atk.StateType.Indeterminate, (element._Checked is null)); }
		if((old._Expanded is null) != (element._Expanded is null)) { NotifyStateChange(Atk.StateType.Expandable, (element._Expanded is not null)); }
		if((old._Expanded == true) != (element._Expanded == true)) { NotifyStateChange(Atk.StateType.Expanded, (element._Expanded == true)); }
		if(old._Selected != element._Selected) { NotifyStateChange(Atk.StateType.Selected, element._Selected); }
		if(old._Enabled != element._Enabled)
		{
			NotifyStateChange(Atk.StateType.Enabled, element._Enabled);
			NotifyStateChange(Atk.StateType.Sensitive, element._Enabled);
		}
		if(old._Showing != element._Showing) { NotifyStateChange(Atk.StateType.Showing, element._Showing); }
		if(old._Focused != element._Focused)
		{
			if(element._Focused && (_Owner is not null)) { GLib.Signal.Emit(_Owner, "active-descendant-changed", Handle); }
			NotifyStateChange(Atk.StateType.Focused, element._Focused);
		}
	}


	/// <summary>Returns the name of the element.</summary>
	/// <returns>Returns the name, NULL if the element has none.</returns>
	/// <remarks>The control uses the name set with <see cref="Accessibility.SetName(Control, string?)"/>; a combo box is named by its
	///          text otherwise, like native combo boxes are.</remarks>
	private string? _GetName()
	{
		if(_Owner is not null) { return _Element._Name; }

		return (Accessibility.GetName(_Control) ?? ((_Element._Role == _AccessibleRole.COMBO_BOX) ? _Element._Value : _Element._Name));
	}


	/// <summary>Returns the description of the element.</summary>
	/// <returns>Returns the description, NULL if the element has none.</returns>
	/// <remarks>Progress bars, level bars and sliders are described by their value unless a description has been set.</remarks>
	private string? _GetDescription()
	{
		string? rval = ((_Owner is null) ? (Accessibility.GetDescription(_Control) ?? _Element._Description) : _Element._Description);
		return (((rval is null) && ((_Element._Role == _AccessibleRole.PROGRESS_BAR) || (_Element._Role == _AccessibleRole.LEVEL_BAR) || (_Element._Role == _AccessibleRole.SLIDER))) ? _Element._Value : rval);
	}


	/// <summary>Returns the actions of the element.</summary>
	/// <returns>Returns the names and the actions.</returns>
	private List<(string Name, Action Action)> _GetActions()
	{
		List<(string Name, Action Action)> rval = new();
		_AccessibleElement element = _Element;
		bool item = (element._Role == _AccessibleRole.TREE_ITEM);

		if(element._Invoke is Action invoke) { rval.Add((item ? "activate" : "click", invoke)); }
		if(element._Toggle is Action toggle) { rval.Add((((element._Role == _AccessibleRole.CHECK_BOX) || (element._Role == _AccessibleRole.SWITCH)) ? "click" : "toggle", toggle)); }
		if(element._Select is Action select) { rval.Add((((element._Role == _AccessibleRole.RADIO_BUTTON) && (element._Invoke is null)) ? "click" : "select", select)); }
		if(element._Expand is Action<bool> expand)
		{
			rval.Add(((element._Role == _AccessibleRole.COMBO_BOX) ? "press" : "expand or contract", () => expand(_Element._Expanded != true)));
		}
		return rval;
	}


	/// <summary>Returns the bounds of the element.</summary>
	/// <param name="coordinates">Coordinate type.</param>
	/// <returns>Returns the bounds.</returns>
	private Rectangle _GetBounds(Atk.CoordType coordinates)
	{
		int x = 0, y = 0;

		if((_Box.Toplevel is Gtk.Widget top) && (top != _Box) && _Box.TranslateCoordinates(top, 0, 0, out int tx, out int ty))
		{
			x = tx;
			y = ty;
			if((coordinates == Atk.CoordType.Screen) && (top.Window is Gdk.Window window))
			{
				window.GetOrigin(out int sx, out int sy);
				x += sx;
				y += sy;
			}
		}

		if(_Owner is null) { return new Rectangle(x, y, _Box.AllocatedWidth, _Box.AllocatedHeight); }

		Rectangle bounds = Rectangle.Round(_Element._Bounds);
		return new Rectangle(x + bounds.X, y + bounds.Y, bounds.Width, bounds.Height);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Marks the snapshot as outdated and schedules a refresh.</summary>
	internal void _Invalidate()
	{
		_Dirty = true;
		if(_Scheduled) { return; }

		_Scheduled = true;
		GLib.Idle.Add(() =>
		{
			_Scheduled = false;
			if(_Dirty) { _Refresh(true); }
			return false;
		});
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Atk.Object                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override Atk.Role OnGetRole()
	{
		_Ensure();
		return _GetRole(_Element._Role);
	}


	/// <inheritdoc/>
	protected override Atk.Object OnGetParent()
	{
		return (_Owner ?? _Box.Parent?.Accessible)!;
	}


	/// <inheritdoc/>
	protected override int OnGetIndexInParent()
	{
		if(_Owner is not null)
		{
			_Ensure();
			int index = _Owner._Children.IndexOf(this);
			return ((index < 0) ? -1 : (_Owner._NativeCount + index));
		}

		return ((_Box.Parent is Gtk.Container parent) ? Array.IndexOf(parent.Children, _Box) : -1);
	}


	/// <inheritdoc/>
	protected override int OnGetNChildren()
	{
		if(_Owner is not null) { return 0; }

		_Ensure();
		return (_NativeCount + _Children.Count);
	}


	/// <inheritdoc/>
	protected override Atk.Object OnRefChild(int i)
	{
		if(_Owner is not null) { return null!; }

		_Ensure();
		if((i == 0) && (_NativeCount > 0)) { return _Box.Child!.Accessible; }

		i -= _NativeCount;
		return (((i >= 0) && (i < _Children.Count)) ? _Children[i] : null)!;
	}


	/// <inheritdoc/>
	protected override Atk.StateSet OnRefStateSet()
	{
		_Ensure();

		Atk.StateSet rval = new();
		_AccessibleElement element = _Element;
		bool enabled = (element._Enabled && _Box.Sensitive);

		if(_Defunct || (_Box.Handle == IntPtr.Zero))
		{
			rval.AddState(Atk.StateType.Defunct);
			return rval;
		}

		if(enabled)
		{
			rval.AddState(Atk.StateType.Enabled);
			rval.AddState(Atk.StateType.Sensitive);
		}
		if(_Box.Visible) { rval.AddState(Atk.StateType.Visible); }
		if(_Box.IsMapped && element._Showing) { rval.AddState(Atk.StateType.Showing); }
		if(_Box.CanFocus) { rval.AddState(Atk.StateType.Focusable); }
		if(element._Focused) { rval.AddState(Atk.StateType.Focused); }
		if(element._Checkable)
		{
			rval.AddState(Atk.StateType.Checkable);
			if(element._Checked == true) { rval.AddState(Atk.StateType.Checked); }
			if(element._Checked is null) { rval.AddState(Atk.StateType.Indeterminate); }
		}
		if(element._Expanded is bool expanded)
		{
			rval.AddState(Atk.StateType.Expandable);
			if(expanded) { rval.AddState(Atk.StateType.Expanded); }
		}
		if(element._Selectable) { rval.AddState(Atk.StateType.Selectable); }
		if(element._Selected) { rval.AddState(Atk.StateType.Selected); }
		if(element._Role == _AccessibleRole.TREE_ITEM) { rval.AddState(Atk.StateType.Transient); }

		return rval;
	}


	/// <inheritdoc/>
	/// <remarks>A tree item has a relation to the item of its parent node.</remarks>
	protected override Atk.RelationSet OnRefRelationSet()
	{
		Atk.RelationSet rval = base.OnRefRelationSet();
		if(_Owner is null) { return rval; }

		_Ensure();
		if(rval.GetRelationByType(Atk.RelationType.NodeChildOf) is Atk.Relation relation) { rval.Remove(relation); }

		int level = _Element._Level;
		if(level > 1)
		{
			for(int i = _Owner._Children.IndexOf(this) - 1; i >= 0; i--)
			{
				if(_Owner._Children[i]._Element._Level == (level - 1))
				{
					rval.AddRelationByType(Atk.RelationType.NodeChildOf, _Owner._Children[i]);
					break;
				}
			}
		}
		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] Atk.IActionImplementor                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	int Atk.IActionImplementor.NActions
	{
		get
		{
			_Ensure();
			return _GetActions().Count;
		}
	}


	/// <inheritdoc/>
	bool Atk.IActionImplementor.DoAction(int i)
	{
		_Ensure();

		List<(string Name, Action Action)> actions = _GetActions();
		if((i < 0) || (i >= actions.Count)) { return false; }

		_Post(actions[i].Action);
		return true;
	}


	/// <inheritdoc/>
	string Atk.IActionImplementor.GetDescription(int i)
	{
		return string.Empty;
	}


	/// <inheritdoc/>
	string Atk.IActionImplementor.GetName(int i)
	{
		List<(string Name, Action Action)> actions = _GetActions();
		return (((i >= 0) && (i < actions.Count)) ? actions[i].Name : null)!;
	}


	/// <inheritdoc/>
	string Atk.IActionImplementor.GetKeybinding(int i)
	{
		return string.Empty;
	}


	/// <inheritdoc/>
	bool Atk.IActionImplementor.SetDescription(int i, string desc)
	{
		return false;
	}


	/// <inheritdoc/>
	string Atk.IActionImplementor.GetLocalizedName(int i)
	{
		return ((Atk.IActionImplementor) this).GetName(i);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] Atk.IComponentImplementor                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	Atk.Layer Atk.IComponentImplementor.Layer
	{
		get { return Atk.Layer.Widget; }
	}


	/// <inheritdoc/>
	int Atk.IComponentImplementor.MdiZorder
	{
		get { return 0; }
	}


	/// <inheritdoc/>
	double Atk.IComponentImplementor.Alpha
	{
		get { return 1d; }
	}


	/// <inheritdoc/>
	uint Atk.IComponentImplementor.AddFocusHandler(Atk.FocusHandler handler)
	{
		return 0;
	}


	/// <inheritdoc/>
	void Atk.IComponentImplementor.RemoveFocusHandler(uint handler_id)
	{}


	/// <inheritdoc/>
	bool Atk.IComponentImplementor.Contains(int x, int y, Atk.CoordType coord_type)
	{
		_Ensure();
		return _GetBounds(coord_type).Contains(x, y);
	}


	/// <inheritdoc/>
	Atk.Object Atk.IComponentImplementor.RefAccessibleAtPoint(int x, int y, Atk.CoordType coord_type)
	{
		if(_Owner is not null) { return null!; }

		_Ensure();
		return _Children.FirstOrDefault(m => m._Element._Showing && m._GetBounds(coord_type).Contains(x, y))!;
	}


	/// <inheritdoc/>
	void Atk.IComponentImplementor.GetExtents(out int x, out int y, out int width, out int height, Atk.CoordType coord_type)
	{
		_Ensure();
		Rectangle bounds = _GetBounds(coord_type);

		x = bounds.X;
		y = bounds.Y;
		width = bounds.Width;
		height = bounds.Height;
	}


	/// <inheritdoc/>
	void Atk.IComponentImplementor.GetPosition(out int x, out int y, Atk.CoordType coord_type)
	{
		_Ensure();
		Rectangle bounds = _GetBounds(coord_type);

		x = bounds.X;
		y = bounds.Y;
	}


	/// <inheritdoc/>
	void Atk.IComponentImplementor.GetSize(out int width, out int height)
	{
		_Ensure();
		Rectangle bounds = _GetBounds(Atk.CoordType.Window);

		width = bounds.Width;
		height = bounds.Height;
	}


	/// <inheritdoc/>
	bool Atk.IComponentImplementor.GrabFocus()
	{
		Action? select = _Element._Select;
		_Post(() =>
		{
			select?.Invoke();
			_Control.Focus();
		});
		return true;
	}


	/// <inheritdoc/>
	bool Atk.IComponentImplementor.SetExtents(int x, int y, int width, int height, Atk.CoordType coord_type)
	{
		return false;
	}


	/// <inheritdoc/>
	bool Atk.IComponentImplementor.SetPosition(int x, int y, Atk.CoordType coord_type)
	{
		return false;
	}


	/// <inheritdoc/>
	bool Atk.IComponentImplementor.SetSize(int width, int height)
	{
		return false;
	}
}
