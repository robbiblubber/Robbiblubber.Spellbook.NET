namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto;
using Eto.Forms;



/// <summary>This class applies a theme to list boxes: the back and text color of the list.</summary>
/// <remarks>GTK does not draw the selection with a custom back color, so the adapter leaves list boxes alone on GTK.</remarks>
[ThemeAdapter(typeof(ListBox))]
internal sealed class _ListBoxAdapter: ThemeAdapter<ListBox>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(ListBox control, Theme theme, ThemeAdapterState state)
	{
		if(Platform.Instance.IsGtk) { return; }

		_ApplyColors(control, state, ThemeColor.FIELD_BACK, ThemeColor.FIELD_TEXT);
	}
}
