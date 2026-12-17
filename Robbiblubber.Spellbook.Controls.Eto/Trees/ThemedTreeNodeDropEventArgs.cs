namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;



/// <summary>This class provides arguments for the <see cref="ThemedTreeView.NodeDragOver"/> and <see cref="ThemedTreeView.NodeDrop"/>
///          events.</summary>
public class ThemedTreeNodeDropEventArgs: EventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="source">Tree view the nodes are dragged from, NULL if the data does not come from a tree view.</param>
	/// <param name="nodes">Dragged nodes, empty if the data does not come from a tree view.</param>
	/// <param name="data">Data of the drag operation.</param>
	/// <param name="target">Target node, NULL to drop at the end of the root nodes.</param>
	/// <param name="position">Drop position relative to the target node.</param>
	/// <param name="modifiers">Pressed modifier keys.</param>
	/// <param name="allowedEffects">Drag effects allowed by the source.</param>
	public ThemedTreeNodeDropEventArgs(ThemedTreeView? source, IReadOnlyList<ThemedTreeNode> nodes, DataObject data, ThemedTreeNode? target, ThemedTreeDropPosition position, Keys modifiers, DragEffects allowedEffects): base()
	{
		Source = source;
		Nodes = nodes;
		Data = data;
		Target = target;
		Position = position;
		Modifiers = modifiers;
		AllowedEffects = allowedEffects;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the tree view the nodes are dragged from.</summary>
	/// <remarks>Returns NULL if the data comes from another control or application.</remarks>
	public ThemedTreeView? Source
	{
		get;
	}


	/// <summary>Gets the dragged nodes.</summary>
	/// <remarks>The list is empty if the data comes from another control or application.</remarks>
	public IReadOnlyList<ThemedTreeNode> Nodes
	{
		get;
	}


	/// <summary>Gets the data of the drag operation.</summary>
	public DataObject Data
	{
		get;
	}


	/// <summary>Gets the target node.</summary>
	/// <remarks>Returns NULL if the nodes are dropped below the last node; then they are added to the root nodes.</remarks>
	public ThemedTreeNode? Target
	{
		get;
	}


	/// <summary>Gets the drop position relative to the target node.</summary>
	public ThemedTreeDropPosition Position
	{
		get;
	}


	/// <summary>Gets the pressed modifier keys.</summary>
	public Keys Modifiers
	{
		get;
	}


	/// <summary>Gets the drag effects allowed by the source.</summary>
	public DragEffects AllowedEffects
	{
		get;
	}


	/// <summary>Gets or sets the drag effect.</summary>
	/// <remarks>For nodes of a tree view, the tree view proposes <see cref="DragEffects.Move"/>, or <see cref="DragEffects.Copy"/> while
	///          the control key is pressed, unless the nodes would be dropped into themselves. For other data, it proposes
	///          <see cref="DragEffects.None"/>. <see cref="DragEffects.None"/> rejects the drop.</remarks>
	public DragEffects Effect
	{
		get; set;
	}


	/// <summary>Gets or sets if the event handler has handled the drop.</summary>
	/// <remarks>If the drop is not handled and the effect is <see cref="DragEffects.Move"/>, the tree view moves the nodes to the drop
	///          position. Copies have to be created by the event handler.</remarks>
	public bool Handled
	{
		get; set;
	}
}
