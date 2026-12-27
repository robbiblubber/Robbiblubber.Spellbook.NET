namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class provides uniform access to the controls auto completion and signature help work with.</summary>
/// <remarks><para>The controls are text controls of Eto (<see cref="TextControl"/>) and the self-drawn <see cref="CodeEditor"/>, which
///          have no common base class with a text.</para>
///          <para>Text controls pass typed characters with their key events. The editor gets them as text input after the key
///          events, on every platform and also from input methods, so <see cref="_TextInput"/> is raised for the editor only and
///          the characters of its key events have to be ignored.</para></remarks>
internal sealed class _TextTarget
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text control, NULL if the control is an editor.</summary>
	private readonly TextControl? _TextControl;

	/// <summary>Editor, NULL if the control is a text control.</summary>
	private readonly CodeEditor? _Editor;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="control">Control.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is not supported.</exception>
	internal _TextTarget(Control control)
	{
		_Validate(control);

		_TextControl = (control as TextControl);
		_Editor = (control as CodeEditor);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Converts an event handler to the type the editor uses.</summary>
	/// <param name="handler">Event handler.</param>
	/// <returns>Returns the converted event handler. Handlers for the same method are equal, so they can be removed again.</returns>
	private static EventHandler _Convert(EventHandler<EventArgs> handler)
	{
		return handler.Method.CreateDelegate<EventHandler>(handler.Target);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Validates a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the control.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the control is neither a <see cref="TextControl"/> nor a <see cref="CodeEditor"/>.</exception>
	internal static Control _Validate(Control control)
	{
		if(control is null) { throw new ArgumentNullException(nameof(control)); }
		if((control is TextControl) || (control is CodeEditor)) { return control; }

		throw new ArgumentException("Control must be a TextBox, a TextArea, a RichTextArea or a CodeEditor.", nameof(control));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal events                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the text has changed.</summary>
	internal event EventHandler<EventArgs> _TextChanged
	{
		add
		{
			if(_Editor is not null) { _Editor.TextChanged += _Convert(value); }
			else { _TextControl!.TextChanged += value; }
		}
		remove
		{
			if(_Editor is not null) { _Editor.TextChanged -= _Convert(value); }
			else { _TextControl!.TextChanged -= value; }
		}
	}


	/// <summary>Occurs when text has been typed into an editor, before it is inserted.</summary>
	internal event EventHandler<TextInputEventArgs> _TextInput
	{
		add { if(_Editor is not null) { _Editor.TextInput += value; } }
		remove { if(_Editor is not null) { _Editor.TextInput -= value; } }
	}


	/// <summary>Occurs after an editor has been scrolled, zoomed or resized.</summary>
	internal event Action _ViewChanged
	{
		add { if(_Editor is not null) { _Editor._ViewChanged += value; } }
		remove { if(_Editor is not null) { _Editor._ViewChanged -= value; } }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the control.</summary>
	internal Control _Control
	{
		get { return ((Control?) _Editor ?? _TextControl!); }
	}


	/// <summary>Gets if the control is an editor.</summary>
	internal bool _IsEditor
	{
		get { return (_Editor is not null); }
	}


	/// <summary>Gets if an input method is composing text in an editor. The keys belong to the input method then.</summary>
	internal bool _IsComposing
	{
		get { return ((_Editor is not null) && _Editor._IsComposing); }
	}


	/// <summary>Gets if the control is a read-only editor.</summary>
	internal bool _IsReadOnlyEditor
	{
		get { return ((_Editor is not null) && _Editor.ReadOnly); }
	}


	/// <summary>Gets the text.</summary>
	internal string _Text
	{
		get { return ((_Editor is not null) ? _Editor.Text : (_TextControl!.Text ?? string.Empty)); }
	}


	/// <summary>Gets the font of the text on the screen. The font of an editor includes its zoom factor.</summary>
	internal Font _Font
	{
		get { return ((_Editor is not null) ? _Editor._DisplayFont : _TextControl!.Font); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the selection.</summary>
	/// <returns>Returns the selection start and length.</returns>
	internal (int Start, int Length) _GetSelection()
	{
		if(_Editor is not null) { return (_Editor.SelectionStart, _Editor.SelectionLength); }
		return (_TextField._Get(_TextControl!)?._GetSelection() ?? (0, 0));
	}


	/// <summary>Gets the bounds of a character.</summary>
	/// <param name="index">Character index.</param>
	/// <returns>Returns the bounds in screen coordinates, or NULL if they are not known or the character is not in the visible lines of
	///          an editor.</returns>
	internal RectangleF? _GetCharacterBounds(int index)
	{
		if(_Editor is not null) { return _Editor._GetScreenBounds(index); }
		return _PlatformServices._Current._GetCharacterBounds(_TextControl!, index);
	}


	/// <summary>Scrolls an editor so that the caret is visible.</summary>
	internal void _ScrollToCaret()
	{
		_Editor?.ScrollToCaret();
	}


	/// <summary>Replaces a part of the text and sets the caret.</summary>
	/// <param name="start">Start index.</param>
	/// <param name="length">Number of characters to replace.</param>
	/// <param name="text">Text to insert.</param>
	/// <param name="caret">Caret position in the inserted text.</param>
	/// <remarks>In an editor, the replacement is undone in one step.</remarks>
	internal void _Replace(int start, int length, string text, int caret)
	{
		if(_Editor is not null)
		{
			_Editor._ReplaceText(start, length, text, caret);
			return;
		}

		if(_TextField._Get(_TextControl!) is _TextField field)
		{
			field._Select(start, length);
			field._Insert(text);
			field._Select(start + caret, 0);
		}
		else { _TextControl!.Text = _Text.Remove(start, length).Insert(start, text); }
	}
}
