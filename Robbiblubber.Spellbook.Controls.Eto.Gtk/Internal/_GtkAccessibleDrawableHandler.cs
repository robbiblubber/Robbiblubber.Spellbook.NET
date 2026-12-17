namespace Robbiblubber.Spellbook.Controls;

using Eto.GtkSharp.Forms.Controls;



/// <summary>This class implements the drawable handler for self-drawn controls on GTK.</summary>
/// <remarks>The handler replaces the event box of the Eto handler with a <see cref="_GtkAccessibleBox"/>, which exposes the
///          accessibility implementation of the control to ATK.</remarks>
internal sealed class _GtkAccessibleDrawableHandler: DrawableHandler
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Replaces the event box created by <see cref="DrawableHandler.Create()"/> with an accessible event box.</summary>
	/// <remarks>The content box of the handler is moved to the new event box; the method is called before the handler is
	///          initialized, so the event handlers are attached to the new event box.</remarks>
	internal void _UseAccessibleBox()
	{
		Gtk.EventBox old = Control;
		Gtk.Widget? content = old.Child;
		_GtkAccessibleBox box = new(this) { Events = old.Events, CanFocus = old.CanFocus, CanDefault = old.CanDefault };

		if(content is not null)
		{
			old.Remove(content);
			box.Add(content);
		}

		Control = box;
		old.Destroy();
	}
}
