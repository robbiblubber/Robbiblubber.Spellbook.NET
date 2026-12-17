namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.Versioning;

using WpfAutomation = System.Windows.Automation;
using WpfPeers = System.Windows.Automation.Peers;



/// <summary>This class provides the mapping of accessible elements to UI Automation for the automation peers.</summary>
[SupportedOSPlatform("windows")]
internal static class _WpfAccessibility
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if an element has a value.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns TRUE for combo boxes, progress bars, level bars and sliders, otherwise returns FALSE.</returns>
	private static bool _HasValue(_AccessibleElement element)
	{
		return ((element._Role == _AccessibleRole.COMBO_BOX) || (element._Role == _AccessibleRole.PROGRESS_BAR) || (element._Role == _AccessibleRole.LEVEL_BAR) || (element._Role == _AccessibleRole.SLIDER));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the control type of a role.</summary>
	/// <param name="role">Role.</param>
	/// <returns>Returns the control type.</returns>
	/// <remarks>Switches are buttons with the toggle pattern, like the toggle switches of Windows.</remarks>
	internal static WpfPeers.AutomationControlType _GetControlType(_AccessibleRole role)
	{
		return role switch
		{
			_AccessibleRole.BUTTON => WpfPeers.AutomationControlType.Button,
			_AccessibleRole.CHECK_BOX => WpfPeers.AutomationControlType.CheckBox,
			_AccessibleRole.RADIO_BUTTON => WpfPeers.AutomationControlType.RadioButton,
			_AccessibleRole.SWITCH => WpfPeers.AutomationControlType.Button,
			_AccessibleRole.COMBO_BOX => WpfPeers.AutomationControlType.ComboBox,
			_AccessibleRole.GROUP => WpfPeers.AutomationControlType.Group,
			_AccessibleRole.TREE => WpfPeers.AutomationControlType.Tree,
			_AccessibleRole.TREE_ITEM => WpfPeers.AutomationControlType.TreeItem,
			_AccessibleRole.TAB_LIST => WpfPeers.AutomationControlType.Tab,
			_AccessibleRole.TAB => WpfPeers.AutomationControlType.TabItem,
			_AccessibleRole.PROGRESS_BAR => WpfPeers.AutomationControlType.ProgressBar,
			_AccessibleRole.LEVEL_BAR => WpfPeers.AutomationControlType.ProgressBar,
			_AccessibleRole.SLIDER => WpfPeers.AutomationControlType.Slider,
			_AccessibleRole.LIST => WpfPeers.AutomationControlType.List,
			_AccessibleRole.LIST_ITEM => WpfPeers.AutomationControlType.ListItem,
			_ => WpfPeers.AutomationControlType.Custom
		};
	}


	/// <summary>Returns if an element supports a pattern.</summary>
	/// <param name="element">Element.</param>
	/// <param name="pattern">Pattern.</param>
	/// <returns>Returns TRUE if the element supports the pattern, otherwise returns FALSE.</returns>
	internal static bool _Supports(_AccessibleElement element, WpfPeers.PatternInterface pattern)
	{
		return pattern switch
		{
			WpfPeers.PatternInterface.Invoke => (element._Invoke is not null),
			WpfPeers.PatternInterface.Toggle => (element._Toggle is not null),
			WpfPeers.PatternInterface.ExpandCollapse => (element._Expand is not null),
			WpfPeers.PatternInterface.Value => _HasValue(element),
			WpfPeers.PatternInterface.SelectionItem => (element._Select is not null),
			_ => false
		};
	}


	/// <summary>Returns the toggle state of an element.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns the toggle state.</returns>
	internal static WpfAutomation.ToggleState _GetToggleState(_AccessibleElement element)
	{
		return ((element._Checked is null) ? WpfAutomation.ToggleState.Indeterminate : ((element._Checked == true) ? WpfAutomation.ToggleState.On : WpfAutomation.ToggleState.Off));
	}


	/// <summary>Returns the expansion state of an element.</summary>
	/// <param name="element">Element.</param>
	/// <returns>Returns the expansion state.</returns>
	internal static WpfAutomation.ExpandCollapseState _GetExpandCollapseState(_AccessibleElement element)
	{
		return ((element._Expanded is null) ? WpfAutomation.ExpandCollapseState.LeafNode :
				((element._Expanded == true) ? WpfAutomation.ExpandCollapseState.Expanded : WpfAutomation.ExpandCollapseState.Collapsed));
	}


	/// <summary>Runs an action of an element.</summary>
	/// <param name="peer">Peer.</param>
	/// <param name="action">Action, NULL if the element does not support it.</param>
	/// <exception cref="WpfAutomation.ElementNotEnabledException">Thrown when the element is disabled.</exception>
	internal static void _Run(WpfPeers.AutomationPeer peer, Action? action)
	{
		if(!peer.IsEnabled()) { throw new WpfAutomation.ElementNotEnabledException(); }
		if(action is null) { throw new InvalidOperationException("The element does not support the action."); }

		action();
	}


	/// <summary>Expands or collapses an element.</summary>
	/// <param name="peer">Peer.</param>
	/// <param name="element">Element.</param>
	/// <param name="expand">Determines if the element is expanded.</param>
	internal static void _Expand(WpfPeers.AutomationPeer peer, _AccessibleElement element, bool expand)
	{
		Action<bool>? action = element._Expand;
		_Run(peer, ((action is null) ? null : () => action(expand)));
	}


	/// <summary>Raises the automation events for the differences between two snapshots of an element.</summary>
	/// <param name="peer">Peer.</param>
	/// <param name="old">Previous snapshot.</param>
	/// <param name="element">New snapshot.</param>
	/// <param name="oldName">Previous name.</param>
	/// <param name="name">New name.</param>
	internal static void _Notify(WpfPeers.AutomationPeer peer, _AccessibleElement old, _AccessibleElement element, string oldName, string name)
	{
		if(oldName != name) { peer.RaisePropertyChangedEvent(WpfAutomation.AutomationElementIdentifiers.NameProperty, oldName, name); }
		if(old._Enabled != element._Enabled) { peer.RaisePropertyChangedEvent(WpfAutomation.AutomationElementIdentifiers.IsEnabledProperty, old._Enabled, element._Enabled); }
		if(old._Showing != element._Showing) { peer.RaisePropertyChangedEvent(WpfAutomation.AutomationElementIdentifiers.IsOffscreenProperty, !old._Showing, !element._Showing); }

		if(element._Toggle is not null)
		{
			WpfAutomation.ToggleState before = _GetToggleState(old), after = _GetToggleState(element);
			if(before != after) { peer.RaisePropertyChangedEvent(WpfAutomation.TogglePatternIdentifiers.ToggleStateProperty, before, after); }
		}

		if(element._Expand is not null)
		{
			WpfAutomation.ExpandCollapseState before = _GetExpandCollapseState(old), after = _GetExpandCollapseState(element);
			if(before != after) { peer.RaisePropertyChangedEvent(WpfAutomation.ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, before, after); }
		}

		if(_HasValue(element) && (old._Value != element._Value))
		{
			peer.RaisePropertyChangedEvent(WpfAutomation.ValuePatternIdentifiers.ValueProperty, (old._Value ?? string.Empty), (element._Value ?? string.Empty));
		}

		if(old._Selected != element._Selected)
		{
			peer.RaisePropertyChangedEvent(WpfAutomation.SelectionItemPatternIdentifiers.IsSelectedProperty, old._Selected, element._Selected);
			if(element._Selected) { peer.RaiseAutomationEvent(WpfPeers.AutomationEvents.SelectionItemPatternOnElementSelected); }
		}

		if(element._Focused && !old._Focused) { peer.RaiseAutomationEvent(WpfPeers.AutomationEvents.AutomationFocusChanged); }
	}
}
