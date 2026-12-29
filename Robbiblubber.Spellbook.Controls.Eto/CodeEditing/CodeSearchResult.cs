namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enum defines the results of a search in a <see cref="CodeEditor"/>.</summary>
public enum CodeSearchResult: int
{
	/// <summary>The text has not been found.</summary>
	NOT_FOUND = 0,

	/// <summary>The text has been found.</summary>
	FOUND = 1,

	/// <summary>The text has been found after the search has continued at the other end of the text.</summary>
	WRAPPED = 2
}
