namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class provides arguments for the <see cref="ThemedTreeView.NodeLoadFailed"/> event.</summary>
public class ThemedTreeNodeErrorEventArgs: ThemedTreeNodeEventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="node">Node whose children could not be loaded.</param>
	/// <param name="exception">Exception.</param>
	public ThemedTreeNodeErrorEventArgs(ThemedTreeNode node, Exception exception): base(node)
	{
		Exception = exception;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the exception.</summary>
	public Exception Exception
	{
		get;
	}
}
