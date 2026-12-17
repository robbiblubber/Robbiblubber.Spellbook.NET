namespace Robbiblubber.Spellbook.Controls.Themes;

using System.Runtime.CompilerServices;

using Eto.Forms;

using Wpf = System.Windows;
using WpfControls = System.Windows.Controls;
using WpfMedia = System.Windows.Media;



/// <summary>This class applies themes to WPF menu bars and context menus.</summary>
/// <remarks><para>The Fluent styles of WPF take the colors of menus from resources; the adapter sets these resources on the menu, so
///          they reach the menu items and the popups of submenus. The text colors are set on the menu items, because their
///          popups do not inherit them from the menu bar.</para></remarks>
[ThemeAdapter(typeof(MenuBar))]
[ThemeAdapter(typeof(ContextMenu))]
internal sealed class _WpfMenuAdapter: IThemeMenuAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the color resources of a menu.</summary>
	/// <param name="state">State of the window or control the menu belongs to.</param>
	/// <param name="element">Menu bar or context menu.</param>
	/// <param name="theme">Theme.</param>
	private static void _SetResources(ThemeAdapterState state, Wpf.FrameworkElement element, Theme theme)
	{
		WpfMedia.SolidColorBrush back = _WpfProperties._Brush(theme[ThemeColor.MENU_BACK]);
		WpfMedia.SolidColorBrush text = _WpfProperties._Brush(theme[ThemeColor.MENU_TEXT]);
		WpfMedia.SolidColorBrush border = _WpfProperties._Brush(theme[ThemeColor.MENU_BORDER]);
		WpfMedia.SolidColorBrush separator = _WpfProperties._Brush(theme[ThemeColor.SEPARATOR]);

		_WpfProperties._SetResource(state, element, "MenuBarBackground", _WpfProperties._Brush(theme[ThemeColor.MENU_BAR_BACK]));
		_WpfProperties._SetResource(state, element, "MenuBarForeground", _WpfProperties._Brush(theme[ThemeColor.TEXT]));
		_WpfProperties._SetResource(state, element, "MenuBarItemBackgroundSelected", _WpfProperties._Brush(theme[ThemeColor.MENU_HIGHLIGHT_BACK]));
		_WpfProperties._SetResource(state, element, "MenuBarItemBorderBrush", separator);
		_WpfProperties._SetResource(state, element, "SeparatorBorderBrush", separator);
		_WpfProperties._SetResource(state, element, "FlyoutBackground", back);
		_WpfProperties._SetResource(state, element, "FlyoutBorderBrush", border);
		_WpfProperties._SetResource(state, element, "ContextMenuBackground", back);
		_WpfProperties._SetResource(state, element, "ContextMenuForeground", text);
		_WpfProperties._SetResource(state, element, "ContextMenuBorderBrush", border);
		_WpfProperties._SetResource(state, element, "TextFillColorDisabled", _WpfProperties._Color(theme[ThemeColor.DISABLED_TEXT]));
		_WpfProperties._SetResource(state, element, "TextFillColorDisabledBrush", _WpfProperties._Brush(theme[ThemeColor.DISABLED_TEXT]));
		_WpfProperties._SetResource(state, element, "CheckBoxBackground", _WpfProperties._Brush(theme[ThemeColor.FIELD_BACK]));
		_WpfProperties._SetResource(state, element, "CheckBoxBorderBrush", _WpfProperties._Brush(theme[ThemeColor.FIELD_BORDER]));
	}


	/// <summary>Sets the text colors of menu items and their sub items.</summary>
	/// <param name="state">State of the window or control the menu belongs to.</param>
	/// <param name="items">Items of a menu.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="role">Text color of enabled items.</param>
	private static void _ApplyItems(ThemeAdapterState state, WpfControls.ItemCollection items, Theme theme, ThemeColor role)
	{
		foreach(object i in items)
		{
			if(i is not WpfControls.MenuItem item) { continue; }

			_ApplyItem(state, item, theme, role);
			_ApplyItems(state, item.Items, theme, ThemeColor.MENU_TEXT);
		}
	}


	/// <summary>Sets the text color of a menu item.</summary>
	/// <param name="state">State of the window or control the menu belongs to.</param>
	/// <param name="item">Menu item.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="role">Text color of the enabled item.</param>
	private static void _ApplyItem(ThemeAdapterState state, WpfControls.MenuItem item, Theme theme, ThemeColor role)
	{
		_WpfProperties._Set(state, item, WpfControls.Control.ForegroundProperty, _WpfProperties._Brush(theme[item.IsEnabled ? role : ThemeColor.DISABLED_TEXT]));

		state.Subscribe("wpf-menu-enabled-" + RuntimeHelpers.GetHashCode(item).ToString(), () => item.IsEnabledChanged += _Changed, () => item.IsEnabledChanged -= _Changed);

		void _Changed(object sender, Wpf.DependencyPropertyChangedEventArgs e)
		{
			if(state.Theme is Theme current) { _ApplyItem(state, item, current, role); }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IThemeMenuAdapter                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public void Apply(Menu menu, Theme theme, ThemeAdapterState state)
	{
		if(menu.ControlObject is WpfControls.Menu bar)
		{
			_SetResources(state, bar, theme);
			_WpfProperties._Set(state, bar, WpfControls.Control.BackgroundProperty, _WpfProperties._Brush(theme[ThemeColor.MENU_BAR_BACK]));
			_WpfProperties._Set(state, bar, WpfControls.Control.ForegroundProperty, _WpfProperties._Brush(theme[ThemeColor.TEXT]));
			_ApplyItems(state, bar.Items, theme, ThemeColor.TEXT);
		}
		else if(menu.ControlObject is WpfControls.ContextMenu context)
		{
			_SetResources(state, context, theme);
			_WpfProperties._Set(state, context, WpfControls.Control.BackgroundProperty, _WpfProperties._Brush(theme[ThemeColor.MENU_BACK]));
			_WpfProperties._Set(state, context, WpfControls.Control.ForegroundProperty, _WpfProperties._Brush(theme[ThemeColor.MENU_TEXT]));
			_WpfProperties._Set(state, context, WpfControls.Control.BorderBrushProperty, _WpfProperties._Brush(theme[ThemeColor.MENU_BORDER]));
			_ApplyItems(state, context.Items, theme, ThemeColor.MENU_TEXT);
		}
	}
}
