namespace Robbiblubber.Spellbook.Controls.Docking;



/// <summary>This enumeration defines the built-in symbols of pane buttons.</summary>
/// <remarks>The symbols are drawn in the glyph color of the theme, so they fit every theme. Use <see cref="DockButton.Image"/> for other
///          symbols.</remarks>
public enum DockGlyph: int
{
	/// <summary>No symbol; the button shows its image.</summary>
	NONE = 0,

	/// <summary>A pin.</summary>
	PIN = 1,

	/// <summary>A pencil.</summary>
	EDIT = 2,

	/// <summary>A circular arrow.</summary>
	REFRESH = 3,

	/// <summary>A plus sign.</summary>
	ADD = 4,

	/// <summary>Three horizontal lines.</summary>
	MENU = 5,

	/// <summary>Three dots.</summary>
	MORE = 6,

	/// <summary>A magnifying glass.</summary>
	SEARCH = 7,

	/// <summary>A funnel.</summary>
	FILTER = 8,

	/// <summary>A gear.</summary>
	SETTINGS = 9,

	/// <summary>A downward chevron.</summary>
	DROP_DOWN = 10
}
