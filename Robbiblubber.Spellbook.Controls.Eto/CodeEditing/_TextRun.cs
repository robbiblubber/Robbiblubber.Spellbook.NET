namespace Robbiblubber.Spellbook.Controls;

using Eto.Drawing;



/// <summary>This structure describes a formatted part of a line.</summary>
/// <param name="Start">Position of the first character in the line.</param>
/// <param name="Length">Number of characters.</param>
/// <param name="Color">Text color.</param>
/// <param name="Underline">Determines if the text is underlined.</param>
/// <param name="Font">Font, NULL for the font of the line.</param>
/// <param name="Strikethrough">Determines if the text is struck through.</param>
internal readonly record struct _TextRun(int Start, int Length, Color Color, bool Underline = false, Font? Font = null, bool Strikethrough = false);
