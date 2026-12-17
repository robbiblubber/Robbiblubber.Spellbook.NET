namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Forms;



/// <summary>This class implements the window that shows floating panes.</summary>
/// <remarks>The window takes the title and the icon of the selected pane.</remarks>
internal sealed class _DockFloatWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Creates a new instance of this class.</summary>
	internal _DockFloatWindow()
	{
		ShowInTaskbar = false;
		Minimizable = false;
		Maximizable = true;
		Resizable = true;
	}
}
