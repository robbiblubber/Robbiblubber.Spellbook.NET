namespace Robbiblubber.Spellbook.Controls.UnitTests.CodeEditing;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class colors text in braces, which can reach over several lines, and counts the tokenized lines.</summary>
internal sealed class _TestTokenizer: ICodeTokenizer
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the number of tokenized lines.</summary>
	internal int _Count
	{
		get; set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] ICodeTokenizer                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public int Tokenize(string line, int state, IList<CodeToken> tokens)
	{
		int start = 0;

		_Count++;
		for(int i = 0; i < line.Length; i++)
		{
			if((state == 0) && (line[i] == '{')) { state = 1; start = i; }
			else if((state == 1) && (line[i] == '}'))
			{
				tokens.Add(new CodeToken(start, i + 1 - start, CodeTokenKind.COMMENT));
				state = 0;
			}
		}
		if((state == 1) && (line.Length > start)) { tokens.Add(new CodeToken(start, line.Length - start, CodeTokenKind.COMMENT)); }

		return state;
	}
}
