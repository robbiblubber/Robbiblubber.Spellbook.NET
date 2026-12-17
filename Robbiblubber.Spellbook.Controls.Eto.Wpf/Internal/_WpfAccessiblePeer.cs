namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.Versioning;

using Eto.Forms;

using Wpf = System.Windows;
using WpfAutomation = System.Windows.Automation;
using WpfPeers = System.Windows.Automation.Peers;
using WpfProvider = System.Windows.Automation.Provider;
using WpfThreading = System.Windows.Threading;



/// <summary>This class implements the automation peer of a self-drawn control on WPF.</summary>
/// <remarks><para>The peer takes snapshots of the control (<see cref="_IAccessibleControl"/>) and keeps one item peer for each item key,
///          so UI Automation clients can hold on to items across snapshots. When the control reports a change and a client listens, the
///          peer takes a new snapshot when the dispatcher is idle, compares it with the previous one and raises the automation events
///          for the differences.</para>
///          <para>Native child elements of the control (for example the text box of an editable combo box) follow the items.</para>
///          </remarks>
[SupportedOSPlatform("windows")]
internal sealed class _WpfAccessiblePeer: WpfPeers.FrameworkElementAutomationPeer, WpfProvider.IInvokeProvider, WpfProvider.IToggleProvider,
										  WpfProvider.IExpandCollapseProvider, WpfProvider.IValueProvider, WpfProvider.ISelectionItemProvider
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Control.</summary>
	private readonly Control _Control;

	/// <summary>Current snapshot of the control.</summary>
	private _AccessibleElement _Element;

	/// <summary>Item peers by key.</summary>
	private readonly Dictionary<object, _WpfAccessibleItemPeer> _Items = new();

	/// <summary>Item peers in their current order.</summary>
	private readonly List<_WpfAccessibleItemPeer> _Children = new();

	/// <summary>Determines if the snapshot is outdated.</summary>
	private bool _Dirty = true;

	/// <summary>Determines if a refresh has been scheduled.</summary>
	private bool _Scheduled = false;

	/// <summary>Determines if the first snapshot has been taken; changes are notified after that.</summary>
	private bool _Ready = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="owner">Native element of the control.</param>
	/// <param name="control">Control.</param>
	internal _WpfAccessiblePeer(Wpf.FrameworkElement owner, Control control): base(owner)
	{
		_Control = control;
		_Element = new _AccessibleElement(control, _AccessibleRole.NONE, null);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if any automation client listens to the events of this peer.</summary>
	/// <returns>Returns TRUE if a client listens, otherwise returns FALSE.</returns>
	private static bool _Listening()
	{
		return (ListenerExists(WpfPeers.AutomationEvents.PropertyChanged) || ListenerExists(WpfPeers.AutomationEvents.StructureChanged) ||
				ListenerExists(WpfPeers.AutomationEvents.AutomationFocusChanged) || ListenerExists(WpfPeers.AutomationEvents.SelectionItemPatternOnElementSelected));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Takes a new snapshot of the control and its items.</summary>
	/// <param name="notify">Determines if changes are notified.</param>
	private void _Refresh(bool notify)
	{
		_Dirty = false;
		if(_Control.IsDisposed || (_Control is not _IAccessibleControl control)) { return; }

		_AccessibleElement old = _Element;
		_Element = control._GetAccessibleElement();
		if(notify) { _WpfAccessibility._Notify(this, old, _Element, _GetName(old), _GetName(_Element)); }

		List<_WpfAccessibleItemPeer> previous = new(_Children);
		HashSet<object> keys = new();
		_Children.Clear();

		foreach(_AccessibleElement i in _Element._Children)
		{
			if(!keys.Add(i._Key)) { continue; }

			if(_Items.TryGetValue(i._Key, out _WpfAccessibleItemPeer? item))
			{
				item._Apply(i, notify);
			}
			else
			{
				item = new _WpfAccessibleItemPeer(this, i);
				_Items.Add(i._Key, item);
			}
			_Children.Add(item);
		}

		foreach(_WpfAccessibleItemPeer i in previous.Where(m => !keys.Contains(m._Element._Key))) { _Items.Remove(i._Element._Key); }

		if(notify && !previous.SequenceEqual(_Children)) { ResetChildrenCache(); }
	}


	/// <summary>Returns the name of the control.</summary>
	/// <param name="element">Snapshot of the control.</param>
	/// <returns>Returns the name.</returns>
	/// <remarks>The control uses the name set with <see cref="Accessibility.SetName(Control, string?)"/> or the name of its label; a
	///          combo box is named by its text otherwise.</remarks>
	private string _GetName(_AccessibleElement element)
	{
		string? rval = base.GetNameCore();
		if(!string.IsNullOrEmpty(rval)) { return rval; }

		return (((element._Role == _AccessibleRole.COMBO_BOX) ? element._Value : element._Name) ?? string.Empty);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the current snapshot of the control.</summary>
	internal _AccessibleElement _Current
	{
		get
		{
			_Ensure();
			return _Element;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Takes a new snapshot if the current one is outdated.</summary>
	internal void _Ensure()
	{
		if(!_Dirty) { return; }

		_Refresh(_Ready);
		_Ready = true;
	}


	/// <summary>Marks the snapshot as outdated and schedules a refresh if an automation client listens.</summary>
	internal void _Invalidate()
	{
		_Dirty = true;
		if(_Scheduled || !_Listening()) { return; }

		_Scheduled = true;
		Owner.Dispatcher.BeginInvoke(WpfThreading.DispatcherPriority.Background, () =>
		{
			_Scheduled = false;
			_Ensure();
		});
	}


	/// <summary>Returns the bounds of a rectangle of the control in screen coordinates.</summary>
	/// <param name="bounds">Rectangle in control coordinates.</param>
	/// <returns>Returns the bounds, an empty rectangle if the control is not shown.</returns>
	internal Wpf.Rect _ToScreen(Eto.Drawing.RectangleF bounds)
	{
		if((Wpf.PresentationSource.FromVisual(Owner) is null) || bounds.IsEmpty) { return Wpf.Rect.Empty; }

		Wpf.Point topLeft = Owner.PointToScreen(new Wpf.Point(bounds.X, bounds.Y));
		Wpf.Point bottomRight = Owner.PointToScreen(new Wpf.Point(bounds.Right, bounds.Bottom));
		return new Wpf.Rect(topLeft, bottomRight);
	}


	/// <summary>Returns the position of an item among the items of the same level under the same parent item.</summary>
	/// <param name="item">Item.</param>
	/// <param name="position">Position, starting with 1; -1 if the item is not shown.</param>
	/// <param name="size">Number of items in the set; -1 if the item is not shown.</param>
	internal void _GetSetPosition(_WpfAccessibleItemPeer item, out int position, out int size)
	{
		_Ensure();

		int index = _Children.IndexOf(item);
		position = size = -1;
		if(index < 0) { return; }

		int level = item._Element._Level;
		int start = index, end = index;
		while((start > 0) && (_Children[start - 1]._Element._Level >= level)) { start--; }
		while((end < (_Children.Count - 1)) && (_Children[end + 1]._Element._Level >= level)) { end++; }

		position = _Children.Skip(start).Take(index - start + 1).Count(m => m._Element._Level == level);
		size = _Children.Skip(start).Take(end - start + 1).Count(m => m._Element._Level == level);
	}


	/// <summary>Gives the keyboard focus to the control.</summary>
	internal void _Focus()
	{
		_Control.Focus();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] AutomationPeer                                                                                        //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override WpfPeers.AutomationControlType GetAutomationControlTypeCore()
	{
		return _WpfAccessibility._GetControlType(_Current._Role);
	}


	/// <inheritdoc/>
	protected override string GetClassNameCore()
	{
		return _Control.GetType().Name;
	}


	/// <inheritdoc/>
	protected override string GetNameCore()
	{
		return _GetName(_Current);
	}


	/// <inheritdoc/>
	protected override string GetHelpTextCore()
	{
		string? rval = base.GetHelpTextCore();
		return (string.IsNullOrEmpty(rval) ? (_Current._Description ?? string.Empty) : rval);
	}


	/// <inheritdoc/>
	protected override List<WpfPeers.AutomationPeer>? GetChildrenCore()
	{
		_Ensure();

		List<WpfPeers.AutomationPeer> rval = new(_Children);
		if(base.GetChildrenCore() is List<WpfPeers.AutomationPeer> native) { rval.AddRange(native); }

		return ((rval.Count == 0) ? null : rval);
	}


	/// <inheritdoc/>
	public override object? GetPattern(WpfPeers.PatternInterface patternInterface)
	{
		return (_WpfAccessibility._Supports(_Current, patternInterface) ? this : base.GetPattern(patternInterface));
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
	// [interface] IValueProvider                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	bool WpfProvider.IValueProvider.IsReadOnly
	{
		get { return true; }
	}


	/// <inheritdoc/>
	string WpfProvider.IValueProvider.Value
	{
		get { return (_Current._Value ?? string.Empty); }
	}


	/// <inheritdoc/>
	void WpfProvider.IValueProvider.SetValue(string value)
	{
		throw new InvalidOperationException("The value is read-only.");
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
	WpfProvider.IRawElementProviderSimple? WpfProvider.ISelectionItemProvider.SelectionContainer
	{
		get { return null; }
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
