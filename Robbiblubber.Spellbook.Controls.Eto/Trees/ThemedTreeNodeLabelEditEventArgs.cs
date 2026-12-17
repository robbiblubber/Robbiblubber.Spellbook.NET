namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class provides arguments for the <see cref="ThemedTreeView.BeforeLabelEdit"/> and
///          <see cref="ThemedTreeView.AfterLabelEdit"/> events.</summary>
public class ThemedTreeNodeLabelEditEventArgs: ThemedTreeNodeCancelEventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="node">Node.</param>
	/// <param name="label">New text, NULL if the edit has been canceled or has not been completed yet.</param>
	public ThemedTreeNodeLabelEditEventArgs(ThemedTreeNode node, string? label): base(node)
	{
		Label = label;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the new text of the node.</summary>
	/// <remarks>The label is NULL in <see cref="ThemedTreeView.BeforeLabelEdit"/> and when the user has canceled the edit with the
	///          escape key. Setting <see cref="ThemedTreeNodeCancelEventArgs.Cancel"/> in <see cref="ThemedTreeView.AfterLabelEdit"/>
	///          keeps the old text.</remarks>
	public string? Label
	{
		get;
	}
}
