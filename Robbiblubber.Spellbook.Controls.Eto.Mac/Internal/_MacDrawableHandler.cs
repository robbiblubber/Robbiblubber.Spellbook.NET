namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;
using Eto.Mac.Forms.Controls;

using MonoMac.CoreGraphics;
using MonoMac.Foundation;
using MonoMac.ObjCRuntime;



/// <summary>This class implements the drawable handler for self-drawn controls on macOS.</summary>
/// <remarks><para>The Eto handler enables its control in <see cref="DrawableHandler.Create()"/>, which reads the enabled state of the
///          parent of the widget; self-drawn controls create their handler before the widget exists, so the handler ignores the enabled
///          state until it is attached to its widget. Controls are enabled by default.</para>
///          <para>The view of the handler implements NSAccessibility for controls that implement <see cref="_IAccessibleControl"/>;
///          the elements of the control are <see cref="_MacAccessibleItem"/> objects.</para></remarks>
internal sealed class _MacDrawableHandler: DrawableHandler
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Replaces the view created by <see cref="DrawableHandler.Create()"/> with an accessible view.</summary>
	/// <remarks>The method is called before the handler is initialized.</remarks>
	internal void _UseAccessibleView()
	{
		EtoDrawableView old = Control;

		Control = new _View() { Handler = this };
		old.Dispose();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] DrawableHandler                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets if the control is enabled.</summary>
	public override bool Enabled
	{
		get { return ((Widget is null) || base.Enabled); }
		set
		{
			if(Widget is not null) { base.Enabled = value; }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _View                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements the view of a self-drawn control.</summary>
	[Register("SpellbookAccessibleDrawableView")]
	internal sealed class _View: EtoDrawableView
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private members                                                                                              //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Root element, NULL if the elements have not been read.</summary>
		private _AccessibleElement? _Root = null;

		/// <summary>Objects of the elements by their keys.</summary>
		private Dictionary<object, _MacAccessibleItem> _Items = new();

		/// <summary>Objects of the top-level elements.</summary>
		private NSObject[] _Children = Array.Empty<NSObject>();

		/// <summary>Last reported state of the elements by their keys.</summary>
		private Dictionary<object, string> _States = new();

		/// <summary>Key of the focused element, NULL if no element has the focus.</summary>
		private object? _FocusedKey = null;

		/// <summary>Determines if a refresh has been scheduled.</summary>
		private bool _Scheduled = false;



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		public _View()
		{}


		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="handle">Native handle.</param>
		public _View(nint handle): base(handle)
		{}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private static methods                                                                                       //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets a text that describes the reported state of an element.</summary>
		/// <param name="element">Element.</param>
		/// <returns>Returns the state text.</returns>
		private static string _GetState(_AccessibleElement element)
		{
			return string.Join("\u001f", element._Name, element._Description, element._Value, element._Checked, element._Expanded, element._Selected, element._Enabled,
							   element._Children.Count);
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private methods                                                                                              //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the control.</summary>
		/// <returns>Returns the control, NULL if it does not implement <see cref="_IAccessibleControl"/>.</returns>
		private _IAccessibleControl? _GetControl()
		{
			return ((Handler as DrawableHandler)?.Widget as _IAccessibleControl);
		}


		/// <summary>Creates or reuses the objects of elements.</summary>
		/// <param name="elements">Elements.</param>
		/// <param name="parent">Parent object, NULL for top-level elements.</param>
		/// <param name="old">Objects of the last refresh.</param>
		/// <returns>Returns the objects.</returns>
		private NSObject[] _Wrap(List<_AccessibleElement> elements, _MacAccessibleItem? parent, Dictionary<object, _MacAccessibleItem> old)
		{
			NSObject[] rval = new NSObject[elements.Count];

			for(int i = 0; i < elements.Count; i++)
			{
				_AccessibleElement element = elements[i];
				if(!old.TryGetValue(element._Key, out _MacAccessibleItem? item)) { item = new _MacAccessibleItem(this, element); }

				item._Element = element;
				item._Parent = parent;
				_Items[element._Key] = item;
				item._Children = _Wrap(element._Children, item, old);
				rval[i] = item;
			}

			return rval;
		}


		/// <summary>Reads the elements of the control.</summary>
		/// <param name="notify">Determines if changes are posted to the assistive technology.</param>
		private void _Refresh(bool notify)
		{
			if(_GetControl() is not _IAccessibleControl control) { return; }

			Dictionary<object, _MacAccessibleItem> old = _Items;
			_Items = new();
			_Root = control._GetAccessibleElement();
			_Children = _Wrap(_Root._Children, null, old);

			Dictionary<object, string> states = new();
			object? focused = null;
			bool layout = (old.Count != _Items.Count);

			foreach(KeyValuePair<object, _MacAccessibleItem> i in _Items)
			{
				string state = _GetState(i.Value._Element);
				states[i.Key] = state;
				if(i.Value._Element._Focused) { focused = i.Key; }

				if(!notify) { continue; }
				if(!_States.TryGetValue(i.Key, out string? last)) { layout = true; }
				else if(last != state) { _MacAccessibility._Post(i.Value, "AXValueChanged"); }
			}

			string rootState = _GetState(_Root);
			if(notify && _States.TryGetValue(this, out string? lastRoot) && (lastRoot != rootState)) { _MacAccessibility._Post(this, "AXValueChanged"); }
			states[this] = rootState;

			if(notify && layout) { _MacAccessibility._Post(this, "AXLayoutChanged"); }
			if(notify && (focused is not null) && (!Equals(focused, _FocusedKey)) && _Items.TryGetValue(focused, out _MacAccessibleItem? item))
			{
				_MacAccessibility._Post(item, "AXFocusedUIElementChanged");
			}

			_States = states;
			_FocusedKey = focused;
		}


		/// <summary>Gets the root element, reading it if necessary.</summary>
		/// <returns>Returns the root element, NULL if the control does not implement <see cref="_IAccessibleControl"/>.</returns>
		private _AccessibleElement? _GetRoot()
		{
			if(_Root is null) { _Refresh(false); }
			return _Root;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// internal methods                                                                                             //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Marks the elements as outdated and schedules a refresh.</summary>
		internal void _Invalidate()
		{
			if(_Scheduled) { return; }

			_Scheduled = true;
			Application.Instance.AsyncInvoke(() =>
			{
				_Scheduled = false;
				_Refresh(true);
			});
		}


		/// <summary>Gets the element at a point.</summary>
		/// <param name="start">Object whose elements are searched.</param>
		/// <param name="point">Point in screen coordinates.</param>
		/// <returns>Returns the deepest object that contains the point.</returns>
		internal NSObject _HitTest(NSObject start, CGPoint point)
		{
			NSObject[] children = ((start is _MacAccessibleItem item) ? item._Children : _Children);

			foreach(NSObject i in children)
			{
				if((i is _MacAccessibleItem child) && child._Element._Showing && _MacAccessibility._ToScreen(this, child._Element._Bounds).Contains(point)) { return _HitTest(child, point); }
			}

			return start;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [interface] NSAccessibility                                                                                  //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Returns if the view is an accessibility element.</summary>
		/// <returns>Returns <c>true</c> if the control implements <see cref="_IAccessibleControl"/>.</returns>
		[Export("isAccessibilityElement")]
		private bool _IsAccessibilityElement()
		{
			return (_GetControl() is not null);
		}


		/// <summary>Gets the role.</summary>
		/// <returns>Returns the role.</returns>
		[Export("accessibilityRole")]
		private NSString _AccessibilityRole()
		{
			return new NSString((_GetRoot() is _AccessibleElement root) ? _MacAccessibility._GetRole(root) : "AXGroup");
		}


		/// <summary>Gets the subrole.</summary>
		/// <returns>Returns the subrole, NULL if the role has none.</returns>
		[Export("accessibilitySubrole")]
		private NSString? _AccessibilitySubrole()
		{
			string? rval = ((_GetRoot() is _AccessibleElement root) ? _MacAccessibility._GetSubrole(root) : null);
			return ((rval is null) ? null : new NSString(rval));
		}


		/// <summary>Gets the description of the role.</summary>
		/// <returns>Returns the description.</returns>
		[Export("accessibilityRoleDescription")]
		private NSString? _AccessibilityRoleDescription()
		{
			return ((_GetRoot() is _AccessibleElement root) ? _MacAccessibility._GetRoleDescription(root) : null);
		}


		/// <summary>Returns if a selector applies to the control.</summary>
		/// <param name="selector">Selector.</param>
		/// <returns>Returns <c>true</c> if the selector applies, otherwise returns <c>false</c>.</returns>
		[Export("isAccessibilitySelectorAllowed:")]
		private bool _IsAccessibilitySelectorAllowed(IntPtr selector)
		{
			if((_GetRoot() is _AccessibleElement root) && (_MacAccessibility._IsAllowed(root, selector) is bool rval)) { return rval; }
			return Messaging.bool_objc_msgSendSuper_IntPtr(SuperHandle, Selector.GetHandle("isAccessibilitySelectorAllowed:"), selector);
		}


		/// <summary>Gets the title.</summary>
		/// <returns>Returns the title, NULL if the control has none.</returns>
		[Export("accessibilityTitle")]
		private NSString? _AccessibilityTitle()
		{
			_AccessibleElement? root = _GetRoot();
			return (((root?._Name is null) || (!_MacAccessibility._HasTitle(root))) ? null : new NSString(root._Name));
		}


		/// <summary>Gets the label.</summary>
		/// <returns>Returns the label, NULL if the control has none.</returns>
		[Export("accessibilityLabel")]
		private NSString? _AccessibilityLabel()
		{
			_AccessibleElement? root = _GetRoot();
			return (((root?._Name is null) || _MacAccessibility._HasTitle(root)) ? null : new NSString(root._Name));
		}


		/// <summary>Gets the value.</summary>
		/// <returns>Returns the value, NULL if the control has none.</returns>
		[Export("accessibilityValue")]
		private NSObject? _AccessibilityValue()
		{
			return ((_GetRoot() is _AccessibleElement root) ? _MacAccessibility._GetValue(root) : null);
		}


		/// <summary>Gets the help text.</summary>
		/// <returns>Returns the description of the control, NULL if it has none.</returns>
		[Export("accessibilityHelp")]
		private NSString? _AccessibilityHelp()
		{
			string? rval = _GetRoot()?._Description;
			return ((rval is null) ? null : new NSString(rval));
		}


		/// <summary>Gets the child objects.</summary>
		/// <returns>Returns the objects of the subviews and of the top-level elements.</returns>
		[Export("accessibilityChildren")]
		private NSArray _AccessibilityChildren()
		{
			_Refresh(false);

			IntPtr native = Messaging.IntPtr_objc_msgSendSuper(SuperHandle, Selector.GetHandle("accessibilityChildren"));
			NSObject[] views = ((native == IntPtr.Zero) ? Array.Empty<NSObject>() : NSArray.ArrayFromHandle<NSObject>(native));

			return NSArray.FromNSObjects(views.Concat(_Children).ToArray());
		}


		/// <summary>Returns if the control is enabled.</summary>
		/// <returns>Returns <c>true</c> if the control is enabled, otherwise returns <c>false</c>.</returns>
		[Export("isAccessibilityEnabled")]
		private bool _IsAccessibilityEnabled()
		{
			return (_GetRoot()?._Enabled ?? true);
		}


		/// <summary>Returns if the control is expanded.</summary>
		/// <returns>Returns <c>true</c> if the control is expanded, otherwise returns <c>false</c>.</returns>
		[Export("isAccessibilityExpanded")]
		private bool _IsAccessibilityExpanded()
		{
			return (_GetRoot()?._Expanded ?? false);
		}


		/// <summary>Performs the default action.</summary>
		/// <returns>Returns <c>true</c> if the control has an action, otherwise returns <c>false</c>.</returns>
		[Export("accessibilityPerformPress")]
		private bool _AccessibilityPerformPress()
		{
			return ((_GetRoot() is _AccessibleElement root) && _MacAccessibility._Press(root));
		}


		/// <summary>Gets the element at a point.</summary>
		/// <param name="point">Point in screen coordinates.</param>
		/// <returns>Returns the deepest element that contains the point.</returns>
		[Export("accessibilityHitTest:")]
		private NSObject _AccessibilityHitTest(CGPoint point)
		{
			_GetRoot();

			NSObject rval = _HitTest(this, point);
			if(!ReferenceEquals(rval, this)) { return rval; }

			IntPtr native = Messaging.IntPtr_objc_msgSendSuper_CGPoint(SuperHandle, Selector.GetHandle("accessibilityHitTest:"), point);
			return (((native == IntPtr.Zero) ? null : Runtime.GetNSObject(native)) ?? this);
		}


		/// <summary>Gets the focused element.</summary>
		/// <returns>Returns the focused element, or the view if no element has the focus.</returns>
		[Export("accessibilityFocusedUIElement")]
		private NSObject _AccessibilityFocusedUIElement()
		{
			_Refresh(false);
			return (((_FocusedKey is not null) && _Items.TryGetValue(_FocusedKey, out _MacAccessibleItem? item)) ? item : this);
		}
	}
}
