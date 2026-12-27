namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enumeration defines the kinds of edits, which decide what is undone in one step.</summary>
internal enum _EditKind: int
{
	/// <summary>The edit is a step of its own.</summary>
	SINGLE = 0,

	/// <summary>A character of a word has been typed.</summary>
	WORD = 1,

	/// <summary>A space or tab has been typed.</summary>
	SPACE = 2,

	/// <summary>A character has been deleted.</summary>
	DELETE = 3
}
