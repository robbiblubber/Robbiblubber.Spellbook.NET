namespace Robbiblubber.Spellbook.Controls.Themes;

using Wpf = System.Windows;
using WpfControls = System.Windows.Controls;
using WpfMedia = System.Windows.Media;



/// <summary>This class replaces the resources that the Fluent style of WPF text boxes uses for its states.</summary>
/// <remarks>The Fluent template draws the background, the border and the text of a text box with its own resources while the mouse
///          is over it, while it has the focus and while it is disabled, regardless of the colors that have been set on the text box. The
///          class sets these resources in the resources of the text box.</remarks>
internal static class _WpfTextResources
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Suffixes of the state resources.</summary>
	private static readonly string[] _States = new[] { string.Empty, "PointerOver", "Focused" };



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies the theme to the resources of a text box.</summary>
	/// <param name="state">State of the themed control.</param>
	/// <param name="box">Native text box.</param>
	/// <param name="theme">Theme.</param>
	internal static void _Apply(ThemeAdapterState state, WpfControls.Control box, Theme theme)
	{
		WpfMedia.SolidColorBrush back = _WpfProperties._Brush(theme[ThemeColor.FIELD_BACK]);
		WpfMedia.SolidColorBrush text = _WpfProperties._Brush(theme[ThemeColor.FIELD_TEXT]);

		_WpfProperties._SetResource(state, box, "TextControlBackground", back);
		_WpfProperties._SetResource(state, box, "TextControlBackgroundPointerOver", back);
		_WpfProperties._SetResource(state, box, "TextControlBackgroundFocused", back);
		_WpfProperties._SetResource(state, box, "TextControlBackgroundDisabled", _WpfProperties._Brush(theme[ThemeColor.DISABLED_BACK]));

		_WpfProperties._SetResource(state, box, "TextControlElevationBorderBrush", _WpfProperties._Brush(theme[ThemeColor.FIELD_BORDER]));
		_WpfProperties._SetResource(state, box, "TextControlBorderBrushPointerOver", _WpfProperties._Brush(theme[ThemeColor.FIELD_BORDER_HOT]));
		_WpfProperties._SetResource(state, box, "TextControlBorderBrushFocused", _WpfProperties._Brush(theme[ThemeColor.FIELD_BORDER_FOCUSED]));
		_WpfProperties._SetResource(state, box, "TextControlBorderBrushDisabled", _WpfProperties._Brush(theme[ThemeColor.DISABLED_BORDER]));

		foreach(string i in _States) { _WpfProperties._SetResource(state, box, "TextControlForeground" + i, text); }
		_WpfProperties._SetResource(state, box, "TextControlForegroundDisabled", _WpfProperties._Brush(theme[ThemeColor.DISABLED_TEXT]));
	}


	/// <summary>Makes the background and the border of a text box invisible in all states.</summary>
	/// <param name="state">State of the themed control.</param>
	/// <param name="box">Native text box.</param>
	/// <remarks>Used for text boxes inside controls that draw their own field, like <see cref="ThemedTextBox"/>.</remarks>
	internal static void _ApplyTransparent(ThemeAdapterState state, WpfControls.Control box)
	{
		WpfMedia.SolidColorBrush clear = WpfMedia.Brushes.Transparent;

		foreach(string i in _States.Append("Disabled"))
		{
			_WpfProperties._SetResource(state, box, "TextControlBackground" + i, clear);
			_WpfProperties._SetResource(state, box, ((i.Length == 0) ? "TextControlElevationBorderBrush" : ("TextControlBorderBrush" + i)), clear);
		}
		_WpfProperties._SetResource(state, box, "TextControlBorderThemeThickness", new Wpf.Thickness(0));
		_WpfProperties._SetResource(state, box, "TextControlBorderThemeThicknessFocused", new Wpf.Thickness(0));
		_WpfProperties._SetResource(state, box, "TextBoxAccentBorderThemeThickness", new Wpf.Thickness(0));
	}
}
