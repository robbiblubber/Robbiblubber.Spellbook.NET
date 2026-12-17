namespace Robbiblubber.Spellbook.Controls;

using System.Diagnostics.CodeAnalysis;



/// <summary>This class provides the texts of the commands of <see cref="EditCommandProvider"/>.</summary>
/// <remarks>The texts are English by default. An application either sets them once, for example when it loads its language:
///          <code>EditCommandTexts.Cut = "&amp;Ausschneiden";</code>
///          or connects a localization through <see cref="ControlTexts.LookUp"/>; the symbols are <c>spellbook:editcommands.</c> and the
///          lower case name of the property, for example <c>spellbook:editcommands.selectall</c>. An explicitly set text wins over the
///          localization; setting a text to NULL uses the localization or the default text again. An ampersand marks the mnemonic.
///          The texts are read when the commands of a provider are created.</remarks>
public static class EditCommandTexts
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Symbol prefix.</summary>
	private const string _PREFIX = "spellbook:editcommands";

	/// <summary>Explicitly set texts.</summary>
	private static readonly Dictionary<string, string> _Texts = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the text of the cut command.</summary>
	[AllowNull]
	public static string Cut
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Cut), "Cu&t"); }
		set { ControlTexts._Set(_Texts, nameof(Cut), value); }
	}


	/// <summary>Gets or sets the text of the copy command.</summary>
	[AllowNull]
	public static string Copy
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Copy), "&Copy"); }
		set { ControlTexts._Set(_Texts, nameof(Copy), value); }
	}


	/// <summary>Gets or sets the text of the paste command.</summary>
	[AllowNull]
	public static string Paste
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Paste), "&Paste"); }
		set { ControlTexts._Set(_Texts, nameof(Paste), value); }
	}


	/// <summary>Gets or sets the text of the delete command.</summary>
	[AllowNull]
	public static string Delete
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Delete), "&Delete"); }
		set { ControlTexts._Set(_Texts, nameof(Delete), value); }
	}


	/// <summary>Gets or sets the text of the undo command.</summary>
	[AllowNull]
	public static string Undo
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Undo), "&Undo"); }
		set { ControlTexts._Set(_Texts, nameof(Undo), value); }
	}


	/// <summary>Gets or sets the text of the redo command.</summary>
	[AllowNull]
	public static string Redo
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Redo), "&Redo"); }
		set { ControlTexts._Set(_Texts, nameof(Redo), value); }
	}


	/// <summary>Gets or sets the text of the select all command.</summary>
	[AllowNull]
	public static string SelectAll
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(SelectAll), "Select &All"); }
		set { ControlTexts._Set(_Texts, nameof(SelectAll), value); }
	}


	/// <summary>Gets or sets the text of the invert selection command.</summary>
	[AllowNull]
	public static string InvertSelection
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(InvertSelection), "&Invert Selection"); }
		set { ControlTexts._Set(_Texts, nameof(InvertSelection), value); }
	}


	/// <summary>Gets or sets the text of the clear selection command.</summary>
	[AllowNull]
	public static string ClearSelection
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(ClearSelection), "C&lear Selection"); }
		set { ControlTexts._Set(_Texts, nameof(ClearSelection), value); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the text of an edit command.</summary>
	/// <param name="command">Edit command.</param>
	/// <returns>Returns the text, with an ampersand marking the mnemonic.</returns>
	public static string Get(EditCommand command)
	{
		return command switch
		{
			EditCommand.CUT => Cut,
			EditCommand.COPY => Copy,
			EditCommand.PASTE => Paste,
			EditCommand.DELETE => Delete,
			EditCommand.UNDO => Undo,
			EditCommand.REDO => Redo,
			EditCommand.SELECT_ALL => SelectAll,
			EditCommand.INVERT_SELECTION => InvertSelection,
			EditCommand.CLEAR_SELECTION => ClearSelection,
			_ => command.ToString()
		};
	}
}
