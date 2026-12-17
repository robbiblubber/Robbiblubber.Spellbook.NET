namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class provides arguments for events of a <see cref="ThemedTreeView"/> that can cancel an operation on a node, for
///          example <see cref="ThemedTreeView.BeforeExpand"/>.</summary>
public class ThemedTreeNodeCancelEventArgs: ThemedTreeNodeEventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="node">Node.</param>
	public ThemedTreeNodeCancelEventArgs(ThemedTreeNode node): base(node)
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets if the operation is canceled.</summary>
	public bool Cancel
	{
		get; set;
	}
}
