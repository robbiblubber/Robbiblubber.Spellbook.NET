namespace Robbiblubber.Spellbook.Controls;

using System.Text;



/// <summary>This class holds the text of an editor as lines and keeps the undo history.</summary>
/// <remarks>Positions are character offsets in the text; a line break counts as one character. All line breaks are converted to
///          <c>\n</c>.</remarks>
internal sealed class _TextBuffer
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Maximum number of undo steps.</summary>
	private const int _MAX_STEPS = 5000;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Lines without line breaks.</summary>
	private readonly List<string> _Lines = new() { string.Empty };

	/// <summary>Text, NULL if it has not been put together since the last change.</summary>
	private string? _CachedText = null;

	/// <summary>Positions of the lines.</summary>
	private readonly List<int> _Starts = new() { 0 };

	/// <summary>Number of lines whose positions are valid.</summary>
	private int _ValidStarts = 1;

	/// <summary>Undo steps.</summary>
	private readonly List<_Step> _UndoSteps = new();

	/// <summary>Redo steps.</summary>
	private readonly List<_Step> _RedoSteps = new();

	/// <summary>Number of open groups.</summary>
	private int _Groups = 0;

	/// <summary>Determines if the next edit continues the last undo step because it belongs to the same group.</summary>
	private bool _Grouped = false;

	/// <summary>Determines if the next edit may be merged with the last undo step.</summary>
	private bool _CanMerge = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal events                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the text has changed.</summary>
	internal event Action<_TextChange>? _Changed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the number of lines, at least 1.</summary>
	internal int _LineCount
	{
		get { return _Lines.Count; }
	}


	/// <summary>Gets the length of the text.</summary>
	internal int _Length
	{
		get { return _GetLineStart(_Lines.Count - 1) + _Lines[^1].Length; }
	}


	/// <summary>Gets the text.</summary>
	internal string _Text
	{
		get { return (_CachedText ??= string.Join('\n', _Lines)); }
	}


	/// <summary>Gets if a step can be undone.</summary>
	internal bool _CanUndo
	{
		get { return (_UndoSteps.Count > 0); }
	}


	/// <summary>Gets if a step can be redone.</summary>
	internal bool _CanRedo
	{
		get { return (_RedoSteps.Count > 0); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Converts line breaks to <c>\n</c>.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the converted text.</returns>
	private static string _Normalize(string text)
	{
		return (text.Contains('\r') ? text.Replace("\r\n", "\n").Replace('\r', '\n') : text);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Replaces a part of the text without recording it.</summary>
	/// <param name="position">Position.</param>
	/// <param name="length">Number of characters to remove.</param>
	/// <param name="text">Text to insert.</param>
	private void _Apply(int position, int length, string text)
	{
		string removed = _GetText(position, length);
		int first = _GetLineAt(position);
		int last = _GetLineAt(position + length);
		string head = _Lines[first].Substring(0, position - _GetLineStart(first));
		string tail = _Lines[last].Substring((position + length) - _GetLineStart(last));
		string[] lines = text.Split('\n');

		lines[0] = head + lines[0];
		lines[^1] += tail;

		if((first == last) && (lines.Length == 1))
		{
			_Lines[first] = lines[0];
		}
		else
		{
			_Lines.RemoveRange(first, last - first + 1);
			_Lines.InsertRange(first, lines);
		}
		_ValidStarts = Math.Min(_ValidStarts, first + 1);

		_CachedText = null;
		_Changed?.Invoke(new _TextChange(position, removed, text, first, last - first + 1, lines.Length));
	}


	/// <summary>Undoes or redoes the edits of a step.</summary>
	/// <param name="from">List the step is taken from.</param>
	/// <param name="to">List the step is moved to.</param>
	/// <param name="undo">Determines if the step is undone.</param>
	/// <returns>Returns the selection after the step, NULL if there is no step.</returns>
	private (int Anchor, int Caret)? _Move(List<_Step> from, List<_Step> to, bool undo)
	{
		_Step step;

		if(from.Count == 0) { return null; }

		step = from[^1];
		from.RemoveAt(from.Count - 1);

		if(undo)
		{
			for(int i = step._Edits.Count - 1; i >= 0; i--) { _Apply(step._Edits[i].Position, step._Edits[i].Inserted.Length, step._Edits[i].Removed); }
		}
		else
		{
			foreach((int Position, string Removed, string Inserted) i in step._Edits) { _Apply(i.Position, i.Removed.Length, i.Inserted); }
		}

		to.Add(step);
		_CanMerge = false;

		return (undo ? step._Before : step._After);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets a line.</summary>
	/// <param name="line">Line index.</param>
	/// <returns>Returns the text of the line without line break.</returns>
	internal string _GetLine(int line)
	{
		return _Lines[line];
	}


	/// <summary>Gets the position of a line.</summary>
	/// <param name="line">Line index.</param>
	/// <returns>Returns the position of the first character of the line.</returns>
	internal int _GetLineStart(int line)
	{
		if(line >= _ValidStarts)
		{
			if(_Starts.Count > _Lines.Count) { _Starts.RemoveRange(_Lines.Count, _Starts.Count - _Lines.Count); }

			for(int i = _ValidStarts; i <= line; i++)
			{
				int start = _Starts[i - 1] + _Lines[i - 1].Length + 1;
				if(i < _Starts.Count) { _Starts[i] = start; } else { _Starts.Add(start); }
			}
			_ValidStarts = line + 1;
		}
		return _Starts[line];
	}


	/// <summary>Gets the line at a position.</summary>
	/// <param name="position">Position.</param>
	/// <returns>Returns the line index.</returns>
	internal int _GetLineAt(int position)
	{
		int low = 0;
		int high = _Lines.Count - 1;

		_GetLineStart(high);
		while(low < high)
		{
			int middle = (low + high + 1) / 2;
			if(_Starts[middle] <= position) { low = middle; } else { high = middle - 1; }
		}
		return low;
	}


	/// <summary>Gets a part of the text.</summary>
	/// <param name="position">Position.</param>
	/// <param name="length">Number of characters.</param>
	/// <returns>Returns the text.</returns>
	internal string _GetText(int position, int length)
	{
		if(length <= 0) { return string.Empty; }

		int line = _GetLineAt(position);
		int column = position - _GetLineStart(line);
		StringBuilder rval = new(length);

		while(rval.Length < length)
		{
			string text = _Lines[line];
			int count = Math.Min(length - rval.Length, text.Length - column);

			rval.Append(text, column, count);
			if(rval.Length < length) { rval.Append('\n'); }
			line++;
			column = 0;
		}
		return rval.ToString();
	}


	/// <summary>Sets the whole text and clears the undo history.</summary>
	/// <param name="text">Text.</param>
	internal void _SetText(string text)
	{
		_UndoSteps.Clear();
		_RedoSteps.Clear();
		_CanMerge = false;
		_Grouped = false;
		_Apply(0, _Length, _Normalize(text));
	}


	/// <summary>Replaces a part of the text.</summary>
	/// <param name="position">Position.</param>
	/// <param name="length">Number of characters to remove.</param>
	/// <param name="text">Text to insert.</param>
	/// <param name="kind">Kind of the edit.</param>
	/// <param name="before">Selection before the edit.</param>
	/// <returns>Returns the position after the inserted text.</returns>
	/// <remarks>Typing is undone word by word: a step ends when a word begins after a space, when typing changes to deleting or when
	///          <see cref="_EndStep"/> has been called.</remarks>
	internal int _Replace(int position, int length, string text, _EditKind kind, (int Anchor, int Caret) before)
	{
		string removed = _GetText(position, length);
		_Step? last = ((_UndoSteps.Count > 0) ? _UndoSteps[^1] : null);
		bool merge = false;
		int rval;

		text = _Normalize(text);
		rval = position + text.Length;
		if((length <= 0) && (text.Length == 0)) { return rval; }

		if(last is not null)
		{
			if((_Groups > 0) && _Grouped)
			{
				merge = true;
			}
			else if(_CanMerge && (_Groups == 0) && (last._After.Caret == before.Caret) && (last._After.Anchor == before.Anchor))
			{
				merge = kind switch
				{
					_EditKind.WORD => (last._Kind == _EditKind.WORD),
					_EditKind.SPACE => ((last._Kind == _EditKind.WORD) || (last._Kind == _EditKind.SPACE)),
					_EditKind.DELETE => (last._Kind == _EditKind.DELETE),
					_ => false
				};
			}
		}

		if(!merge)
		{
			last = new _Step(before);
			_UndoSteps.Add(last);
			if(_UndoSteps.Count > _MAX_STEPS) { _UndoSteps.RemoveAt(0); }
		}
		last!._Edits.Add((position, removed, text));
		last._Kind = kind;
		last._After = (rval, rval);

		_RedoSteps.Clear();
		_Grouped = (_Groups > 0);
		_CanMerge = true;

		_Apply(position, length, text);
		return rval;
	}


	/// <summary>Sets the selection that is restored when the last step is redone.</summary>
	/// <param name="after">Selection.</param>
	internal void _SetAfter((int Anchor, int Caret) after)
	{
		if(_UndoSteps.Count > 0) { _UndoSteps[^1]._After = after; }
	}


	/// <summary>Begins a group of edits that are undone in one step.</summary>
	internal void _BeginGroup()
	{
		if(_Groups == 0) { _Grouped = false; }
		_Groups++;
	}


	/// <summary>Ends a group of edits.</summary>
	internal void _EndGroup()
	{
		_Groups--;
		if(_Groups == 0) { _EndStep(); }
	}


	/// <summary>Ends the current undo step, so that the next edit begins a new one.</summary>
	internal void _EndStep()
	{
		_CanMerge = false;
	}


	/// <summary>Undoes the last step.</summary>
	/// <returns>Returns the selection before the step, NULL if there is no step.</returns>
	internal (int Anchor, int Caret)? _Undo()
	{
		return _Move(_UndoSteps, _RedoSteps, true);
	}


	/// <summary>Redoes the last undone step.</summary>
	/// <returns>Returns the selection after the step, NULL if there is no step.</returns>
	internal (int Anchor, int Caret)? _Redo()
	{
		return _Move(_RedoSteps, _UndoSteps, false);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Step                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class represents an undo step.</summary>
	private sealed class _Step
	{
		/// <summary>Edits in the order they have been made.</summary>
		internal readonly List<(int Position, string Removed, string Inserted)> _Edits = new();

		/// <summary>Selection before the step.</summary>
		internal readonly (int Anchor, int Caret) _Before;

		/// <summary>Selection after the step.</summary>
		internal (int Anchor, int Caret) _After;

		/// <summary>Kind of the last edit.</summary>
		internal _EditKind _Kind = _EditKind.SINGLE;


		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="before">Selection before the step.</param>
		internal _Step((int Anchor, int Caret) before)
		{
			_Before = before;
		}
	}
}
