namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;

using WpfControls = System.Windows.Controls;



/// <summary>This class applies a theme to text areas on WPF.</summary>
/// <remarks>Besides the back and text color of the field, the adapter replaces the resources of the Fluent style, so the field keeps
///          the colors of the theme while the mouse is over it, while it has the focus and while it is disabled. It replaces the adapter
///          of the core library for <see cref="TextArea"/> when the application runs on WPF.</remarks>
[ThemeAdapter(typeof(TextArea))]
internal sealed class _WpfTextAreaAdapter: ThemeAdapter<TextArea>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(TextArea control, Theme theme, ThemeAdapterState state)
	{
		_ApplyColors(control, state, ThemeColor.FIELD_BACK, ThemeColor.FIELD_TEXT);
		if(control.ControlObject is WpfControls.Control box) { _WpfTextResources._Apply(state, box, theme); }
	}
}
