namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;

using WpfControls = System.Windows.Controls;



/// <summary>This class applies a theme to text boxes on WPF.</summary>
/// <remarks>Besides the back and text color of the field, the adapter replaces the resources of the Fluent style, so the field keeps
///          the colors of the theme while the mouse is over it, while it has the focus and while it is disabled. It replaces the adapter
///          of the core library for <see cref="TextBox"/> when the application runs on WPF.</remarks>
[ThemeAdapter(typeof(TextBox))]
internal sealed class _WpfTextBoxAdapter: ThemeAdapter<TextBox>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(TextBox control, Theme theme, ThemeAdapterState state)
	{
		_ApplyColors(control, state, ThemeColor.FIELD_BACK, ThemeColor.FIELD_TEXT);
		if(control.ControlObject is WpfControls.Control box) { _WpfTextResources._Apply(state, box, theme); }
	}
}
