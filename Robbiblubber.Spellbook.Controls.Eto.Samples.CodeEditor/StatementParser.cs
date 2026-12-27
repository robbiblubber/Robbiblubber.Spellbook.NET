namespace Robbiblubber.Spellbook.Controls.Samples.CodeEditing;



/// <summary>This class finds calls in the statement at the cursor.</summary>
/// <remarks>The <see cref="SignatureCallParser"/> reads the text from the beginning with every key. In a script with many thousand lines,
///          it is enough to begin after the last semicolon. The sample does not check if the semicolon is in a string or comment.</remarks>
public sealed class StatementParser: ISignatureCallParser
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Parser that gets the statement.</summary>
	private readonly SignatureCallParser _Parser = new() { StringDelimiters = "'\"", LineComment = "--", BlockCommentStart = "/*", BlockCommentEnd = "*/" };



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the start of the statement at a position.</summary>
	/// <param name="text">Text.</param>
	/// <param name="index">Index.</param>
	/// <returns>Returns the index after the last semicolon before the position, or zero.</returns>
	public static int GetStart(string text, int index)
	{
		return ((index == 0) ? 0 : (text.LastIndexOf(';', index - 1) + 1));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns if a position is in code, not in a string or comment.</summary>
	/// <param name="text">Text.</param>
	/// <param name="index">Index.</param>
	/// <returns>Returns <c>true</c> if the position is in code, otherwise returns <c>false</c>.</returns>
	public bool IsCode(string text, int index)
	{
		int start = GetStart(text, index);
		return (_Parser.GetSyntaxState(text[start..index], index - start) == SignatureCallParser.SyntaxState.CODE);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] ISignatureCallParser                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public SignatureCall? Parse(string text, int caretIndex)
	{
		int start = GetStart(text, caretIndex);
		SignatureCall? rval = _Parser.Parse(text[start..caretIndex], caretIndex - start);

		if(rval is null) { return null; }
		return new SignatureCall(rval.Name, rval.Qualifier, rval.NameStart + start, rval.OpenIndex + start, rval.ArgumentIndex, rval.ArgumentStart + start);
	}
}
