namespace Robbiblubber.Spellbook.Controls.Samples.ExceptionHandling;

using System.Diagnostics;
using System.Runtime.Versioning;

using Robbiblubber.Spellbook;
using Robbiblubber.Spellbook.Controls;



/// <summary>This class implements the main window of the sample: buttons that provoke the different kinds of errors, options for
///          the exception handler and a log of its events.</summary>
[SupportedOSPlatform("windows")]
public partial class MainWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Exception thrown by "Same exception 3 times"; it is created once, so that it is the same exception each time.</summary>
	private Exception? _Repeated = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public MainWindow()
	{
		InitializeComponent();

		ExceptionHandler.ExceptionOccurred += _ExceptionHandler_ExceptionOccurred;
		ExceptionHandler.ReportRequested += _ExceptionHandler_ReportRequested;
		_Log("Log file: " + ((ErrorLog.Current as FileErrorLog)?.CurrentFile ?? "(none)"));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Adds a line to the log list.</summary>
	/// <param name="text">Text.</param>
	private void _Log(string text)
	{
		_ListLog.Items.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + text);
		_ListLog.TopIndex = Math.Max(0, (_ListLog.Items.Count - 1));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the ExceptionOccurred event of the exception handler: logs it and suppresses the dialog if the option is
	///          set.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ExceptionHandler_ExceptionOccurred(object? sender, ExceptionOccurredEventArgs e)
	{
		if(_CheckSuppress.Checked) { e.ShowDialog = false; }
		_Log("ExceptionOccurred: " + e.Context + ", " + e.Exception.GetType().Name + ": " + e.Exception.Message + ", repeated = " + e.Repeated
			 + ", dialog = " + e.ShowDialog);
	}


	/// <summary>Handles the ReportRequested event of the exception handler.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ExceptionHandler_ReportRequested(object? sender, ExceptionReportEventArgs e)
	{
		_Log("ReportRequested: " + e.Exception.Message + ", " + e.Details.Length + " characters of details");
		ThemedMessageBox.Show(e.Owner, "Here the application would open its feedback window with the details:\n\n" + e.Details.Split('\n')[0] + "\n…",
							  "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Information);
	}


	/// <summary>Handles the CheckedChanged event of the report option.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _CheckReport_CheckedChanged(object? sender, EventArgs e)
	{
		ExceptionHandler.ReportRequested -= _ExceptionHandler_ReportRequested;
		if(_CheckReport.Checked) { ExceptionHandler.ReportRequested += _ExceptionHandler_ReportRequested; }
	}


	/// <summary>Handles the CheckedChanged event of the suppress option.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _CheckSuppress_CheckedChanged(object? sender, EventArgs e)
	{}


	/// <summary>Handles the CheckedChanged event of the German texts option.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _CheckGerman_CheckedChanged(object? sender, EventArgs e)
	{
		bool g = _CheckGerman.Checked;
		ExceptionHandlerTexts.Title = (g ? "Fehler" : null);
		ExceptionHandlerTexts.Message = (g ? "Ein unerwarteter Fehler ist aufgetreten." : null);
		ExceptionHandlerTexts.Fatal = (g ? "Die Anwendung kann nicht fortgesetzt werden und wird beendet." : null);
		ExceptionHandlerTexts.Hint = (g ? "Sie können weiterarbeiten. Speichern Sie zur Sicherheit Ihre Arbeit und starten Sie die Anwendung neu." : null);
		ExceptionHandlerTexts.Log = (g ? "Der Fehler wurde ins Protokoll geschrieben:" : null);
		ExceptionHandlerTexts.Details = (g ? "&Details" : null);
		ExceptionHandlerTexts.Copy = (g ? "&Kopieren" : null);
		ExceptionHandlerTexts.Report = (g ? "Fehler &melden…" : null);
		ExceptionHandlerTexts.Continue = (g ? "&Weiter" : null);
		ExceptionHandlerTexts.Exit = (g ? "&Beenden" : null);
	}


	/// <summary>Handles the Click event of "Exception in event handler".</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonUi_Click(object? sender, EventArgs e)
	{
		throw new InvalidOperationException("Test exception in an event handler.");
	}


	/// <summary>Handles the Click event of "Exception in async void handler".</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private async void _ButtonAsync_Click(object? sender, EventArgs e)
	{
		await Task.Delay(200);
		throw new InvalidOperationException("Test exception in an async void handler after await.");
	}


	/// <summary>Handles the Click event of "Error in forgotten task".</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonForget_Click(object? sender, EventArgs e)
	{
		Task.Run(async () =>
		{
			await Task.Delay(200);
			throw new FormatException("Test exception in a forgotten task.");
		}).Forget("sample task");
	}


	/// <summary>Handles the Click event of "Unobserved task".</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private async void _ButtonUnobserved_Click(object? sender, EventArgs e)
	{
		_ = Task.Run(() => throw new ArgumentException("Test exception in a task that nobody observes."));
		await Task.Delay(500);
		GC.Collect();
		GC.WaitForPendingFinalizers();
		_Log("Garbage collection done.");
	}


	/// <summary>Handles the Click event of "Same exception 3 times".</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonRepeat_Click(object? sender, EventArgs e)
	{
		try
		{
			throw new InvalidOperationException("Test exception that is thrown three times.");
		}
		catch(InvalidOperationException ex) { _Repeated ??= ex; }

		Exception error = _Repeated;
		for(int i = 0; i < 3; i++) { BeginInvoke(() => System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(error)); }
	}


	/// <summary>Handles the Click event of "Write handled error to log".</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonWrite_Click(object? sender, EventArgs e)
	{
		try
		{
			File.ReadAllText(Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid().ToString("N") + ".txt"));
		}
		catch(IOException ex)
		{
			ErrorLog.Write(ex, "sample, handled");
			_Log("Written to the log: " + ex.Message);
		}
	}


	/// <summary>Handles the Click event of "Handle error, cannot continue".</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonHandle_Click(object? sender, EventArgs e)
	{
		try
		{
			throw new NotSupportedException("Test exception that the application cannot continue after.");
		}
		catch(NotSupportedException ex)
		{
			ExceptionAction rval = ExceptionHandler.Handle(ex, "sample, fatal", this, false);
			_Log("Handle returned " + rval + "; the sample does not end itself.");
		}
	}


	/// <summary>Handles the Click event of "Exception on other thread".</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonThread_Click(object? sender, EventArgs e)
	{
		new Thread(() => throw new InvalidOperationException("Test exception on another thread.")) { IsBackground = true }.Start();
	}


	/// <summary>Handles the Click event of "Open log folder".</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonOpenLog_Click(object? sender, EventArgs e)
	{
		Directory.CreateDirectory(Program.LogDirectory);
		Process.Start(new ProcessStartInfo(Program.LogDirectory) { UseShellExecute = true })?.Dispose();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Form                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		ExceptionHandler.ExceptionOccurred -= _ExceptionHandler_ExceptionOccurred;
		ExceptionHandler.ReportRequested -= _ExceptionHandler_ReportRequested;
		base.OnFormClosed(e);
	}
}
