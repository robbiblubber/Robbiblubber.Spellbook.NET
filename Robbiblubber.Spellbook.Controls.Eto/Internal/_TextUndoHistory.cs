namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.CompilerServices;

using Eto.Forms;



/// <summary>This class implements an undo history for text controls on platforms without a native one.</summary>
/// <remarks><para>The history records the changes of the text while the control has the focus or an edit command is executed. Typing
///          and deleting single characters in a row are merged into one step. A change while the control does not have the focus
///          (the application sets the text) clears the history, like setting the text of a Windows Forms text box.</para>
///          <para>The history is created when the edit commands query it for the first time, usually when the control gets the
///          focus.</para></remarks>
internal sealed class _TextUndoHistory
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Maximum number of steps.</summary>
	private const int _MAX_STEPS = 200;

	/// <summary>Maximum time in milliseconds between two changes that are merged.</summary>
	private const long _MERGE_TIME = 1500;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Histories by control.</summary>
	private static readonly ConditionalWeakTable<TextControl, _TextUndoHistory> _Histories = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text control.</summary>
	private readonly TextControl _Control;

	/// <summary>Text after the last change.</summary>
	private string _Text;

	/// <summary>Undo steps.</summary>
	private readonly List<_Step> _UndoSteps = new();

	/// <summary>Redo steps.</summary>
	private readonly List<_Step> _RedoSteps = new();

	/// <summary>Time of the last recorded change.</summary>
	private long _LastTime = 0;

	/// <summary>Determines if the history changes the text itself.</summary>
	private bool _Applying = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="control">Text control.</param>
	private _TextUndoHistory(TextControl control)
	{
		_Control = control;
		_Text = (control.Text ?? string.Empty);

		control.TextChanged += _Control_TextChanged;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static properties                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the number of edit commands being executed.</summary>
	/// <remarks>Changes while an edit command is executed are recorded even if the control does not have the focus.</remarks>
	internal static int _Executing
	{
		get; set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the history of a text control, creating it if necessary.</summary>
	/// <param name="control">Text control.</param>
	/// <returns>Returns the history.</returns>
	internal static _TextUndoHistory _Get(TextControl control)
	{
		return _Histories.GetValue(control, m => new _TextUndoHistory(m));
	}


	/// <summary>Determines the change between two texts.</summary>
	/// <param name="before">Text before the change.</param>
	/// <param name="after">Text after the change.</param>
	/// <returns>Returns the position, the removed and the inserted text.</returns>
	internal static (int Position, string Removed, string Inserted) _Diff(string before, string after)
	{
		int prefix = 0;
		int suffix = 0;
		int max = Math.Min(before.Length, after.Length);

		while((prefix < max) && (before[prefix] == after[prefix])) { prefix++; }
		while((suffix < (max - prefix)) && (before[before.Length - 1 - suffix] == after[after.Length - 1 - suffix])) { suffix++; }

		return (prefix, before.Substring(prefix, before.Length - prefix - suffix), after.Substring(prefix, after.Length - prefix - suffix));
	}


	/// <summary>Returns if a change continues the previous change, so both are undone in one step.</summary>
	/// <param name="last">Previous change.</param>
	/// <param name="position">Position of the change.</param>
	/// <param name="removed">Removed text.</param>
	/// <param name="inserted">Inserted text.</param>
	/// <returns>Returns <c>true</c> if the changes are merged, otherwise returns <c>false</c>.</returns>
	internal static bool _Continues(_Step last, int position, string removed, string inserted)
	{
		if((inserted.Length == 1) && (removed.Length == 0))
		{
			return ((last._Removed.Length == 0) && (inserted[0] != '\n') && ((last._Position + last._Inserted.Length) == position));
		}

		if((removed.Length == 1) && (inserted.Length == 0) && (last._Inserted.Length == 0))
		{
			return (((position + 1) == last._Position) || (position == last._Position));
		}

		return false;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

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
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the text of the control without recording it.</summary>
	/// <param name="text">Text.</param>
	/// <param name="start">Selection start.</param>
	/// <param name="length">Selection length.</param>
	private void _Apply(string text, int start, int length)
	{
		_Applying = true;
		try
		{
			_Control.Text = text;
			TextBoxEditAdapter._SetSelection(_Control, start, length);
		}
		finally { _Applying = false; }

		_Text = text;
		_LastTime = 0;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Undoes the last step.</summary>
	internal void _Undo()
	{
		_Step step;
		string text = (_Control.Text ?? string.Empty);

		if(_UndoSteps.Count == 0) { return; }

		step = _UndoSteps[^1];
		_UndoSteps.RemoveAt(_UndoSteps.Count - 1);
		if((step._Position + step._Inserted.Length) > text.Length) { return; }

		_Apply(text.Substring(0, step._Position) + step._Removed + text.Substring(step._Position + step._Inserted.Length), step._Position, step._Removed.Length);
		_RedoSteps.Add(step);
	}


	/// <summary>Redoes the last undone step.</summary>
	internal void _Redo()
	{
		_Step step;
		string text = (_Control.Text ?? string.Empty);

		if(_RedoSteps.Count == 0) { return; }

		step = _RedoSteps[^1];
		_RedoSteps.RemoveAt(_RedoSteps.Count - 1);
		if((step._Position + step._Removed.Length) > text.Length) { return; }

		_Apply(text.Substring(0, step._Position) + step._Inserted + text.Substring(step._Position + step._Removed.Length), step._Position + step._Inserted.Length, 0);
		_UndoSteps.Add(step);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the TextChanged event of the control.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Control_TextChanged(object? sender, EventArgs e)
	{
		string text = (_Control.Text ?? string.Empty);
		long now = Environment.TickCount64;
		(int Position, string Removed, string Inserted) change;

		if(_Applying || (text == _Text)) { return; }

		if((!_Control.HasFocus) && (_Executing == 0))
		{
			_UndoSteps.Clear();
			_RedoSteps.Clear();
			_Text = text;
			return;
		}

		change = _Diff(_Text, text);
		_Text = text;
		_RedoSteps.Clear();

		if((_UndoSteps.Count > 0) && ((now - _LastTime) <= _MERGE_TIME) && _Continues(_UndoSteps[^1], change.Position, change.Removed, change.Inserted))
		{
			_Step last = _UndoSteps[^1];

			if(change.Removed.Length == 0)
			{
				last._Inserted += change.Inserted;
			}
			else if(change.Position < last._Position)
			{
				last._Position = change.Position;
				last._Removed = (change.Removed + last._Removed);
			}
			else { last._Removed += change.Removed; }
		}
		else
		{
			_UndoSteps.Add(new _Step(change.Position, change.Removed, change.Inserted));
			if(_UndoSteps.Count > _MAX_STEPS) { _UndoSteps.RemoveAt(0); }
		}

		_LastTime = now;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Step                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class represents a step of the history.</summary>
	internal sealed class _Step
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="position">Position of the change.</param>
		/// <param name="removed">Removed text.</param>
		/// <param name="inserted">Inserted text.</param>
		internal _Step(int position, string removed, string inserted)
		{
			_Position = position;
			_Removed = removed;
			_Inserted = inserted;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// internal properties                                                                                          //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets or sets the position of the change.</summary>
		internal int _Position
		{
			get; set;
		}


		/// <summary>Gets or sets the removed text.</summary>
		internal string _Removed
		{
			get; set;
		}


		/// <summary>Gets or sets the inserted text.</summary>
		internal string _Inserted
		{
			get; set;
		}
	}
}
