namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to list boxes on GTK.</summary>
/// <remarks>The widget is themed with the style sheet of the theme (see <c>_GtkStyles</c>). The adapter replaces the adapter of the core
///          library for <see cref="ListBox"/> when the application runs on GTK.</remarks>
[ThemeAdapter(typeof(ListBox))]
internal sealed class _GtkListBoxAdapter: ThemeAdapter<ListBox>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(ListBox control, Theme theme, ThemeAdapterState state)
	{
		if(control.ControlObject is Gtk.Widget widget) { _GtkStyles._Apply(state, widget, theme); }
	}
}
