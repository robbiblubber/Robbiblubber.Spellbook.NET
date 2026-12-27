namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class describes a part of a piece with the same style.</summary>
/// <param name="Start">Position in the text of the piece.</param>
/// <param name="Length">Number of characters.</param>
/// <param name="Style">Style.</param>
/// <param name="Link">Link target, NULL if the part is not a link.</param>
/// <param name="SourceStart">Position in the Markdown text.</param>
/// <param name="SourceEnd">Position in the Markdown text after the part.</param>
/// <param name="IsExact">Determines if the characters are the same in the Markdown text. Otherwise the part can only be copied as a whole,
///                       for example bold text with its asterisks.</param>
internal sealed record _MarkdownSpan(int Start, int Length, _MarkdownStyle Style, string? Link, int SourceStart, int SourceEnd, bool IsExact);
