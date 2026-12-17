namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class implements a text field for a GTK entry (text box or editable combo box).</summary>
/// <remarks>Cut, copy, paste and delete use the entry. GTK 3 entries have no undo history, so a text box uses the history of
///          <see cref="_TextUndoHistory"/>; the entry of a combo box has none.</remarks>
internal sealed class _GtkEntryField: _TextField
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Entry.</summary>
	private readonly Gtk.Entry _Entry;

	/// <summary>Text box the entry belongs to, NULL for the entry of a combo box.</summary>
	private readonly TextControl? _Owner;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="entry">Entry.</param>
	/// <param name="owner">Text box the entry belongs to, NULL for the entry of a combo box.</param>
	internal _GtkEntryField(Gtk.Entry entry, TextControl? owner)
	{
		_Entry = entry;
		_Owner = owner;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _TextField                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override string _Text
	{
		get { return (_Entry.Text ?? string.Empty); }
	}


	/// <inheritdoc/>
	internal override bool _ReadOnly
	{
		get { return (!_Entry.IsEditable); }
	}


	/// <inheritdoc/>
	internal override bool _SingleLine
	{
		get { return true; }
	}


	/// <inheritdoc/>
	internal override bool _CanUndo
	{
		get { return ((_Owner is not null) && _TextUndoHistory._Get(_Owner)._CanUndo); }
	}


	/// <inheritdoc/>
	internal override bool _CanRedo
	{
		get { return ((_Owner is not null) && _TextUndoHistory._Get(_Owner)._CanRedo); }
	}


	/// <inheritdoc/>
	internal override (int Start, int Length) _GetSelection()
	{
		if(_Entry.GetSelectionBounds(out int start, out int end)) { return (Math.Min(start, end), Math.Abs(end - start)); }
		return (_Entry.Position, 0);
	}


	/// <inheritdoc/>
	internal override void _Select(int start, int length)
	{
		_Entry.SelectRegion(start, start + length);
	}


	/// <inheritdoc/>
	internal override void _Insert(string text)
	{
		int position;

		_Entry.DeleteSelection();
		position = _Entry.Position;
		_Entry.InsertText(text, ref position);
		_Entry.Position = position;
	}


	/// <inheritdoc/>
	internal override void _Cut()
	{
		_Entry.CutClipboard();
	}


	/// <inheritdoc/>
	internal override void _Copy()
	{
		_Entry.CopyClipboard();
	}


	/// <inheritdoc/>
	internal override void _DeleteSelection()
	{
		_Entry.DeleteSelection();
	}


	/// <inheritdoc/>
	internal override void _SelectAll()
	{
		_Entry.SelectRegion(0, -1);
	}


	/// <inheritdoc/>
	internal override void _Undo()
	{
		if(_Owner is not null) { _TextUndoHistory._Get(_Owner)._Undo(); }
	}


	/// <inheritdoc/>
	internal override void _Redo()
	{
		if(_Owner is not null) { _TextUndoHistory._Get(_Owner)._Redo(); }
	}
}
