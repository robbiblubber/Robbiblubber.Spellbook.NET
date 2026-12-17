namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.Versioning;

using WpfControls = System.Windows.Controls;



/// <summary>This class implements a text field for a WPF text box (text box, text area or the text box of an editable combo
///          box).</summary>
/// <remarks>All commands use the text box, including its undo history.</remarks>
[SupportedOSPlatform("windows")]
internal sealed class _WpfTextField: _TextField
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text box.</summary>
	private readonly WpfControls.TextBox _TextBox;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="textBox">Text box.</param>
	internal _WpfTextField(WpfControls.TextBox textBox)
	{
		_TextBox = textBox;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] _TextField                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	internal override string _Text
	{
		get { return (_TextBox.Text ?? string.Empty); }
	}


	/// <inheritdoc/>
	internal override bool _ReadOnly
	{
		get { return _TextBox.IsReadOnly; }
	}


	/// <inheritdoc/>
	internal override bool _SingleLine
	{
		get { return (!_TextBox.AcceptsReturn); }
	}


	/// <inheritdoc/>
	internal override bool _CanUndo
	{
		get { return _TextBox.CanUndo; }
	}


	/// <inheritdoc/>
	internal override bool _CanRedo
	{
		get { return _TextBox.CanRedo; }
	}


	/// <inheritdoc/>
	internal override (int Start, int Length) _GetSelection()
	{
		return (_TextBox.SelectionStart, _TextBox.SelectionLength);
	}


	/// <inheritdoc/>
	internal override void _Select(int start, int length)
	{
		_TextBox.Select(start, length);
	}


	/// <inheritdoc/>
	internal override void _Insert(string text)
	{
		_TextBox.SelectedText = text;
		_TextBox.Select(_TextBox.SelectionStart + text.Length, 0);
	}


	/// <inheritdoc/>
	internal override void _Cut()
	{
		_TextBox.Cut();
	}


	/// <inheritdoc/>
	internal override void _Copy()
	{
		_TextBox.Copy();
	}


	/// <inheritdoc/>
	internal override void _DeleteSelection()
	{
		_TextBox.SelectedText = string.Empty;
	}


	/// <inheritdoc/>
	internal override void _SelectAll()
	{
		_TextBox.SelectAll();
	}


	/// <inheritdoc/>
	internal override void _Undo()
	{
		_TextBox.Undo();
	}


	/// <inheritdoc/>
	internal override void _Redo()
	{
		_TextBox.Redo();
	}
}
