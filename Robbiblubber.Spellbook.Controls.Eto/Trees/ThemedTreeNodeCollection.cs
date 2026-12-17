namespace Robbiblubber.Spellbook.Controls;

using System.Collections.ObjectModel;



/// <summary>This class implements the collection of the child nodes of a <see cref="ThemedTreeNode"/> or the root nodes of a
///          <see cref="ThemedTreeView"/>.</summary>
/// <remarks>A node can only be in one collection; adding a node that is already in a collection throws an exception. Changes are
///          displayed by the tree view immediately, or after <see cref="ThemedTreeView.EndUpdate"/>.</remarks>
public sealed class ThemedTreeNodeCollection: Collection<ThemedTreeNode>
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Owner node, NULL for the root nodes.</summary>
	private readonly ThemedTreeNode? _Owner;

	/// <summary>Tree view of the root nodes, NULL for child nodes.</summary>
	private readonly ThemedTreeView? _Tree;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="owner">Owner node, NULL for the root nodes.</param>
	/// <param name="tree">Tree view of the root nodes, NULL for child nodes.</param>
	internal ThemedTreeNodeCollection(ThemedTreeNode? owner, ThemedTreeView? tree): base()
	{
		_Owner = owner;
		_Tree = tree;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the tree view of the collection.</summary>
	private ThemedTreeView? _TreeView
	{
		get { return (_Tree ?? _Owner?.TreeView); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Attaches a node to the collection.</summary>
	/// <param name="node">Node.</param>
	/// <exception cref="ArgumentNullException">Thrown when the node is NULL.</exception>
	/// <exception cref="InvalidOperationException">Thrown when the node is already in a collection or would become its own
	///                                              descendant.</exception>
	private void _Attach(ThemedTreeNode node)
	{
		if(node is null) { throw new ArgumentNullException(nameof(node)); }
		if((node.Parent is not null) || (node._RootTree is not null)) { throw new InvalidOperationException("The node is already in a tree."); }

		for(ThemedTreeNode? i = _Owner; i is not null; i = i.Parent)
		{
			if(i == node) { throw new InvalidOperationException("A node cannot be added to its own descendants."); }
		}

		node.Parent = _Owner;
		node._RootTree = _Tree;
	}


	/// <summary>Detaches a node from the collection.</summary>
	/// <param name="node">Node.</param>
	private void _Detach(ThemedTreeNode node)
	{
		ThemedTreeView? tree = _TreeView;

		node.Parent = null;
		node._RootTree = null;
		tree?._OnNodeRemoved(node);
	}


	/// <summary>Notifies the tree view that the collection has changed.</summary>
	private void _Changed()
	{
		_TreeView?._OnStructureChanged(_Owner);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Adds a node with a text.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the new node.</returns>
	public ThemedTreeNode Add(string text)
	{
		ThemedTreeNode rval = new(text);
		Add(rval);

		return rval;
	}


	/// <summary>Adds nodes.</summary>
	/// <param name="nodes">Nodes.</param>
	/// <remarks>The tree view is updated once after all nodes have been added.</remarks>
	public void AddRange(IEnumerable<ThemedTreeNode> nodes)
	{
		ThemedTreeView? tree = _TreeView;

		tree?.BeginUpdate();
		try
		{
			foreach(ThemedTreeNode i in nodes) { Add(i); }
		}
		finally { tree?.EndUpdate(); }
	}


	/// <summary>Finds nodes by name.</summary>
	/// <param name="name">Name.</param>
	/// <param name="recursive">Determines if the descendants are searched as well.</param>
	/// <returns>Returns the nodes whose <see cref="ThemedTreeNode.Name"/> equals the name.</returns>
	public ThemedTreeNode[] Find(string name, bool recursive)
	{
		List<ThemedTreeNode> rval = new();

		foreach(ThemedTreeNode i in this)
		{
			if(i.Name == name) { rval.Add(i); }
			if(recursive) { rval.AddRange(i.Nodes.Find(name, true)); }
		}
		return rval.ToArray();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Collection<ThemedTreeNode>                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void InsertItem(int index, ThemedTreeNode item)
	{
		_Attach(item);
		base.InsertItem(index, item);
		_Changed();
	}


	/// <inheritdoc/>
	protected override void SetItem(int index, ThemedTreeNode item)
	{
		ThemedTreeNode old = this[index];
		if(old == item) { return; }

		_Attach(item);
		base.SetItem(index, item);
		_Detach(old);
		_Changed();
	}


	/// <inheritdoc/>
	protected override void RemoveItem(int index)
	{
		ThemedTreeNode node = this[index];

		base.RemoveItem(index);
		_Detach(node);
		_Changed();
	}


	/// <inheritdoc/>
	protected override void ClearItems()
	{
		ThemedTreeNode[] nodes = this.ToArray();

		base.ClearItems();
		foreach(ThemedTreeNode i in nodes) { _Detach(i); }
		_Changed();
	}
}
