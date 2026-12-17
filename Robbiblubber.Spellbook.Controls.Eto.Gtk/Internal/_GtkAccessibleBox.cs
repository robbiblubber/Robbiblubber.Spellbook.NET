namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class implements the event box of self-drawn controls on GTK.</summary>
/// <remarks>The box creates a <see cref="_GtkAccessible"/> for its control when an assistive technology asks for its accessible
///          object; controls that do not implement <see cref="_IAccessibleControl"/> keep the accessible object of GTK.</remarks>
internal sealed class _GtkAccessibleBox: Gtk.EventBox
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handler.</summary>
	private readonly _GtkAccessibleDrawableHandler _Handler;

	/// <summary>Accessible object, NULL if it has not been created.</summary>
	private _GtkAccessible? _Accessible = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="handler">Handler.</param>
	internal _GtkAccessibleBox(_GtkAccessibleDrawableHandler handler): base()
	{
		_Handler = handler;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the accessible object, NULL if it has not been created.</summary>
	internal _GtkAccessible? _Current
	{
		get { return _Accessible; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Gtk.Widget                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override Atk.Object OnGetAccessible()
	{
		if((_Accessible is null) && (_Handler.Widget is Control control) && (control is _IAccessibleControl))
		{
			_Accessible = new _GtkAccessible(this, control);
		}

		return (_Accessible ?? base.OnGetAccessible());
	}
}
