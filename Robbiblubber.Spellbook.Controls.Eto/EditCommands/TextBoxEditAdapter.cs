namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class implements edit commands for <see cref="TextBox"/> and <see cref="TextArea"/>.</summary>
/// <remarks><para>Cut, copy, paste and delete use the native implementation of the platform where there is one, so they become part of
///          the native undo history. Undo and redo use the native history on Windows (WPF). On platforms without one (GTK), the
///          adapter keeps its own history, which records the changes while the control has the focus.</para>
///          <para>Paste inserts only the first line into a <see cref="TextBox"/>. Other text controls, like <see cref="PasswordBox"/>,
///          are not supported.</para></remarks>
public class TextBoxEditAdapter: EditAdapter<TextControl>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if the selection of a text can be inverted.</summary>
	/// <param name="start">Selection start.</param>
	/// <param name="length">Selection length.</param>
	/// <param name="textLength">Text length.</param>
	/// <returns>Returns <c>true</c> if the selection can be inverted, otherwise returns <c>false</c>.</returns>
	/// <remarks>A selection can only be inverted if the result is a single range: nothing or everything is selected, or the selection
	///          touches the start or the end of the text.</remarks>
	internal static bool _CanInvert(int start, int length, int textLength)
	{
		return ((textLength > 0) && ((length == 0) || (start == 0) || ((start + length) == textLength)));
	}


	/// <summary>Inverts the selection of a text.</summary>
	/// <param name="start">Selection start.</param>
	/// <param name="length">Selection length.</param>
	/// <param name="textLength">Text length.</param>
	/// <returns>Returns the inverted selection.</returns>
	internal static (int Start, int Length) _Invert(int start, int length, int textLength)
	{
		int end = start + length;

		if(length == 0) { return (0, textLength); }
		if((start == 0) && (end == textLength)) { return (end, 0); }
		if(start == 0) { return (end, textLength - end); }

		return (0, start);
	}


	/// <summary>Gets the number of characters deleted at a position without selection.</summary>
	/// <param name="text">Text.</param>
	/// <param name="start">Position.</param>
	/// <returns>Returns 2 for a line break of two characters, otherwise 1.</returns>
	internal static int _GetDeleteLength(string text, int start)
	{
		return ((((start + 1) < text.Length) && (text[start] == '\r') && (text[start + 1] == '\n')) ? 2 : 1);
	}


	/// <summary>Gets the first line of a text.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the first line.</returns>
	internal static string _FirstLine(string text)
	{
		int end = text.IndexOfAny(['\r', '\n']);
		return ((end < 0) ? text : text.Substring(0, end));
	}


	/// <summary>Returns if a control is a supported text control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns <c>true</c> if the control is a <see cref="TextBox"/> or a <see cref="TextArea"/>, otherwise returns
	///          <c>false</c>.</returns>
	internal static bool _IsSupported(TextControl control)
	{
		return ((control is TextBox) || (control is TextArea));
	}


	/// <summary>Gets the selection of a text control.</summary>
	/// <param name="control">Text control.</param>
	/// <returns>Returns the selection start and length.</returns>
	internal static (int Start, int Length) _GetSelection(TextControl control)
	{
		Range<int> selection = control switch
		{
			TextBox m => m.Selection,
			TextArea m => m.Selection,
			_ => Range.FromLength(0, 0)
		};
		int length = (control.Text ?? string.Empty).Length;
		int start = Math.Clamp(selection.Start, 0, length);

		return (start, Math.Clamp(selection.Length(), 0, length - start));
	}


	/// <summary>Sets the selection of a text control.</summary>
	/// <param name="control">Text control.</param>
	/// <param name="start">Selection start.</param>
	/// <param name="length">Selection length.</param>
	internal static void _SetSelection(TextControl control, int start, int length)
	{
		Range<int> selection = Range.FromLength(start, length);

		if(control is TextBox textBox)
		{
			textBox.Selection = selection;
		}
		else if(control is TextArea textArea) { textArea.Selection = selection; }
	}


	/// <summary>Returns if a text control is read-only.</summary>
	/// <param name="control">Text control.</param>
	/// <returns>Returns <c>true</c> if the control is read-only, otherwise returns <c>false</c>.</returns>
	internal static bool _IsReadOnly(TextControl control)
	{
		return control switch
		{
			TextBox m => m.ReadOnly,
			TextArea m => m.ReadOnly,
			_ => true
		};
	}


	/// <summary>Returns if an edit command can be executed for a text field.</summary>
	/// <param name="field">Text field.</param>
	/// <param name="command">Edit command.</param>
	/// <returns>Returns <c>true</c> if the command can be executed, otherwise returns <c>false</c>.</returns>
	internal static bool _CanExecuteText(_TextField field, EditCommand command)
	{
		(int Start, int Length) selection = field._GetSelection();
		bool writable = (!field._ReadOnly);
		int length = field._Text.Length;

		return command switch
		{
			EditCommand.CUT => (writable && (selection.Length > 0)),
			EditCommand.COPY => (selection.Length > 0),
			EditCommand.PASTE => (writable && _Clipboard._ContainsText()),
			EditCommand.DELETE => (writable && ((selection.Length > 0) || (selection.Start < length))),
			EditCommand.UNDO => (writable && field._CanUndo),
			EditCommand.REDO => (writable && field._CanRedo),
			EditCommand.SELECT_ALL => (length > 0),
			EditCommand.INVERT_SELECTION => _CanInvert(selection.Start, selection.Length, length),
			EditCommand.CLEAR_SELECTION => (selection.Length > 0),
			_ => false
		};
	}


	/// <summary>Executes an edit command for a text field.</summary>
	/// <param name="field">Text field.</param>
	/// <param name="command">Edit command.</param>
	internal static void _ExecuteText(_TextField field, EditCommand command)
	{
		(int Start, int Length) selection = field._GetSelection();
		(int Start, int Length) inverted;
		string text;

		_TextUndoHistory._Executing++;
		try
		{
			switch(command)
			{
				case EditCommand.CUT:
					field._Cut();
					break;
				case EditCommand.COPY:
					field._Copy();
					break;
				case EditCommand.PASTE:
					if(_Clipboard._TryGetText(out text)) { field._Insert(field._SingleLine ? _FirstLine(text) : text); }
					break;
				case EditCommand.DELETE:
					if(selection.Length == 0) { field._Select(selection.Start, _GetDeleteLength(field._Text, selection.Start)); }
					field._DeleteSelection();
					break;
				case EditCommand.UNDO:
					field._Undo();
					break;
				case EditCommand.REDO:
					field._Redo();
					break;
				case EditCommand.SELECT_ALL:
					field._SelectAll();
					break;
				case EditCommand.INVERT_SELECTION:
					inverted = _Invert(selection.Start, selection.Length, field._Text.Length);
					field._Select(inverted.Start, inverted.Length);
					break;
				case EditCommand.CLEAR_SELECTION:
					field._Select(selection.Start + selection.Length, 0);
					break;
			}
		}
		finally { _TextUndoHistory._Executing--; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] EditAdapter<TextControl>                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override bool _CanExecute(TextControl control, EditCommand command)
	{
		if((!_IsSupported(control)) || (!control.Enabled) || (_TextField._Get(control) is not _TextField field)) { return false; }
		return _CanExecuteText(field, command);
	}


	/// <inheritdoc/>
	protected override void _Execute(TextControl control, EditCommand command)
	{
		if(_TextField._Get(control) is _TextField field) { _ExecuteText(field, command); }
	}
}
