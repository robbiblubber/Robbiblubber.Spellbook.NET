namespace Robbiblubber.Spellbook.Controls;

using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

using Eto.Forms;

using Robbiblubber.Spellbook;



/// <summary>This class catches the exceptions that nobody handles, writes them to the error log and shows them in a dialog.</summary>
/// <remarks><para>The application calls <see cref="Install"/> at the start of <c>Main</c>, after the Eto application has been created
///          and before the first window is shown, and sets <see cref="ErrorLog.Current"/> before. Then the handler catches:</para>
///          <list type="bullet">
///          <item>exceptions on the UI thread, including <c>async void</c> event handlers: the dialog offers to continue or to end
///                the application. Continuing needs the platform library (Robbiblubber.Spellbook.Controls.Eto.Wpf or .Gtk); without
///                it, Eto.Forms ends the application after the dialog (see <see cref="CanContinue"/>);</item>
///          <item>errors that are reported with <see cref="ErrorLog.Report"/>, for example by
///                <see cref="TaskOp.Forget(Task, string?)"/>, and exceptions of tasks that nobody observes
///                (<see cref="TaskScheduler.UnobservedTaskException"/>): they are shown on the UI thread like the others;</item>
///          <item>exceptions on other threads (<see cref="AppDomain.UnhandledException"/>): the runtime ends the application in any case,
///                the handler writes the exception and shows a simple message box.</item>
///          </list>
///          <para><see cref="Handle"/> shows an exception that the application has caught itself, for example an error at startup.
///          <see cref="ExceptionOccurred"/> can suppress the dialog. The dialog offers "Report Error" if
///          <see cref="ReportRequested"/> has a handler. The same exception is shown only once within <see cref="RepeatInterval"/>,
///          so that an exception in a paint handler does not open one dialog after the other; later ones are only written to the
///          log.</para></remarks>
public static class ExceptionHandler
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Lock object.</summary>
	private static readonly object _Lock = new();

	/// <summary>Key of the exception shown last, NULL if none.</summary>
	private static string? _LastKey = null;

	/// <summary>Time when the exception with <see cref="_LastKey"/> has been shown.</summary>
	private static DateTime _LastTime = DateTime.MinValue;

	/// <summary>Determines if a dialog is open.</summary>
	private static bool _Showing = false;

	/// <summary>Event arguments of the exception the dialog is shown for, NULL if none.</summary>
	private static ExceptionOccurredEventArgs? _Args = null;

	/// <summary>Interval in which the same exception is not shown again.</summary>
	private static TimeSpan _Interval = TimeSpan.FromSeconds(10);



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the exception dialog.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Context.</param>
	/// <param name="owner">Owner window, NULL if none.</param>
	/// <param name="canContinue">Determines if the application can continue.</param>
	/// <param name="args">Event arguments with the note and the option, NULL for none.</param>
	/// <returns>Returns the window.</returns>
	internal static _ExceptionWindow _CreateWindow(Exception exception, string? context, Window? owner, bool canContinue,
												   ExceptionOccurredEventArgs? args = null)
	{
		Themes.Theme? theme = ((owner is null) ? null : Themes.ThemeManager.GetTheme(owner));

		return new _ExceptionWindow(exception, context, canContinue, theme, (owner is not null), args?.Note, args?.Option);
	}


	/// <summary>Raises <see cref="ReportRequested"/>.</summary>
	/// <param name="owner">Window that the report window should belong to.</param>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Context.</param>
	/// <param name="details">Details.</param>
	internal static void _RequestReport(Window? owner, Exception exception, string? context, string details)
	{
		try
		{
			ReportRequested?.Invoke(null, new ExceptionReportEventArgs(owner, exception, context, details));
		}
		catch(Exception ex) { Handle(ex, nameof(ExceptionHandler) + "." + nameof(ReportRequested), owner); }
	}


	/// <summary>Resets the repeat detection; tests call it.</summary>
	internal static void _ResetForTest()
	{
		lock(_Lock)
		{
			_LastKey = null;
			_LastTime = DateTime.MinValue;
			_Showing = false;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the key that identifies an exception to detect repeats.</summary>
	/// <param name="exception">Exception.</param>
	/// <returns>Returns the key.</returns>
	private static string _GetKey(Exception exception)
	{
		return (exception.GetType().FullName + "\n" + exception.Message + "\n" + exception.StackTrace);
	}


	/// <summary>Shows an exception on the UI thread and ends the application if the user chooses to.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Context.</param>
	/// <remarks>The exception has been written to the log before.</remarks>
	private static void _ShowAndExit(Exception exception, string? context)
	{
		if(_Show(exception, context, null, true) == ExceptionAction.EXIT) { _Exit(ExitCode); }
	}


	/// <summary>Shows an exception on the UI thread; if the method is called on another thread, the exception is passed to the UI
	///          thread.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Context.</param>
	/// <remarks>The exception has been written to the log before. Without an Eto application, it is only written to the log.</remarks>
	private static void _Post(Exception exception, string? context)
	{
		Application? app = Application.Instance;

		if(app is null) return;
		if(app.IsUIThread)
		{
			_ShowAndExit(exception, context);
			return;
		}

		try
		{
			app.AsyncInvoke(() => _ShowAndExit(exception, context));
		}
		catch(Exception ex) when (ex is InvalidOperationException or ObjectDisposedException) {} // the UI thread has ended
	}


	/// <summary>Shows an exception unless it is suppressed.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Context.</param>
	/// <param name="owner">Owner window, NULL for the active window.</param>
	/// <param name="canContinue">Determines if the application can continue.</param>
	/// <returns>Returns what happens next.</returns>
	private static ExceptionAction _Show(Exception exception, string? context, Window? owner, bool canContinue)
	{
		string key = _GetKey(exception);
		DateTime now = _Clock();
		bool repeated;

		lock(_Lock)
		{
			repeated = (_Showing || ((key == _LastKey) && ((now - _LastTime) < _Interval)));
			if(!repeated)
			{
				_LastKey = key;
				_LastTime = now;
			}
		}

		ExceptionOccurredEventArgs e = new(exception, context, canContinue, repeated);
		try
		{
			ExceptionOccurred?.Invoke(null, e);
		}
		catch(Exception ex) { ErrorLog.Write(ex, nameof(ExceptionHandler) + "." + nameof(ExceptionOccurred)); }

		ExceptionAction rval = e.Action;
		if(e.ShowDialog && (!_Showing))
		{
			_Showing = true;
			_Args = e;
			bool shown = false;
			try
			{
				rval = _ShowWindow(exception, context, (owner ?? ThemedMessageBox._GetOwner(null)), canContinue);
				shown = true;
			}
			catch(Exception ex)
			{
				// the dialog itself has failed; the application must not end because of it
				ErrorLog.Write(ex, nameof(ExceptionHandler) + " dialog");
				rval = e.Action;
			}
			finally
			{
				_Showing = false;
				_Args = null;
			}

			if(shown)
			{
				try
				{
					DialogClosed?.Invoke(null, e);
				}
				catch(Exception ex) { ErrorLog.Write(ex, nameof(ExceptionHandler) + "." + nameof(DialogClosed)); }
			}
		}

		return (canContinue ? rval : ExceptionAction.EXIT);
	}


	/// <summary>Shows the exception dialog.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Context.</param>
	/// <param name="owner">Owner window, NULL if none.</param>
	/// <param name="canContinue">Determines if the application can continue.</param>
	/// <returns>Returns the choice of the user.</returns>
	private static ExceptionAction _ShowDefaultWindow(Exception exception, string? context, Window? owner, bool canContinue)
	{
		ExceptionOccurredEventArgs? args = _Args;
		using _ExceptionWindow window = _CreateWindow(exception, context, owner, canContinue, args);
		DialogResult result = ((owner is null) ? window.ShowModal() : window.ShowModal(owner));
		if(args is not null) { args.OptionChecked = window._OptionChecked; }

		return ((result == DialogResult.Abort) ? ExceptionAction.EXIT : ExceptionAction.CONTINUE);
	}


	/// <summary>Shows the message for an exception that ends the application, on any thread.</summary>
	/// <param name="exception">Exception.</param>
	private static void _ShowTerminating(Exception exception)
	{
		StringBuilder text = new();
		text.Append(ExceptionHandlerTexts.Message).Append(' ').Append(ExceptionHandlerTexts.Fatal).Append("\n\n").Append(exception.Message);
		if(_LogFile is string file) { text.Append("\n\n").Append(ExceptionHandlerTexts.Log).Append('\n').Append(file); }

		_ShowMessage(text.ToString(), _Caption);
	}


	/// <summary>Shows the message for an exception that ends the application with the message box of the platform.</summary>
	/// <param name="text">Text.</param>
	/// <param name="caption">Caption.</param>
	/// <remarks>The method may be called on any thread; the message box is shown on the UI thread.</remarks>
	private static void _ShowNativeMessage(string text, string caption)
	{
		if(Application.Instance is not Application app) return;

		if(app.IsUIThread)
		{
			MessageBox.Show(text, caption, MessageBoxType.Error);
		}
		else { app.Invoke(() => MessageBox.Show(text, caption, MessageBoxType.Error)); }
	}


	/// <summary>Handles an exception on the UI thread that the platform library has caught.</summary>
	/// <param name="exception">Exception.</param>
	/// <returns>Returns TRUE: the application continues unless the user ends it in the dialog.</returns>
	/// <remarks>Platforms that call event handlers through reflection wrap the exception in a
	///          <see cref="TargetInvocationException"/>; the dialog shows the original exception.</remarks>
	private static bool _OnUiException(Exception exception)
	{
		while((exception is TargetInvocationException) && (exception.InnerException is not null)) { exception = exception.InnerException; }

		ErrorLog.Write(exception, "UI thread");
		_ShowAndExit(exception, "UI thread");
		return true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static properties                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the function that shows the exception dialog; tests replace it.</summary>
	internal static Func<Exception, string?, Window?, bool, ExceptionAction> _ShowWindow
	{
		get; set;
	} = _ShowDefaultWindow;


	/// <summary>Gets or sets the function that shows the message for an exception that ends the application; tests replace it.</summary>
	internal static Action<string, string> _ShowMessage
	{
		get; set;
	} = _ShowNativeMessage;


	/// <summary>Gets or sets the action that ends the application; tests replace it.</summary>
	internal static Action<int> _Exit
	{
		get; set;
	} = Environment.Exit;


	/// <summary>Gets or sets the clock; tests replace it.</summary>
	internal static Func<DateTime> _Clock
	{
		get; set;
	} = () => DateTime.UtcNow;


	/// <summary>Gets the caption of the dialog.</summary>
	internal static string _Caption
	{
		get { return (string.IsNullOrWhiteSpace(Caption) ? ExceptionHandlerTexts.Title : Caption); }
	}


	/// <summary>Gets the path of the current log file, NULL if the log does not write to files.</summary>
	internal static string? _LogFile
	{
		get { return ((ErrorLog.Current is FileErrorLog log) ? log.CurrentFile : null); }
	}


	/// <summary>Gets if a handler for <see cref="ReportRequested"/> is set.</summary>
	internal static bool _CanReport
	{
		get { return (ReportRequested is not null); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static events                                                                                             //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when an exception is about to be shown.</summary>
	/// <remarks>The exception has been written to the log. Handlers can suppress the dialog. The event is raised on the UI thread,
	///          except for exceptions that end the application.</remarks>
	public static event EventHandler<ExceptionOccurredEventArgs>? ExceptionOccurred;


	/// <summary>Occurs when the user wants to report an exception, for example to open a feedback window filled with the
	///          details.</summary>
	/// <remarks>The exception dialog shows its "Report Error" button only if the event has a handler. The dialog stays open.</remarks>
	public static event EventHandler<ExceptionReportEventArgs>? ReportRequested;


	/// <summary>Occurs when the exception dialog has been closed.</summary>
	/// <remarks>The event arguments are those of <see cref="ExceptionOccurred"/>; <see cref="ExceptionOccurredEventArgs.OptionChecked"/>
	///          tells if the user has checked the option. The event is raised on the UI thread before the application ends or
	///          continues.</remarks>
	public static event EventHandler<ExceptionOccurredEventArgs>? DialogClosed;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if the handler is installed.</summary>
	public static bool Installed
	{
		get; private set;
	}


	/// <summary>Gets if the application can continue after an exception on the UI thread.</summary>
	/// <remarks>This needs the platform library for the current platform; without it, Eto.Forms ends the application after an
	///          exception on the UI thread, and the dialog only offers to exit.</remarks>
	public static bool CanContinue
	{
		get; private set;
	}


	/// <summary>Gets or sets the caption of the dialog, for example the name of the application; NULL for
	///          <see cref="ExceptionHandlerTexts.Title"/>.</summary>
	public static string? Caption
	{
		get; set;
	}


	/// <summary>Gets or sets the interval in which the same exception is not shown again; it is only written to the log.</summary>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the value is negative.</exception>
	/// <remarks>The default is ten seconds; <see cref="TimeSpan.Zero"/> shows every exception.</remarks>
	public static TimeSpan RepeatInterval
	{
		get { return _Interval; }
		set
		{
			ArgumentOutOfRangeException.ThrowIfLessThan(value, TimeSpan.Zero);
			_Interval = value;
		}
	}


	/// <summary>Gets or sets the exit code when the user ends the application in the dialog.</summary>
	public static int ExitCode
	{
		get; set;
	} = 1;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Installs the handler.</summary>
	/// <exception cref="InvalidOperationException">Thrown when there is no Eto application yet.</exception>
	/// <remarks>Call the method on the UI thread after the Eto application has been created and before the first window is shown.
	///          Calling it again does nothing.</remarks>
	public static void Install()
	{
		if(Installed) return;
		Application app = (Application.Instance ?? throw new InvalidOperationException("Create the Eto application before installing the exception handler."));
		Installed = true;

		CanContinue = _PlatformServices._Current._HookExceptions(_OnUiException);
		if(!CanContinue) { app.UnhandledException += _Application_UnhandledException; }

		AppDomain.CurrentDomain.UnhandledException += _AppDomain_UnhandledException;
		TaskScheduler.UnobservedTaskException += _TaskScheduler_UnobservedTaskException;
		ErrorLog.Reported += _ErrorLog_Reported;
	}


	/// <summary>Removes the handler.</summary>
	public static void Uninstall()
	{
		if(!Installed) return;
		Installed = false;

		if(CanContinue)
		{
			_PlatformServices._Current._UnhookExceptions();
		}
		else if(Application.Instance is Application app) { app.UnhandledException -= _Application_UnhandledException; }
		CanContinue = false;

		AppDomain.CurrentDomain.UnhandledException -= _AppDomain_UnhandledException;
		TaskScheduler.UnobservedTaskException -= _TaskScheduler_UnobservedTaskException;
		ErrorLog.Reported -= _ErrorLog_Reported;
	}


	/// <summary>Writes an exception that the application has caught to the log and shows it in the exception dialog.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Short description of where the exception has occurred, NULL if unknown.</param>
	/// <param name="owner">Owner window, NULL for the active window.</param>
	/// <param name="canContinue">Determines if the application can continue; FALSE shows only an Exit button.</param>
	/// <returns>Returns what the caller should do next; always <see cref="ExceptionAction.EXIT"/> if the application cannot
	///          continue. The method does not end the application itself.</returns>
	/// <remarks>Call the method on the UI thread. It works without <see cref="Install"/>.</remarks>
	public static ExceptionAction Handle(Exception exception, string? context = null, Window? owner = null, bool canContinue = true)
	{
		ArgumentNullException.ThrowIfNull(exception);

		ErrorLog.Write(exception, context);
		return _Show(exception, context, owner, canContinue);
	}


	/// <summary>Gets the details of an exception as shown in the dialog and passed to <see cref="ReportRequested"/>.</summary>
	/// <param name="exception">Exception.</param>
	/// <param name="context">Short description of where the exception has occurred, NULL if unknown.</param>
	/// <returns>Returns the application, its version, the time, the context, the operating system, the runtime, the log file and
	///          the exception with its inner exceptions and stack traces.</returns>
	public static string GetDetails(Exception exception, string? context = null)
	{
		ArgumentNullException.ThrowIfNull(exception);

		StringBuilder rval = new();
		AssemblyName? app = Assembly.GetEntryAssembly()?.GetName();

		if(app is not null) { rval.Append("Application: ").Append(app.Name).Append(' ').Append(app.Version).AppendLine(); }
		rval.Append("Time: ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).AppendLine();
		if(!string.IsNullOrWhiteSpace(context)) { rval.Append("Context: ").Append(context.Trim()).AppendLine(); }
		rval.Append("System: ").Append(RuntimeInformation.OSDescription).Append(" (").Append(RuntimeInformation.OSArchitecture).Append(')').AppendLine();
		rval.Append("Runtime: ").Append(RuntimeInformation.FrameworkDescription).AppendLine();
		if(_LogFile is string file) { rval.Append("Log: ").Append(file).AppendLine(); }
		rval.AppendLine();
		rval.Append(exception.ToString());

		return rval.ToString();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the UnhandledException event of the Eto application: an exception that ends the application, used when the
	///          platform does not allow to continue.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>Exceptions on the UI thread are shown in the dialog with only an Exit button; exceptions on other threads are
	///          handled by <see cref="_AppDomain_UnhandledException(object?, System.UnhandledExceptionEventArgs)"/>.</remarks>
	private static void _Application_UnhandledException(object? sender, Eto.UnhandledExceptionEventArgs e)
	{
		if((Application.Instance is not Application app) || (!app.IsUIThread)) return;

		Exception exception = ((e.ExceptionObject as Exception) ?? new Exception(Convert.ToString(e.ExceptionObject)));
		ErrorLog.Write(exception, "UI thread");
		_Show(exception, "UI thread", null, false);
	}


	/// <summary>Handles the UnhandledException event of the application domain: an exception on another thread ends the
	///          application.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private static void _AppDomain_UnhandledException(object? sender, System.UnhandledExceptionEventArgs e)
	{
		Exception exception = ((e.ExceptionObject as Exception) ?? new Exception(Convert.ToString(e.ExceptionObject)));

		ErrorLog.Write(exception, (e.IsTerminating ? "unhandled, terminating" : "unhandled"));
		if(!e.IsTerminating) return;

		try
		{
			_ShowTerminating(exception);
		}
		catch(Exception) {} // the application ends anyway
	}


	/// <summary>Handles the UnobservedTaskException event of the task scheduler: a task has failed and nobody has observed it.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private static void _TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
	{
		e.SetObserved();

		AggregateException error = e.Exception.Flatten();
		Exception exception = ((error.InnerExceptions.Count == 1) ? error.InnerExceptions[0] : error);
		if(exception is OperationCanceledException) return;

		ErrorLog.Write(exception, "unobserved task");
		_Post(exception, "unobserved task");
	}


	/// <summary>Handles the Reported event of the error log: an error that nobody handles.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private static void _ErrorLog_Reported(object? sender, ErrorReportedEventArgs e)
	{
		_Post(e.Exception, e.Context);
	}
}
