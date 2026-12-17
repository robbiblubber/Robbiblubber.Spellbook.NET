namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto;
using Eto.Forms;



/// <summary>This class applies a theme to drop-down lists: the back color of the field.</summary>
/// <remarks>GTK draws the native control with its own theme and ignores the back color, so the adapter leaves the control alone on GTK;
///          the native theme of the application (<see cref="ThemeManager.SetsColorMode"/>) applies there. Use the themed controls for a
///          consistent appearance on all platforms.</remarks>
[ThemeAdapter(typeof(DropDown))]
internal sealed class _DropDownAdapter: ThemeAdapter<DropDown>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(DropDown control, Theme theme, ThemeAdapterState state)
	{
		if(Platform.Instance.IsGtk) { return; }

		state.ApplyColor(control, nameof(DropDown.BackgroundColor), ThemeColor.FIELD_BACK);
	}
}
