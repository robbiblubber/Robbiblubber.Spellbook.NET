namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.CompilerServices;

using Eto.Forms;



/// <summary>This class provides uniform access to the text field of a control for the edit commands.</summary>
/// <remarks><para>The platform libraries provide text fields for the native controls (<see cref="_PlatformServices._GetTextField"/>),
///          so that cut, copy, paste and delete use the native implementation and become part of the native undo history. The default
///          implementation works with the Eto API of <see cref="TextBox"/> and <see cref="TextArea"/> and keeps its own undo
///          history.</para>
///          <para>Text fields are cached per control.</para></remarks>
internal abstract class _TextField
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text fields by control.</summary>
	private static readonly ConditionalWeakTable<Control, _TextField> _Fields = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the text field of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the text field, or NULL if the control has no text field.</returns>
	internal static _TextField? _Get(Control control)
	{
		_TextField? rval;

		if(_Fields.TryGetValue(control, out rval)) { return rval; }

		rval = _PlatformServices._Current._GetTextField(control);
		if((rval is null) && (control is TextControl text) && ((control is TextBox) || (control is TextArea))) { rval = new _EtoTextField(text); }

		if(rval is not null) { _Fields.AddOrUpdate(control, rval); }
		return rval;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the text.</summary>
	internal abstract string _Text
	{
		get;
	}


	/// <summary>Gets if the text is read-only.</summary>
	internal abstract bool _ReadOnly
	{
		get;
	}


	/// <summary>Gets if the field accepts only a single line.</summary>
	internal abstract bool _SingleLine
	{
		get;
	}


	/// <summary>Gets if a step can be undone.</summary>
	internal virtual bool _CanUndo
	{
		get { return false; }
	}


	/// <summary>Gets if a step can be redone.</summary>
	internal virtual bool _CanRedo
	{
		get { return false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the selection.</summary>
	/// <returns>Returns the selection start and length.</returns>
	internal abstract (int Start, int Length) _GetSelection();


	/// <summary>Sets the selection.</summary>
	/// <param name="start">Selection start.</param>
	/// <param name="length">Selection length.</param>
	internal abstract void _Select(int start, int length);


	/// <summary>Replaces the selection with a text.</summary>
	/// <param name="text">Text.</param>
	internal abstract void _Insert(string text);


	/// <summary>Gets the selected text.</summary>
	/// <returns>Returns the selected text.</returns>
	internal virtual string _GetSelectedText()
	{
		(int Start, int Length) selection = _GetSelection();
		string text = _Text;

		if((selection.Start + selection.Length) > text.Length) { return string.Empty; }
		return text.Substring(selection.Start, selection.Length);
	}


	/// <summary>Cuts the selection to the clipboard.</summary>
	internal virtual void _Cut()
	{
		if(_Clipboard._TrySetText(_GetSelectedText())) { _Insert(string.Empty); }
	}


	/// <summary>Copies the selection to the clipboard.</summary>
	internal virtual void _Copy()
	{
		_Clipboard._TrySetText(_GetSelectedText());
	}


	/// <summary>Deletes the selection.</summary>
	internal virtual void _DeleteSelection()
	{
		_Insert(string.Empty);
	}


	/// <summary>Selects the whole text.</summary>
	internal virtual void _SelectAll()
	{
		_Select(0, _Text.Length);
	}


	/// <summary>Undoes the last step.</summary>
	internal virtual void _Undo()
	{}


	/// <summary>Redoes the last undone step.</summary>
	internal virtual void _Redo()
	{}
}
