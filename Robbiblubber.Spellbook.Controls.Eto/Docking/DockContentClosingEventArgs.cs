namespace Robbiblubber.Spellbook.Controls.Docking;

using System.ComponentModel;

using Eto.Forms;



/// <summary>This class provides data for the <see cref="DockPanel.ContentClosing"/> event.</summary>
public class DockContentClosingEventArgs: CancelEventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="content">Form.</param>
	public DockContentClosingEventArgs(Form content)
	{
		Content = content;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the form that is about to be closed.</summary>
	public Form Content
	{
		get;
	}
}
