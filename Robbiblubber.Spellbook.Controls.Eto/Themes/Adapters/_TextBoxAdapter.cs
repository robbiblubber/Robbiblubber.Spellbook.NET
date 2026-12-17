namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to text boxes and search boxes: the back and text color of the field.</summary>
[ThemeAdapter(typeof(TextBox))]
internal sealed class _TextBoxAdapter: ThemeAdapter<TextBox>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(TextBox control, Theme theme, ThemeAdapterState state)
	{
		_ApplyColors(control, state, ThemeColor.FIELD_BACK, ThemeColor.FIELD_TEXT);
	}
}
