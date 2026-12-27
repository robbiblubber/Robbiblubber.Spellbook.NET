namespace Robbiblubber.Spellbook.Controls;



/// <summary>Languages that a <see cref="CodeEditor"/> colors implement this interface.</summary>
/// <remarks>The editor splits the text line by line, and only as far as it is visible. What reaches over the end of a line, for
///          example a block comment, is passed on as a state. After a change, the editor continues until a line ends with the same
///          state as before.</remarks>
public interface ICodeTokenizer
{
	/// <summary>Splits a line into tokens.</summary>
	/// <param name="line">Text of the line without line break.</param>
	/// <param name="state">State at the end of the previous line, 0 for the first line.</param>
	/// <param name="tokens">List the tokens are added to, in ascending order and without overlaps. Text between the tokens is plain
	///                      text.</param>
	/// <returns>Returns the state at the end of the line. 0 is the state outside of everything.</returns>
	public int Tokenize(string line, int state, IList<CodeToken> tokens);
}
