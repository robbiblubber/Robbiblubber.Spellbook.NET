namespace Robbiblubber.Spellbook.Controls;

using System.Text;

using Eto.Drawing;



/// <summary>This class implements a node of a <see cref="ThemedTreeView"/>.</summary>
/// <remarks><para>A node has a text and optionally an image, a detail text, a font style and a color. Optional properties are set with
///          object initializers: <c>new ThemedTreeNode("Customers", tableImage) { Detail = "dbo" }</c>.</para>
///          <para>Nodes whose children are loaded when they are expanded set <see cref="LoadOnDemand"/>; they show an expander
///          although they have no children yet. The tree view loads the children with its
///          <see cref="ThemedTreeView.NodeLoader"/> or the <see cref="ThemedTreeView.BeforeExpand"/> event.</para></remarks>
public class ThemedTreeNode
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Text.</summary>
	private string _Text;

	/// <summary>Detail text.</summary>
	private string? _Detail = null;

	/// <summary>Image.</summary>
	private Image? _Image = null;

	/// <summary>Image key.</summary>
	private string? _ImageKey = null;

	/// <summary>Image of the expanded node.</summary>
	private Image? _ExpandedImage = null;

	/// <summary>Font style.</summary>
	private FontStyle _FontStyle = FontStyle.None;

	/// <summary>Text color.</summary>
	private Color? _ForeColor = null;

	/// <summary>Determines if the children are loaded when the node is expanded.</summary>
	private bool _LoadOnDemand = false;

	/// <summary>Determines if the node shows a check box when the tree view shows check boxes.</summary>
	private bool _ShowCheckBox = true;

	/// <summary>Tree view of a root node, NULL for child nodes and nodes that are not in a tree.</summary>
	internal ThemedTreeView? _RootTree = null;

	/// <summary>Determines if the node is expanded.</summary>
	internal bool _Expanded = false;

	/// <summary>Cancellation of the running load of the children, NULL if the children are not being loaded.</summary>
	internal CancellationTokenSource? _Loading = null;

	/// <summary>Cached width of the node content, NULL if it has to be measured.</summary>
	internal float? _Width = null;

	/// <summary>Check state: TRUE, FALSE or NULL for indeterminate.</summary>
	internal bool? _Checked = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public ThemedTreeNode(): this(string.Empty)
	{}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text.</param>
	public ThemedTreeNode(string text)
	{
		_Text = (text ?? string.Empty);
		Nodes = new ThemedTreeNodeCollection(this, null);
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text.</param>
	/// <param name="image">Image.</param>
	public ThemedTreeNode(string text, Image? image): this(text)
	{
		_Image = image;
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text.</param>
	/// <param name="imageKey">Key of the image in <see cref="ThemedTreeView.Images"/>.</param>
	public ThemedTreeNode(string text, string? imageKey): this(text)
	{
		_ImageKey = imageKey;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Notifies the tree view that the node has changed.</summary>
	/// <param name="measure">Determines if the size of the node content has changed.</param>
	private void _Changed(bool measure)
	{
		if(measure) { _Width = null; }
		TreeView?._OnNodeChanged(this, measure);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the child nodes.</summary>
	public ThemedTreeNodeCollection Nodes
	{
		get;
	}


	/// <summary>Gets the parent node.</summary>
	/// <remarks>Returns NULL for root nodes and nodes that are not in a tree.</remarks>
	public ThemedTreeNode? Parent
	{
		get; internal set;
	}


	/// <summary>Gets the tree view of the node.</summary>
	/// <remarks>Returns NULL if the node is not in a tree view.</remarks>
	public ThemedTreeView? TreeView
	{
		get
		{
			ThemedTreeNode node = this;
			while(node.Parent is not null) { node = node.Parent; }

			return node._RootTree;
		}
	}


	/// <summary>Gets the level of the node.</summary>
	/// <remarks>Root nodes have the level 0.</remarks>
	public int Level
	{
		get
		{
			int rval = 0;
			for(ThemedTreeNode? i = Parent; i is not null; i = i.Parent) { rval++; }

			return rval;
		}
	}


	/// <summary>Gets the index of the node in the collection of its parent.</summary>
	/// <remarks>Returns -1 if the node is not in a collection.</remarks>
	public int Index
	{
		get
		{
			if(Parent is not null) { return Parent.Nodes.IndexOf(this); }
			return (_RootTree?.Nodes.IndexOf(this) ?? -1);
		}
	}


	/// <summary>Gets or sets the text.</summary>
	public string Text
	{
		get { return _Text; }
		set
		{
			value ??= string.Empty;
			if(value == _Text) { return; }

			_Text = value;
			_Changed(true);
		}
	}


	/// <summary>Gets or sets the detail text.</summary>
	/// <remarks>The detail text is displayed after the text in a gray color, for example a type or a count.</remarks>
	public string? Detail
	{
		get { return _Detail; }
		set
		{
			if(value == _Detail) { return; }

			_Detail = value;
			_Changed(true);
		}
	}


	/// <summary>Gets or sets the image.</summary>
	/// <remarks>Images have a size of 16 x 16. Dark themes display the dark variant of the image (see <see cref="Themes.ThemeImages"/>).</remarks>
	public Image? Image
	{
		get { return _Image; }
		set
		{
			if(value == _Image) { return; }

			_Image = value;
			_Changed(true);
		}
	}


	/// <summary>Gets or sets the key of the image in <see cref="ThemedTreeView.Images"/>.</summary>
	/// <remarks>The key is used if <see cref="Image"/> is NULL.</remarks>
	public string? ImageKey
	{
		get { return _ImageKey; }
		set
		{
			if(value == _ImageKey) { return; }

			_ImageKey = value;
			_Changed(true);
		}
	}


	/// <summary>Gets or sets the image of the expanded node.</summary>
	/// <remarks>If the image is NULL, the expanded node displays <see cref="Image"/>, for example a closed and an open folder.</remarks>
	public Image? ExpandedImage
	{
		get { return _ExpandedImage; }
		set
		{
			if(value == _ExpandedImage) { return; }

			_ExpandedImage = value;
			_Changed(true);
		}
	}


	/// <summary>Gets or sets the font style.</summary>
	public FontStyle FontStyle
	{
		get { return _FontStyle; }
		set
		{
			if(value == _FontStyle) { return; }

			_FontStyle = value;
			_Changed(true);
		}
	}


	/// <summary>Gets or sets the text color.</summary>
	/// <remarks>If the color is NULL, the text color of the tree view is used. Selected nodes use the selection colors.</remarks>
	public Color? ForeColor
	{
		get { return _ForeColor; }
		set
		{
			if(value == _ForeColor) { return; }

			_ForeColor = value;
			_Changed(false);
		}
	}


	/// <summary>Gets or sets if the children are loaded when the node is expanded.</summary>
	/// <remarks>A node that loads its children on demand shows an expander although it has no children. The flag is reset when the
	///          children have been loaded.</remarks>
	public bool LoadOnDemand
	{
		get { return _LoadOnDemand; }
		set
		{
			if(value == _LoadOnDemand) { return; }

			_LoadOnDemand = value;
			_Changed(false);
		}
	}


	/// <summary>Gets if the node has children or loads them on demand.</summary>
	public bool HasChildren
	{
		get { return ((Nodes.Count > 0) || _LoadOnDemand); }
	}


	/// <summary>Gets if the children of the node are being loaded.</summary>
	public bool IsLoading
	{
		get { return (_Loading is not null); }
	}


	/// <summary>Gets or sets if the node is expanded.</summary>
	public bool IsExpanded
	{
		get { return _Expanded; }
		set
		{
			if(value)
			{
				Expand();
			}
			else { Collapse(); }
		}
	}


	/// <summary>Gets if the node is selected.</summary>
	/// <remarks>With <see cref="ThemedTreeView.MultiSelect"/>, several nodes can be selected.</remarks>
	public bool IsSelected
	{
		get { return ((TreeView is ThemedTreeView tree) && tree._IsSelected(this)); }
	}


	/// <summary>Gets or sets the check state.</summary>
	/// <remarks><para>The state is TRUE, FALSE or NULL for indeterminate. Check boxes are shown when
	///          <see cref="ThemedTreeView.CheckBoxes"/> is set.</para>
	///          <para>With <see cref="ThemedTreeView.CascadeChecks"/>, checking a node checks or unchecks all its descendants, and a
	///          parent is indeterminate when its children have different states.</para></remarks>
	public bool? Checked
	{
		get { return _Checked; }
		set
		{
			if(TreeView is ThemedTreeView tree)
			{
				tree._SetChecked(this, value, false);
			}
			else { _Checked = value; }
		}
	}


	/// <summary>Gets or sets if the node shows a check box when the tree view shows check boxes.</summary>
	/// <remarks>The default is TRUE. Nodes without check box are not changed by <see cref="ThemedTreeView.CascadeChecks"/>.</remarks>
	public bool ShowCheckBox
	{
		get { return _ShowCheckBox; }
		set
		{
			if(value == _ShowCheckBox) { return; }

			_ShowCheckBox = value;
			_Changed(true);
		}
	}


	/// <summary>Gets or sets the tool tip of the node.</summary>
	/// <remarks>If the tool tip is NULL, nodes whose text does not fit show their text as tool tip.</remarks>
	public string? ToolTip
	{
		get; set;
	}


	/// <summary>Gets if the node is visible, that is all its parents are expanded.</summary>
	/// <remarks>A visible node may be scrolled out of view.</remarks>
	public bool IsVisible
	{
		get
		{
			if(TreeView is null) { return false; }

			for(ThemedTreeNode? i = Parent; i is not null; i = i.Parent)
			{
				if(!i._Expanded) { return false; }
			}
			return true;
		}
	}


	/// <summary>Gets or sets the name of the node.</summary>
	/// <remarks>The name identifies the node, for example in <see cref="ThemedTreeNodeCollection.Find(string, bool)"/>.</remarks>
	public string? Name
	{
		get; set;
	}


	/// <summary>Gets or sets an object with data of the node.</summary>
	public object? Tag
	{
		get; set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Expands the node.</summary>
	/// <remarks>If the node is not in a tree view, it is marked as expanded.</remarks>
	public void Expand()
	{
		if(TreeView is ThemedTreeView tree)
		{
			tree._Expand(this);
		}
		else { _Expanded = true; }
	}


	/// <summary>Collapses the node.</summary>
	public void Collapse()
	{
		if(TreeView is ThemedTreeView tree)
		{
			tree._Collapse(this);
		}
		else { _Expanded = false; }
	}


	/// <summary>Expands a collapsed node and collapses an expanded node.</summary>
	public void Toggle()
	{
		if(_Expanded)
		{
			Collapse();
		}
		else { Expand(); }
	}


	/// <summary>Expands the node and all its descendants.</summary>
	/// <remarks>Nodes that load their children on demand are expanded, but their children are not expanded after loading.</remarks>
	public void ExpandAll()
	{
		TreeView?.BeginUpdate();
		try
		{
			Expand();
			foreach(ThemedTreeNode i in Nodes) { i.ExpandAll(); }
		}
		finally { TreeView?.EndUpdate(); }
	}


	/// <summary>Collapses the node and all its descendants.</summary>
	public void CollapseAll()
	{
		TreeView?.BeginUpdate();
		try
		{
			foreach(ThemedTreeNode i in Nodes) { i.CollapseAll(); }
			Collapse();
		}
		finally { TreeView?.EndUpdate(); }
	}


	/// <summary>Expands the parents of the node and scrolls the tree view so that the node is visible.</summary>
	public void EnsureVisible()
	{
		TreeView?._EnsureVisible(this);
	}


	/// <summary>Removes the node from its tree view or parent.</summary>
	public void Remove()
	{
		if(Parent is not null)
		{
			Parent.Nodes.Remove(this);
		}
		else { _RootTree?.Nodes.Remove(this); }
	}


	/// <summary>Creates a copy of the node and its descendants.</summary>
	/// <returns>Returns a node with the same properties and copies of the child nodes; the copy is not in a tree view. The
	///          <see cref="Tag"/> is copied by reference.</returns>
	/// <remarks>The tree view uses this method to copy dragged nodes. Derived classes override it to copy their own data.</remarks>
	public virtual ThemedTreeNode Clone()
	{
		ThemedTreeNode rval = new(_Text)
		{
			_Detail = _Detail,
			_Image = _Image,
			_ImageKey = _ImageKey,
			_ExpandedImage = _ExpandedImage,
			_FontStyle = _FontStyle,
			_ForeColor = _ForeColor,
			_LoadOnDemand = (_LoadOnDemand && (Nodes.Count == 0)),
			_ShowCheckBox = _ShowCheckBox,
			_Checked = _Checked,
			_Expanded = _Expanded,
			Name = Name,
			Tag = Tag,
			ToolTip = ToolTip
		};
		foreach(ThemedTreeNode i in Nodes) { rval.Nodes.Add(i.Clone()); }

		return rval;
	}


	/// <summary>Returns the path of the node.</summary>
	/// <param name="separator">Separator between the node texts.</param>
	/// <returns>Returns the texts of the root node, all parents and the node, separated by the separator.</returns>
	public string GetPath(string separator = "/")
	{
		StringBuilder rval = new(_Text);
		for(ThemedTreeNode? i = Parent; i is not null; i = i.Parent) { rval.Insert(0, i._Text + separator); }

		return rval.ToString();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] object                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns a string representation of this instance.</summary>
	/// <returns>Returns the text of the node.</returns>
	public override string ToString()
	{
		return _Text;
	}
}
