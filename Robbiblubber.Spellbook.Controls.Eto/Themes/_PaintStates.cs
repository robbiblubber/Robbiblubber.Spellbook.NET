namespace Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This enumeration defines the interaction states of a self-drawn control.</summary>
[Flags]
internal enum _PaintStates: int
{
	/// <summary>No state.</summary>
	NONE = 0,

	/// <summary>The mouse is over the control.</summary>
	HOT = 1,

	/// <summary>The control is pressed.</summary>
	PRESSED = 2,

	/// <summary>The control has the focus.</summary>
	FOCUSED = 4,

	/// <summary>The control is the default button.</summary>
	DEFAULT = 8
}
