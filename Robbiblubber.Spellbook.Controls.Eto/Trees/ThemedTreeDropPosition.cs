namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enumeration defines where dragged nodes are dropped relative to the target node of a <see cref="ThemedTreeView"/>.</summary>
public enum ThemedTreeDropPosition: int
{
	/// <summary>The nodes are inserted before the target node.</summary>
	BEFORE = 0,

	/// <summary>The nodes are added to the children of the target node; without target node, they are added to the root nodes.</summary>
	INSIDE = 1,

	/// <summary>The nodes are inserted after the target node.</summary>
	AFTER = 2
}
