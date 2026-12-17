namespace Robbiblubber.Spellbook.Controls;

using Eto.Forms;
using Eto.Mac.Forms.Controls;

using MonoMac.AppKit;



/// <summary>This class implements the tab control handler on macOS, which reverses the order of the tabs from right to left.</summary>
/// <remarks>A Cocoa tab view shows its tabs from the left whatever the layout direction. The handler keeps the native tabs in
///          reverse order while the control flows from right to left (see <see cref="TextDirection"/>) and translates the indexes,
///          so the first page is shown on the right. The platform library registers the handler when it is loaded; tab controls
///          created before keep the Eto handler.</remarks>
internal sealed class _MacTabControlHandler: TabControlHandler, TabControl.IHandler
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Determines if the native tabs are in reverse order.</summary>
	private bool _Reversed = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns the native index of a tab.</summary>
	/// <param name="index">Index of the tab page.</param>
	/// <param name="count">Number of native tabs.</param>
	/// <returns>Returns the native index.</returns>
	private int _ToNative(int index, int count)
	{
		return (_Reversed ? (count - 1 - index) : index);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the order of the native tabs.</summary>
	/// <param name="reversed">Determines if the native tabs are shown in reverse order.</param>
	internal void _SetReversed(bool reversed)
	{
		if(reversed == _Reversed) { return; }

		NSTabViewItem[] items = Control.Items;
		NSTabViewItem? selected = Control.Selected;

		_Reversed = reversed;
		foreach(NSTabViewItem i in items) { Control.Remove(i); }
		for(int i = items.Length - 1; i >= 0; i--) { Control.Add(items[i]); }
		if(selected is not null) { Control.Select(selected); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] TabControl.IHandler                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the index of the selected tab page.</summary>
	public new int SelectedIndex
	{
		get
		{
			if(Control.Selected is not NSTabViewItem selected) { return -1; }
			return _ToNative((int) Control.IndexOf(selected), Control.Items.Length);
		}
		set { Control.SelectAt(_ToNative(value, Control.Items.Length)); }
	}


	/// <summary>Inserts a tab page.</summary>
	/// <param name="index">Index of the tab page, -1 to add it at the end.</param>
	/// <param name="page">Tab page.</param>
	public new void InsertTab(int index, TabPage page)
	{
		_SetReversed(TextDirection.IsRightToLeft(Widget));

		int count = Control.Items.Length;
		if(index < 0) { index = count; }
		if(!_Reversed)
		{
			base.InsertTab(index, page);
			return;
		}
		base.InsertTab(count - index, page);
	}


	/// <summary>Removes a tab page.</summary>
	/// <param name="index">Index of the tab page.</param>
	/// <param name="page">Tab page.</param>
	public new void RemoveTab(int index, TabPage page)
	{
		if(!_Reversed)
		{
			base.RemoveTab(index, page);
			return;
		}

		bool selected = (SelectedIndex == index);
		Control.Remove(((TabPageHandler) page.Handler).Control);
		if(selected && (Control.Items.Length > 0)) { SelectedIndex = Math.Min(index, Control.Items.Length - 1); }
		if(Widget.Loaded) { Callback.OnSelectedIndexChanged(Widget, EventArgs.Empty); }
	}
}
