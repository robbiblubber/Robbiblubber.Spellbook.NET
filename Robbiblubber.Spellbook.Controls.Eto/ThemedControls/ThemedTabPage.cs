namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements a page of a <see cref="ThemedTabControl"/>.</summary>
/// <remarks>A page is a panel: set its <see cref="Panel.Content"/> to the controls of the page. The tab shows the <see cref="Text"/>
///          and the <see cref="Image"/> of the page; the <see cref="Control.ToolTip"/> of the page is shown for its tab.</remarks>
public class ThemedTabPage: Panel
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text.</summary>
	private string _Text = string.Empty;

	/// <summary>Image, NULL for none.</summary>
	private Image? _Image = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedTabPage()
	{}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="content">Content.</param>
	public ThemedTabPage(Control? content): this()
	{
		Content = content;
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text of the tab.</param>
	/// <param name="content">Content.</param>
	public ThemedTabPage(string text, Control? content = null): this(content)
	{
		Text = text;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the tab control that holds the page, NULL if it is not on a tab control.</summary>
	internal ThemedTabControl? _Owner
	{
		get; set;
	} = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the text of the tab.</summary>
	/// <remarks>An ampersand marks a mnemonic character and is not shown; two ampersands show one.</remarks>
	public string Text
	{
		get { return _Text; }
		set
		{
			value ??= string.Empty;
			if(value == _Text) { return; }

			_Text = value;
			_Owner?._OnPageChanged();
		}
	}


	/// <summary>Gets or sets the image of the tab.</summary>
	/// <remarks>The image is drawn in 16 by 16 pixels; images registered with <see cref="Themes.ThemeImages"/> follow the theme.</remarks>
	public Image? Image
	{
		get { return _Image; }
		set
		{
			if(value == _Image) { return; }

			_Image = value;
			_Owner?._OnPageChanged();
		}
	}
}
