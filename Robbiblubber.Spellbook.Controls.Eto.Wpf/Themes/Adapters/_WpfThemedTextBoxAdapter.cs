namespace Robbiblubber.Spellbook.Controls.Themes;

using WpfControls = System.Windows.Controls;



/// <summary>This class adapts themed text boxes on WPF.</summary>
/// <remarks>The <see cref="ThemedTextBox"/> draws its own field around a native text box. The Fluent style of WPF draws a background
///          and a border of its own in some states, for example a lighter field when the text box is disabled; the adapter makes them
///          invisible, so only the field of the themed text box shows.</remarks>
[ThemeAdapter(typeof(ThemedTextBox))]
internal sealed class _WpfThemedTextBoxAdapter: ThemeAdapter<ThemedTextBox>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(ThemedTextBox control, Theme theme, ThemeAdapterState state)
	{
		if(control.TextBox.ControlObject is WpfControls.Control box) { _WpfTextResources._ApplyTransparent(state, box); }
	}


	/// <inheritdoc/>
	protected override bool _IncludesChildren(ThemedTextBox control)
	{
		return false;
	}
}
