namespace Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This enumeration defines the areas where a dock panel shows its contents.</summary>
public enum DockArea: int
{
	/// <summary>The document area in the center of the dock panel.</summary>
	DOCUMENT = 0,

	/// <summary>The left edge of the dock panel.</summary>
	LEFT = 1,

	/// <summary>The right edge of the dock panel.</summary>
	RIGHT = 2,

	/// <summary>The top edge of the dock panel.</summary>
	TOP = 3,

	/// <summary>The bottom edge of the dock panel.</summary>
	BOTTOM = 4,

	/// <summary>A floating window.</summary>
	FLOAT = 5
}
