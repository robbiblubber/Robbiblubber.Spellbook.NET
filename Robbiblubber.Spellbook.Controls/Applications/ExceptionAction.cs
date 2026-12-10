namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.Versioning;



/// <summary>This enumeration defines what happens after an unexpected exception (see <see cref="ExceptionHandler"/>).</summary>
[SupportedOSPlatform("windows")]
public enum ExceptionAction
{
	/// <summary>The application continues.</summary>
	CONTINUE = 0,

	/// <summary>The application ends.</summary>
	EXIT = 1
}
