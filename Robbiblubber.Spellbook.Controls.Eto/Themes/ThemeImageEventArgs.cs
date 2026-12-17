namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Drawing;



/// <summary>This class provides the arguments of the <see cref="ThemeManager.ResolveImage"/> event.</summary>
public class ThemeImageEventArgs: EventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="source">Object that shows the image, for example a <see cref="Eto.Forms.ButtonMenuItem"/>.</param>
	/// <param name="original">Original image.</param>
	/// <param name="theme">Theme.</param>
	/// <param name="image">Image to show.</param>
	public ThemeImageEventArgs(object? source, Image original, Theme theme, Image image)
	{
		Source = source;
		Original = original;
		Theme = theme;
		Image = image;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the object that shows the image, for example a <see cref="Eto.Forms.ButtonMenuItem"/>.</summary>
	public object? Source
	{
		get;
	}


	/// <summary>Gets the original image.</summary>
	public Image Original
	{
		get;
	}


	/// <summary>Gets the theme.</summary>
	public Theme Theme
	{
		get;
	}


	/// <summary>Gets or sets the image to show.</summary>
	/// <remarks>The image is preset with the dark variant or the lightened copy for dark themes and with the original image for light
	///          themes. NULL shows the original image.</remarks>
	public Image? Image
	{
		get; set;
	}
}
