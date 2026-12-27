namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enumeration defines the kinds of blocks that a <see cref="MarkdownView"/> shows.</summary>
internal enum _MarkdownBlockKind: int
{
	/// <summary>Paragraph, heading or list item.</summary>
	TEXT = 0,

	/// <summary>Code block; every line is a piece.</summary>
	CODE = 1,

	/// <summary>Table; every cell is a piece.</summary>
	TABLE = 2,

	/// <summary>Horizontal rule.</summary>
	RULE = 3,

	/// <summary>Title of a section.</summary>
	TITLE = 4,

	/// <summary>Title of an alert, for example a note or warning.</summary>
	ALERT = 5
}
