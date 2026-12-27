namespace Robbiblubber.Spellbook.Controls;

using System.Globalization;



/// <summary>This class finds characters and words in a line of text.</summary>
internal static class _TextNavigation
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the class of a character.</summary>
	/// <param name="value">Character.</param>
	/// <returns>Returns 0 for white space, 1 for word characters and 2 for everything else.</returns>
	private static int _GetClass(char value)
	{
		if(char.IsWhiteSpace(value)) { return 0; }
		return ((char.IsLetterOrDigit(value) || (value == '_') || char.IsSurrogate(value) || (char.GetUnicodeCategory(value) == UnicodeCategory.NonSpacingMark)) ? 1 : 2);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the position after the character at a position.</summary>
	/// <param name="line">Text of the line.</param>
	/// <param name="column">Position in the line, less than its length.</param>
	/// <returns>Returns the position; characters that consist of several code units are skipped as a whole.</returns>
	internal static int _Next(string line, int column)
	{
		return column + StringInfo.GetNextTextElementLength(line, column);
	}


	/// <summary>Gets the position of the character before a position.</summary>
	/// <param name="line">Text of the line.</param>
	/// <param name="column">Position in the line, greater than 0.</param>
	/// <returns>Returns the position; characters that consist of several code units are skipped as a whole.</returns>
	internal static int _Previous(string line, int column)
	{
		int rval = 0;

		if((line[column - 1] < 0x80) && ((column < 2) || (line[column - 2] < 0x80))) { return column - 1; }

		while(true)
		{
			int next = _Next(line, rval);
			if(next >= column) { return rval; }
			rval = next;
		}
	}


	/// <summary>Gets the start of the next word.</summary>
	/// <param name="line">Text of the line.</param>
	/// <param name="column">Position in the line, less than its length.</param>
	/// <returns>Returns the position.</returns>
	internal static int _NextWord(string line, int column)
	{
		int kind = _GetClass(line[column]);

		while((column < line.Length) && (_GetClass(line[column]) == kind)) { column++; }
		while((column < line.Length) && (_GetClass(line[column]) == 0)) { column++; }

		return column;
	}


	/// <summary>Gets the start of the word before a position.</summary>
	/// <param name="line">Text of the line.</param>
	/// <param name="column">Position in the line, greater than 0.</param>
	/// <returns>Returns the position.</returns>
	internal static int _PreviousWord(string line, int column)
	{
		while((column > 0) && (_GetClass(line[column - 1]) == 0)) { column--; }
		if(column == 0) { return 0; }

		int kind = _GetClass(line[column - 1]);
		while((column > 0) && (_GetClass(line[column - 1]) == kind)) { column--; }

		return column;
	}


	/// <summary>Gets the word at a position.</summary>
	/// <param name="line">Text of the line.</param>
	/// <param name="column">Position in the line.</param>
	/// <returns>Returns the start and the end of the word, or of the white space or symbols at the position.</returns>
	internal static (int Start, int End) _GetWord(string line, int column)
	{
		int start;
		int end;
		int kind;

		if(line.Length == 0) { return (0, 0); }

		if((column >= line.Length) || ((column > 0) && (_GetClass(line[column]) != 1) && (_GetClass(line[column - 1]) == 1))) { column--; }
		kind = _GetClass(line[column]);
		start = column;
		end = column + 1;

		while((start > 0) && (_GetClass(line[start - 1]) == kind)) { start--; }
		while((end < line.Length) && (_GetClass(line[end]) == kind)) { end++; }

		return (start, end);
	}
}
