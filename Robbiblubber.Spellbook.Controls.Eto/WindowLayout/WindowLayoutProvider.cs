namespace Robbiblubber.Spellbook.Controls;

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text;

using Eto;
using Eto.Drawing;
using Eto.Forms;



/// <summary>This class saves and restores the layout of a window or of a panel.</summary>
/// <remarks><para>For a window, the provider restores the window bounds and state before the window is shown and saves them when it
///          is closed. Windows whose saved position is no longer visible (for example because a monitor has been disconnected) are
///          moved onto the nearest screen.</para>
///          <para>For splitters, grids (<see cref="GridView"/>, <see cref="TreeGridView"/>) and tab controls with <c>SaveLayout</c> set
///          to <c>true</c>, the splitter position, the column widths, order and visibility, or the selected tab are saved as well. The
///          controls are identified by their <see cref="Eto.Widget.ID"/> and the IDs of their parents. This also works with a panel as
///          container; its layout is restored when it is loaded and saved when its window is closed or the provider is
///          disposed.</para>
///          <para>The layouts are kept in a <see cref="IWindowLayoutStore"/>, by default a <see cref="DdnWindowLayoutStore"/> for
///          <see cref="ConfigFile"/>. The values have the same format as in the Windows Forms library; sizes are in logical
///          pixels.</para></remarks>
/// <example><code>
/// WindowLayoutProvider layout = new(this) { ConfigFile = "docwelder.layout" };
/// layout.SetSaveLayout(_SplitMain, true);
/// layout.SetSaveLayout(_GridResults, true);
/// </code></example>
public class WindowLayoutProvider: IDisposable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public constants                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Key of the window bounds and state.</summary>
	public const string WINDOW_KEY = "window";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Scale of splitter ratios.</summary>
	private const int _RATIO_SCALE = 100000;

	/// <summary>Height of the window strip that has to be visible on a screen.</summary>
	private const int _CAPTION_HEIGHT = 30;

	/// <summary>Minimum width of the visible part of the window strip.</summary>
	private const int _MIN_VISIBLE_WIDTH = 100;

	/// <summary>Number of times the size of a restored window is corrected.</summary>
	private const int _SIZE_ATTEMPTS = 3;

	/// <summary>Splitter mode: ratio.</summary>
	private const int _SPLIT_RATIO = 0;

	/// <summary>Splitter mode: fixed size of panel 1.</summary>
	private const int _SPLIT_PANEL1 = 1;

	/// <summary>Splitter mode: fixed size of panel 2.</summary>
	private const int _SPLIT_PANEL2 = 2;

	/// <summary>Saved window state: normal (the value of the Windows Forms library).</summary>
	private const int _STATE_NORMAL = 0;

	/// <summary>Saved window state: minimized (the value of the Windows Forms library).</summary>
	private const int _STATE_MINIMIZED = 1;

	/// <summary>Saved window state: maximized (the value of the Windows Forms library).</summary>
	private const int _STATE_MAXIMIZED = 2;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Window or panel whose layout is saved.</summary>
	private Control? _Container = null;

	/// <summary>Window whose Closing event is hooked, NULL if none.</summary>
	private Window? _HookedWindow = null;

	/// <summary>Controls whose layout is saved.</summary>
	private readonly HashSet<Control> _Controls = new();

	/// <summary>Layout store, NULL for the default store.</summary>
	private IWindowLayoutStore? _Store = null;

	/// <summary>Default layout store, NULL if it has not been created yet.</summary>
	private DdnWindowLayoutStore? _DefaultStore = null;

	/// <summary>Configuration file.</summary>
	private string? _ConfigFile = null;

	/// <summary>Layouts to apply again when a control is loaded.</summary>
	private readonly Dictionary<Control, int[]> _PendingLayouts = new();

	/// <summary>Determines if the layout has been saved since it has been restored.</summary>
	private bool _Saved = false;

	/// <summary>Determines if the window bounds are checked again when the window is shown.</summary>
	private bool _CheckOnShown = false;

	/// <summary>Size the window has been restored to, <c>null</c> if it has not been restored.</summary>
	private Size? _RestoredSize = null;

	/// <summary>Disposed flag.</summary>
	private bool _Disposed = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public WindowLayoutProvider()
	{}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="container">Window or panel whose layout is saved.</param>
	/// <remarks>Create the provider in the constructor of the window or panel, so that the layout is restored before it is
	///          shown.</remarks>
	public WindowLayoutProvider(Control container): this()
	{
		Container = container;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets a key that identifies a screen configuration.</summary>
	/// <param name="screens">Bounds of the screens.</param>
	/// <returns>Returns an eight-digit hexadecimal key that only depends on the bounds of the screens.</returns>
	internal static string _GetScreenConfigurationKey(IEnumerable<Rectangle> screens)
	{
		StringBuilder text = new();
		uint hash = 2166136261;

		foreach(Rectangle i in screens.OrderBy(m => m.X).ThenBy(m => m.Y)) { text.Append($"{i.X},{i.Y},{i.Width},{i.Height};"); }
		foreach(char i in text.ToString())
		{
			hash ^= i;
			hash *= 16777619;
		}
		return hash.ToString("x8");
	}


	/// <summary>Moves and shrinks window bounds so that the window is visible.</summary>
	/// <param name="bounds">Window bounds.</param>
	/// <param name="workingAreas">Working areas of the screens.</param>
	/// <returns>Returns the bounds unchanged if the top strip of the window (where the caption is) is visible on a screen; otherwise
	///          the bounds moved onto, and if necessary shrunk to, the working area of the nearest screen.</returns>
	internal static Rectangle _FitToScreen(Rectangle bounds, IReadOnlyList<Rectangle> workingAreas)
	{
		Rectangle caption = new(bounds.X, bounds.Y, bounds.Width, Math.Min(bounds.Height, _CAPTION_HEIGHT));
		Rectangle target;
		int width;
		int height;

		if(workingAreas.Count == 0) { return bounds; }
		foreach(Rectangle i in workingAreas)
		{
			Rectangle visible = Rectangle.Intersect(caption, i);
			if((visible.Width >= Math.Min(_MIN_VISIBLE_WIDTH, bounds.Width)) && (visible.Height >= Math.Min(caption.Height, _CAPTION_HEIGHT / 2))) { return bounds; }
		}

		target = workingAreas.OrderByDescending(m => _Area(Rectangle.Intersect(bounds, m))).ThenBy(m => _Distance(bounds, m)).First();
		width = Math.Min(bounds.Width, target.Width);
		height = Math.Min(bounds.Height, target.Height);
		return new Rectangle(Math.Clamp(bounds.X, target.Left, target.Right - width), Math.Clamp(bounds.Y, target.Top, target.Bottom - height), width, height);
	}


	/// <summary>Gets the working areas of the screens.</summary>
	/// <returns>Returns the working areas.</returns>
	internal static Rectangle[] _GetWorkingAreas()
	{
		try
		{
			return Screen.Screens.Select(m => Rectangle.Round(m.WorkingArea)).ToArray();
		}
		catch(Exception) { return Array.Empty<Rectangle>(); }
	}


	/// <summary>Returns if an array is a permutation of the numbers 0 to n - 1.</summary>
	/// <param name="values">Values.</param>
	/// <returns>Returns <c>true</c> if the values are a permutation, otherwise returns <c>false</c>.</returns>
	internal static bool _IsPermutation(IReadOnlyCollection<int> values)
	{
		return values.OrderBy(m => m).SequenceEqual(Enumerable.Range(0, values.Count));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the area of a rectangle.</summary>
	/// <param name="r">Rectangle.</param>
	/// <returns>Returns the area.</returns>
	private static long _Area(Rectangle r)
	{
		return (((r.Width <= 0) || (r.Height <= 0)) ? 0L : ((long) r.Width * r.Height));
	}


	/// <summary>Gets the distance between the centers of two rectangles.</summary>
	/// <param name="a">First rectangle.</param>
	/// <param name="b">Second rectangle.</param>
	/// <returns>Returns the squared distance.</returns>
	private static long _Distance(Rectangle a, Rectangle b)
	{
		long dx = (a.X + (a.Width / 2)) - (b.X + (b.Width / 2));
		long dy = (a.Y + (a.Height / 2)) - (b.Y + (b.Height / 2));

		return ((dx * dx) + (dy * dy));
	}


	/// <summary>Gets the nesting depth of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the number of parents.</returns>
	private static int _GetDepth(Control control)
	{
		int rval = 0;
		for(Control? i = control.Parent; i is not null; i = i.Parent) { rval++; }

		return rval;
	}


	/// <summary>Gets the key of a control.</summary>
	/// <param name="control">Control.</param>
	/// <param name="root">Container.</param>
	/// <returns>Returns the key, or NULL if the control has no ID.</returns>
	/// <remarks>The key consists of the IDs of the control and its parents with an ID up to the container. Parents without an ID (for
	///          example layouts) are skipped.</remarks>
	private static string? _GetControlKey(Control control, Control root)
	{
		List<string> names = new();

		if(string.IsNullOrWhiteSpace(control.ID)) { return null; }
		for(Control? i = control; (i is not null) && (i != root); i = i.Parent)
		{
			if(!string.IsNullOrWhiteSpace(i.ID)) { names.Insert(0, i.ID); }
		}
		return ("ctl_" + string.Join("_", names));
	}


	/// <summary>Gets the space available for the panels of a splitter.</summary>
	/// <param name="split">Splitter.</param>
	/// <returns>Returns the space in logical pixels.</returns>
	private static int _GetSplitSpace(Splitter split)
	{
		return (((split.Orientation == Orientation.Horizontal) ? split.Width : split.Height) - split.SplitterWidth);
	}


	/// <summary>Gets the layout of a splitter.</summary>
	/// <param name="split">Splitter.</param>
	/// <returns>Returns mode and value.</returns>
	private static int[]? _GetSplitLayout(Splitter split)
	{
		int space = _GetSplitSpace(split);

		if(space <= 0) { return null; }
		return split.FixedPanel switch
		{
			SplitterFixedPanel.Panel1 => [_SPLIT_PANEL1, split.Position],
			SplitterFixedPanel.Panel2 => [_SPLIT_PANEL2, (space - split.Position)],
			_ => [_SPLIT_RATIO, (int) ((long) split.Position * _RATIO_SCALE / space)]
		};
	}


	/// <summary>Restores the layout of a splitter.</summary>
	/// <param name="split">Splitter.</param>
	/// <param name="value">Saved layout.</param>
	/// <remarks>Before the splitter has its size, ratios are set as relative position and fixed sizes as position; Eto.Forms applies
	///          them when the splitter is laid out.</remarks>
	private static void _SetSplitLayout(Splitter split, int[] value)
	{
		int space = _GetSplitSpace(split);

		if((value.Length != 2) || (value[1] < 0)) { return; }
		try
		{
			switch(value[0])
			{
				case _SPLIT_PANEL1:
					split.Position = Math.Max(split.Panel1MinimumSize, value[1]);
					break;
				case _SPLIT_PANEL2:
					if(split.FixedPanel == SplitterFixedPanel.Panel2)
					{
						split.RelativePosition = value[1];
					}
					else if(space > 0) { split.Position = Math.Max(split.Panel1MinimumSize, (space - value[1])); }
					break;
				default:
					if(split.FixedPanel == SplitterFixedPanel.None)
					{
						split.RelativePosition = Math.Clamp((value[1] / (double) _RATIO_SCALE), 0d, 1d);
					}
					else if(space > 0) { split.Position = (int) ((long) value[1] * space / _RATIO_SCALE); }
					break;
			}
		}
		catch(Exception ex) when ((ex is ArgumentException) || (ex is InvalidOperationException)) {}
	}


	/// <summary>Gets the layout of a grid.</summary>
	/// <param name="grid">Grid.</param>
	/// <returns>Returns the number of columns, their widths (-1 for automatically sized columns), display indices and visibility.</returns>
	private static int[] _GetGridLayout(Grid grid)
	{
		List<GridColumn> columns = grid.Columns.ToList();
		List<int> rval = new() { columns.Count };

		rval.AddRange(columns.Select(m => (m.AutoSize ? -1 : m.Width)));
		rval.AddRange(columns.Select(m => m.DisplayIndex));
		rval.AddRange(columns.Select(m => (m.Visible ? 1 : 0)));
		return rval.ToArray();
	}


	/// <summary>Restores the layout of a grid.</summary>
	/// <param name="grid">Grid.</param>
	/// <param name="value">Saved layout.</param>
	private static void _SetGridLayout(Grid grid, int[] value)
	{
		int n = grid.Columns.Count;

		if((value.Length != ((3 * n) + 1)) || (value[0] != n) || (!_IsPermutation(value.Skip(n + 1).Take(n).ToArray()))) { return; }
		for(int i = 0; i < n; i++)
		{
			GridColumn column = grid.Columns[i];
			if((value[i + 1] >= 0) && (!column.AutoSize)) { column.Width = Math.Max(column.MinWidth, value[i + 1]); }
			column.Visible = (value[(2 * n) + 1 + i] != 0);
		}
		foreach(int i in Enumerable.Range(0, n).OrderBy(m => value[n + 1 + m])) { grid.Columns[i].DisplayIndex = value[n + 1 + i]; }
	}


	/// <summary>Corrects the size of a visible window that differs from its restored size.</summary>
	/// <param name="window">Window.</param>
	/// <param name="size">Restored size.</param>
	/// <remarks>If GTK draws the title bar and the border of a window itself, for example of a dialog, the size of the visible window
	///          includes them, but the size that is set does not. Without correction, the window would grow each time. GTK resizes a
	///          window later and treats the title bar differently before and after it is shown, so the result is checked again.</remarks>
	private static void _CorrectSize(Window window, Size size)
	{
		Size requested = size;
		int attempts = 0;
		UITimer timer = new() { Interval = 0.05 };

		timer.Elapsed += (m, n) =>
		{
			if(window.IsDisposed || (!window.Visible) || (window.WindowState != WindowState.Normal) || (window.Size == size) || (++attempts > _SIZE_ATTEMPTS))
			{
				timer.Stop();
				timer.Dispose();
				return;
			}
			requested += (size - window.Size);
			window.Size = requested;
		};
		timer.Start();
	}


	/// <summary>Converts a window state to the saved value.</summary>
	/// <param name="state">Window state.</param>
	/// <returns>Returns the value of the Windows Forms library.</returns>
	private static int _ToStateValue(WindowState state)
	{
		return state switch
		{
			WindowState.Maximized => _STATE_MAXIMIZED,
			WindowState.Minimized => _STATE_MINIMIZED,
			_ => _STATE_NORMAL
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the effective layout name.</summary>
	/// <param name="root">Container.</param>
	/// <returns>Returns the layout name.</returns>
	private string _GetLayoutName(Control root)
	{
		string rval = (string.IsNullOrWhiteSpace(LayoutName) ? (string.IsNullOrWhiteSpace(root.ID) ? root.GetType().Name : root.ID) : LayoutName);

		if(PerScreenConfiguration) { rval += "_" + GetScreenConfigurationKey(); }
		return rval;
	}


	/// <summary>Restores the window bounds and state.</summary>
	/// <param name="window">Window.</param>
	/// <param name="layout">Layout name.</param>
	private void _RestoreWindow(Window window, string layout)
	{
		int[]? value = Store.Read(layout, WINDOW_KEY);
		Rectangle[] areas = _GetWorkingAreas();
		Rectangle bounds;

		if((value is null) || (value.Length < 6)) { return; }

		Size size = (window.Resizable ? new Size(value[2], value[3]) : window.Size);
		if((value[4] > 0) && window.Resizable) { size = new Size((int) Math.Round(size.Width * 96d / value[4]), (int) Math.Round(size.Height * 96d / value[4])); }

		bounds = _FitToScreen(new Rectangle(new Point(value[0], value[1]), size), areas);
		window.Location = bounds.Location;
		if(window.Resizable)
		{
			window.Size = bounds.Size;
			_RestoredSize = bounds.Size;
		}
		_CheckOnShown = true;

		if(((value[5] == _STATE_MAXIMIZED) && RestoreMaximized && window.Resizable) || ((value[5] == _STATE_MINIMIZED) && RestoreMinimized))
		{
			window.WindowState = ((value[5] == _STATE_MAXIMIZED) ? WindowState.Maximized : WindowState.Minimized);
		}
	}


	/// <summary>Saves the window bounds and state.</summary>
	/// <param name="window">Window.</param>
	/// <param name="layout">Layout name.</param>
	/// <remarks>The values are in logical pixels; the field for the DPI is 0, so the Windows Forms library does not scale them.</remarks>
	private void _SaveWindow(Window window, string layout)
	{
		Rectangle bounds = ((window.WindowState == WindowState.Normal) ? window.Bounds : window.RestoreBounds);

		if((bounds.Width <= 0) || (bounds.Height <= 0)) { return; }
		Store.Write(layout, WINDOW_KEY, [bounds.X, bounds.Y, bounds.Width, bounds.Height, 0, _ToStateValue(window.WindowState)]);
	}


	/// <summary>Applies a column layout again when the control is loaded.</summary>
	/// <param name="control">Grid.</param>
	/// <param name="value">Saved layout.</param>
	/// <remarks>Grids on hidden tab pages are created by some platforms only when they are shown, which can reset the columns.</remarks>
	private void _ReapplyOnLoad(Control control, int[] value)
	{
		if(control.Loaded) { return; }

		if(!_PendingLayouts.ContainsKey(control)) { control.LoadComplete += _Control_LoadComplete; }
		_PendingLayouts[control] = value;
	}


	/// <summary>Hooks the events of the container.</summary>
	/// <param name="root">Container, NULL to unhook only.</param>
	private void _Hook(Control? root)
	{
		if(_Container is not null)
		{
			_Container.PreLoad -= _Container_PreLoad;
			_Container.Shown -= _Container_Shown;
		}
		_HookWindow(null);

		if(root is null) { return; }

		root.PreLoad += _Container_PreLoad;
		root.Shown += _Container_Shown;
		if(root is Window window) { _HookWindow(window); }
	}


	/// <summary>Hooks the Closing event of the window.</summary>
	/// <param name="window">Window, NULL to unhook only.</param>
	private void _HookWindow(Window? window)
	{
		if(_HookedWindow == window) { return; }

		if(_HookedWindow is not null) { _HookedWindow.Closing -= _Window_Closing; }
		_HookedWindow = window;
		if(_HookedWindow is not null) { _HookedWindow.Closing += _Window_Closing; }
	}


	/// <summary>Restores the layout automatically.</summary>
	/// <remarks>A layout file that cannot be read must not prevent the window from loading, so I/O errors are ignored.
	///          <see cref="Restore"/> itself throws them.</remarks>
	private void _AutoRestore()
	{
		try
		{
			Restore();
		}
		catch(IOException) {}
		catch(UnauthorizedAccessException) {}
	}


	/// <summary>Saves the layout automatically.</summary>
	/// <remarks>A layout file that cannot be written must not fail closing or disposing, so I/O errors are ignored.
	///          <see cref="Save"/> itself throws them.</remarks>
	private void _AutoSave()
	{
		try
		{
			Save();
		}
		catch(IOException) {}
		catch(UnauthorizedAccessException) {}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="Restored"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnRestored(EventArgs e)
	{
		Restored?.Invoke(this, e);
	}


	/// <summary>Raises the <see cref="Saving"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSaving(EventArgs e)
	{
		Saving?.Invoke(this, e);
	}


	/// <summary>Releases the resources used by this instance.</summary>
	/// <param name="disposing">Determines if managed resources are released.</param>
	/// <remarks>The layout of a panel that is disposed before its window has been closed is saved here.</remarks>
	protected virtual void Dispose(bool disposing)
	{
		if((!disposing) || _Disposed) { return; }

		if(AutoSave && (!_Saved) && (_Container is not null) && (_Container is not Window)) { _AutoSave(); }
		_Disposed = true;
		_Hook(null);
		_Container = null;
		foreach(Control i in _PendingLayouts.Keys) { i.LoadComplete -= _Control_LoadComplete; }
		_PendingLayouts.Clear();
		_Controls.Clear();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs after the layout has been restored.</summary>
	public event EventHandler? Restored;


	/// <summary>Occurs before the layout is saved.</summary>
	/// <remarks>Event handlers can write additional values to <see cref="Store"/>; they are committed together with the layout.</remarks>
	public event EventHandler? Saving;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the window or panel whose layout is saved.</summary>
	public Control? Container
	{
		get { return _Container; }
		set
		{
			if(value == _Container) { return; }

			_Hook(value);
			_Container = value;
		}
	}


	/// <summary>Gets or sets the layout name.</summary>
	/// <remarks>If this property is NULL or empty, the ID of the container is used, or the name of its class if it has no ID. Names
	///          consist of letters, digits, underscores and hyphens.</remarks>
	public string? LayoutName
	{
		get; set;
	} = null;


	/// <summary>Gets or sets the configuration file of the default store.</summary>
	/// <remarks>A relative path is relative to the user configuration path of the application; NULL or empty for
	///          <see cref="DdnWindowLayoutStore.DEFAULT_FILE_NAME"/>. The property has no effect if <see cref="Store"/> has been
	///          set.</remarks>
	public string? ConfigFile
	{
		get { return _ConfigFile; }
		set
		{
			_ConfigFile = value;
			_DefaultStore = null;
		}
	}


	/// <summary>Gets or sets the layout store.</summary>
	/// <remarks>Setting this property to NULL restores the default store, a <see cref="DdnWindowLayoutStore"/> for
	///          <see cref="ConfigFile"/>.</remarks>
	[AllowNull]
	public IWindowLayoutStore Store
	{
		get { return (_Store ?? (_DefaultStore ??= new DdnWindowLayoutStore(_ConfigFile))); }
		set { _Store = value; }
	}


	/// <summary>Gets or sets if the layout is restored automatically before the container is shown.</summary>
	public bool AutoRestore
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if the layout is saved automatically when the window is closed.</summary>
	public bool AutoSave
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if a maximized window is restored maximized.</summary>
	public bool RestoreMaximized
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if a minimized window is restored minimized.</summary>
	public bool RestoreMinimized
	{
		get; set;
	} = false;


	/// <summary>Gets or sets if separate layouts are kept for each screen configuration.</summary>
	/// <remarks>If this property is <c>true</c>, a key of the screen configuration (see <see cref="GetScreenConfigurationKey"/>) is
	///          appended to the layout name, so for example a laptop keeps different layouts with and without external monitors.</remarks>
	public bool PerScreenConfiguration
	{
		get; set;
	} = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets a key that identifies the current screen configuration.</summary>
	/// <returns>Returns the key.</returns>
	public static string GetScreenConfigurationKey()
	{
		try
		{
			return _GetScreenConfigurationKey(Screen.Screens.Select(m => Rectangle.Round(m.Bounds)));
		}
		catch(Exception) { return _GetScreenConfigurationKey(Array.Empty<Rectangle>()); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if the layout of a control is saved.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if the layout is saved, otherwise returns <c>false</c>.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public virtual bool GetSaveLayout(Control control)
	{
		ArgumentNullException.ThrowIfNull(control);
		return _Controls.Contains(control);
	}


	/// <summary>Sets if the layout of a control is saved.</summary>
	/// <param name="control">Splitter, grid or tab control. The control needs an ID.</param>
	/// <param name="value">Value.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the layout of the control cannot be saved.</exception>
	public virtual void SetSaveLayout(Control control, bool value)
	{
		ArgumentNullException.ThrowIfNull(control);
		if(!CanSaveLayout(control)) { throw new ArgumentException("The layout of this control cannot be saved.", nameof(control)); }

		if(value)
		{
			_Controls.Add(control);
		}
		else { _Controls.Remove(control); }
	}


	/// <summary>Returns if the layout of a control can be saved.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> for splitters, grids, tab controls and themed tab controls, otherwise returns <c>false</c>.</returns>
	public virtual bool CanSaveLayout(Control control)
	{
		return ((control is Splitter) || (control is Grid) || (control is TabControl) || (control is ThemedTabControl));
	}


	/// <summary>Restores the layout.</summary>
	/// <remarks>For a window, the window bounds and state are restored first, then the layouts of the controls, outer controls first.
	///          Values that do not match the controls (for example because columns have been added) are ignored.</remarks>
	public virtual void Restore()
	{
		Control? root = _Container;
		string layout;

		if(root is null) { return; }

		layout = _GetLayoutName(root);
		if(root is Window window) { _RestoreWindow(window, layout); }

		foreach(Control i in _Controls.OrderBy(m => _GetDepth(m)).ToList())
		{
			string? key = _GetControlKey(i, root);
			int[]? value = ((key is null) ? null : Store.Read(layout, key));

			if(value is null) { continue; }
			switch(i)
			{
				case Splitter split:
					_SetSplitLayout(split, value);
					break;
				case Grid grid:
					_SetGridLayout(grid, value);
					_ReapplyOnLoad(grid, value);
					break;
				case TabControl tabs:
					if((value.Length == 1) && (value[0] >= 0) && (value[0] < tabs.Pages.Count)) { tabs.SelectedIndex = value[0]; }
					break;
				case ThemedTabControl themedTabs:
					if((value.Length == 1) && (value[0] >= 0) && (value[0] < themedTabs.Pages.Count)) { themedTabs.SelectedIndex = value[0]; }
					break;
			}
		}

		_Saved = false;
		_OnRestored(EventArgs.Empty);
	}


	/// <summary>Saves the layout.</summary>
	public virtual void Save()
	{
		Control? root = _Container;
		string layout;

		if(root is null) { return; }

		layout = _GetLayoutName(root);
		if(root is Window window) { _SaveWindow(window, layout); }

		foreach(Control i in _Controls)
		{
			string? key = _GetControlKey(i, root);
			int[]? value = i switch
			{
				Splitter split => _GetSplitLayout(split),
				Grid grid => _GetGridLayout(grid),
				TabControl tabs => [tabs.SelectedIndex],
				ThemedTabControl themedTabs => [themedTabs.SelectedIndex],
				_ => null
			};
			if((key is not null) && (value is not null)) { Store.Write(layout, key, value); }
		}

		_OnSaving(EventArgs.Empty);
		Store.Commit();
		_Saved = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the PreLoad event of the container: restores the layout before the container is shown.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Container_PreLoad(object? sender, EventArgs e)
	{
		if((_Container is not null) && (_Container is not Window)) { _HookWindow(_Container.ParentWindow); }
		if(AutoRestore) { _AutoRestore(); }
	}


	/// <summary>Handles the Shown event of the container.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The bounds are checked again, because the window may have been moved or scaled by the window manager when it was
	///          shown. For a panel, the window is hooked if it was not known before.</remarks>
	private void _Container_Shown(object? sender, EventArgs e)
	{
		if((_Container is not null) && (_Container is not Window) && (_HookedWindow is null)) { _HookWindow(_Container.ParentWindow); }
		if((!_CheckOnShown) || (sender is not Window window) || (window.WindowState != WindowState.Normal)) { return; }

		_CheckOnShown = false;
		if(Platform.Instance.IsGtk && (_RestoredSize is Size size)) { _CorrectSize(window, size); }
		_RestoredSize = null;
		Rectangle bounds = _FitToScreen(window.Bounds, _GetWorkingAreas());
		if(bounds != window.Bounds) { window.Bounds = bounds; }
	}


	/// <summary>Handles the Closing event of the window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The layout is saved while the window still has its bounds.</remarks>
	private void _Window_Closing(object? sender, CancelEventArgs e)
	{
		if(AutoSave && (!e.Cancel)) { _AutoSave(); }
	}


	/// <summary>Handles the LoadComplete event of grids whose layout has been restored before they were loaded.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Control_LoadComplete(object? sender, EventArgs e)
	{
		if(sender is not Control control) { return; }

		control.LoadComplete -= _Control_LoadComplete;
		if(!_PendingLayouts.Remove(control, out int[]? value)) { return; }
		if(control is Grid grid) { _SetGridLayout(grid, value); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IDisposable                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Releases the resources used by this instance.</summary>
	public void Dispose()
	{
		Dispose(true);
		GC.SuppressFinalize(this);
	}
}
