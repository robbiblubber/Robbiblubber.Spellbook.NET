namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements a color dialog in the colors of a theme.</summary>
/// <remarks><para>The dialog is used like <see cref="ColorDialog"/>: set <see cref="Color"/>, call <see cref="ShowDialog(Control?)"/>
///          and read <see cref="Color"/> when the result is <see cref="DialogResult.Ok"/>:
///          <code>ThemedColorDialog dialog = new() { Color = panel.BackgroundColor };
///if(dialog.ShowDialog(this) == DialogResult.Ok) { panel.BackgroundColor = dialog.Color; }</code></para>
///          <para>The dialog shows basic colors, custom colors, an area for saturation and value with a hue slider, number fields for
///          hue, saturation, value, red, green and blue, and the hexadecimal value, which also takes color names like <c>teal</c>.
///          With <see cref="AllowAlpha"/>, the color can be transparent: there is an alpha slider and an alpha field, and the
///          hexadecimal value has eight digits. Clicking the lower half of the preview goes back to the original color.</para>
///          <para>The custom colors are kept in <see cref="CustomColors"/>; an application that wants to keep them between sessions
///          saves and restores this property. The dialog uses the theme of its owner (see <see cref="ThemeManager.GetTheme(Control)"/>),
///          or <see cref="Theme"/> if it is set. The texts come from <see cref="ThemedColorDialogTexts"/>.</para></remarks>
public class ThemedColorDialog
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public constants                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Number of custom colors.</summary>
	public const int CUSTOM_COLOR_COUNT = _ColorDialogWindow._CUSTOM_COUNT;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Custom colors.</summary>
	private Color?[] _CustomColors = new Color?[CUSTOM_COLOR_COUNT];



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedColorDialog()
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the window of the dialog.</summary>
	/// <param name="owner">Owner window, NULL for none.</param>
	/// <returns>Returns the window.</returns>
	internal _ColorDialogWindow _CreateWindow(Window? owner)
	{
		Theme? theme = (Theme ?? ((owner is null) ? null : ThemeManager.GetTheme(owner)));

		return new _ColorDialogWindow(Color, _CustomColors, AllowAlpha, (string.IsNullOrEmpty(Title) ? null : Title), theme, (owner is not null));
	}


	/// <summary>Takes over the result of the window.</summary>
	/// <param name="window">Window.</param>
	internal void _TakeResult(_ColorDialogWindow window)
	{
		Color = window._Color;
		_CustomColors = window._CustomColors;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the color.</summary>
	/// <remarks>The default color is black.</remarks>
	public Color Color
	{
		get; set;
	} = Colors.Black;


	/// <summary>Gets or sets if the color can be transparent.</summary>
	/// <remarks>Without alpha, the dialog shows and returns the color without its transparency.</remarks>
	public bool AllowAlpha
	{
		get; set;
	} = false;


	/// <summary>Gets or sets the custom colors.</summary>
	/// <remarks>The dialog has <see cref="CUSTOM_COLOR_COUNT"/> custom colors; NULL is an empty cell. Setting fewer colors leaves the
	///          other cells empty, more colors are ignored. OK returns the custom colors as the user has left them, Cancel leaves them
	///          unchanged.</remarks>
	public Color?[] CustomColors
	{
		get { return (Color?[]) _CustomColors.Clone(); }
		set
		{
			_CustomColors = new Color?[CUSTOM_COLOR_COUNT];
			if(value is not null) { Array.Copy(value, _CustomColors, Math.Min(value.Length, CUSTOM_COLOR_COUNT)); }
		}
	}


	/// <summary>Gets or sets the title, NULL for the title from <see cref="ThemedColorDialogTexts.Title"/>.</summary>
	public string? Title
	{
		get; set;
	}


	/// <summary>Gets or sets the theme, NULL for the theme of the owner.</summary>
	public Theme? Theme
	{
		get; set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shows the dialog with the active window as owner.</summary>
	/// <returns>Returns <see cref="DialogResult.Ok"/> if the user has chosen a color, otherwise <see cref="DialogResult.Cancel"/>.</returns>
	public DialogResult ShowDialog()
	{
		return ShowDialog(null);
	}


	/// <summary>Shows the dialog.</summary>
	/// <param name="parent">Control whose window owns the dialog, NULL for the active window.</param>
	/// <returns>Returns <see cref="DialogResult.Ok"/> if the user has chosen a color, otherwise <see cref="DialogResult.Cancel"/>.</returns>
	public DialogResult ShowDialog(Control? parent)
	{
		Window? owner = ThemedMessageBox._GetOwner(parent);
		using _ColorDialogWindow window = _CreateWindow(owner);

		if(!((owner is null) ? window.ShowModal() : window.ShowModal(owner))) { return DialogResult.Cancel; }

		_TakeResult(window);
		return DialogResult.Ok;
	}
}
