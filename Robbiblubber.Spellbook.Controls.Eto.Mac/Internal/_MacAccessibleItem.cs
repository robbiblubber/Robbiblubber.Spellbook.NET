namespace Robbiblubber.Spellbook.Controls;

using MonoMac.CoreGraphics;
using MonoMac.Foundation;



/// <summary>This class implements the NSAccessibility object of an element of a self-drawn control.</summary>
/// <remarks>The object is kept for the key of its element, so VoiceOver keeps its position while the control rebuilds its elements.</remarks>
[Register("SpellbookAccessibleItem")]
internal sealed class _MacAccessibleItem: NSObject
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="view">View of the control.</param>
	/// <param name="element">Element.</param>
	internal _MacAccessibleItem(_MacDrawableHandler._View view, _AccessibleElement element)
	{
		_View = view;
		_Element = element;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the view of the control.</summary>
	internal _MacDrawableHandler._View _View { get; }


	/// <summary>Gets or sets the element.</summary>
	internal _AccessibleElement _Element { get; set; }


	/// <summary>Gets or sets the parent object.</summary>
	internal NSObject? _Parent { get; set; } = null;


	/// <summary>Gets or sets the objects of the child elements.</summary>
	internal NSObject[] _Children { get; set; } = Array.Empty<NSObject>();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] NSAccessibility                                                                                      //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if the object is an accessibility element.</summary>
	/// <returns>Returns <c>true</c>.</returns>
	[Export("isAccessibilityElement")]
	private bool _IsAccessibilityElement()
	{
		return true;
	}


	/// <summary>Gets the role.</summary>
	/// <returns>Returns the role.</returns>
	[Export("accessibilityRole")]
	private NSString _AccessibilityRole()
	{
		return new NSString(_MacAccessibility._GetRole(_Element));
	}


	/// <summary>Gets the subrole.</summary>
	/// <returns>Returns the subrole, NULL if the role has none.</returns>
	[Export("accessibilitySubrole")]
	private NSString? _AccessibilitySubrole()
	{
		string? rval = _MacAccessibility._GetSubrole(_Element);
		return ((rval is null) ? null : new NSString(rval));
	}


	/// <summary>Gets the description of the role.</summary>
	/// <returns>Returns the description.</returns>
	[Export("accessibilityRoleDescription")]
	private NSString? _AccessibilityRoleDescription()
	{
		return _MacAccessibility._GetRoleDescription(_Element);
	}


	/// <summary>Returns if a selector applies to the element.</summary>
	/// <param name="selector">Selector.</param>
	/// <returns>Returns <c>true</c> if the selector applies, otherwise returns <c>false</c>.</returns>
	[Export("isAccessibilitySelectorAllowed:")]
	private bool _IsAccessibilitySelectorAllowed(IntPtr selector)
	{
		return (_MacAccessibility._IsAllowed(_Element, selector) ?? true);
	}


	/// <summary>Gets the title.</summary>
	/// <returns>Returns the title, NULL if the element has none.</returns>
	[Export("accessibilityTitle")]
	private NSString? _AccessibilityTitle()
	{
		return (((_Element._Name is null) || (!_MacAccessibility._HasTitle(_Element))) ? null : new NSString(_Element._Name));
	}


	/// <summary>Gets the label.</summary>
	/// <returns>Returns the label, NULL if the element has none.</returns>
	[Export("accessibilityLabel")]
	private NSString? _AccessibilityLabel()
	{
		return (((_Element._Name is null) || _MacAccessibility._HasTitle(_Element)) ? null : new NSString(_Element._Name));
	}


	/// <summary>Gets the value.</summary>
	/// <returns>Returns the value, NULL if the element has none.</returns>
	[Export("accessibilityValue")]
	private NSObject? _AccessibilityValue()
	{
		return _MacAccessibility._GetValue(_Element);
	}


	/// <summary>Gets the help text.</summary>
	/// <returns>Returns the description of the element, NULL if it has none.</returns>
	[Export("accessibilityHelp")]
	private NSString? _AccessibilityHelp()
	{
		return ((_Element._Description is null) ? null : new NSString(_Element._Description));
	}


	/// <summary>Gets the parent object.</summary>
	/// <returns>Returns the parent object.</returns>
	[Export("accessibilityParent")]
	private NSObject? _AccessibilityParent()
	{
		return (_Parent ?? _View);
	}


	/// <summary>Gets the child objects.</summary>
	/// <returns>Returns the child objects.</returns>
	[Export("accessibilityChildren")]
	private NSArray _AccessibilityChildren()
	{
		return NSArray.FromNSObjects(_Children);
	}


	/// <summary>Gets the frame in screen coordinates.</summary>
	/// <returns>Returns the frame.</returns>
	[Export("accessibilityFrame")]
	private CGRect _AccessibilityFrame()
	{
		return _MacAccessibility._ToScreen(_View, _Element._Bounds);
	}


	/// <summary>Gets the window.</summary>
	/// <returns>Returns the window of the control.</returns>
	[Export("accessibilityWindow")]
	private NSObject? _AccessibilityWindow()
	{
		return _View.Window;
	}


	/// <summary>Gets the top-level element.</summary>
	/// <returns>Returns the window of the control.</returns>
	[Export("accessibilityTopLevelUIElement")]
	private NSObject? _AccessibilityTopLevelUIElement()
	{
		return _View.Window;
	}


	/// <summary>Returns if the element is enabled.</summary>
	/// <returns>Returns <c>true</c> if the element is enabled, otherwise returns <c>false</c>.</returns>
	[Export("isAccessibilityEnabled")]
	private bool _IsAccessibilityEnabled()
	{
		return _Element._Enabled;
	}


	/// <summary>Returns if the element has the focus.</summary>
	/// <returns>Returns <c>true</c> if the element has the focus, otherwise returns <c>false</c>.</returns>
	[Export("isAccessibilityFocused")]
	private bool _IsAccessibilityFocused()
	{
		return _Element._Focused;
	}


	/// <summary>Returns if the element is selected.</summary>
	/// <returns>Returns <c>true</c> if the element is selected, otherwise returns <c>false</c>.</returns>
	[Export("isAccessibilitySelected")]
	private bool _IsAccessibilitySelected()
	{
		return _Element._Selected;
	}


	/// <summary>Selects the element.</summary>
	/// <param name="selected">Determines if the element is selected; elements cannot be unselected.</param>
	[Export("setAccessibilitySelected:")]
	private void _SetAccessibilitySelected(bool selected)
	{
		if(selected && (!_Element._Selected)) { _Element._Select?.Invoke(); }
	}


	/// <summary>Returns if the element is expanded.</summary>
	/// <returns>Returns <c>true</c> if the element is expanded, otherwise returns <c>false</c>.</returns>
	[Export("isAccessibilityExpanded")]
	private bool _IsAccessibilityExpanded()
	{
		return (_Element._Expanded ?? false);
	}


	/// <summary>Expands or collapses the element.</summary>
	/// <param name="expanded">Determines if the element is expanded.</param>
	[Export("setAccessibilityExpanded:")]
	private void _SetAccessibilityExpanded(bool expanded)
	{
		if((_Element._Expanded is not null) && (_Element._Expanded.Value != expanded)) { _Element._Expand?.Invoke(expanded); }
	}


	/// <summary>Gets the level of a tree item.</summary>
	/// <returns>Returns the level, 0 for top-level items; the levels of the elements start at 1.</returns>
	[Export("accessibilityDisclosureLevel")]
	private nint _AccessibilityDisclosureLevel()
	{
		return Math.Max(0, _Element._Level - 1);
	}


	/// <summary>Performs the default action.</summary>
	/// <returns>Returns <c>true</c> if the element has an action, otherwise returns <c>false</c>.</returns>
	[Export("accessibilityPerformPress")]
	private bool _AccessibilityPerformPress()
	{
		return _MacAccessibility._Press(_Element);
	}


	/// <summary>Gets the element at a point.</summary>
	/// <param name="point">Point in screen coordinates.</param>
	/// <returns>Returns the deepest element that contains the point.</returns>
	[Export("accessibilityHitTest:")]
	private NSObject _AccessibilityHitTest(CGPoint point)
	{
		return _View._HitTest(this, point);
	}
}
