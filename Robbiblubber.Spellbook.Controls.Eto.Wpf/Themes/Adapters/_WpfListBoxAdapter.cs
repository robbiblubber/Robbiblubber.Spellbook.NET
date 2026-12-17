namespace Robbiblubber.Spellbook.Controls.Themes;

using System.Runtime.CompilerServices;

using Eto.Forms;

using Wpf = System.Windows;
using WpfControls = System.Windows.Controls;
using WpfMedia = System.Windows.Media;



/// <summary>This class applies a theme to list boxes on WPF.</summary>
/// <remarks>The items of the Fluent style take their text color from the <c>ListBoxItemForeground</c> resource and have no disabled
///          state of their own, so the adapter replaces the item resources and switches the text color when the list box is enabled or
///          disabled. It replaces the adapter of the core library for <see cref="ListBox"/> when the application runs on WPF.</remarks>
[ThemeAdapter(typeof(ListBox))]
internal sealed class _WpfListBoxAdapter: ThemeAdapter<ListBox>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Item container styles that have been created by this adapter.</summary>
	private static readonly ConditionalWeakTable<Wpf.Style, object> _Styles = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the content alignment of the items explicitly.</summary>
	/// <param name="state">State of the themed control.</param>
	/// <param name="box">List box.</param>
	/// <remarks>The default item style binds the content alignment to the list box with a <c>FindAncestor</c> binding. When the theme
	///          changes, WPF applies the styles again and reports these bindings as failures while the items are rebuilt. The item
	///          container style replaces them with fixed values and is based on the default style of the current theme. A style that
	///          the application has set is left alone.</remarks>
	private static void _FixAlignment(ThemeAdapterState state, WpfControls.ListBox box)
	{
		if((box.ItemContainerStyle is Wpf.Style current) && !_Styles.TryGetValue(current, out _)) { return; }

		Wpf.Style style = new(typeof(WpfControls.ListBoxItem), box.TryFindResource(typeof(WpfControls.ListBoxItem)) as Wpf.Style);
		style.Setters.Add(new Wpf.Setter(WpfControls.Control.HorizontalContentAlignmentProperty, Wpf.HorizontalAlignment.Stretch));
		style.Setters.Add(new Wpf.Setter(WpfControls.Control.VerticalContentAlignmentProperty, Wpf.VerticalAlignment.Center));
		style.Seal();
		_Styles.Add(style, new object());

		_WpfProperties._Set(state, box, WpfControls.ItemsControl.ItemContainerStyleProperty, style);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(ListBox control, Theme theme, ThemeAdapterState state)
	{
		if(control.ControlObject is not WpfControls.ListBox box) { return; }

		WpfMedia.SolidColorBrush field = _WpfProperties._Brush(theme[ThemeColor.FIELD_BACK]);
		WpfMedia.SolidColorBrush text = _WpfProperties._Brush(theme[box.IsEnabled ? ThemeColor.FIELD_TEXT : ThemeColor.DISABLED_TEXT]);
		WpfMedia.SolidColorBrush selectionBack = _WpfProperties._Brush(theme[box.IsEnabled ? ThemeColor.SELECTION_BACK : ThemeColor.INACTIVE_SELECTION_BACK]);
		WpfMedia.SolidColorBrush selectionText = _WpfProperties._Brush(theme[box.IsEnabled ? ThemeColor.SELECTION_TEXT : ThemeColor.DISABLED_TEXT]);

		_WpfProperties._Set(state, box, WpfControls.Control.BackgroundProperty, field);
		_WpfProperties._Set(state, box, WpfControls.Control.ForegroundProperty, text);
		_WpfProperties._Set(state, box, WpfControls.Control.BorderBrushProperty, _WpfProperties._Brush(theme[ThemeColor.FIELD_BORDER]));

		_WpfProperties._SetResource(state, box, "ListBoxBackground", field);
		_WpfProperties._SetResource(state, box, "ListBoxItemForeground", text);
		_WpfProperties._SetResource(state, box, "ListBoxItemSelectedBackgroundThemeBrush", selectionBack);
		_WpfProperties._SetResource(state, box, "ListBoxItemSelectedForegroundThemeBrush", selectionText);
		_WpfProperties._SetResource(state, box, "ListBoxItemSelectedBackgroundPointerOverThemeBrush", selectionBack);
		_WpfProperties._SetResource(state, box, "ListBoxItemUnselectedBackgroundPointerOverThemeBrush", _WpfProperties._Brush(theme[ThemeColor.HOT_BACK]));

		_FixAlignment(state, box);

		state.Subscribe("wpf-enabled", () => box.IsEnabledChanged += _Changed, () => box.IsEnabledChanged -= _Changed);

		void _Changed(object sender, Wpf.DependencyPropertyChangedEventArgs e)
		{
			if(state.Theme is Theme current) { _Apply(control, current, state); }
		}
	}
}
