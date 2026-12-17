namespace Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This class connects dock panels, so that the user can drag panes from one dock panel to another.</summary>
/// <remarks><para>Dock panels that do not share a space are isolated from each other: their panes stay in their own panel and
///          their own floating windows. Panels that share a space accept each other's panes, as far as the scopes of the panes and
///          the <see cref="DockPanel.CanDrop"/> event allow it.</para>
///          <code>DockSpace space = new();
///firstWindow.Dock.Space = space;
///secondWindow.Dock.Space = space;</code></remarks>
public sealed class DockSpace
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Dock panels.</summary>
	private readonly List<DockPanel> _Panels = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Adds a dock panel.</summary>
	/// <param name="panel">Dock panel.</param>
	internal void _Add(DockPanel panel)
	{
		if(!_Panels.Contains(panel)) { _Panels.Add(panel); }
	}


	/// <summary>Removes a dock panel.</summary>
	/// <param name="panel">Dock panel.</param>
	internal void _Remove(DockPanel panel)
	{
		_Panels.Remove(panel);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


	/// <summary>Gets the dock panels of the space.</summary>
	public IReadOnlyList<DockPanel> Panels
	{
		get { return _Panels.AsReadOnly(); }
	}
}
