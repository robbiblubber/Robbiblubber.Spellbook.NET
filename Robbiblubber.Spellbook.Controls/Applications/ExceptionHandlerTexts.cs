namespace Robbiblubber.Spellbook.Controls;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;



/// <summary>This class provides the texts of the exception dialog of <see cref="ExceptionHandler"/>.</summary>
/// <remarks>The texts are English by default. An application either sets them or connects a localization through
///          <see cref="ControlTexts.LookUp"/>; the symbols are <c>spellbook:exception.</c> and the lower case name of the property, for
///          example <c>spellbook:exception.continue</c>. An explicitly set text wins over the localization; setting a text to NULL uses
///          the localization or the default text again. An ampersand marks the mnemonic of a button.</remarks>
[SupportedOSPlatform("windows")]
public static class ExceptionHandlerTexts
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Symbol prefix.</summary>
	private const string _PREFIX = "spellbook:exception";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Explicitly set texts.</summary>
	private static readonly Dictionary<string, string> _Texts = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the title of the exception dialog if the application has not set a caption.</summary>
	[AllowNull]
	public static string Title
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Title), "Error"); }
		set { ControlTexts._Set(_Texts, nameof(Title), value); }
	}


	/// <summary>Gets or sets the first line of the exception dialog.</summary>
	[AllowNull]
	public static string Message
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Message), "An unexpected error has occurred."); }
		set { ControlTexts._Set(_Texts, nameof(Message), value); }
	}


	/// <summary>Gets or sets the text that tells the user that the application will be closed.</summary>
	[AllowNull]
	public static string Fatal
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Fatal), "The application cannot continue and will be closed."); }
		set { ControlTexts._Set(_Texts, nameof(Fatal), value); }
	}


	/// <summary>Gets or sets the hint shown if the application can continue.</summary>
	[AllowNull]
	public static string Hint
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Hint), "You can continue working. To be on the safe side, save your work and restart the application."); }
		set { ControlTexts._Set(_Texts, nameof(Hint), value); }
	}


	/// <summary>Gets or sets the text in front of the path of the log file.</summary>
	[AllowNull]
	public static string Log
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Log), "The error has been written to the log:"); }
		set { ControlTexts._Set(_Texts, nameof(Log), value); }
	}


	/// <summary>Gets or sets the text of the button that shows or hides the details.</summary>
	[AllowNull]
	public static string Details
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Details), "&Details"); }
		set { ControlTexts._Set(_Texts, nameof(Details), value); }
	}


	/// <summary>Gets or sets the text of the button that copies the details to the clipboard.</summary>
	[AllowNull]
	public static string Copy
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Copy), "&Copy"); }
		set { ControlTexts._Set(_Texts, nameof(Copy), value); }
	}


	/// <summary>Gets or sets the text of the button that reports the error (see <see cref="ExceptionHandler.ReportRequested"/>).</summary>
	[AllowNull]
	public static string Report
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Report), "&Report Error…"); }
		set { ControlTexts._Set(_Texts, nameof(Report), value); }
	}


	/// <summary>Gets or sets the text of the button that continues the application.</summary>
	[AllowNull]
	public static string Continue
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Continue), "C&ontinue"); }
		set { ControlTexts._Set(_Texts, nameof(Continue), value); }
	}


	/// <summary>Gets or sets the text of the button that ends the application.</summary>
	[AllowNull]
	public static string Exit
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Exit), "E&xit"); }
		set { ControlTexts._Set(_Texts, nameof(Exit), value); }
	}
}
