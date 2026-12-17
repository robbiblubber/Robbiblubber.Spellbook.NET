namespace Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This class is the base class for the nodes of the layout tree of a dock panel.</summary>
internal abstract class _DockNode
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the split that contains the node, NULL for the root node.</summary>
	internal _DockSplit? _Parent
	{
		get; set;
	} = null;
}
