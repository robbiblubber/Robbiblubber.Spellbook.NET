namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class implements a text field for a GTK text view (text area).</summary>
/// <remarks>Cut, copy, paste and delete use the text buffer. GTK 3 text views have no undo history, so the history of
///          <see cref="_TextUndoHistory"/> is used.</remarks>
internal sealed class _GtkTextViewField: _TextField
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text view.</summary>
	private readonly Gtk.TextView _View;

	/// <summary>Text area the text view belongs to.</summary>
	private readonly TextArea _Owner;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="view">Text view.</param>
	/// <param name="owner">Text area the text view belongs to.</param>
	internal _GtkTextViewField(Gtk.TextView view, TextArea owner)
	{
		_View = view;
		_Owner = owner;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static properties                                                                                        //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the clipboard.</summary>
	private static Gtk.Clipboard _GtkClipboard
	{
		get { return Gtk.Clipboard.Get(Gdk.Selection.Clipboard); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Scrolls the cursor into view.</summary>
	private void _ScrollToCursor()
	{
		_View.ScrollMarkOnscreen(_View.Buffer.InsertMark);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _TextField                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override string _Text
	{
		get { return (_View.Buffer.Text ?? string.Empty); }
	}


	/// <inheritdoc/>
	internal override bool _ReadOnly
	{
		get { return (!_View.Editable); }
	}


	/// <inheritdoc/>
	internal override bool _SingleLine
	{
		get { return false; }
	}


	/// <inheritdoc/>
	internal override bool _CanUndo
	{
		get { return _TextUndoHistory._Get(_Owner)._CanUndo; }
	}


	/// <inheritdoc/>
	internal override bool _CanRedo
	{
		get { return _TextUndoHistory._Get(_Owner)._CanRedo; }
	}


	/// <inheritdoc/>
	internal override (int Start, int Length) _GetSelection()
	{
		Gtk.TextBuffer buffer = _View.Buffer;

		if(buffer.GetSelectionBounds(out Gtk.TextIter start, out Gtk.TextIter end)) { return (Math.Min(start.Offset, end.Offset), Math.Abs(end.Offset - start.Offset)); }
		return (buffer.GetIterAtMark(buffer.InsertMark).Offset, 0);
	}


	/// <inheritdoc/>
	internal override void _Select(int start, int length)
	{
		Gtk.TextBuffer buffer = _View.Buffer;

		buffer.SelectRange(buffer.GetIterAtOffset(start + length), buffer.GetIterAtOffset(start));
		_ScrollToCursor();
	}


	/// <inheritdoc/>
	internal override void _Insert(string text)
	{
		_View.Buffer.DeleteSelection(true, _View.Editable);
		_View.Buffer.InsertAtCursor(text);
		_ScrollToCursor();
	}


	/// <inheritdoc/>
	internal override void _Cut()
	{
		_View.Buffer.CutClipboard(_GtkClipboard, _View.Editable);
		_ScrollToCursor();
	}


	/// <inheritdoc/>
	internal override void _Copy()
	{
		_View.Buffer.CopyClipboard(_GtkClipboard);
	}


	/// <inheritdoc/>
	internal override void _DeleteSelection()
	{
		_View.Buffer.DeleteSelection(true, _View.Editable);
		_ScrollToCursor();
	}


	/// <inheritdoc/>
	internal override void _SelectAll()
	{
		_View.Buffer.SelectRange(_View.Buffer.StartIter, _View.Buffer.EndIter);
	}


	/// <inheritdoc/>
	internal override void _Undo()
	{
		_TextUndoHistory._Get(_Owner)._Undo();
	}


	/// <inheritdoc/>
	internal override void _Redo()
	{
		_TextUndoHistory._Get(_Owner)._Redo();
	}
}
