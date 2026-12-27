namespace Robbiblubber.Spellbook.Controls;



/// <summary>This class describes a change of a text buffer.</summary>
/// <param name="Position">Position of the change.</param>
/// <param name="Removed">Removed text.</param>
/// <param name="Inserted">Inserted text.</param>
/// <param name="Line">Index of the first changed line.</param>
/// <param name="RemovedLines">Number of lines that have been replaced.</param>
/// <param name="InsertedLines">Number of lines that replace them.</param>
internal sealed record _TextChange(int Position, string Removed, string Inserted, int Line, int RemovedLines, int InsertedLines);
