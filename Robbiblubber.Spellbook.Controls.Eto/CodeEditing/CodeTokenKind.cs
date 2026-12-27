namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enumeration defines the kinds of tokens a <see cref="CodeEditor"/> colors.</summary>
public enum CodeTokenKind: int
{
	/// <summary>Plain text.</summary>
	TEXT = 0,

	/// <summary>Keyword.</summary>
	KEYWORD = 1,

	/// <summary>Data type.</summary>
	TYPE = 2,

	/// <summary>Function or method name.</summary>
	FUNCTION = 3,

	/// <summary>Quoted name or attribute.</summary>
	NAME = 4,

	/// <summary>String literal.</summary>
	STRING = 5,

	/// <summary>Numeric literal.</summary>
	NUMBER = 6,

	/// <summary>Comment.</summary>
	COMMENT = 7,

	/// <summary>Parameter or variable.</summary>
	PARAMETER = 8,

	/// <summary>Operator, parenthesis or delimiter.</summary>
	OPERATOR = 9,

	/// <summary>Command, directive or tag.</summary>
	COMMAND = 10,

	/// <summary>Invalid text, for example an unterminated string.</summary>
	ERROR = 11
}
