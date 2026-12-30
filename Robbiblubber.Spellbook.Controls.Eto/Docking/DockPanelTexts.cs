namespace Robbiblubber.Spellbook.Controls.Docking;

using System.Diagnostics.CodeAnalysis;



/// <summary>This class provides the texts of the menus and buttons of <see cref="DockPanel"/>.</summary>
/// <remarks>The texts are English by default. An application either sets them once, for example when it loads its language:
///          <code>DockPanelTexts.CloseAll = "Alle schließen";</code>
///          or connects a localization through <see cref="ControlTexts.LookUp"/>; the symbols are <c>spellbook:docking.</c> and the
///          lower case name of the property, for example <c>spellbook:docking.closeall</c>. An explicitly set text wins over the
///          localization; setting a text to NULL uses the localization or the default text again. The texts are read each time a menu
///          or a tool tip is shown.</remarks>
public static class DockPanelTexts
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Symbol prefix.</summary>
	private const string _PREFIX = "spellbook:docking";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Explicitly set texts.</summary>
	private static readonly Dictionary<string, string> _Texts = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the text of the command that docks a floating or hidden pane.</summary>
	[AllowNull]
	public static string Dock
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Dock), "Dock"); }
		set { ControlTexts._Set(_Texts, nameof(Dock), value); }
	}


	/// <summary>Gets or sets the text of the command that shows a pane in a floating window.</summary>
	[AllowNull]
	public static string Float
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Float), "Float"); }
		set { ControlTexts._Set(_Texts, nameof(Float), value); }
	}


	/// <summary>Gets or sets the text of the command that docks a pane at the left edge.</summary>
	[AllowNull]
	public static string DockLeft
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(DockLeft), "Dock Left"); }
		set { ControlTexts._Set(_Texts, nameof(DockLeft), value); }
	}


	/// <summary>Gets or sets the text of the command that docks a pane at the right edge.</summary>
	[AllowNull]
	public static string DockRight
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(DockRight), "Dock Right"); }
		set { ControlTexts._Set(_Texts, nameof(DockRight), value); }
	}


	/// <summary>Gets or sets the text of the command that docks a pane at the top edge.</summary>
	[AllowNull]
	public static string DockTop
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(DockTop), "Dock Top"); }
		set { ControlTexts._Set(_Texts, nameof(DockTop), value); }
	}


	/// <summary>Gets or sets the text of the command that docks a pane at the bottom edge.</summary>
	[AllowNull]
	public static string DockBottom
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(DockBottom), "Dock Bottom"); }
		set { ControlTexts._Set(_Texts, nameof(DockBottom), value); }
	}


	/// <summary>Gets or sets the text of the command that shows a pane as document.</summary>
	[AllowNull]
	public static string DockDocument
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(DockDocument), "Dock as Document"); }
		set { ControlTexts._Set(_Texts, nameof(DockDocument), value); }
	}


	/// <summary>Gets or sets the text of the command that hides a pane at its edge.</summary>
	[AllowNull]
	public static string AutoHide
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(AutoHide), "Auto Hide"); }
		set { ControlTexts._Set(_Texts, nameof(AutoHide), value); }
	}


	/// <summary>Gets or sets the text of the command that closes a tab.</summary>
	[AllowNull]
	public static string Close
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(Close), "Close"); }
		set { ControlTexts._Set(_Texts, nameof(Close), value); }
	}


	/// <summary>Gets or sets the text of the command that closes all tabs of a group.</summary>
	[AllowNull]
	public static string CloseAll
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(CloseAll), "Close All"); }
		set { ControlTexts._Set(_Texts, nameof(CloseAll), value); }
	}


	/// <summary>Gets or sets the text of the command that closes the other tabs of a group.</summary>
	[AllowNull]
	public static string CloseOthers
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(CloseOthers), "Close Others"); }
		set { ControlTexts._Set(_Texts, nameof(CloseOthers), value); }
	}


	/// <summary>Gets or sets the text of the command that closes the tabs after a tab.</summary>
	[AllowNull]
	public static string CloseRight
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(CloseRight), "Close to the Right"); }
		set { ControlTexts._Set(_Texts, nameof(CloseRight), value); }
	}


	/// <summary>Gets or sets the text of the button that lists all tabs.</summary>
	[AllowNull]
	public static string ShowAll
	{
		get { return ControlTexts._Get(_Texts, _PREFIX, nameof(ShowAll), "Show all tabs"); }
		set { ControlTexts._Set(_Texts, nameof(ShowAll), value); }
	}
}
