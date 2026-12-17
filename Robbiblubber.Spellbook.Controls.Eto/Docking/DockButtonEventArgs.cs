namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Forms;



/// <summary>This class provides data for the <see cref="DockPanel.ButtonClick"/> event.</summary>
public class DockButtonEventArgs: DockContentEventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="content">Form.</param>
	/// <param name="button">Button.</param>
	public DockButtonEventArgs(Form content, DockButton button): base(content)
	{
		Button = button;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the button.</summary>
	public DockButton Button
	{
		get;
	}
}
