namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;
using Eto.GtkSharp;



/// <summary>This class handles the keys of a toplevel window before they are sent to the focused widget.</summary>
internal sealed class _GtkPreviewKeyHook
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Window.</summary>
	private Gtk.Window? _Window;

	/// <summary>Function that returns if the focus is in the control that has set the hook.</summary>
	private readonly Func<bool> _Active;

	/// <summary>Handler.</summary>
	private readonly Func<Keys, bool> _Handler;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="window">Window.</param>
	/// <param name="active">Function that returns if the focus is in the control that has set the hook.</param>
	/// <param name="handler">Handler that returns if it has handled the keys.</param>
	internal _GtkPreviewKeyHook(Gtk.Window window, Func<bool> active, Func<Keys, bool> handler)
	{
		_Window = window;
		_Active = active;
		_Handler = handler;

		_Window.KeyPressEvent += _Window_KeyPressEvent;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Removes the hook.</summary>
	internal void _Remove()
	{
		if(_Window is null) { return; }

		_Window.KeyPressEvent -= _Window_KeyPressEvent;
		_Window = null;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the KeyPressEvent of the window.</summary>
	/// <param name="o">Sender.</param>
	/// <param name="args">Event arguments.</param>
	[GLib.ConnectBefore]
	private void _Window_KeyPressEvent(object o, Gtk.KeyPressEventArgs args)
	{
		if(!_Active()) { return; }

		KeyEventArgs? e = args.Event.ToEto();
		if((e is not null) && _Handler(e.KeyData)) { args.RetVal = true; }
	}
}
