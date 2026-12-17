namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class displays message boxes in the colors of a theme.</summary>
/// <remarks><para>The class has the same <c>Show</c> methods as <see cref="MessageBox"/> of Eto.Forms, so a call can be changed by
///          replacing the class name: <c>ThemedMessageBox.Show(this, "Save changes?", "Editor", MessageBoxButtons.YesNoCancel,
///          MessageBoxType.Question)</c>. The message box uses the theme of its owner (see <see cref="ThemeManager.GetTheme(Control)"/>),
///          without owner the theme of the active window or of the application. It behaves like a Windows message box on every
///          platform: Esc and the close button cancel if the buttons have a cancel or OK button, Ctrl+C copies caption, text and
///          buttons, and on Windows the system sound of the message type is played. The button texts come from
///          <see cref="ThemedMessageBoxTexts"/>.</para>
///          <para>Like <see cref="MessageBox"/>, the default type is <see cref="MessageBoxType.Information"/>.</para></remarks>
public static class ThemedMessageBox
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Displays a message box.</summary>
	/// <param name="parent">Control whose window owns the message box, NULL for the active window.</param>
	/// <param name="text">Text.</param>
	/// <param name="caption">Caption.</param>
	/// <param name="buttons">Buttons.</param>
	/// <param name="type">Message type.</param>
	/// <param name="defaultButton">Default button.</param>
	/// <returns>Returns the result.</returns>
	private static DialogResult _Show(Control? parent, string? text, string? caption, MessageBoxButtons buttons, MessageBoxType type, MessageBoxDefaultButton defaultButton)
	{
		Window? owner = _GetOwner(parent);
		using _MessageBoxWindow window = _CreateWindow(owner, text, caption, buttons, type, defaultButton);

		return ((owner is null) ? window.ShowModal() : window.ShowModal(owner));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the window that owns a dialog.</summary>
	/// <param name="parent">Control, NULL for the active window.</param>
	/// <returns>Returns the window of the control, the active window or the main form; NULL if there is none.</returns>
	internal static Window? _GetOwner(Control? parent)
	{
		if(parent is not null) { return ((parent as Window) ?? parent.ParentWindow); }

		Application? app = Application.Instance;
		if(app is null) { return null; }

		try
		{
			Window[] windows = app.Windows.Where(m => m.Visible).ToArray();
			return (windows.LastOrDefault(m => m.HasFocus) ?? app.MainForm ?? windows.LastOrDefault());
		}
		catch(Exception) { return app.MainForm; }
	}


	/// <summary>Creates the window of a message box.</summary>
	/// <param name="owner">Owner window, NULL for none.</param>
	/// <param name="text">Text.</param>
	/// <param name="caption">Caption.</param>
	/// <param name="buttons">Buttons.</param>
	/// <param name="type">Message type.</param>
	/// <param name="defaultButton">Default button.</param>
	/// <returns>Returns the window.</returns>
	internal static _MessageBoxWindow _CreateWindow(Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxType type, MessageBoxDefaultButton defaultButton)
	{
		Theme? theme = ((owner is null) ? null : ThemeManager.GetTheme(owner));
		return new _MessageBoxWindow((text ?? string.Empty), (caption ?? string.Empty), buttons, type, defaultButton, theme, (owner is not null));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Displays a message box in the colors of the theme.</summary>
	/// <param name="text">The text to display in the message box.</param>
	/// <param name="type">The type of the message, which determines the icon.</param>
	/// <returns>Returns the result of the button that the user has clicked.</returns>
	public static DialogResult Show(string? text, MessageBoxType type = MessageBoxType.Information)
	{
		return _Show(null, text, null, MessageBoxButtons.OK, type, MessageBoxDefaultButton.Default);
	}


	/// <summary>Displays a message box in the colors of the theme.</summary>
	/// <param name="text">The text to display in the message box.</param>
	/// <param name="caption">The text to display in the title bar of the message box.</param>
	/// <param name="type">The type of the message, which determines the icon.</param>
	/// <returns>Returns the result of the button that the user has clicked.</returns>
	public static DialogResult Show(string? text, string? caption, MessageBoxType type = MessageBoxType.Information)
	{
		return _Show(null, text, caption, MessageBoxButtons.OK, type, MessageBoxDefaultButton.Default);
	}


	/// <summary>Displays a message box in the colors of the theme.</summary>
	/// <param name="parent">The control whose window owns the message box; its theme is used.</param>
	/// <param name="text">The text to display in the message box.</param>
	/// <param name="type">The type of the message, which determines the icon.</param>
	/// <returns>Returns the result of the button that the user has clicked.</returns>
	public static DialogResult Show(Control parent, string? text, MessageBoxType type = MessageBoxType.Information)
	{
		return _Show(parent, text, null, MessageBoxButtons.OK, type, MessageBoxDefaultButton.Default);
	}


	/// <summary>Displays a message box in the colors of the theme.</summary>
	/// <param name="parent">The control whose window owns the message box; its theme is used.</param>
	/// <param name="text">The text to display in the message box.</param>
	/// <param name="caption">The text to display in the title bar of the message box.</param>
	/// <param name="type">The type of the message, which determines the icon.</param>
	/// <returns>Returns the result of the button that the user has clicked.</returns>
	public static DialogResult Show(Control parent, string? text, string? caption, MessageBoxType type = MessageBoxType.Information)
	{
		return _Show(parent, text, caption, MessageBoxButtons.OK, type, MessageBoxDefaultButton.Default);
	}


	/// <summary>Displays a message box in the colors of the theme.</summary>
	/// <param name="text">The text to display in the message box.</param>
	/// <param name="buttons">The buttons to display in the message box.</param>
	/// <param name="type">The type of the message, which determines the icon.</param>
	/// <param name="defaultButton">The default button of the message box.</param>
	/// <returns>Returns the result of the button that the user has clicked.</returns>
	public static DialogResult Show(string? text, MessageBoxButtons buttons, MessageBoxType type = MessageBoxType.Information, MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Default)
	{
		return _Show(null, text, null, buttons, type, defaultButton);
	}


	/// <summary>Displays a message box in the colors of the theme.</summary>
	/// <param name="text">The text to display in the message box.</param>
	/// <param name="caption">The text to display in the title bar of the message box.</param>
	/// <param name="buttons">The buttons to display in the message box.</param>
	/// <param name="type">The type of the message, which determines the icon.</param>
	/// <param name="defaultButton">The default button of the message box.</param>
	/// <returns>Returns the result of the button that the user has clicked.</returns>
	public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxType type = MessageBoxType.Information, MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Default)
	{
		return _Show(null, text, caption, buttons, type, defaultButton);
	}


	/// <summary>Displays a message box in the colors of the theme.</summary>
	/// <param name="parent">The control whose window owns the message box; its theme is used.</param>
	/// <param name="text">The text to display in the message box.</param>
	/// <param name="buttons">The buttons to display in the message box.</param>
	/// <param name="type">The type of the message, which determines the icon.</param>
	/// <param name="defaultButton">The default button of the message box.</param>
	/// <returns>Returns the result of the button that the user has clicked.</returns>
	public static DialogResult Show(Control parent, string? text, MessageBoxButtons buttons, MessageBoxType type = MessageBoxType.Information, MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Default)
	{
		return _Show(parent, text, null, buttons, type, defaultButton);
	}


	/// <summary>Displays a message box in the colors of the theme.</summary>
	/// <param name="parent">The control whose window owns the message box; its theme is used.</param>
	/// <param name="text">The text to display in the message box.</param>
	/// <param name="caption">The text to display in the title bar of the message box.</param>
	/// <param name="buttons">The buttons to display in the message box.</param>
	/// <param name="type">The type of the message, which determines the icon.</param>
	/// <param name="defaultButton">The default button of the message box.</param>
	/// <returns>Returns the result of the button that the user has clicked.</returns>
	public static DialogResult Show(Control parent, string? text, string? caption, MessageBoxButtons buttons, MessageBoxType type = MessageBoxType.Information, MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Default)
	{
		return _Show(parent, text, caption, buttons, type, defaultButton);
	}
}
