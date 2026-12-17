namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class passes the enter key of a single-line text field on to the default button of its window.</summary>
/// <remarks>A GTK entry takes the enter key for itself and does not pass it on to its window, so the window never sees it. The entry
///          raises its activate signal when nobody else has handled the key; the hook listens to the signal of the entry that has
///          the focus.</remarks>
internal sealed class _GtkDefaultKeyHook
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Window.</summary>
	private Gtk.Window? _Window;

	/// <summary>Entry that has the focus, NULL if the focus is not in an entry.</summary>
	private Gtk.Entry? _Entry = null;

	/// <summary>Handler.</summary>
	private readonly Func<bool> _Handler;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="window">Window.</param>
	/// <param name="handler">Handler that is called when the enter key is pressed in an entry.</param>
	internal _GtkDefaultKeyHook(Gtk.Window window, Func<bool> handler)
	{
		_Window = window;
		_Handler = handler;

		_Window.SetFocus += _Window_SetFocus;
		_Attach(_Window.Focus);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Listens to the activate signal of a widget if it is an entry.</summary>
	/// <param name="widget">Widget, NULL for none.</param>
	private void _Attach(Gtk.Widget? widget)
	{
		if(_Entry is not null) { _Entry.Activated -= _Entry_Activated; }
		_Entry = (widget as Gtk.Entry);
		if(_Entry is not null) { _Entry.Activated += _Entry_Activated; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Removes the hook.</summary>
	internal void _Remove()
	{
		if(_Window is null) { return; }

		_Window.SetFocus -= _Window_SetFocus;
		_Attach(null);
		_Window = null;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the set-focus signal of the window.</summary>
	/// <param name="o">Sender.</param>
	/// <param name="args">Event arguments.</param>
	private void _Window_SetFocus(object o, Gtk.SetFocusArgs args)
	{
		_Attach(args.Focus);
	}


	/// <summary>Handles the activate signal of the entry.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Entry_Activated(object? sender, EventArgs e)
	{
		_Handler();
	}
}
