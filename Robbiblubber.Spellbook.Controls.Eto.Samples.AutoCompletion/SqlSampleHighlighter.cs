namespace Robbiblubber.Spellbook.Controls.Samples.AutoCompletion;

using System.Text.RegularExpressions;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class implements a simple SQL keyword highlighter for rich text areas.</summary>
/// <remarks>The highlighter only changes colors; the text stays the same, so an auto completion session survives it even without
///          <see cref="AutoCompletionProvider.SuspendTracking"/>.</remarks>
public static class SqlSampleHighlighter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Keywords.</summary>
	private static readonly string[] _Keywords = new string[]
	{
		"SELECT", "FROM", "WHERE", "JOIN", "INNER", "LEFT", "RIGHT", "FULL", "OUTER", "CROSS", "ON", "AND", "OR", "NOT", "IN", "EXISTS",
		"BETWEEN", "LIKE", "IS", "NULL", "AS", "DISTINCT", "TOP", "ORDER", "GROUP", "BY", "HAVING", "ASC", "DESC", "INSERT", "INTO",
		"VALUES", "UPDATE", "SET", "DELETE", "CASE", "WHEN", "THEN", "ELSE", "END", "UNION", "ALL", "WITH"
	};

	/// <summary>Keyword expression.</summary>
	private static readonly Regex _Keyword = new(@"\b(" + string.Join("|", _Keywords) + @")\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Highlights the keywords of a rich text area.</summary>
	/// <param name="box">Rich text area.</param>
	/// <param name="textColor">Text color.</param>
	/// <param name="keywordColor">Keyword color.</param>
	public static void Highlight(RichTextArea box, Color textColor, Color keywordColor)
	{
		string text = box.Text ?? string.Empty;

		if(text.Length == 0) { return; }

		box.Buffer.SetForeground(new Range<int>(0, text.Length - 1), textColor);
		foreach(Match i in _Keyword.Matches(text))
		{
			box.Buffer.SetForeground(new Range<int>(i.Index, i.Index + i.Length - 1), keywordColor);
		}
	}


	/// <summary>Removes the highlighting of a rich text area.</summary>
	/// <param name="box">Rich text area.</param>
	/// <param name="textColor">Text color.</param>
	public static void Clear(RichTextArea box, Color textColor)
	{
		string text = box.Text ?? string.Empty;
		if(text.Length > 0) { box.Buffer.SetForeground(new Range<int>(0, text.Length - 1), textColor); }
	}
}
