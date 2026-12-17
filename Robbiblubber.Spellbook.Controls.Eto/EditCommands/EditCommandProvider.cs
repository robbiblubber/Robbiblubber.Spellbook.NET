namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.CompilerServices;

using Eto.Forms;



/// <summary>This class provides edit commands (cut, copy, paste, ...) for the focused control of a window or panel.</summary>
/// <remarks><para>The provider offers an Eto <see cref="Command"/> for every edit command (<see cref="CutCommand"/>,
///          <see cref="CopyCommand"/>, ...). Menu items and tool bar buttons created from these commands execute the command for the
///          focused control; the provider enables and disables the commands while the window is shown. Existing menu items and tool
///          items can also be bound with <see cref="SetEditCommand(MenuItem, EditCommand?)"/>, like in the Windows Forms
///          library.</para>
///          <para>The target of a command is resolved from the focused control upwards: the first control that implements
///          <see cref="IEditable"/>, or <see cref="IEditableBearing"/> with a non-NULL <see cref="IEditableBearing.Editable"/>, handles
///          the command. If there is none, the adapter registered for the focused control in <see cref="EditAdapters"/> is used.
///          Controls with <c>EditCommandsEnabled</c> set to <c>false</c>, and their child controls, are excluded.</para>
///          <para>The target follows the logical focus of the window, so it stays while a menu is open or another window is active,
///          like the active control of a Windows Forms form. For a panel, there is no target while the focus is outside of the
///          panel.</para>
///          <para>The commands are updated regularly (<see cref="UpdateInterval"/>) and when a context menu attached with
///          <see cref="SetContextMenu(Control, ContextMenu?)"/> opens. A disabled command does not consume its shortcut keys, so the
///          focused control can still handle them itself.</para>
///          <para>The <see cref="Querying"/> and <see cref="Executing"/> events let the application change the availability of
///          commands or implement them, for example delete in a list.</para>
///          <para>The provider is disposed when its window is closed.</para></remarks>
/// <example><code>
/// EditCommandProvider edit = new(this);
///
/// Menu = new MenuBar(new SubMenuItem() { Text = "&amp;Edit", Items = { edit.UndoCommand, edit.RedoCommand, new SeparatorMenuItem(),
///                                                                   edit.CutCommand, edit.CopyCommand, edit.PasteCommand } });
/// edit.SetEditCommandsEnabled(_LogView, false);
/// </code></example>
public class EditCommandProvider: IEditable, IDisposable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>All edit commands.</summary>
	private static readonly EditCommand[] _AllCommands = Enum.GetValues<EditCommand>();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Window or panel whose focused control is the target of the commands.</summary>
	private Control? _Container = null;

	/// <summary>Window whose Closed event is hooked, NULL if none.</summary>
	private Window? _HookedWindow = null;

	/// <summary>Commands by edit command.</summary>
	private readonly Dictionary<EditCommand, Command> _Commands = new();

	/// <summary>Edit commands of bound menu items.</summary>
	private readonly Dictionary<MenuItem, EditCommand> _MenuItems = new();

	/// <summary>Edit commands of bound tool items.</summary>
	private readonly Dictionary<ToolItem, EditCommand> _ToolItems = new();

	/// <summary>Controls excluded from edit commands.</summary>
	private readonly ConditionalWeakTable<Control, object> _DisabledControls = new();

	/// <summary>Attached context menus with their controls.</summary>
	private readonly Dictionary<ContextMenu, List<Control>> _ContextMenus = new();

	/// <summary>Control that has been clicked with the alternate mouse button last, NULL if none.</summary>
	private Control? _ContextSource = null;

	/// <summary>Timer for regular updates.</summary>
	private readonly UITimer _Timer;

	/// <summary>Determines if the commands are updated automatically.</summary>
	private bool _AutoUpdate = true;

	/// <summary>Availability of all commands at the last update, NULL before the first update.</summary>
	private bool[]? _LastState = null;

	/// <summary>Window whose focused control is the target, NULL for the container window.</summary>
	private Window? _CurrentWindow = null;

	/// <summary>Activation and focused control of the observed windows at the last check.</summary>
	private readonly Dictionary<Window, (bool Active, Control? Focused)> _WindowStates = new();

	/// <summary>Editable object whose EditStateChanged event is hooked.</summary>
	private IEditable? _ObservedEditable = null;

	/// <summary>Handlers of the <see cref="EditStateChanged"/> event.</summary>
	private EventHandler? _EditStateChanged = null;

	/// <summary>Determines if an update is running.</summary>
	private bool _Updating = false;

	/// <summary>Disposed flag.</summary>
	private bool _Disposed = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public EditCommandProvider()
	{
		foreach(EditCommand i in _AllCommands)
		{
			string text = EditCommandTexts.Get(i);
			Command command = new() { ID = "spellbook.edit." + i.ToString().ToLowerInvariant(), MenuText = text, ToolBarText = _StripMnemonic(text), ToolTip = _StripMnemonic(text), Shortcut = _GetDefaultShortcut(i), Enabled = false, Tag = i };

			command.Executed += _Command_Executed;
			_Commands.Add(i, command);
		}

		_Timer = new UITimer() { Interval = 0.1 };
		_Timer.Elapsed += _Timer_Elapsed;
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="container">Window or panel whose focused control is the target of the commands.</param>
	public EditCommandProvider(Control container): this()
	{
		Container = container;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Removes the mnemonic marks from a text.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the text without mnemonic marks; a double ampersand becomes a single one.</returns>
	internal static string _StripMnemonic(string text)
	{
		return text.Replace("&&", "\u0001").Replace("&", string.Empty).Replace('\u0001', '&');
	}


	/// <summary>Gets the default shortcut of an edit command.</summary>
	/// <param name="command">Edit command.</param>
	/// <returns>Returns the shortcut, <see cref="Keys.None"/> for none.</returns>
	internal static Keys _GetDefaultShortcut(EditCommand command)
	{
		Keys modifier = (Application.Instance?.CommonModifier ?? Keys.Control);

		return command switch
		{
			EditCommand.CUT => (modifier | Keys.X),
			EditCommand.COPY => (modifier | Keys.C),
			EditCommand.PASTE => (modifier | Keys.V),
			EditCommand.UNDO => (modifier | Keys.Z),
			EditCommand.REDO => (OperatingSystem.IsWindows() ? (modifier | Keys.Y) : (modifier | Keys.Shift | Keys.Z)),
			EditCommand.SELECT_ALL => (modifier | Keys.A),
			_ => Keys.None
		};
	}


	/// <summary>Finds the focused control within a container.</summary>
	/// <param name="container">Container.</param>
	/// <returns>Returns the innermost control that contains the focus, or NULL if there is none.</returns>
	internal static Control? _FindFocused(Container container)
	{
		Control? rval = null;

		foreach(Control i in container.Children)
		{
			if(_PlatformServices._Current._IsFocusWithin(i)) { rval = i; }
		}

		return rval;
	}


	/// <summary>Returns if a control is a child of a container or the container itself.</summary>
	/// <param name="control">Control.</param>
	/// <param name="container">Container.</param>
	/// <returns>Returns <c>true</c> if the control is within the container, otherwise returns <c>false</c>.</returns>
	internal static bool _IsWithin(Control control, Control container)
	{
		for(Control? i = control; i is not null; i = i.Parent)
		{
			if(ReferenceEquals(i, container)) { return true; }
		}

		return false;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Hooks the Closed event of a window.</summary>
	/// <param name="window">Window, NULL to unhook.</param>
	private void _HookWindow(Window? window)
	{
		if(ReferenceEquals(_HookedWindow, window)) { return; }

		if(_HookedWindow is not null) { _HookedWindow.Closed -= _Window_Closed; }
		_HookedWindow = window;
		if(_HookedWindow is not null) { _HookedWindow.Closed += _Window_Closed; }
	}


	/// <summary>Starts or stops the timer as needed.</summary>
	private void _UpdateTimer()
	{
		bool needed = ((!_Disposed) && _AutoUpdate && (_Container is not null));

		if(needed && (!_Timer.Started))
		{
			_Timer.Start();
		}
		else if((!needed) && _Timer.Started) { _Timer.Stop(); }
	}


	/// <summary>Gets the windows whose focus is observed: the container window and the visible windows it owns.</summary>
	/// <param name="window">Container window.</param>
	/// <returns>Returns the windows.</returns>
	private List<Window> _GetWindows(Window window)
	{
		List<Window> rval = new() { window };

		if(!IncludeOwnedWindows) { return rval; }

		foreach(Window i in Application.Instance?.Windows ?? Enumerable.Empty<Window>())
		{
			if((!ReferenceEquals(i, window)) && ReferenceEquals(i.Owner, window) && (!i.IsDisposed) && i.Visible) { rval.Add(i); }
		}

		return rval;
	}


	/// <summary>Gets the focused control of a container window and the windows it owns.</summary>
	/// <param name="window">Container window.</param>
	/// <returns>Returns the focused control of the window the user worked in last, or NULL if it has none.</returns>
	/// <remarks>An active window becomes the current window when it has been activated or when its focused control changes. Focus
	///          changes in inactive windows are ignored, as are changes in the container window while its menu is open, so the menu
	///          applies to the window the user worked in before.</remarks>
	private Control? _GetActiveControl(Window window)
	{
		List<Window> windows = _GetWindows(window);

		foreach(Window i in windows)
		{
			bool active = i.HasFocus;
			Control? focused = _FindFocused(i);

			if(active && ((!ReferenceEquals(i, window)) || (!_PlatformServices._Current._IsMenuOpen(i))))
			{
				if(_WindowStates.TryGetValue(i, out (bool Active, Control? Focused) last))
				{
					if((!last.Active) || ((focused is not null) && (!ReferenceEquals(focused, last.Focused)))) { _CurrentWindow = i; }
				}
				else { _CurrentWindow = i; }
			}

			if((!ReferenceEquals(i, window)) && (!_WindowStates.ContainsKey(i))) { i.KeyDown += _OwnedWindow_KeyDown; }
			_WindowStates[i] = (active, focused);
		}

		foreach(Window i in _WindowStates.Keys.Where(m => !windows.Contains(m)).ToList())
		{
			i.KeyDown -= _OwnedWindow_KeyDown;
			_WindowStates.Remove(i);
		}
		if((_CurrentWindow is null) || (!windows.Contains(_CurrentWindow))) { _CurrentWindow = window; }

		return _WindowStates[_CurrentWindow].Focused;
	}


	/// <summary>Forgets the observed windows and detaches from the windows owned by the container window.</summary>
	private void _ClearWindowStates()
	{
		foreach(Window i in _WindowStates.Keys) { i.KeyDown -= _OwnedWindow_KeyDown; }
		_WindowStates.Clear();
		_CurrentWindow = null;
	}


	/// <summary>Returns if a control is excluded from edit commands.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if the control or one of its parents is excluded, otherwise returns <c>false</c>.</returns>
	private bool _IsExcluded(Control control)
	{
		for(Control? i = control; i is not null; i = i.Parent)
		{
			if(_DisabledControls.TryGetValue(i, out _)) { return true; }
		}

		return false;
	}


	/// <summary>Resolves the target of the commands for a control.</summary>
	/// <param name="control">Focused control.</param>
	/// <returns>Returns the editable object that handles the commands, or the adapter of the control; both are NULL if the control
	///          does not support edit commands.</returns>
	private (IEditable? Editable, IEditAdapter? Adapter) _Resolve(Control control)
	{
		for(Control? i = control; i is not null; i = i.Parent)
		{
			if((i is IEditable editable) && (!ReferenceEquals(editable, this))) { return (editable, null); }
			if((i is IEditableBearing bearing) && (bearing.Editable is IEditable borne) && (!ReferenceEquals(borne, this))) { return (borne, null); }
		}

		return (null, EditAdapters.Find(control));
	}


	/// <summary>Returns if a command can be executed for a control, without raising events.</summary>
	/// <param name="control">Focused control.</param>
	/// <param name="command">Edit command.</param>
	/// <returns>Returns <c>true</c> if the command can be executed, otherwise returns <c>false</c>.</returns>
	private bool _CanExecuteDefault(Control? control, EditCommand command)
	{
		(IEditable? Editable, IEditAdapter? Adapter) target;

		if((control is null) || _IsExcluded(control)) { return false; }

		target = _Resolve(control);
		if(target.Editable is not null) { return target.Editable.CanExecute(command); }

		return (target.Adapter?.CanExecute(control, command) ?? false);
	}


	/// <summary>Executes a command for a control, without raising events.</summary>
	/// <param name="control">Focused control.</param>
	/// <param name="command">Edit command.</param>
	private void _ExecuteDefault(Control? control, EditCommand command)
	{
		(IEditable? Editable, IEditAdapter? Adapter) target;

		if((control is null) || _IsExcluded(control)) { return; }

		target = _Resolve(control);
		if(target.Editable is not null)
		{
			target.Editable.Execute(command);
		}
		else { target.Adapter?.Execute(control, command); }
	}


	/// <summary>Returns if a command can be executed for a control and raises the <see cref="Querying"/> event.</summary>
	/// <param name="control">Focused control.</param>
	/// <param name="command">Edit command.</param>
	/// <returns>Returns <c>true</c> if the command can be executed, otherwise returns <c>false</c>.</returns>
	private bool _CanExecute(Control? control, EditCommand command)
	{
		EditCommandQueryEventArgs e = new(command, control, _CanExecuteDefault(control, command));

		_OnQuerying(e);
		return e.CanExecute;
	}


	/// <summary>Observes the EditStateChanged event of the current editable object.</summary>
	/// <param name="editable">Editable object, NULL for none.</param>
	private void _Observe(IEditable? editable)
	{
		if(ReferenceEquals(editable, _ObservedEditable)) { return; }

		if(_ObservedEditable is not null) { _ObservedEditable.EditStateChanged -= _ObservedEditable_EditStateChanged; }
		_ObservedEditable = editable;
		if(_ObservedEditable is not null) { _ObservedEditable.EditStateChanged += _ObservedEditable_EditStateChanged; }
	}


	/// <summary>Removes the context menu attachment of a control.</summary>
	/// <param name="control">Control.</param>
	private void _DetachContextMenu(Control control)
	{
		foreach(KeyValuePair<ContextMenu, List<Control>> i in _ContextMenus.ToArray())
		{
			if(!i.Value.Remove(control)) { continue; }

			control.MouseDown -= _ContextControl_MouseDown;
			if(i.Value.Count == 0)
			{
				i.Key.Opening -= _ContextMenu_Opening;
				_ContextMenus.Remove(i.Key);
			}
		}

		if(ReferenceEquals(_ContextSource, control)) { _ContextSource = null; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="Querying"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnQuerying(EditCommandQueryEventArgs e)
	{
		Querying?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="Executing"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnExecuting(EditCommandExecuteEventArgs e)
	{
		Executing?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="Executed"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnExecuted(EditCommandEventArgs e)
	{
		Executed?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="EditStateChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnEditStateChanged(EventArgs e)
	{
		_EditStateChanged?.Invoke(this, e);
	}


	/// <summary>Releases the resources of the provider.</summary>
	/// <param name="disposing">Determines if the method is called from <see cref="Dispose()"/>.</param>
	protected virtual void Dispose(bool disposing)
	{
		if((!disposing) || _Disposed) { return; }

		_Disposed = true;
		_UpdateTimer();
		_Timer.Elapsed -= _Timer_Elapsed;
		_Timer.Dispose();

		foreach(MenuItem i in _MenuItems.Keys) { i.Click -= _Item_Click; }
		foreach(ToolItem i in _ToolItems.Keys) { i.Click -= _Item_Click; }
		foreach(Control i in _ContextMenus.Values.SelectMany(m => m).Distinct().ToArray()) { _DetachContextMenu(i); }
		foreach(Command i in _Commands.Values)
		{
			i.Executed -= _Command_Executed;
			i.Enabled = false;
		}

		_MenuItems.Clear();
		_ToolItems.Clear();
		_DisabledControls.Clear();
		_Observe(null);
		_HookWindow(null);
		_ClearWindowStates();

		if(_Container is not null) { _Container.PreLoad -= _Container_PreLoad; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the availability of a command is determined.</summary>
	/// <remarks>Event handlers can change <see cref="EditCommandQueryEventArgs.CanExecute"/>, for example to enable delete in a list.
	///          The event is raised for every command at every update, so handlers should be fast.</remarks>
	public event EventHandler<EditCommandQueryEventArgs>? Querying;

	/// <summary>Occurs before a command is executed.</summary>
	/// <remarks>Event handlers can implement the command and set <see cref="EditCommandExecuteEventArgs.Handled"/> to skip the default
	///          implementation.</remarks>
	public event EventHandler<EditCommandExecuteEventArgs>? Executing;

	/// <summary>Occurs after a command has been executed.</summary>
	public event EventHandler<EditCommandEventArgs>? Executed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the window or panel whose focused control is the target of the commands.</summary>
	/// <remarks>The provider is disposed when the window (or the window of the panel) is closed.</remarks>
	public Control? Container
	{
		get { return _Container; }
		set
		{
			if(ReferenceEquals(value, _Container)) { return; }

			if(_Container is not null) { _Container.PreLoad -= _Container_PreLoad; }
			_HookWindow(null);
			_ClearWindowStates();

			_Container = value;
			if(_Container is Window window)
			{
				_HookWindow(window);
			}
			else if(_Container is not null)
			{
				_Container.PreLoad += _Container_PreLoad;
				if(_Container.ParentWindow is Window parent) { _HookWindow(parent); }
			}

			_UpdateTimer();
		}
	}


	/// <summary>Gets or sets if the windows owned by the container window are included.</summary>
	/// <remarks>Owned windows are, for example, the floating panes and the auto-hide panes of a <see cref="Docking.DockPanel"/>. The
	///          property only applies if <see cref="Container"/> is a window. The shortcuts of the edit commands also work in owned
	///          windows, where the menu of the container window does not receive them. The default is <c>true</c>.</remarks>
	public bool IncludeOwnedWindows
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if the commands are enabled and disabled automatically.</summary>
	/// <remarks>If this property is <c>false</c>, the application updates them by calling <see cref="UpdateItems"/>.</remarks>
	public bool AutoUpdate
	{
		get { return _AutoUpdate; }
		set
		{
			_AutoUpdate = value;
			_UpdateTimer();
		}
	}


	/// <summary>Gets or sets the interval of the automatic updates in milliseconds.</summary>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the value is less than 1.</exception>
	public int UpdateInterval
	{
		get { return (int) Math.Round(_Timer.Interval * 1000); }
		set
		{
			if(value < 1) { throw new ArgumentOutOfRangeException(nameof(value), "Value must be at least 1."); }
			_Timer.Interval = (value / 1000.0);
		}
	}


	/// <summary>Gets the control that is the target of the commands.</summary>
	/// <remarks><para>This is the focused control within <see cref="Container"/>, following the logical focus of the window: it
	///          stays while a menu is open or another window is active, like the active control of a Windows Forms form. For a panel,
	///          it is NULL while the focus is outside of the panel. A control counts as focused while the focus is in one of its native
	///          parts, for example the text box of a combo box.</para>
	///          <para>With <see cref="IncludeOwnedWindows"/>, the windows owned by the container window count as well, for example
	///          floating panes of a <see cref="Docking.DockPanel"/>: the target is the focused control of the window the user worked in
	///          last.</para></remarks>
	public virtual Control? ActiveControl
	{
		get
		{
			Control? root = _Container;

			if((root is null) || _Disposed || (!root.Loaded)) { return null; }

			if(root is Window window) { return _GetActiveControl(window); }
			return ((root is Container container) ? _FindFocused(container) : null);
		}
	}


	/// <summary>Gets the cut command.</summary>
	public Command CutCommand
	{
		get { return _Commands[EditCommand.CUT]; }
	}


	/// <summary>Gets the copy command.</summary>
	public Command CopyCommand
	{
		get { return _Commands[EditCommand.COPY]; }
	}


	/// <summary>Gets the paste command.</summary>
	public Command PasteCommand
	{
		get { return _Commands[EditCommand.PASTE]; }
	}


	/// <summary>Gets the delete command.</summary>
	/// <remarks>The command has no shortcut by default, so the Delete key stays with the focused control.</remarks>
	public Command DeleteCommand
	{
		get { return _Commands[EditCommand.DELETE]; }
	}


	/// <summary>Gets the undo command.</summary>
	public Command UndoCommand
	{
		get { return _Commands[EditCommand.UNDO]; }
	}


	/// <summary>Gets the redo command.</summary>
	public Command RedoCommand
	{
		get { return _Commands[EditCommand.REDO]; }
	}


	/// <summary>Gets the select all command.</summary>
	public Command SelectAllCommand
	{
		get { return _Commands[EditCommand.SELECT_ALL]; }
	}


	/// <summary>Gets the invert selection command.</summary>
	public Command InvertSelectionCommand
	{
		get { return _Commands[EditCommand.INVERT_SELECTION]; }
	}


	/// <summary>Gets the clear selection command.</summary>
	public Command ClearSelectionCommand
	{
		get { return _Commands[EditCommand.CLEAR_SELECTION]; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the Eto command of an edit command.</summary>
	/// <param name="command">Edit command.</param>
	/// <returns>Returns the command.</returns>
	/// <remarks>Text, tool tip and shortcut of the command can be changed before menu items or tool items are created from it.</remarks>
	public Command GetCommand(EditCommand command)
	{
		return _Commands[command];
	}


	/// <summary>Gets the edit command of a menu item.</summary>
	/// <param name="item">Menu item.</param>
	/// <returns>Returns the edit command, or NULL if the item is not bound to an edit command.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the item is NULL.</exception>
	public virtual EditCommand? GetEditCommand(MenuItem item)
	{
		if(item is null) { throw new ArgumentNullException(nameof(item)); }
		return (_MenuItems.TryGetValue(item, out EditCommand rval) ? rval : null);
	}


	/// <summary>Sets the edit command of a menu item.</summary>
	/// <param name="item">Menu item.</param>
	/// <param name="value">Edit command, NULL to remove the binding.</param>
	/// <remarks>The item executes the command when it is clicked and is enabled and disabled with it. Its text and shortcut are not
	///          changed.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the item is NULL.</exception>
	public virtual void SetEditCommand(MenuItem item, EditCommand? value)
	{
		if(item is null) { throw new ArgumentNullException(nameof(item)); }

		if(value is null)
		{
			if(_MenuItems.Remove(item)) { item.Click -= _Item_Click; }
			return;
		}

		if(!_MenuItems.ContainsKey(item)) { item.Click += _Item_Click; }
		_MenuItems[item] = value.Value;
		item.Enabled = _Commands[value.Value].Enabled;
	}


	/// <summary>Gets the edit command of a tool item.</summary>
	/// <param name="item">Tool item.</param>
	/// <returns>Returns the edit command, or NULL if the item is not bound to an edit command.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the item is NULL.</exception>
	public virtual EditCommand? GetEditCommand(ToolItem item)
	{
		if(item is null) { throw new ArgumentNullException(nameof(item)); }
		return (_ToolItems.TryGetValue(item, out EditCommand rval) ? rval : null);
	}


	/// <summary>Sets the edit command of a tool item.</summary>
	/// <param name="item">Tool item.</param>
	/// <param name="value">Edit command, NULL to remove the binding.</param>
	/// <remarks>The item executes the command when it is clicked and is enabled and disabled with it.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the item is NULL.</exception>
	public virtual void SetEditCommand(ToolItem item, EditCommand? value)
	{
		if(item is null) { throw new ArgumentNullException(nameof(item)); }

		if(value is null)
		{
			if(_ToolItems.Remove(item)) { item.Click -= _Item_Click; }
			return;
		}

		if(!_ToolItems.ContainsKey(item)) { item.Click += _Item_Click; }
		_ToolItems[item] = value.Value;
		item.Enabled = _Commands[value.Value].Enabled;
	}


	/// <summary>Gets if edit commands are enabled for a control and its child controls.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if edit commands are enabled, otherwise returns <c>false</c>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public virtual bool GetEditCommandsEnabled(Control control)
	{
		if(control is null) { throw new ArgumentNullException(nameof(control)); }
		return (!_DisabledControls.TryGetValue(control, out _));
	}


	/// <summary>Sets if edit commands are enabled for a control and its child controls.</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Value.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public virtual void SetEditCommandsEnabled(Control control, bool value)
	{
		if(control is null) { throw new ArgumentNullException(nameof(control)); }

		if(value)
		{
			_DisabledControls.Remove(control);
		}
		else { _DisabledControls.AddOrUpdate(control, control); }
	}


	/// <summary>Gets the context menu attached to a control with <see cref="SetContextMenu(Control, ContextMenu?)"/>.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the context menu, or NULL if none is attached.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public virtual ContextMenu? GetContextMenu(Control control)
	{
		if(control is null) { throw new ArgumentNullException(nameof(control)); }
		return _ContextMenus.FirstOrDefault(m => m.Value.Contains(control)).Key;
	}


	/// <summary>Attaches a context menu to a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="menu">Context menu, NULL to remove it.</param>
	/// <remarks>The menu becomes the <see cref="Control.ContextMenu"/> of the control. When it opens, the control gets the focus and
	///          the commands are updated, so commands in the menu apply to the clicked control. A menu can be attached to several
	///          controls.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public virtual void SetContextMenu(Control control, ContextMenu? menu)
	{
		if(control is null) { throw new ArgumentNullException(nameof(control)); }

		_DetachContextMenu(control);
		control.ContextMenu = menu;
		if((menu is null) || _Disposed) { return; }

		if(!_ContextMenus.TryGetValue(menu, out List<Control>? controls))
		{
			_ContextMenus.Add(menu, controls = new List<Control>());
			menu.Opening += _ContextMenu_Opening;
		}
		controls.Add(control);
		control.MouseDown += _ContextControl_MouseDown;
	}


	/// <summary>Enables and disables the commands and bound items according to the availability of the commands.</summary>
	/// <remarks>This method is called automatically if <see cref="AutoUpdate"/> is <c>true</c>. It also raises
	///          <see cref="EditStateChanged"/> if the availability of a command has changed since the last update.</remarks>
	public virtual void UpdateItems()
	{
		Control? control;
		bool[] current;

		if(_Disposed || _Updating) { return; }

		_Updating = true;
		try
		{
			control = ActiveControl;
			_Observe(((control is null) || _IsExcluded(control)) ? null : _Resolve(control).Editable);

			current = _AllCommands.Select(m => _CanExecute(control, m)).ToArray();
			if(_Disposed) { return; }

			for(int i = 0; i < _AllCommands.Length; i++)
			{
				Command command = _Commands[_AllCommands[i]];
				if(command.Enabled != current[i]) { command.Enabled = current[i]; }
			}

			foreach(KeyValuePair<MenuItem, EditCommand> i in _MenuItems.ToArray())
			{
				bool enabled = current[Array.IndexOf(_AllCommands, i.Value)];
				if(i.Key.Enabled != enabled) { i.Key.Enabled = enabled; }
			}

			foreach(KeyValuePair<ToolItem, EditCommand> i in _ToolItems.ToArray())
			{
				bool enabled = current[Array.IndexOf(_AllCommands, i.Value)];
				if(i.Key.Enabled != enabled) { i.Key.Enabled = enabled; }
			}

			if((_LastState is null) || (!current.SequenceEqual(_LastState)))
			{
				bool raise = (_LastState is not null);

				_LastState = current;
				if(raise) { _OnEditStateChanged(EventArgs.Empty); }
			}
		}
		finally { _Updating = false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Elapsed event of the timer.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Timer_Elapsed(object? sender, EventArgs e)
	{
		if((_Container is not null) && _Container.Loaded) { UpdateItems(); }
	}


	/// <summary>Handles the PreLoad event of a panel container.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Container_PreLoad(object? sender, EventArgs e)
	{
		if((_Container is not null) && (_Container is not Window) && (_HookedWindow is null)) { _HookWindow(_Container.ParentWindow); }
	}


	/// <summary>Handles the Closed event of the window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Window_Closed(object? sender, EventArgs e)
	{
		Dispose();
	}


	/// <summary>Handles the Executed event of the commands.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Command_Executed(object? sender, EventArgs e)
	{
		if((sender is Command command) && (command.Tag is EditCommand edit)) { Execute(edit); }
	}


	/// <summary>Handles the Click event of bound items.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Item_Click(object? sender, EventArgs e)
	{
		if((sender is MenuItem menuItem) && _MenuItems.TryGetValue(menuItem, out EditCommand command))
		{
			Execute(command);
		}
		else if((sender is ToolItem toolItem) && _ToolItems.TryGetValue(toolItem, out command)) { Execute(command); }
	}


	/// <summary>Handles the MouseDown event of controls with an attached context menu.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ContextControl_MouseDown(object? sender, MouseEventArgs e)
	{
		if((sender is Control control) && e.Buttons.HasFlag(MouseButtons.Alternate)) { _ContextSource = control; }
	}


	/// <summary>Handles the Opening event of attached context menus.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ContextMenu_Opening(object? sender, EventArgs e)
	{
		Control? source = null;

		if((sender is ContextMenu menu) && _ContextMenus.TryGetValue(menu, out List<Control>? controls))
		{
			source = (((_ContextSource is not null) && controls.Contains(_ContextSource)) ? _ContextSource : ((controls.Count == 1) ? controls[0] : null));
		}

		if((source is not null) && source.Enabled && source.Visible && (!source.HasFocus))
		{
			source.Focus();
		}
		_ContextSource = null;

		UpdateItems();
	}


	/// <summary>Handles the KeyDown event of the windows owned by the container window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The shortcuts of the menu of the container window do not work in owned windows, so the provider executes the
	///          commands whose shortcuts are pressed there.</remarks>
	private void _OwnedWindow_KeyDown(object? sender, KeyEventArgs e)
	{
		if(e.Handled || _Disposed || (sender is not Window window) || (!_WindowStates.ContainsKey(window))) { return; }

		foreach(KeyValuePair<EditCommand, Command> i in _Commands)
		{
			if((i.Value.Shortcut == Keys.None) || (i.Value.Shortcut != e.KeyData)) { continue; }

			_CurrentWindow = window;
			if(CanExecute(i.Key))
			{
				Execute(i.Key);
				e.Handled = true;
			}
			return;
		}
	}


	/// <summary>Handles the EditStateChanged event of the current editable object.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ObservedEditable_EditStateChanged(object? sender, EventArgs e)
	{
		if(_AutoUpdate) { UpdateItems(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IEditable                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the availability of a command has changed.</summary>
	/// <remarks>The availability is checked with the regular updates (see <see cref="UpdateItems"/>).</remarks>
	public event EventHandler? EditStateChanged
	{
		add { _EditStateChanged += value; }
		remove { _EditStateChanged -= value; }
	}


	/// <inheritdoc/>
	/// <remarks>The command applies to <see cref="ActiveControl"/>. The <see cref="Querying"/> event is raised.</remarks>
	public virtual bool CanExecute(EditCommand command)
	{
		return _CanExecute(ActiveControl, command);
	}


	/// <inheritdoc/>
	/// <remarks>The command applies to <see cref="ActiveControl"/>. If it can be executed, the <see cref="Executing"/> event is raised,
	///          the command is executed unless an event handler has handled it, the <see cref="Executed"/> event is raised and the
	///          commands are updated.</remarks>
	public virtual void Execute(EditCommand command)
	{
		Control? control = ActiveControl;
		EditCommandExecuteEventArgs e;

		if(_Disposed || (!_CanExecute(control, command))) { return; }

		e = new EditCommandExecuteEventArgs(command, control);
		_OnExecuting(e);

		if(!e.Handled) { _ExecuteDefault(control, command); }

		_OnExecuted(new EditCommandEventArgs(command, control));
		UpdateItems();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IDisposable                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Releases the resources of the provider.</summary>
	public void Dispose()
	{
		Dispose(true);
		GC.SuppressFinalize(this);
	}
}
