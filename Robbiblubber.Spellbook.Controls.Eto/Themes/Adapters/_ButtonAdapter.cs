namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto;
using Eto.Forms;



/// <summary>This class applies a theme to buttons: the back and text color of the button.</summary>
/// <remarks>GTK draws the native control with its own theme and ignores the back color, so the adapter leaves the control alone on GTK;
///          the native theme of the application (<see cref="ThemeManager.SetsColorMode"/>) applies there. Use the themed controls for a
///          consistent appearance on all platforms.</remarks>
[ThemeAdapter(typeof(Button))]
internal sealed class _ButtonAdapter: ThemeAdapter<Button>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(Button control, Theme theme, ThemeAdapterState state)
	{
		if(Platform.Instance.IsGtk) { return; }

		state.ApplyColor(control, nameof(Button.BackgroundColor), ThemeColor.BUTTON_BACK);
		_ApplyTextColor(control, state, ThemeColor.BUTTON_TEXT);
	}
}
