namespace Robbiblubber.Spellbook.Controls.Samples.EditCommands;

using Eto.Forms;



/// <summary>This class implements a note board that implements all edit commands itself.</summary>
/// <remarks>The board implements <see cref="IEditable"/>, so the provider passes the commands to it while its list has the focus.
///          Cut, copy, paste and delete work on whole notes; undo and redo restore the list of notes.</remarks>
public sealed class NoteBoard: Panel, IEditable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Maximum number of undo steps.</summary>
	private const int _MAX_UNDO = 100;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>List of notes.</summary>
	private readonly ListBox _ListNotes;

	/// <summary>Undo steps.</summary>
	private readonly LinkedList<string[]> _Undo = new();

	/// <summary>Redo steps.</summary>
	private readonly Stack<string[]> _Redo = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public NoteBoard()
	{
		_ListNotes = new ListBox() { ID = "_ListNotes" };
		foreach(string i in new[] { "Buy milk", "Call Anna", "Water the plants", "Book flight to Lisbon" }) { _ListNotes.Items.Add(i); }
		_ListNotes.SelectedIndexChanged += _ListNotes_SelectedIndexChanged;

		Content = _ListNotes;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the notes.</summary>
	/// <returns>Returns the notes.</returns>
	private string[] _GetNotes()
	{
		return _ListNotes.Items.Select(m => m.Text).ToArray();
	}


	/// <summary>Saves an undo step.</summary>
	private void _SaveUndo()
	{
		_Undo.AddLast(_GetNotes());
		while(_Undo.Count > _MAX_UNDO) { _Undo.RemoveFirst(); }
		_Redo.Clear();
	}


	/// <summary>Sets the notes.</summary>
	/// <param name="notes">Notes.</param>
	/// <param name="selected">Index of the selected note.</param>
	private void _SetNotes(IEnumerable<string> notes, int selected)
	{
		_ListNotes.Items.Clear();
		foreach(string i in notes) { _ListNotes.Items.Add(i); }
		_ListNotes.SelectedIndex = ((selected < _ListNotes.Items.Count) ? selected : -1);

		EditStateChanged?.Invoke(this, EventArgs.Empty);
	}


	/// <summary>Removes the selected note.</summary>
	private void _RemoveSelected()
	{
		int index = _ListNotes.SelectedIndex;
		List<string> notes = _GetNotes().ToList();

		_SaveUndo();
		notes.RemoveAt(index);
		_SetNotes(notes, Math.Min(index, notes.Count - 1));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Adds a note.</summary>
	/// <param name="text">Text.</param>
	public void AddNote(string text)
	{
		List<string> notes = _GetNotes().ToList();

		_SaveUndo();
		notes.Add(text);
		_SetNotes(notes, notes.Count - 1);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the SelectedIndexChanged event of the list.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ListNotes_SelectedIndexChanged(object? sender, EventArgs e)
	{
		EditStateChanged?.Invoke(this, EventArgs.Empty);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IEditable                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public event EventHandler? EditStateChanged;


	/// <inheritdoc/>
	public bool CanExecute(EditCommand command)
	{
		bool selected = (_ListNotes.SelectedIndex >= 0);

		return command switch
		{
			EditCommand.CUT => selected,
			EditCommand.COPY => selected,
			EditCommand.PASTE => Clipboard.Instance.ContainsText,
			EditCommand.DELETE => selected,
			EditCommand.UNDO => (_Undo.Count > 0),
			EditCommand.REDO => (_Redo.Count > 0),
			EditCommand.CLEAR_SELECTION => selected,
			_ => false
		};
	}


	/// <inheritdoc/>
	public void Execute(EditCommand command)
	{
		List<string> notes;
		string[] lines;
		int index;

		switch(command)
		{
			case EditCommand.CUT:
				Clipboard.Instance.Text = _ListNotes.Items[_ListNotes.SelectedIndex].Text;
				_RemoveSelected();
				break;
			case EditCommand.COPY:
				Clipboard.Instance.Text = _ListNotes.Items[_ListNotes.SelectedIndex].Text;
				break;
			case EditCommand.PASTE:
				lines = (Clipboard.Instance.Text ?? string.Empty).Split('\n').Select(m => m.Trim()).Where(m => m.Length > 0).ToArray();
				if(lines.Length == 0) { break; }

				notes = _GetNotes().ToList();
				index = ((_ListNotes.SelectedIndex < 0) ? notes.Count : (_ListNotes.SelectedIndex + 1));
				_SaveUndo();
				notes.InsertRange(index, lines);
				_SetNotes(notes, index);
				break;
			case EditCommand.DELETE:
				_RemoveSelected();
				break;
			case EditCommand.UNDO:
				_Redo.Push(_GetNotes());
				notes = _Undo.Last!.Value.ToList();
				_Undo.RemoveLast();
				_SetNotes(notes, -1);
				break;
			case EditCommand.REDO:
				_Undo.AddLast(_GetNotes());
				_SetNotes(_Redo.Pop(), -1);
				break;
			case EditCommand.CLEAR_SELECTION:
				_ListNotes.SelectedIndex = -1;
				break;
		}
	}
}
