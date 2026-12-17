namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;

using Wpf = System.Windows;
using WpfControls = System.Windows.Controls;
using WpfMedia = System.Windows.Media;
using WpfThreading = System.Windows.Threading;



/// <summary>This class applies a theme to grids and tree grids on WPF.</summary>
/// <remarks><para>The adapter themes the native <see cref="WpfControls.DataGrid"/>: back color of the grid and the rows, text color, border,
///          grid lines, column headers and selection colors.</para>
///          <para>The styles of WPF take most of their colors from resources: the classic styles from the system colors, the Fluent
///          styles (which Eto uses for its light and dark native themes) from their own resource keys. The adapter replaces both kinds
///          of resources in the resources of the grid, so the states that the styles draw, like hovered headers and inactive selections,
///          use the colors of the theme.</para>
///          <para>The Fluent template of the grid animates its background to a fixed light color when the grid is disabled. The adapter
///          puts the grid back into its normal visual state instead; the disabled grid shows its cells in the disabled text color.</para>
///          <para>It replaces the adapter of the core library for <see cref="Grid"/> when the application runs on WPF.</para></remarks>
[ThemeAdapter(typeof(Grid))]
internal sealed class _WpfGridAdapter: ThemeAdapter<Grid>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Puts a disabled grid back into its normal visual state.</summary>
	/// <param name="grid">Grid.</param>
	/// <remarks>The visual state is changed at once and again after WPF has processed the change of
	///          <see cref="Wpf.UIElement.IsEnabled"/>, so the disabled state does not show.</remarks>
	private static void _ResetVisualState(WpfControls.DataGrid grid)
	{
		if(grid.IsEnabled) { return; }

		Wpf.VisualStateManager.GoToState(grid, "Normal", false);
		grid.Dispatcher.BeginInvoke(WpfThreading.DispatcherPriority.Loaded, () => { if(!grid.IsEnabled) { Wpf.VisualStateManager.GoToState(grid, "Normal", false); } });
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(Grid control, Theme theme, ThemeAdapterState state)
	{
		if(control.ControlObject is not WpfControls.DataGrid grid) { return; }

		WpfMedia.SolidColorBrush field = _WpfProperties._Brush(theme[ThemeColor.FIELD_BACK]);
		WpfMedia.SolidColorBrush text = _WpfProperties._Brush(theme[grid.IsEnabled ? ThemeColor.FIELD_TEXT : ThemeColor.DISABLED_TEXT]);
		WpfMedia.SolidColorBrush lines = _WpfProperties._Brush(theme[ThemeColor.GRID_LINE]);
		WpfMedia.SolidColorBrush headerBack = _WpfProperties._Brush(theme[ThemeColor.HEADER_BACK]);
		WpfMedia.SolidColorBrush headerText = _WpfProperties._Brush(theme[ThemeColor.HEADER_TEXT]);
		WpfMedia.SolidColorBrush disabledText = _WpfProperties._Brush(theme[ThemeColor.DISABLED_TEXT]);
		WpfMedia.SolidColorBrush selectionBack = _WpfProperties._Brush(theme[ThemeColor.SELECTION_BACK]);
		WpfMedia.SolidColorBrush selectionText = _WpfProperties._Brush(theme[ThemeColor.SELECTION_TEXT]);

		_WpfProperties._Set(state, grid, WpfControls.Control.BackgroundProperty, _WpfProperties._Brush(theme[ThemeColor.FIELD_BACK], false));
		_WpfProperties._Set(state, grid, WpfControls.Control.ForegroundProperty, text);
		_WpfProperties._Set(state, grid, WpfControls.Control.BorderBrushProperty, _WpfProperties._Brush(theme[ThemeColor.FIELD_BORDER]));
		_WpfProperties._Set(state, grid, WpfControls.DataGrid.RowBackgroundProperty, field);
		_WpfProperties._Set(state, grid, WpfControls.DataGrid.AlternatingRowBackgroundProperty, field);
		_WpfProperties._Set(state, grid, WpfControls.DataGrid.HorizontalGridLinesBrushProperty, lines);
		_WpfProperties._Set(state, grid, WpfControls.DataGrid.VerticalGridLinesBrushProperty, lines);

		_WpfProperties._SetResource(state, grid, Wpf.SystemColors.WindowBrushKey, field);
		_WpfProperties._SetResource(state, grid, Wpf.SystemColors.ControlBrushKey, headerBack);
		_WpfProperties._SetResource(state, grid, Wpf.SystemColors.WindowTextBrushKey, text);
		_WpfProperties._SetResource(state, grid, Wpf.SystemColors.ControlTextBrushKey, text);
		_WpfProperties._SetResource(state, grid, Wpf.SystemColors.GrayTextBrushKey, disabledText);
		_WpfProperties._SetResource(state, grid, Wpf.SystemColors.HighlightBrushKey, selectionBack);
		_WpfProperties._SetResource(state, grid, Wpf.SystemColors.HighlightTextBrushKey, selectionText);
		_WpfProperties._SetResource(state, grid, Wpf.SystemColors.InactiveSelectionHighlightBrushKey, _WpfProperties._Brush(theme[ThemeColor.INACTIVE_SELECTION_BACK]));
		_WpfProperties._SetResource(state, grid, Wpf.SystemColors.InactiveSelectionHighlightTextBrushKey, _WpfProperties._Brush(theme[ThemeColor.INACTIVE_SELECTION_TEXT]));

		_WpfProperties._SetResource(state, grid, "ControlFillColorDefaultBrush", field);
		_WpfProperties._SetResource(state, grid, "TextFillColorPrimaryBrush", text);
		_WpfProperties._SetResource(state, grid, "TextFillColorDisabledBrush", disabledText);
		_WpfProperties._SetResource(state, grid, "DataGridColumnHeaderBackground", headerBack);
		_WpfProperties._SetResource(state, grid, "DataGridColumnHeaderForeground", headerText);
		_WpfProperties._SetResource(state, grid, "DataGridHeaderBackground", headerBack);
		_WpfProperties._SetResource(state, grid, "DataGridHeaderBorderBrush", lines);
		_WpfProperties._SetResource(state, grid, "DataGridHeaderSeparatorBrush", lines);
		_WpfProperties._SetResource(state, grid, "DataGridHeaderBackgroundPointerOver", _WpfProperties._Brush(theme[ThemeColor.HOT_BACK]));
		_WpfProperties._SetResource(state, grid, "DataGridHeaderBorderBrushPointerOver", lines);
		_WpfProperties._SetResource(state, grid, "DataGridHeaderBackgroundPressed", _WpfProperties._Brush(theme[ThemeColor.BUTTON_BACK_PRESSED]));
		_WpfProperties._SetResource(state, grid, "DataGridHeaderBorderBrushPressed", lines);
		_WpfProperties._SetResource(state, grid, "DataGridHeaderBackgroundDisabled", headerBack);
		_WpfProperties._SetResource(state, grid, "DataGridHeaderBorderBrushDisabled", lines);
		_WpfProperties._SetResource(state, grid, "DataGridRowSelectedBackgroundThemeBrush", selectionBack);
		_WpfProperties._SetResource(state, grid, "DataGridRowSelectedForegroundThemeBrush", selectionText);
		_WpfProperties._SetResource(state, grid, "DisabledControlLightColor", _WpfProperties._Color(theme[ThemeColor.FIELD_BACK]));
		_WpfProperties._SetResource(state, grid, "DisabledControlDarkColor", _WpfProperties._Color(theme[ThemeColor.FIELD_BACK]));
		_WpfProperties._SetResource(state, grid, "DisabledForegroundColor", _WpfProperties._Color(theme[ThemeColor.DISABLED_TEXT]));

		state.Subscribe("wpf-enabled", () => grid.IsEnabledChanged += _Changed, () => grid.IsEnabledChanged -= _Changed);
		_ResetVisualState(grid);

		void _Changed(object sender, Wpf.DependencyPropertyChangedEventArgs e)
		{
			if(state.Theme is Theme current) { _Apply(control, current, state); }
		}
	}
}
