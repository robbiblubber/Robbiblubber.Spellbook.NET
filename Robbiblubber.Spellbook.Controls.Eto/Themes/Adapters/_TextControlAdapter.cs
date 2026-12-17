namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to controls with a text, like labels, check boxes and radio buttons: the text color.</summary>
[ThemeAdapter(typeof(TextControl))]
internal sealed class _TextControlAdapter: ThemeAdapter<TextControl>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(TextControl control, Theme theme, ThemeAdapterState state)
	{
		_ApplyTextColor(control, state, ThemeColor.TEXT);
	}
}
