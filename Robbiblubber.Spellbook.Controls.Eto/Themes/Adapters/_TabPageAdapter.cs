namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to tab pages: the back color of the page.</summary>
[ThemeAdapter(typeof(TabPage))]
internal sealed class _TabPageAdapter: ThemeAdapter<TabPage>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(TabPage control, Theme theme, ThemeAdapterState state)
	{
		_ApplyColors(control, state, ThemeColor.BACK, null);
	}
}
