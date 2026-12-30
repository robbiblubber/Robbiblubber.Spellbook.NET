namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;
using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class represents a floating window that shows one or more panes.</summary>
internal sealed class _DockFloat
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="dock">Dock panel.</param>
	internal _DockFloat(DockPanel dock)
	{
		_Group = new _DockGroup(DockArea.FLOAT) { _Float = this };
		_View = new _DockGroupView(dock, _Group);
		_Group._View = _View;
		_View._UpdateColors();

		_Window = new _DockFloatWindow() { Content = _View, Owner = dock.ParentWindow };
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Gets the group of the window.</summary>
	internal _DockGroup _Group
	{
		get;
	}


	/// <summary>Gets the view of the group.</summary>
	internal _DockGroupView _View
	{
		get;
	}


	/// <summary>Gets the window.</summary>
	internal _DockFloatWindow _Window
	{
		get;
	}


	/// <summary>Gets or sets the position where the dock panel has placed the window last.</summary>
	internal Point? _PlacedAt
	{
		get; set;
	} = null;


	/// <summary>Gets or sets if the window has been shown.</summary>
	internal bool _Shown
	{
		get; set;
	} = false;


	/// <summary>Gets or sets if the window is being closed.</summary>
	internal bool _Closing
	{
		get; set;
	} = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Gets the bounds of the window, for a window that is not minimized or maximized.</summary>
	/// <returns>Returns the bounds in screen coordinates.</returns>
	internal Rectangle _GetBounds()
	{
		return ((_Window.WindowState == Eto.Forms.WindowState.Normal) ? _Window.Bounds : _Window.RestoreBounds);
	}


	/// <summary>Updates the window for the selected pane.</summary>
	/// <remarks>The window shows the title and icon of the selected pane; panes without an icon show the icon of the owner
	///          window.</remarks>
	internal void _Sync()
	{
		_DockItem? selected = _Group._Selected;

		string title = (selected?._Title ?? string.Empty);
		if(_Window.Title != title) { _Window.Title = title; }

		if((selected?._Form.Icon ?? _Window.Owner?.Icon) is Icon icon)
		{
			Icon original = ((ThemeImages.GetOriginal(icon) as Icon) ?? icon);
			Theme theme = ThemeManager.GetTheme(_Window);

			Icon rval = ThemeImages._ForWindow((ThemeManager._IsThemed(_Window, out _) && !theme.IsSystem) ? ((ThemeImages.Resolve(original, theme, _Window) as Icon) ?? original) : original);
			if(_Window.Icon != rval) { _Window.Icon = rval; }
		}

		_View._Update();
	}
}
