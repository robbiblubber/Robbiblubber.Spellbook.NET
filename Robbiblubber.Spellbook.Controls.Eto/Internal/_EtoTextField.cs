namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class implements a text field with the Eto API of <see cref="TextBox"/> and <see cref="TextArea"/>.</summary>
/// <remarks>The field keeps its own undo history (<see cref="_TextUndoHistory"/>). Platform text fields can derive from it to keep the
///          history and replace the editing methods.</remarks>
internal class _EtoTextField: _TextField
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="control">Text box or text area.</param>
	internal _EtoTextField(TextControl control)
	{
		_Control = control;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the text control.</summary>
	internal TextControl _Control
	{
		get;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _TextField                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override string _Text
	{
		get { return (_Control.Text ?? string.Empty); }
	}


	/// <inheritdoc/>
	internal override bool _ReadOnly
	{
		get { return TextBoxEditAdapter._IsReadOnly(_Control); }
	}


	/// <inheritdoc/>
	internal override bool _SingleLine
	{
		get { return (_Control is not TextArea); }
	}


	/// <inheritdoc/>
	internal override bool _CanUndo
	{
		get { return _TextUndoHistory._Get(_Control)._CanUndo; }
	}


	/// <inheritdoc/>
	internal override bool _CanRedo
	{
		get { return _TextUndoHistory._Get(_Control)._CanRedo; }
	}


	/// <inheritdoc/>
	internal override (int Start, int Length) _GetSelection()
	{
		return TextBoxEditAdapter._GetSelection(_Control);
	}


	/// <inheritdoc/>
	internal override void _Select(int start, int length)
	{
		TextBoxEditAdapter._SetSelection(_Control, start, length);
	}


	/// <inheritdoc/>
	internal override void _Insert(string text)
	{
		(int Start, int Length) selection = _GetSelection();
		string current = _Text;

		_Control.Text = (current.Substring(0, selection.Start) + text + current.Substring(selection.Start + selection.Length));
		_Select(selection.Start + text.Length, 0);
	}


	/// <inheritdoc/>
	internal override void _SelectAll()
	{
		if(_Control is TextBox textBox)
		{
			textBox.SelectAll();
		}
		else if(_Control is TextArea textArea) { textArea.SelectAll(); }
	}


	/// <inheritdoc/>
	internal override void _Undo()
	{
		_TextUndoHistory._Get(_Control)._Undo();
	}


	/// <inheritdoc/>
	internal override void _Redo()
	{
		_TextUndoHistory._Get(_Control)._Redo();
	}
}
