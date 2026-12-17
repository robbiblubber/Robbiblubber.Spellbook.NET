namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to editable combo boxes: the back and text color of the field.</summary>
[ThemeAdapter(typeof(ComboBox))]
internal sealed class _ComboBoxAdapter: ThemeAdapter<ComboBox>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(ComboBox control, Theme theme, ThemeAdapterState state)
	{
		_ApplyColors(control, state, ThemeColor.FIELD_BACK, ThemeColor.FIELD_TEXT);
	}
}
