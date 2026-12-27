namespace Robbiblubber.Spellbook.Controls;

using System.ComponentModel;



/// <summary>This class provides the arguments of the <see cref="MarkdownView.LinkClick"/> event.</summary>
/// <remarks>Set <see cref="HandledEventArgs.Handled"/> to prevent the view from opening the link itself.</remarks>
public class MarkdownLinkEventArgs: HandledEventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="url">Link target.</param>
	public MarkdownLinkEventArgs(string url)
	{
		Url = url;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the link target as it is written in the Markdown text.</summary>
	public string Url
	{
		get;
	}
}
