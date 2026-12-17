namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements the translucent window that previews the drop position while a pane is dragged.</summary>
internal sealed class _DockHint: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	internal _DockHint()
	{
		WindowStyle = WindowStyle.None;
		Resizable = false;
		Minimizable = false;
		Maximizable = false;
		ShowInTaskbar = false;
		Topmost = true;
		CanFocus = false;
		ShowActivated = false;
		Opacity = 0.35;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shows the preview.</summary>
	/// <param name="bounds">Bounds in screen coordinates.</param>
	/// <param name="color">Color.</param>
	/// <param name="owner">Owner window.</param>
	internal void _Show(RectangleF bounds, Color color, Window? owner)
	{
		Rectangle rect = Rectangle.Round(bounds);
		BackgroundColor = color;
		if(Bounds != rect) { Bounds = rect; }

		if(!Visible)
		{
			Owner = owner;
			Show();
		}
	}


	/// <summary>Hides the preview.</summary>
	internal void _Hide()
	{
		if(Visible) { Visible = false; }
	}
}
