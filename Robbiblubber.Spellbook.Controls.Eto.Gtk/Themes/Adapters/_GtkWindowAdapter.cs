namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class applies a theme to windows on GTK.</summary>
/// <remarks>Besides the back color of the window and the style of its tool bar, the adapter passes all sizes of the window icon to GTK, which Eto does not: Eto only
///          passes one image, which the window manager then scales for the task bar and the window switcher. It replaces the adapter
///          of the core library for <see cref="Window"/> when the application runs on GTK.</remarks>
[ThemeAdapter(typeof(Window))]
internal sealed class _GtkWindowAdapter: ThemeAdapter<Window>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void _Apply(Window control, Theme theme, ThemeAdapterState state)
	{
		_ApplyColors(control, state, ThemeColor.BACK, null);
		if(control.ToolBar?.ControlObject is Gtk.Widget toolBar) { _GtkStyles._Apply(state, toolBar, theme); }
		if((control.ControlObject is not Gtk.Window window) || (control.Icon is not Icon icon)) { return; }

		Gdk.Pixbuf[] sizes = icon.Frames.Select(m => m.Bitmap.ControlObject as Gdk.Pixbuf).OfType<Gdk.Pixbuf>().ToArray();
		if(sizes.Length > 1) { window.IconList = sizes; }
	}
}
