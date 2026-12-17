namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enumeration defines the direction in which text and layouts flow.</summary>
public enum TextFlow: int
{
	/// <summary>The direction is taken from the parent control, or from <see cref="TextDirection.Default"/> for windows.</summary>
	INHERIT = 0,

	/// <summary>Text and layouts flow from left to right.</summary>
	LEFT_TO_RIGHT = 1,

	/// <summary>Text and layouts flow from right to left; layouts are mirrored.</summary>
	RIGHT_TO_LEFT = 2
}
