namespace Robbiblubber.Spellbook;



/// <summary>This class provides data for the <see cref="ErrorLog.Reported"/> event.</summary>
/// <param name="exception">Exception.</param>
/// <param name="context">Short description of where the error has occurred, NULL if unknown.</param>
public class ErrorReportedEventArgs(Exception exception, string? context): EventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the exception.</summary>
	public Exception Exception
	{
		get { return exception; }
	}


	/// <summary>Gets a short description of where the error has occurred, NULL if unknown.</summary>
	public string? Context
	{
		get { return context; }
	}
}
