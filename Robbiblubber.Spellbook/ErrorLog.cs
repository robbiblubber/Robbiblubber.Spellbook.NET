namespace Robbiblubber.Spellbook;



/// <summary>This class provides the error log of the application and the reporting of errors that nobody handles.</summary>
/// <remarks><para>The application sets its log once at startup, for example
///          <code>ErrorLog.Current = new FileErrorLog(Path.Combine(PathOp.UserConfigurationPath, "log"), "myapp");</code>
///          Without a log, <see cref="Write"/> does nothing.</para>
///          <para><see cref="Write"/> only writes an error that has been handled, for example one that has been shown to the user or
///          that is ignored on purpose. <see cref="Report"/> is for errors that nobody handles, for example in a task that nobody
///          waits for (see <see cref="TaskOp.Forget(Task, string?)"/>): it writes them and raises <see cref="Reported"/>, so that the
///          application can show them. Neither method throws.</para></remarks>
public static class ErrorLog
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static events                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when an error has been reported with <see cref="Report"/>.</summary>
	/// <remarks>The event is raised on the thread that reports the error. The error has been written to the log before. Exceptions of
	///          a handler are written to the log and do not reach the other handlers or the caller.</remarks>
	public static event EventHandler<ErrorReportedEventArgs>? Reported;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the error log of the application, NULL if errors are not written.</summary>
	public static IErrorLog? Current
	{
		get; set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Writes an error to the log.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Short description of where the error has occurred, NULL if unknown.</param>
	/// <remarks>Nothing happens if no log is set. Errors of the log are ignored.</remarks>
	public static void Write(Exception exception, string? context = null)
	{
		ArgumentNullException.ThrowIfNull(exception);

		IErrorLog? log = Current;
		if(log is null) return;

		try
		{
			log.Write(exception, context);
		}
		catch(Exception) {} // the log cannot write its own errors
	}


	/// <summary>Reports an error that nobody handles: writes it to the log and raises <see cref="Reported"/>.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Short description of where the error has occurred, NULL if unknown.</param>
	public static void Report(Exception exception, string? context = null)
	{
		ArgumentNullException.ThrowIfNull(exception);

		Write(exception, context);

		EventHandler<ErrorReportedEventArgs>? handlers = Reported;
		if(handlers is null) return;

		ErrorReportedEventArgs e = new(exception, context);
		foreach(EventHandler<ErrorReportedEventArgs> i in handlers.GetInvocationList().Cast<EventHandler<ErrorReportedEventArgs>>())
		{
			try
			{
				i(null, e);
			}
			catch(Exception ex) { Write(ex, nameof(ErrorLog) + "." + nameof(Reported)); }
		}
	}
}
