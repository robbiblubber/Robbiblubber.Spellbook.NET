namespace Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This class implements a node of the layout tree that shows one or more forms in tabs.</summary>
internal sealed class _DockGroup: _DockNode
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="area">Area of the group; <see cref="DockArea.DOCUMENT"/> for document groups.</param>
	internal _DockGroup(DockArea area)
	{
		_Area = area;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the area of the group.</summary>
	internal DockArea _Area
	{
		get;
	}


	/// <summary>Gets if the group belongs to the document area.</summary>
	internal bool _IsDocument
	{
		get { return (_Area == DockArea.DOCUMENT); }
	}


	/// <summary>Gets the items of the group.</summary>
	internal List<_DockItem> _Items
	{
		get;
	} = new();


	/// <summary>Gets or sets the selected item.</summary>
	internal _DockItem? _Selected
	{
		get; set;
	} = null;


	/// <summary>Gets or sets the floating window that shows the group, NULL for groups of the layout tree.</summary>
	internal _DockFloat? _Float
	{
		get; set;
	} = null;


	/// <summary>Gets or sets the view of the group.</summary>
	internal _DockGroupView? _View
	{
		get; set;
	} = null;


	/// <summary>Gets or sets if the group is hidden at its edge and slides out on demand.</summary>
	internal bool _AutoHide
	{
		get; set;
	} = false;


	/// <summary>Gets or sets the size of the group while it slides out: the width for the left and right edge, the height for the
	///          top and bottom edge.</summary>
	internal int _HiddenSize
	{
		get; set;
	} = 0;


	/// <summary>Gets or sets the node next to which the group is restored, NULL to restore it at its edge.</summary>
	internal _DockNode? _RestoreSibling
	{
		get; set;
	} = null;


	/// <summary>Gets or sets the split that the group has been part of before it has been hidden.</summary>
	/// <remarks>Only the orientation, the order, the fixed panel and the position are used.</remarks>
	internal _DockSplit? _RestoreSplit
	{
		get; set;
	} = null;


	/// <summary>Gets if the group can be hidden at its edge.</summary>
	internal bool _CanAutoHide
	{
		get { return (!_IsDocument && (_Float is null) && (_Items.Count > 0) && _Items.All(m => m._Settings.AutoHidable)); }
	}
}
