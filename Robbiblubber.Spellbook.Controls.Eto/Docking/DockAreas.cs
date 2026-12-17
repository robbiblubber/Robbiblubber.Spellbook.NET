namespace Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This enumeration defines combinations of dock areas.</summary>
/// <remarks>The values are used for <see cref="DockableAttribute.AllowedAreas"/>.</remarks>
[Flags]
public enum DockAreas: int
{
	/// <summary>No area.</summary>
	NONE = 0,

	/// <summary>The document area.</summary>
	DOCUMENT = 1,

	/// <summary>The left edge.</summary>
	LEFT = 2,

	/// <summary>The right edge.</summary>
	RIGHT = 4,

	/// <summary>The top edge.</summary>
	TOP = 8,

	/// <summary>The bottom edge.</summary>
	BOTTOM = 16,

	/// <summary>Floating windows.</summary>
	FLOAT = 32,

	/// <summary>All edges.</summary>
	EDGES = 30,

	/// <summary>All areas.</summary>
	ALL = 63
}
