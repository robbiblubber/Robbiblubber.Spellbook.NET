namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.Versioning;

using Wpf = System.Windows;
using WpfAutomation = System.Windows.Automation;
using WpfPeers = System.Windows.Automation.Peers;
using WpfProvider = System.Windows.Automation.Provider;



/// <summary>This class implements the automation peer of an item of a self-drawn control on WPF, for example a tree node or a tab.</summary>
[SupportedOSPlatform("windows")]
internal sealed class _WpfAccessibleItemPeer: WpfPeers.AutomationPeer, WpfProvider.IInvokeProvider, WpfProvider.IToggleProvider,
											  WpfProvider.IExpandCollapseProvider, WpfProvider.ISelectionItemProvider
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Peer of the control.</summary>
	private readonly _WpfAccessiblePeer _Owner;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="owner">Peer of the control.</param>
	/// <param name="element">Element of the item.</param>
	internal _WpfAccessibleItemPeer(_WpfAccessiblePeer owner, _AccessibleElement element): base()
	{
		_Owner = owner;
		_Element = element;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private properties                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the current snapshot of the item.</summary>
	private _AccessibleElement _Current
	{
		get
		{
			_Owner._Ensure();
			return _Element;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the snapshot of the item.</summary>
	internal _AccessibleElement _Element { get; private set; }



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Applies a new snapshot of the item.</summary>
	/// <param name="element">Element.</param>
	/// <param name="notify">Determines if changes are notified.</param>
	internal void _Apply(_AccessibleElement element, bool notify)
	{
		_AccessibleElement old = _Element;
		_Element = element;

		if(notify) { _WpfAccessibility._Notify(this, old, element, (old._Name ?? string.Empty), (element._Name ?? string.Empty)); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] AutomationPeer                                                                                        //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override string GetAcceleratorKeyCore()
	{
		return string.Empty;
	}


	/// <inheritdoc/>
	protected override string GetAccessKeyCore()
	{
		return string.Empty;
	}


	/// <inheritdoc/>
	protected override WpfPeers.AutomationControlType GetAutomationControlTypeCore()
	{
		return _WpfAccessibility._GetControlType(_Current._Role);
	}


	/// <inheritdoc/>
	protected override string GetAutomationIdCore()
	{
		return string.Empty;
	}


	/// <inheritdoc/>
	protected override Wpf.Rect GetBoundingRectangleCore()
	{
		return _Owner._ToScreen(_Current._Bounds);
	}


	/// <inheritdoc/>
	protected override List<WpfPeers.AutomationPeer>? GetChildrenCore()
	{
		return null;
	}


	/// <inheritdoc/>
	protected override string GetClassNameCore()
	{
		return string.Empty;
	}


	/// <inheritdoc/>
	protected override Wpf.Point GetClickablePointCore()
	{
		Wpf.Rect bounds = GetBoundingRectangleCore();
		return (bounds.IsEmpty ? new Wpf.Point(double.NaN, double.NaN) : new Wpf.Point(bounds.Left + (bounds.Width / 2d), bounds.Top + (bounds.Height / 2d)));
	}


	/// <inheritdoc/>
	protected override string GetHelpTextCore()
	{
		return (_Current._Description ?? string.Empty);
	}


	/// <inheritdoc/>
	protected override string GetItemStatusCore()
	{
		return string.Empty;
	}


	/// <inheritdoc/>
	protected override string GetItemTypeCore()
	{
		return string.Empty;
	}


	/// <inheritdoc/>
	protected override WpfPeers.AutomationPeer? GetLabeledByCore()
	{
		return null;
	}


	/// <inheritdoc/>
	protected override string GetNameCore()
	{
		return (_Current._Name ?? string.Empty);
	}


	/// <inheritdoc/>
	protected override WpfPeers.AutomationOrientation GetOrientationCore()
	{
		return WpfPeers.AutomationOrientation.None;
	}


	/// <inheritdoc/>
	/// <remarks>The position is counted among the items of the same level under the same parent item.</remarks>
	protected override int GetPositionInSetCore()
	{
		_Owner._GetSetPosition(this, out int rval, out _);
		return rval;
	}


	/// <inheritdoc/>
	protected override int GetSizeOfSetCore()
	{
		_Owner._GetSetPosition(this, out _, out int rval);
		return rval;
	}


	/// <inheritdoc/>
	protected override bool HasKeyboardFocusCore()
	{
		return _Current._Focused;
	}


	/// <inheritdoc/>
	protected override bool IsContentElementCore()
	{
		return true;
	}


	/// <inheritdoc/>
	protected override bool IsControlElementCore()
	{
		return true;
	}


	/// <inheritdoc/>
	protected override bool IsEnabledCore()
	{
		return _Current._Enabled;
	}


	/// <inheritdoc/>
	protected override bool IsKeyboardFocusableCore()
	{
		return (_Current._Select is not null);
	}


	/// <inheritdoc/>
	protected override bool IsOffscreenCore()
	{
		return !_Current._Showing;
	}


	/// <inheritdoc/>
	protected override bool IsPasswordCore()
	{
		return false;
	}


	/// <inheritdoc/>
	protected override bool IsRequiredForFormCore()
	{
		return false;
	}


	/// <inheritdoc/>
	protected override void SetFocusCore()
	{
		_Current._Select?.Invoke();
		_Owner._Focus();
	}


	/// <inheritdoc/>
	public override object? GetPattern(WpfPeers.PatternInterface patternInterface)
	{
		return (_WpfAccessibility._Supports(_Current, patternInterface) ? this : null);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IInvokeProvider                                                                                      //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	void WpfProvider.IInvokeProvider.Invoke()
	{
		_WpfAccessibility._Run(this, _Current._Invoke);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IToggleProvider                                                                                      //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	WpfAutomation.ToggleState WpfProvider.IToggleProvider.ToggleState
	{
		get { return _WpfAccessibility._GetToggleState(_Current); }
	}


	/// <inheritdoc/>
	void WpfProvider.IToggleProvider.Toggle()
	{
		_WpfAccessibility._Run(this, _Current._Toggle);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IExpandCollapseProvider                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	WpfAutomation.ExpandCollapseState WpfProvider.IExpandCollapseProvider.ExpandCollapseState
	{
		get { return _WpfAccessibility._GetExpandCollapseState(_Current); }
	}


	/// <inheritdoc/>
	void WpfProvider.IExpandCollapseProvider.Expand()
	{
		_WpfAccessibility._Expand(this, _Current, true);
	}


	/// <inheritdoc/>
	void WpfProvider.IExpandCollapseProvider.Collapse()
	{
		_WpfAccessibility._Expand(this, _Current, false);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] ISelectionItemProvider                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	bool WpfProvider.ISelectionItemProvider.IsSelected
	{
		get { return _Current._Selected; }
	}


	/// <inheritdoc/>
	WpfProvider.IRawElementProviderSimple WpfProvider.ISelectionItemProvider.SelectionContainer
	{
		get { return ProviderFromPeer(_Owner); }
	}


	/// <inheritdoc/>
	void WpfProvider.ISelectionItemProvider.Select()
	{
		_WpfAccessibility._Run(this, _Current._Select);
	}


	/// <inheritdoc/>
	void WpfProvider.ISelectionItemProvider.AddToSelection()
	{
		_WpfAccessibility._Run(this, _Current._Select);
	}


	/// <inheritdoc/>
	void WpfProvider.ISelectionItemProvider.RemoveFromSelection()
	{}
}
