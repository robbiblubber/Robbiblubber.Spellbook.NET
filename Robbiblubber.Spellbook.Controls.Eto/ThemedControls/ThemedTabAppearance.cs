namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enumeration defines how a <see cref="ThemedTabControl"/> draws its tabs.</summary>
public enum ThemedTabAppearance: int
{
	/// <summary>The tabs are drawn as tabs; the selected tab is joined to the framed page area and has a line in the accent color.</summary>
	TABS = 0,

	/// <summary>The tabs are drawn as buttons, the selected one in the accent color; the page area has no frame.</summary>
	BUTTONS = 1,

	/// <summary>Like <see cref="BUTTONS"/>, but only the selected button and the button under the mouse have a face.</summary>
	FLAT_BUTTONS = 2
}
