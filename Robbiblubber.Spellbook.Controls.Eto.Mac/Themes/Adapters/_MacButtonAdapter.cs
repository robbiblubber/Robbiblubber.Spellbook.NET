namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to buttons on macOS.</summary>
/// <remarks>Native buttons lose their bezel when they get a background color, so they keep the native look and follow the appearance of
///          the application, which the theme manager sets to the dark or the light appearance of the theme. The adapter replaces the
///          adapter of the core library for <see cref="Button"/> when the application runs on macOS.</remarks>
[ThemeAdapter(typeof(Button))]
internal sealed class _MacButtonAdapter: ThemeAdapter<Button>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(Button control, Theme theme, ThemeAdapterState state)
	{}
}
