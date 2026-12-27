namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enumeration defines the styles of a part of a Markdown text.</summary>
[Flags]
internal enum _MarkdownStyle: int
{
	/// <summary>Plain text.</summary>
	NONE = 0,

	/// <summary>Bold text.</summary>
	BOLD = 1,

	/// <summary>Italic text.</summary>
	ITALIC = 2,

	/// <summary>Code.</summary>
	CODE = 4,

	/// <summary>Struck through text.</summary>
	STRIKETHROUGH = 8
}
