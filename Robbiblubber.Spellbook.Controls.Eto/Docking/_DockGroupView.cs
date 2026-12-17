namespace Robbiblubber.Spellbook.Controls.Docking;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class implements the view of a dock group: a tab strip above the content of the selected form.</summary>
internal sealed class _DockGroupView: Panel
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Panel that shows the content of the selected form.</summary>
	private readonly Panel _Body = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="dock">Dock panel.</param>
	/// <param name="group">Group.</param>
	internal _DockGroupView(DockPanel dock, _DockGroup group)
	{
		_Dock = dock;
		_Group = group;
		_Strip = new _DockTabStrip(dock, group);

		TableLayout layout = new() { Spacing = new Size(0, 0), Padding = new Padding(0) };
		layout.Rows.Add(new TableRow(_Strip));
		layout.Rows.Add(new TableRow(_Body) { ScaleHeight = true });
		Content = layout;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the dock panel.</summary>
	internal DockPanel _Dock
	{
		get;
	}


	/// <summary>Gets the group.</summary>
	internal _DockGroup _Group
	{
		get;
	}


	/// <summary>Gets the tab strip.</summary>
	internal _DockTabStrip _Strip
	{
		get;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Shows the content of the selected form.</summary>
	internal void _Update()
	{
		Control? content = _Group._Selected?._Content;

		if(_Body.Content != content)
		{
			if((content is not null) && (content.Parent is not null)) { content.Detach(); }
			_Body.Content = content;
			if(content is not null) { ThemeManager._Adopt(content); }
		}
		bool single = ((_Group._Float is not null) && (_Group._Items.Count == 1));
		bool buttons = (_Group._Selected?._Buttons.Any(m => m.Visible) ?? false);
		bool visible = (!single || buttons);
		if(_Strip.Visible != visible) { _Strip.Visible = visible; }

		_Strip._UpdateSize();
		_Strip.Invalidate();
	}


	/// <summary>Updates the colors.</summary>
	internal void _UpdateColors()
	{
		_Body.BackgroundColor = _Dock.Colors._Get(DockPanelColors._Slot.ACTIVE_TAB_BACK_COLOR);
		_Strip.Invalidate();
	}
}
