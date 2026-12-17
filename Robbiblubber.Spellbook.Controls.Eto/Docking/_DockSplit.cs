namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Forms;



/// <summary>This class implements a node of the layout tree that divides its space between two nodes.</summary>
internal sealed class _DockSplit: _DockNode
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>First node.</summary>
	private _DockNode _FirstNode;

	/// <summary>Second node.</summary>
	private _DockNode _SecondNode;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="orientation">Orientation; <see cref="Orientation.Horizontal"/> places the nodes side by side.</param>
	/// <param name="first">First node (left or top).</param>
	/// <param name="second">Second node (right or bottom).</param>
	/// <param name="fixedPanel">Index of the node that keeps its size, -1 if the space is divided by a ratio.</param>
	/// <param name="position">Size of the fixed node in pixels, or the ratio of the first node.</param>
	internal _DockSplit(Orientation orientation, _DockNode first, _DockNode second, int fixedPanel, double position)
	{
		_Orientation = orientation;
		_FirstNode = first;
		_SecondNode = second;
		_Fixed = fixedPanel;
		_Position = position;

		first._Parent = this;
		second._Parent = this;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the orientation.</summary>
	internal Orientation _Orientation
	{
		get;
	}


	/// <summary>Gets the first node.</summary>
	internal _DockNode _First
	{
		get { return _FirstNode; }
	}


	/// <summary>Gets the second node.</summary>
	internal _DockNode _Second
	{
		get { return _SecondNode; }
	}


	/// <summary>Gets the index of the node that keeps its size, -1 if the space is divided by a ratio.</summary>
	internal int _Fixed
	{
		get;
	}


	/// <summary>Gets or sets the size of the fixed node in pixels, or the ratio of the first node.</summary>
	internal double _Position
	{
		get; set;
	}




	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Replaces a child node.</summary>
	/// <param name="node">Node to replace.</param>
	/// <param name="replacement">Replacement.</param>
	internal void _Replace(_DockNode node, _DockNode replacement)
	{
		if(node == _FirstNode)
		{
			_FirstNode = replacement;
		}
		else if(node == _SecondNode)
		{
			_SecondNode = replacement;
		}
		else { return; }

		replacement._Parent = this;
		node._Parent = null;
	}


	/// <summary>Returns the other child node.</summary>
	/// <param name="node">Child node.</param>
	/// <returns>Returns the child node that is not the given node.</returns>
	internal _DockNode _GetSibling(_DockNode node)
	{
		return ((node == _FirstNode) ? _SecondNode : _FirstNode);
	}
}
