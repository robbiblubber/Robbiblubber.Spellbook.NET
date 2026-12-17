namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to link buttons: the link color.</summary>
[ThemeAdapter(typeof(LinkButton))]
internal sealed class _LinkButtonAdapter: ThemeAdapter<LinkButton>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(LinkButton control, Theme theme, ThemeAdapterState state)
	{
		_ApplyTextColor(control, state, ThemeColor.LINK);
	}
}
