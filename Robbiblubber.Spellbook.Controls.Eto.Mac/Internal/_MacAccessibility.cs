namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.InteropServices;

using Eto.Drawing;

using MonoMac.AppKit;
using MonoMac.CoreGraphics;
using MonoMac.Foundation;
using MonoMac.ObjCRuntime;



/// <summary>This class provides the NSAccessibility helpers of the macOS platform library.</summary>
internal static class _MacAccessibility
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Path of the AppKit framework.</summary>
	private const string _APPKIT = "/System/Library/Frameworks/AppKit.framework/AppKit";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Posts an accessibility notification.</summary>
	/// <param name="element">Element.</param>
	/// <param name="notification">Notification.</param>
	[DllImport(_APPKIT, EntryPoint = "NSAccessibilityPostNotification")]
	private static extern void _PostNotification(IntPtr element, IntPtr notification);


	/// <summary>Gets the localized description of a role.</summary>
	/// <param name="role">Role.</param>
	/// <param name="subrole">Subrole, <see cref="IntPtr.Zero"/> if there is none.</param>
	/// <returns>Returns the description.</returns>
	[DllImport(_APPKIT, EntryPoint = "NSAccessibilityRoleDescription")]
	private static extern IntPtr _RoleDescription(IntPtr role, IntPtr subrole);


	/// <summary>Plays the alert sound.</summary>
	[DllImport(_APPKIT, EntryPoint = "NSBeep")]
	private static extern void _NSBeep();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Plays the alert sound.</summary>
	internal static void _Beep()
	{
		try
		{
			_NSBeep();
		}
		catch(Exception ex) when ((ex is DllNotFoundException) || (ex is EntryPointNotFoundException)) {}
	}


	/// <summary>Posts an accessibility notification.</summary>
	/// <param name="element">Element.</param>
	/// <param name="notification">Notification name, for example <c>AXValueChanged</c>.</param>
	internal static void _Post(NSObject element, string notification)
	{
		try
		{
			using NSString name = new(notification);
			_PostNotification(element.Handle, name.Handle);
		}
		catch(Exception ex) when ((ex is DllNotFoundException) || (ex is EntryPointNotFoundException)) {}
	}


	/// <summary>Sets an accessibility property of a native view if the view supports it.</summary>
	/// <param name="view">View.</param>
	/// <param name="selector">Setter selector, for example <c>setAccessibilityLabel:</c>.</param>
	/// <param name="value">Value, NULL to remove it.</param>
	internal static void _Set(NSView view, string selector, NSObject? value)
	{
		Selector sel = new(selector);
		if(!view.RespondsToSelector(sel)) { return; }

		Messaging.void_objc_msgSend_IntPtr(view.Handle, sel.Handle, ((value is null) ? IntPtr.Zero : value.Handle));
	}


	/// <summary>Gets the NSAccessibility role of an element.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns the role.</returns>
	internal static string _GetRole(_AccessibleElement element)
	{
		return element._Role switch
		{
			_AccessibleRole.BUTTON => "AXButton",
			_AccessibleRole.CHECK_BOX => "AXCheckBox",
			_AccessibleRole.RADIO_BUTTON => "AXRadioButton",
			_AccessibleRole.SWITCH => "AXCheckBox",
			_AccessibleRole.COMBO_BOX => "AXPopUpButton",
			_AccessibleRole.TREE => "AXOutline",
			_AccessibleRole.TREE_ITEM => "AXRow",
			_AccessibleRole.TAB_LIST => "AXTabGroup",
			_AccessibleRole.TAB => "AXRadioButton",
			_AccessibleRole.PROGRESS_BAR => "AXProgressIndicator",
			_AccessibleRole.LEVEL_BAR => "AXLevelIndicator",
			_AccessibleRole.SLIDER => "AXSlider",
			_AccessibleRole.LIST => "AXList",
			_AccessibleRole.LIST_ITEM => "AXCell",
			_ => "AXGroup"
		};
	}


	/// <summary>Gets the NSAccessibility subrole of an element.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns the subrole, NULL if the role has none.</returns>
	internal static string? _GetSubrole(_AccessibleElement element)
	{
		return element._Role switch
		{
			_AccessibleRole.SWITCH => "AXSwitch",
			_AccessibleRole.TREE_ITEM => "AXOutlineRow",
			_AccessibleRole.TAB => "AXTabButton",
			_ => null
		};
	}


	/// <summary>Gets the localized description of the role of an element.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns the description, NULL if it cannot be determined.</returns>
	internal static NSString? _GetRoleDescription(_AccessibleElement element)
	{
		try
		{
			using NSString role = new(_GetRole(element));
			string? subrole = _GetSubrole(element);
			using NSString? sub = ((subrole is null) ? null : new NSString(subrole));

			return Runtime.GetNSObject<NSString>(_RoleDescription(role.Handle, (sub?.Handle ?? IntPtr.Zero)));
		}
		catch(Exception ex) when ((ex is DllNotFoundException) || (ex is EntryPointNotFoundException)) { return null; }
	}


	/// <summary>Returns if the name of an element is its title, which macOS reads from visible text, rather than its label.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns <c>true</c> if the name is the title, otherwise returns <c>false</c>.</returns>
	internal static bool _HasTitle(_AccessibleElement element)
	{
		return element._Role switch
		{
			_AccessibleRole.BUTTON or _AccessibleRole.CHECK_BOX or _AccessibleRole.RADIO_BUTTON or _AccessibleRole.SWITCH or _AccessibleRole.TAB => true,
			_ => false
		};
	}


	/// <summary>Returns if an NSAccessibility selector applies to an element.</summary>
	/// <param name="element">Element.</param>
	/// <param name="selector">Selector.</param>
	/// <returns>Returns <c>true</c> or <c>false</c> for the selectors of the elements, NULL for other selectors.</returns>
	internal static bool? _IsAllowed(_AccessibleElement element, IntPtr selector)
	{
		string name = new Selector(selector).Name;

		return name switch
		{
			"accessibilityTitle" => _HasTitle(element),
			"accessibilityLabel" => !_HasTitle(element),
			"accessibilityPerformPress" => ((element._Invoke is not null) || (element._Toggle is not null) || (element._Select is not null) ||
											((element._Expand is not null) && (element._Expanded is not null))),
			"isAccessibilityExpanded" or "setAccessibilityExpanded:" => (element._Expanded is not null),
			"accessibilityDisclosureLevel" => (element._Role == _AccessibleRole.TREE_ITEM),
			"isAccessibilitySelected" or "setAccessibilitySelected:" => (element._Selectable || (element._Role == _AccessibleRole.TAB) ||
																		  (element._Role == _AccessibleRole.TREE_ITEM) || (element._Role == _AccessibleRole.LIST_ITEM)),
			_ => null
		};
	}


	/// <summary>Gets the NSAccessibility value of an element.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns the value, NULL if the element has none.</returns>
	/// <remarks>Check boxes, radio buttons, switches and tabs have a number (0 unchecked, 1 checked, 2 mixed), other elements their value
	///          text.</remarks>
	internal static NSObject? _GetValue(_AccessibleElement element)
	{
		if(element._Checkable || (element._Role == _AccessibleRole.TAB) || (element._Role == _AccessibleRole.RADIO_BUTTON))
		{
			bool? on = ((element._Role == _AccessibleRole.TAB) ? element._Selected : element._Checked);
			return NSNumber.FromInt32((on is null) ? 2 : (on.Value ? 1 : 0));
		}

		return ((element._Value is null) ? null : new NSString(element._Value));
	}


	/// <summary>Converts a rectangle of a view to screen coordinates.</summary>
	/// <param name="view">View.</param>
	/// <param name="bounds">Rectangle in the coordinates of the Eto control (origin at the top left).</param>
	/// <returns>Returns the rectangle in screen coordinates.</returns>
	internal static CGRect _ToScreen(NSView view, RectangleF bounds)
	{
		double y = (view.IsFlipped ? bounds.Y : (view.Bounds.Height - bounds.Y - bounds.Height));
		CGRect rect = new(bounds.X, y, bounds.Width, bounds.Height);

		rect = view.ConvertRectToView(rect, null);
		return (view.Window?.ConvertRectToScreen(rect) ?? rect);
	}


	/// <summary>Performs the default action of an element.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns <c>true</c> if the element has an action, otherwise returns <c>false</c>.</returns>
	internal static bool _Press(_AccessibleElement element)
	{
		Action? action = (element._Invoke ?? element._Toggle ?? element._Select);
		if(action is null)
		{
			if((element._Expand is null) || (element._Expanded is null)) { return false; }
			action = () => element._Expand(!element._Expanded.Value);
		}

		action();
		return true;
	}
}
