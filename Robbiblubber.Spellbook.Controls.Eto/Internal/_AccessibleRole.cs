namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enumeration defines the roles of accessible elements in self-drawn controls.</summary>
/// <remarks>The platform libraries map the roles to UI Automation control types (WPF) and ATK roles (GTK).</remarks>
internal enum _AccessibleRole: int
{
	/// <summary>The element has no specific role.</summary>
	NONE = 0,

	/// <summary>The element is a push button.</summary>
	BUTTON = 1,

	/// <summary>The element is a check box.</summary>
	CHECK_BOX = 2,

	/// <summary>The element is a radio button.</summary>
	RADIO_BUTTON = 3,

	/// <summary>The element is a switch.</summary>
	SWITCH = 4,

	/// <summary>The element is a combo box.</summary>
	COMBO_BOX = 5,

	/// <summary>The element groups other controls.</summary>
	GROUP = 6,

	/// <summary>The element is a tree.</summary>
	TREE = 7,

	/// <summary>The element is an item of a tree.</summary>
	TREE_ITEM = 8,

	/// <summary>The element is a list of tabs.</summary>
	TAB_LIST = 9,

	/// <summary>The element is a tab.</summary>
	TAB = 10,

	/// <summary>The element is a progress bar; its value is the progress.</summary>
	PROGRESS_BAR = 11,

	/// <summary>The element shows a level, like a password strength; its value is the level.</summary>
	LEVEL_BAR = 12,

	/// <summary>The element is a slider; its value is the position.</summary>
	SLIDER = 13,

	/// <summary>The element is a list.</summary>
	LIST = 14,

	/// <summary>The element is an item of a list.</summary>
	LIST_ITEM = 15
}
