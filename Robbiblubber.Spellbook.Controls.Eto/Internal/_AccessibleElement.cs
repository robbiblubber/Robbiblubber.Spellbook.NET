namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This class describes an accessible element of a self-drawn control.</summary>
/// <remarks><para>Self-drawn controls describe themselves and their items (tree nodes, tabs) with a snapshot of elements; the platform
///          libraries expose the snapshot to screen readers. A control creates a new snapshot whenever it is asked for one; elements
///          that represent the same item carry the same key, so the platform can keep its accessible objects across snapshots.</para>
///          </remarks>
internal sealed class _AccessibleElement
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="key">Object that identifies the element across snapshots.</param>
	/// <param name="role">Role.</param>
	/// <param name="name">Name.</param>
	internal _AccessibleElement(object key, _AccessibleRole role, string? name)
	{
		_Key = key;
		_Role = role;
		_Name = name;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the object that identifies the element across snapshots.</summary>
	internal object _Key { get; }


	/// <summary>Gets or sets the role.</summary>
	internal _AccessibleRole _Role { get; set; }


	/// <summary>Gets or sets the name.</summary>
	internal string? _Name { get; set; }


	/// <summary>Gets or sets the description.</summary>
	internal string? _Description { get; set; } = null;


	/// <summary>Gets or sets the value, for example the text of a combo box.</summary>
	internal string? _Value { get; set; } = null;


	/// <summary>Gets or sets if the element can be checked.</summary>
	internal bool _Checkable { get; set; } = false;


	/// <summary>Gets or sets the check state; NULL for the indeterminate state.</summary>
	internal bool? _Checked { get; set; } = false;


	/// <summary>Gets or sets the expansion state; NULL if the element cannot be expanded.</summary>
	internal bool? _Expanded { get; set; } = null;


	/// <summary>Gets or sets if the element can be selected.</summary>
	internal bool _Selectable { get; set; } = false;


	/// <summary>Gets or sets if the element is selected.</summary>
	internal bool _Selected { get; set; } = false;


	/// <summary>Gets or sets if the element has the keyboard focus.</summary>
	internal bool _Focused { get; set; } = false;


	/// <summary>Gets or sets if the element is enabled.</summary>
	internal bool _Enabled { get; set; } = true;


	/// <summary>Gets or sets if the element is visible on the screen.</summary>
	internal bool _Showing { get; set; } = true;


	/// <summary>Gets or sets the level of a tree item, starting with 1; 0 for other elements.</summary>
	internal int _Level { get; set; } = 0;


	/// <summary>Gets or sets the bounds of the element in control coordinates.</summary>
	internal RectangleF _Bounds { get; set; } = RectangleF.Empty;


	/// <summary>Gets the child elements.</summary>
	internal List<_AccessibleElement> _Children { get; } = new();


	/// <summary>Gets or sets the default action, NULL if the element has none.</summary>
	internal Action? _Invoke { get; set; } = null;


	/// <summary>Gets or sets the action that toggles the check state, NULL if the element has none.</summary>
	internal Action? _Toggle { get; set; } = null;


	/// <summary>Gets or sets the action that selects the element, NULL if the element has none.</summary>
	internal Action? _Select { get; set; } = null;


	/// <summary>Gets or sets the action that expands (TRUE) or collapses (FALSE) the element, NULL if the element has none.</summary>
	internal Action<bool>? _Expand { get; set; } = null;
}
