namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.Versioning;

using Wpf = System.Windows;
using WpfControls = System.Windows.Controls;
using WpfMedia = System.Windows.Media;



/// <summary>This class gives WPF menu items the compact layout of Windows Forms menus.</summary>
/// <remarks>The Fluent templates of WPF are made for touch: they put fixed margins around the text, so an entry of a menu is about
///          32 pixels high and the menu bar about 46 pixels. The margins are part of the templates and have no properties, therefore
///          they are changed on the elements of the applied template. Elements that a template does not have are skipped, so the
///          classic templates, which are compact already, remain as they are.</remarks>
[SupportedOSPlatform("windows")]
internal static class _WpfMenuLayout
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Minimum height of an entry in pixels, the height of an entry in Windows Forms.</summary>
	private const double _ENTRY_HEIGHT = 22;

	/// <summary>Width and height of the box of checkable entries in pixels, the size of an icon.</summary>
	private const double _CHECK_SIZE = 16;

	/// <summary>Font size of the check mark in pixels.</summary>
	private const double _CHECK_FONT_SIZE = 12;

	/// <summary>Vertical offset of a submenu in pixels that puts its first entry next to the entry that opens it.</summary>
	private const double _SUBMENU_OFFSET = -16;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies the compact layout to the template of a menu item.</summary>
	/// <param name="item">Menu item. Its template must be applied.</param>
	internal static void _Apply(WpfControls.MenuItem item)
	{
		if(_GetPart(item, "Border") is not WpfControls.Border border) { return; }
		if((_GetPart(item, "Icon") is not Wpf.DependencyObject icon) || (WpfMedia.VisualTreeHelper.GetParent(icon) is not WpfControls.Grid content)) { return; }

		if((item.Role == WpfControls.MenuItemRole.TopLevelHeader) || (item.Role == WpfControls.MenuItemRole.TopLevelItem))
		{
			border.Margin = new Wpf.Thickness(1);
			content.Margin = new Wpf.Thickness(6, 1, 6, 1);
			return;
		}

		border.Margin = new Wpf.Thickness(4, 0, 4, 0);
		border.MinHeight = _ENTRY_HEIGHT;
		content.Margin = new Wpf.Thickness(8, 1, 8, 1);

		foreach(object i in content.Children)
		{
			if(i is WpfControls.ContentPresenter presenter) { presenter.VerticalAlignment = Wpf.VerticalAlignment.Center; }
		}

		if(_GetPart(item, "CheckBoxIconBorder") is WpfControls.Border box)
		{
			box.Width = _CHECK_SIZE;
			box.Height = _CHECK_SIZE;
		}
		if(_GetPart(item, "CheckBoxIcon") is WpfControls.TextBlock mark) { mark.FontSize = _CHECK_FONT_SIZE; }
		if(_GetPart(item, "PART_Popup") is WpfControls.Primitives.Popup popup) { popup.VerticalOffset = _SUBMENU_OFFSET; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets an element of the applied template of a menu item.</summary>
	/// <param name="item">Menu item.</param>
	/// <param name="name">Name of the element.</param>
	/// <returns>Returns the element, NULL if the template does not have it.</returns>
	private static object? _GetPart(WpfControls.MenuItem item, string name)
	{
		return item.Template?.FindName(name, item);
	}
}
