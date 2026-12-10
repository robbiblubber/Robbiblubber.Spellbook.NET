namespace Robbiblubber.Spellbook.Controls;

using System.Runtime.Versioning;



/// <summary>This class provides data for the <see cref="ExceptionHandler.ReportRequested"/> event.</summary>
/// <param name="owner">Window that the report window should belong to.</param>
/// <param name="exception">Exception.</param>
/// <param name="context">Short description of where the exception has occurred, NULL if unknown.</param>
/// <param name="details">Details of the exception as shown in the dialog (see <see cref="ExceptionHandler.GetDetails"/>).</param>
[SupportedOSPlatform("windows")]
public class ExceptionReportEventArgs(IWin32Window? owner, Exception exception, string? context, string details): EventArgs
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the window that the report window should belong to, NULL if none.</summary>
	public IWin32Window? Owner
	{
		get { return owner; }
	}


	/// <summary>Gets the exception.</summary>
	public Exception Exception
	{
		get { return exception; }
	}


	/// <summary>Gets a short description of where the exception has occurred, NULL if unknown.</summary>
	public string? Context
	{
		get { return context; }
	}


	/// <summary>Gets the details of the exception as shown in the dialog.</summary>
	public string Details
	{
		get { return details; }
	}
}
