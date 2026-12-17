namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;



/// <summary>This class describes where a dragged pane is dropped.</summary>
internal sealed class _DockTarget
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="panel">Dock panel of the target.</param>
	/// <param name="group">Target group, NULL for an edge of the dock panel.</param>
	/// <param name="side">Side of the group or of the dock panel; <see cref="DockArea.DOCUMENT"/> adds the pane to the tabs of the
	///                    group.</param>
	/// <param name="bounds">Bounds of the preview in screen coordinates.</param>
	internal _DockTarget(DockPanel panel, _DockGroup? group, DockArea side, RectangleF bounds)
	{
		_Panel = panel;
		_Group = group;
		_Side = side;
		_Bounds = bounds;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the dock panel of the target.</summary>
	internal DockPanel _Panel
	{
		get;
	}


	/// <summary>Gets the target group, NULL for an edge of the dock panel.</summary>
	internal _DockGroup? _Group
	{
		get;
	}


	/// <summary>Gets the side; <see cref="DockArea.DOCUMENT"/> adds the pane to the tabs of the group.</summary>
	internal DockArea _Side
	{
		get;
	}


	/// <summary>Gets the bounds of the preview in screen coordinates.</summary>
	internal RectangleF _Bounds
	{
		get;
	}
}
