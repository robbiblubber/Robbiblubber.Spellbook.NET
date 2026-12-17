namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to group boxes: the caption color.</summary>
[ThemeAdapter(typeof(GroupBox))]
internal sealed class _GroupBoxAdapter: ThemeAdapter<GroupBox>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(GroupBox control, Theme theme, ThemeAdapterState state)
	{
		_ApplyTextColor(control, state, ThemeColor.TEXT);
	}
}
