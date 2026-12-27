namespace Robbiblubber.Spellbook.Controls.Samples.CodeEditing;



/// <summary>This class splits SQL into tokens. It is a small example, not a complete SQL grammar.</summary>
/// <remarks>Block comments and strings can reach over several lines; the state tells the editor what is still open at the end of a
///          line.</remarks>
public sealed class SqlSampleTokenizer: ICodeTokenizer
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>State inside of a block comment.</summary>
	private const int _IN_COMMENT = 1;

	/// <summary>State inside of a string.</summary>
	private const int _IN_STRING = 2;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Keywords.</summary>
	private static readonly HashSet<string> _Keywords = new(StringComparer.OrdinalIgnoreCase)
	{
		"ADD", "ALL", "ALTER", "AND", "AS", "ASC", "BEGIN", "BETWEEN", "BY", "CASE", "CHECK", "COMMIT", "CONSTRAINT", "CREATE", "CROSS",
		"DEFAULT", "DELETE", "DESC", "DISTINCT", "DROP", "ELSE", "END", "EXISTS", "FOREIGN", "FROM", "FULL", "GROUP", "HAVING", "IN",
		"INDEX", "INNER", "INSERT", "INTO", "IS", "JOIN", "KEY", "LEFT", "LIKE", "LIMIT", "NOT", "NULL", "ON", "OR", "ORDER", "OUTER",
		"PRIMARY", "REFERENCES", "RIGHT", "ROLLBACK", "SELECT", "SET", "TABLE", "THEN", "UNION", "UNIQUE", "UPDATE", "VALUES", "VIEW",
		"WHEN", "WHERE", "WITH"
	};

	/// <summary>Data types.</summary>
	private static readonly HashSet<string> _Types = new(StringComparer.OrdinalIgnoreCase)
	{
		"BIGINT", "BLOB", "BOOLEAN", "CHAR", "DATE", "DECIMAL", "FLOAT", "INT", "INTEGER", "NUMERIC", "NVARCHAR", "REAL", "SMALLINT",
		"TEXT", "TIME", "TIMESTAMP", "VARCHAR"
	};



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the end of an open comment or string.</summary>
	/// <param name="line">Text of the line.</param>
	/// <param name="start">Position to search from.</param>
	/// <param name="mark">Text that ends it.</param>
	/// <param name="open">Returns if the end has not been found.</param>
	/// <returns>Returns the position after the end.</returns>
	private static int _FindEnd(string line, int start, string mark, out bool open)
	{
		int index = ((start < line.Length) ? line.IndexOf(mark, start, StringComparison.Ordinal) : -1);

		open = (index < 0);
		return (open ? line.Length : (index + mark.Length));
	}


	/// <summary>Gets the kind of a word.</summary>
	/// <param name="line">Text of the line.</param>
	/// <param name="start">Start of the word.</param>
	/// <param name="end">End of the word.</param>
	/// <returns>Returns the kind.</returns>
	private static CodeTokenKind _GetWordKind(string line, int start, int end)
	{
		string word = line.Substring(start, end - start);

		if(_Keywords.Contains(word)) { return CodeTokenKind.KEYWORD; }
		if(_Types.Contains(word)) { return CodeTokenKind.TYPE; }

		return (((end < line.Length) && (line[end] == '(')) ? CodeTokenKind.FUNCTION : CodeTokenKind.TEXT);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] ICodeTokenizer                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	public int Tokenize(string line, int state, IList<CodeToken> tokens)
	{
		int position = 0;

		while((position < line.Length) || ((state != 0) && (position == 0)))
		{
			int start = position;
			CodeTokenKind kind;
			bool open;

			if(state != 0)
			{
				position = _FindEnd(line, position, ((state == _IN_COMMENT) ? "*/" : "'"), out open);
				if(position > start) { tokens.Add(new CodeToken(start, position - start, ((state == _IN_COMMENT) ? CodeTokenKind.COMMENT : CodeTokenKind.STRING))); }
				if(open) { return state; }

				state = 0;
				continue;
			}

			char current = line[position];
			char next = ((position < (line.Length - 1)) ? line[position + 1] : '\0');

			if(char.IsWhiteSpace(current)) { position++; continue; }

			if((current == '-') && (next == '-'))
			{
				tokens.Add(new CodeToken(position, line.Length - position, CodeTokenKind.COMMENT));
				return 0;
			}

			if((current == '/') && (next == '*'))
			{
				position = _FindEnd(line, position + 2, "*/", out open);
				kind = CodeTokenKind.COMMENT;
				if(open) { state = _IN_COMMENT; }
			}
			else if(current == '\'')
			{
				position = _FindEnd(line, position + 1, "'", out open);
				kind = CodeTokenKind.STRING;
				if(open) { state = _IN_STRING; }
			}
			else if((current == '"') || (current == '['))
			{
				position = _FindEnd(line, position + 1, ((current == '"') ? "\"" : "]"), out open);
				kind = (open ? CodeTokenKind.ERROR : CodeTokenKind.NAME);
			}
			else if(char.IsDigit(current))
			{
				while((position < line.Length) && (char.IsLetterOrDigit(line[position]) || (line[position] == '.'))) { position++; }
				kind = CodeTokenKind.NUMBER;
			}
			else if(((current == '@') || (current == ':')) && (char.IsLetter(next) || (next == '_')))
			{
				position++;
				while((position < line.Length) && (char.IsLetterOrDigit(line[position]) || (line[position] == '_'))) { position++; }
				kind = CodeTokenKind.PARAMETER;
			}
			else if(char.IsLetter(current) || (current == '_'))
			{
				while((position < line.Length) && (char.IsLetterOrDigit(line[position]) || (line[position] == '_'))) { position++; }
				kind = _GetWordKind(line, start, position);
			}
			else
			{
				position++;
				kind = (char.IsSurrogate(current) ? CodeTokenKind.TEXT : CodeTokenKind.OPERATOR);
			}

			if(kind != CodeTokenKind.TEXT) { tokens.Add(new CodeToken(start, position - start, kind)); }
			if(state != 0) { return state; }
		}
		return state;
	}
}
