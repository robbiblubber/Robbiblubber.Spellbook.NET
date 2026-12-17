namespace Robbiblubber.Spellbook.Controls.Docking;

using System.ComponentModel;

using Eto.Forms;



/// <summary>This class provides data for the <see cref="DockPanel.CanDrop"/> event.</summary>
/// <remarks>Set <see cref="CancelEventArgs.Cancel"/> to reject the drop position; the dock panel shows no preview there and ignores
///          the drop.</remarks>
public class DockDropEventArgs: CancelEventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="content">Dragged form.</param>
	/// <param name="source">Dock panel the form comes from.</param>
	/// <param name="area">Area where the form would be shown.</param>
	/// <param name="group">Forms of the tab group the form would join; empty if the form would get a group of its own.</param>
	public DockDropEventArgs(Form content, DockPanel source, DockArea area, IReadOnlyList<Form> group)
	{
		Content = content;
		Source = source;
		Area = area;
		Group = group;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Gets the dragged form.</summary>
	public Form Content
	{
		get;
	}


	/// <summary>Gets the dock panel the form comes from.</summary>
	public DockPanel Source
	{
		get;
	}


	/// <summary>Gets the area where the form would be shown.</summary>
	public DockArea Area
	{
		get;
	}


	/// <summary>Gets the forms of the tab group the form would join; empty if the form would get a group of its own.</summary>
	public IReadOnlyList<Form> Group
	{
		get;
	}
}
