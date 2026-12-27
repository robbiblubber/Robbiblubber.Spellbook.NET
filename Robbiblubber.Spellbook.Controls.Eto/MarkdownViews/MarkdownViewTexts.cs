namespace Robbiblubber.Spellbook.Controls;

using System.Diagnostics.CodeAnalysis;



/// <summary>This class provides the texts of <see cref="MarkdownView"/>.</summary>
/// <remarks>The texts are English by default. An application either sets them before the view is created, or connects a localization
///          through <see cref="ControlTexts.LookUp"/>; the symbols are <c>spellbook:markdownview.</c> and the lower case name of the
///          property, for example <c>spellbook:markdownview.copy</c>. An explicitly set text wins over the localization; setting a text
///          to NULL uses the localization or the default text again.</remarks>
public static class MarkdownViewTexts
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Symbol prefix.</summary>
	private const string _PREFIX = "spellbook:markdownview";

	/// <summary>Explicitly set texts.</summary>
	private static readonly Dictionary<string, string> _Texts = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the title of an alert.</summary>
	/// <param name="kind">Kind in upper case.</param>
	/// <returns>Returns the title.</returns>
	internal static string _GetAlert(string kind)
	{
		return kind switch
		{
			"NOTE" => Note,
			"TIP" => Tip,
			"IMPORTANT" => Important,
			"WARNING" => Warning,
			"CAUTION" => Caution,
			_ => kind
		};
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the menu item that copies the selection as text.</summary>
	[AllowNull]
	public static string Copy
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Copy), "&Copy"); }
		set { ControlTexts._Set(_Texts, nameof(Copy), value); }
	}


	/// <summary>Gets or sets the menu item that copies the selection as Markdown.</summary>
	[AllowNull]
	public static string CopyMarkdown
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(CopyMarkdown), "Copy as &Markdown"); }
		set { ControlTexts._Set(_Texts, nameof(CopyMarkdown), value); }
	}


	/// <summary>Gets or sets the menu item that selects the whole text.</summary>
	[AllowNull]
	public static string SelectAll
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(SelectAll), "Select &all"); }
		set { ControlTexts._Set(_Texts, nameof(SelectAll), value); }
	}


	/// <summary>Gets or sets the tool tip of the button that copies a code block.</summary>
	[AllowNull]
	public static string CopyCode
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(CopyCode), "Copy code"); }
		set { ControlTexts._Set(_Texts, nameof(CopyCode), value); }
	}


	/// <summary>Gets or sets the title of notes.</summary>
	[AllowNull]
	public static string Note
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Note), "Note"); }
		set { ControlTexts._Set(_Texts, nameof(Note), value); }
	}


	/// <summary>Gets or sets the title of tips.</summary>
	[AllowNull]
	public static string Tip
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Tip), "Tip"); }
		set { ControlTexts._Set(_Texts, nameof(Tip), value); }
	}


	/// <summary>Gets or sets the title of important information.</summary>
	[AllowNull]
	public static string Important
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Important), "Important"); }
		set { ControlTexts._Set(_Texts, nameof(Important), value); }
	}


	/// <summary>Gets or sets the title of warnings.</summary>
	[AllowNull]
	public static string Warning
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Warning), "Warning"); }
		set { ControlTexts._Set(_Texts, nameof(Warning), value); }
	}


	/// <summary>Gets or sets the title of cautions.</summary>
	[AllowNull]
	public static string Caution
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Caution), "Caution"); }
		set { ControlTexts._Set(_Texts, nameof(Caution), value); }
	}
}
