namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Forms;



/// <summary>This class applies a theme to drop-downs on GTK.</summary>
/// <remarks>The widget is themed with the style sheet of the theme (see <c>_GtkStyles</c>). The adapter replaces the adapter of the core
///          library for <see cref="DropDown"/> when the application runs on GTK.</remarks>
[ThemeAdapter(typeof(DropDown))]
internal sealed class _GtkDropDownAdapter: ThemeAdapter<DropDown>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(DropDown control, Theme theme, ThemeAdapterState state)
	{
		if(control.ControlObject is Gtk.Widget widget) { _GtkStyles._Apply(state, widget, theme); }
	}
}
