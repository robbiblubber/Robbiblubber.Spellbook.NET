namespace Robbiblubber.Spellbook;



/// <summary>Classes that write errors to a log implement this interface.</summary>
/// <remarks>The application sets its log in <see cref="ErrorLog.Current"/>; <see cref="FileErrorLog"/> writes a text file per day.
///          Implementations must not throw; <see cref="ErrorLog.Write"/> ignores exceptions of the log anyway.</remarks>
public interface IErrorLog
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Writes an error to the log.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Short description of where the error has occurred, NULL if unknown.</param>
	void Write(Exception exception, string? context = null);
}
