namespace Robbiblubber.Spellbook.Controls;



/// <summary>This structure describes a token in a line of a <see cref="CodeEditor"/>.</summary>
/// <param name="Start">Position of the first character in the line.</param>
/// <param name="Length">Number of characters.</param>
/// <param name="Kind">Kind of the token.</param>
public readonly record struct CodeToken(int Start, int Length, CodeTokenKind Kind);
