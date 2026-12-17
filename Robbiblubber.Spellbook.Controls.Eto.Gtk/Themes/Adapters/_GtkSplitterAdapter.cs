namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to splitters on GTK.</summary>
/// <remarks>The separator between the panels gets the separator color of the theme.</remarks>
[ThemeAdapter(typeof(Splitter))]
internal sealed class _GtkSplitterAdapter: ThemeAdapter<Splitter>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(Splitter control, Theme theme, ThemeAdapterState state)
	{
		if(control.ControlObject is Gtk.Widget widget) { _GtkStyles._Apply(state, widget, theme); }
	}
}
