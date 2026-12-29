namespace Robbiblubber.Spellbook.Controls;

using System;
using System.Text;
using System.Text.RegularExpressions;



/// <summary>This class describes what is searched in a <see cref="CodeEditor"/>.</summary>
/// <remarks>A plain text is found as it is. A whole word is neither preceded nor followed by a letter, a digit or an underscore. In a regular
///          expression, <c>^</c> and <c>$</c> stand for the start and the end of a line. Empty matches are not found.</remarks>
public sealed class CodeSearch
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Time in seconds after which a regular expression is canceled.</summary>
	private const double _TIMEOUT = 2;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Regular expression.</summary>
	private readonly Regex _Regex;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="text">Text or regular expression.</param>
	/// <param name="matchCase">Determines if upper and lower case are distinguished.</param>
	/// <param name="wholeWord">Determines if only whole words are found.</param>
	/// <param name="isRegularExpression">Determines if the text is a regular expression.</param>
	/// <exception cref="ArgumentException">Thrown when the text is empty or not a valid regular expression.</exception>
	public CodeSearch(string text, bool matchCase = false, bool wholeWord = false, bool isRegularExpression = false)
	{
		ArgumentException.ThrowIfNullOrEmpty(text);

		string pattern = (isRegularExpression ? text : Regex.Escape(text));
		if(wholeWord) { pattern = @"(?<!\w)(?:" + pattern + @")(?!\w)"; }

		_Regex = new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.Multiline | (matchCase ? RegexOptions.None : RegexOptions.IgnoreCase), TimeSpan.FromSeconds(_TIMEOUT));
		Text = text;
		MatchCase = matchCase;
		WholeWord = wholeWord;
		IsRegularExpression = isRegularExpression;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the text that replaces a match.</summary>
	/// <param name="match">Match.</param>
	/// <param name="replacement">Replacement.</param>
	/// <returns>Returns the text.</returns>
	private string _GetText(Match match, string replacement)
	{
		return (IsRegularExpression ? match.Result(replacement) : replacement);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal methods                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Finds a match from a position.</summary>
	/// <param name="text">Text.</param>
	/// <param name="position">Position. Searching forwards, the match starts at or after it, searching backwards, before it.</param>
	/// <param name="backwards">Determines if the last match before the position is found.</param>
	/// <returns>Returns the position and the length of the match, NULL if there is none.</returns>
	internal (int Position, int Length)? _Find(string text, int position, bool backwards)
	{
		(int Position, int Length)? rval = null;

		for(Match i = (backwards ? _Regex.Match(text) : _Regex.Match(text, position)); i.Success; i = i.NextMatch())
		{
			if(i.Length == 0) { continue; }
			if(!backwards) { return (i.Index, i.Length); }
			if(i.Index >= position) { break; }
			rval = (i.Index, i.Length);
		}
		return rval;
	}


	/// <summary>Gets the text that replaces a part of a text.</summary>
	/// <param name="text">Text.</param>
	/// <param name="position">Position of the part.</param>
	/// <param name="length">Length of the part.</param>
	/// <param name="replacement">Replacement.</param>
	/// <returns>Returns the text, NULL if the part is not a match.</returns>
	internal string? _GetReplacement(string text, int position, int length, string replacement)
	{
		Match match = _Regex.Match(text, position);
		return ((match.Success && (length > 0) && (match.Index == position) && (match.Length == length)) ? _GetText(match, replacement) : null);
	}


	/// <summary>Replaces all matches in a part of a text.</summary>
	/// <param name="text">Text.</param>
	/// <param name="start">Start of the part.</param>
	/// <param name="end">End of the part. Matches that go beyond it are not replaced.</param>
	/// <param name="replacement">Replacement.</param>
	/// <returns>Returns the range from the first to the last match, its new text and the number of matches, which is 0 if there are none.</returns>
	internal (int Position, int Length, string Text, int Count) _ReplaceAll(string text, int start, int end, string replacement)
	{
		StringBuilder result = new();
		int first = start;
		int last = start;
		int count = 0;

		for(Match i = _Regex.Match(text, start); i.Success && ((i.Index + i.Length) <= end); i = i.NextMatch())
		{
			if(i.Length == 0) { continue; }

			if(count++ == 0) { first = i.Index; } else { result.Append(text, last, i.Index - last); }
			result.Append(_GetText(i, replacement));
			last = i.Index + i.Length;
		}
		return (first, last - first, result.ToString(), count);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the text or regular expression.</summary>
	public string Text
	{
		get;
	}


	/// <summary>Gets if upper and lower case are distinguished.</summary>
	public bool MatchCase
	{
		get;
	}


	/// <summary>Gets if only whole words are found.</summary>
	public bool WholeWord
	{
		get;
	}


	/// <summary>Gets if the text is a regular expression.</summary>
	public bool IsRegularExpression
	{
		get;
	}
}
