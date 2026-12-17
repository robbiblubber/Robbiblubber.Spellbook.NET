namespace Robbiblubber.Spellbook.Controls;



/// <summary>This enumeration defines what happens after an unexpected exception (see <see cref="ExceptionHandler"/>).</summary>
public enum ExceptionAction: int
{
	/// <summary>The application continues.</summary>
	CONTINUE = 0,

	/// <summary>The application ends.</summary>
	EXIT = 1
}
