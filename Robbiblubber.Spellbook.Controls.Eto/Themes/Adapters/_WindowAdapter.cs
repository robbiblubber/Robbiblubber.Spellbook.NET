namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to windows: the back color of the window.</summary>
[ThemeAdapter(typeof(Window))]
internal sealed class _WindowAdapter: ThemeAdapter<Window>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(Window control, Theme theme, ThemeAdapterState state)
	{
		_ApplyColors(control, state, ThemeColor.BACK, null);
	}
}
