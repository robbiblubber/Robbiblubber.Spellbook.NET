namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto;
using Eto.Forms;



/// <summary>This class applies a theme to grids and tree grids: the back color and the colors of the cells.</summary>
/// <remarks>The text color of the cells is set in the <see cref="Grid.CellFormatting"/> event; selected rows keep the selection colors
///          of the platform. GTK does not draw the rows correctly with a custom back color, so the adapter leaves grids alone on
///          GTK.</remarks>
[ThemeAdapter(typeof(Grid))]
internal sealed class _GridAdapter: ThemeAdapter<Grid>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the CellFormatting event of a themed grid.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private static void _Grid_CellFormatting(object? sender, GridCellFormatEventArgs e)
	{
		if((sender is not Grid grid) || (ThemeManager._GetState(grid)?.Theme is not Theme theme)) { return; }

		e.ForegroundColor = theme[grid.Enabled ? ThemeColor.FIELD_TEXT : ThemeColor.DISABLED_TEXT];
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(Grid control, Theme theme, ThemeAdapterState state)
	{
		if(Platform.Instance.IsGtk) { return; }

		state.ApplyColor(control, nameof(Grid.BackgroundColor), ThemeColor.FIELD_BACK);
		state.Subscribe("cell-formatting", () => control.CellFormatting += _Grid_CellFormatting, () => control.CellFormatting -= _Grid_CellFormatting);
		control.Invalidate();
	}
}
