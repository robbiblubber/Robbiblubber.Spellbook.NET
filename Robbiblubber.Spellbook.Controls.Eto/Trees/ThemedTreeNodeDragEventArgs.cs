namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class provides arguments for the <see cref="ThemedTreeView.NodeDrag"/> event.</summary>
public class ThemedTreeNodeDragEventArgs: EventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="nodes">Dragged nodes.</param>
	/// <param name="data">Data of the drag operation.</param>
	public ThemedTreeNodeDragEventArgs(IReadOnlyList<ThemedTreeNode> nodes, DataObject data): base()
	{
		Nodes = nodes;
		Data = data;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the dragged nodes.</summary>
	/// <remarks>The nodes are the selected nodes in tree order; descendants of selected nodes are not included.</remarks>
	public IReadOnlyList<ThemedTreeNode> Nodes
	{
		get;
	}


	/// <summary>Gets the data of the drag operation.</summary>
	/// <remarks>The data contains the node texts as text. The event handler can add data for other controls and applications, for
	///          example file names.</remarks>
	public DataObject Data
	{
		get;
	}


	/// <summary>Gets or sets the allowed drag effects.</summary>
	/// <remarks>The default is <see cref="DragEffects.Move"/> and <see cref="DragEffects.Copy"/>.</remarks>
	public DragEffects AllowedEffects
	{
		get; set;
	} = DragEffects.Move | DragEffects.Copy;


	/// <summary>Gets or sets if the drag operation is canceled.</summary>
	public bool Cancel
	{
		get; set;
	}
}
