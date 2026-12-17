namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies themes to GTK menu bars and context menus.</summary>
/// <remarks><para>The menu bar, the menus of its items and context menus are given the style class of the theme. Menus are shown in
///          windows of their own, so each menu widget gets the class; it does not inherit it from the window.</para>
///          <para>GTK hides the images of menu items by default; the adapter turns them on.</para></remarks>
[ThemeAdapter(typeof(MenuBar))]
[ThemeAdapter(typeof(ContextMenu))]
internal sealed class _GtkMenuAdapter: IThemeMenuAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Determines if the images of menu items have been turned on.</summary>
	private static bool _ImagesEnabled = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Turns on the images of menu items.</summary>
	private static void _EnableImages()
	{
		if(_ImagesEnabled) { return; }

		_ImagesEnabled = true;
		try
		{
			Gtk.Settings.Default?.SetProperty("gtk-menu-images", new GLib.Value(true));
		}
		catch(Exception) {}
	}


	/// <summary>Applies a theme to the menus of menu items.</summary>
	/// <param name="items">Menu items.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="state">State of the window or control the menu belongs to.</param>
	private static void _ApplyItems(IEnumerable<MenuItem> items, Theme theme, ThemeAdapterState state)
	{
		foreach(MenuItem i in items)
		{
			if(i is not ISubmenu submenu) { continue; }

			if((i.ControlObject is Gtk.MenuItem item) && (item.Submenu is Gtk.Widget menu)) { _GtkStyles._Apply(state, menu, theme); }
			_ApplyItems(submenu.Items, theme, state);
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IThemeMenuAdapter                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public void Apply(Menu menu, Theme theme, ThemeAdapterState state)
	{
		_EnableImages();

		if(menu.ControlObject is Gtk.Widget widget) { _GtkStyles._Apply(state, widget, theme); }
		if(menu is ISubmenu submenu) { _ApplyItems(submenu.Items, theme, state); }
	}
}
