namespace Robbiblubber.Spellbook.UnitTests.Controls.Applications;

using System.Reflection;
using System.Runtime.Versioning;
using System.Windows.Forms;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the <see cref="ExceptionHandler"/> class and its dialog.</summary>
[TestFixture][Apartment(ApartmentState.STA)][SupportedOSPlatform("windows")][NonParallelizable]
public class ExceptionHandlerTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Exceptions passed to the dialog.</summary>
	private readonly List<(Exception Exception, string? Context, bool CanContinue)> _Shown = new();

	/// <summary>Exit codes passed to the exit action.</summary>
	private readonly List<int> _Exits = new();

	/// <summary>Errors written to the log.</summary>
	private readonly List<(Exception Exception, string? Context)> _Logged = new();

	/// <summary>Choice of the dialog.</summary>
	private ExceptionAction _Choice;

	/// <summary>Current time of the handler's clock.</summary>
	private DateTime _Now;

	/// <summary>Original dialog function.</summary>
	private Func<Exception, string?, IWin32Window?, bool, ExceptionAction> _OriginalShow = null!;

	/// <summary>Original exit action.</summary>
	private Action<int> _OriginalExit = null!;

	/// <summary>Original clock.</summary>
	private Func<DateTime> _OriginalClock = null!;

	/// <summary>Log set before the test.</summary>
	private IErrorLog? _PreviousLog;

	/// <summary>Previous synchronization context.</summary>
	private SynchronizationContext? _PreviousSync;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// nested classes                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class records the errors written to the log.</summary>
	/// <param name="target">List to record to.</param>
	private sealed class _RecordingLog(List<(Exception Exception, string? Context)> target): IErrorLog
	{
		/// <summary>Writes an error.</summary>
		/// <param name="exception">Exception.</param>
		/// <param name="context">Context.</param>
		public void Write(Exception exception, string? context = null) { target.Add((exception, context)); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// setup                                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Replaces the dialog, the exit action, the clock and the log.</summary>
	[SetUp]
	public void SetUp()
	{
		_Shown.Clear();
		_Exits.Clear();
		_Logged.Clear();
		_Choice = ExceptionAction.CONTINUE;
		_Now = new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

		_OriginalShow = ExceptionHandler._ShowWindow;
		_OriginalExit = ExceptionHandler._Exit;
		_OriginalClock = ExceptionHandler._Clock;
		_PreviousLog = ErrorLog.Current;
		_PreviousSync = SynchronizationContext.Current;

		ExceptionHandler._ShowWindow = (ex, ctx, owner, canContinue) => { _Shown.Add((ex, ctx, canContinue)); return _Choice; };
		ExceptionHandler._Exit = m => _Exits.Add(m);
		ExceptionHandler._Clock = () => _Now;
		ExceptionHandler._ResetForTest();
		ExceptionHandler.RepeatInterval = TimeSpan.FromSeconds(10);
		ErrorLog.Current = new _RecordingLog(_Logged);
	}


	/// <summary>Restores everything.</summary>
	[TearDown]
	public void TearDown()
	{
		ExceptionHandler.Uninstall();
		ExceptionHandler._ShowWindow = _OriginalShow;
		ExceptionHandler._Exit = _OriginalExit;
		ExceptionHandler._Clock = _OriginalClock;
		ExceptionHandler._ResetForTest();
		ExceptionHandler.Caption = null;
		ErrorLog.Current = _PreviousLog;
		SynchronizationContext.SetSynchronizationContext(_PreviousSync);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates an exception with a stack trace.</summary>
	/// <param name="message">Message.</param>
	/// <returns>Returns the exception.</returns>
	private static Exception _Thrown(string message)
	{
		try
		{
			throw new InvalidOperationException(message);
		}
		catch(Exception ex) { return ex; }
	}


	/// <summary>Raises the Click event of a button.</summary>
	/// <param name="button">Button.</param>
	/// <remarks><see cref="Button.PerformClick()"/> does nothing as long as the window is not visible.</remarks>
	private static void _Click(Button button)
	{
		typeof(Button).GetMethod("OnClick", (BindingFlags.Instance | BindingFlags.NonPublic))!.Invoke(button, new object[] { EventArgs.Empty });
	}


	/// <summary>Handles the ReportRequested event in tests that need a handler.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Report(object? sender, ExceptionReportEventArgs e)
	{}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// tests                                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handle writes the exception to the log, shows it and returns the choice; it does not end the application.</summary>
	[Test]
	public void Handle_LogsAndShows()
	{
		Exception error = _Thrown("boom");
		_Choice = ExceptionAction.EXIT;

		ExceptionAction rval = ExceptionHandler.Handle(error, "ctx");

		Assert.That(rval, Is.EqualTo(ExceptionAction.EXIT));
		Assert.That(_Logged.Single(), Is.EqualTo((error, (string?) "ctx")));
		Assert.That(_Shown.Single(), Is.EqualTo((error, (string?) "ctx", true)));
		Assert.That(_Exits, Is.Empty);
	}


	/// <summary>If the application cannot continue, the result is Exit.</summary>
	[Test]
	public void Handle_CannotContinue_ReturnsExit()
	{
		Assert.That(ExceptionHandler.Handle(_Thrown("x"), null, null, false), Is.EqualTo(ExceptionAction.EXIT));
		Assert.That(_Shown.Single().CanContinue, Is.False);
	}


	/// <summary>The same exception is shown once within the repeat interval; it is written to the log every time.</summary>
	[Test]
	public void Handle_Repeated_ShownOnce()
	{
		Exception error = _Thrown("same");

		ExceptionHandler.Handle(error);
		_Now = _Now.AddSeconds(5);
		ExceptionHandler.Handle(error);
		Assert.That(_Shown, Has.Count.EqualTo(1));

		ExceptionHandler.Handle(_Thrown("other"));
		Assert.That(_Shown, Has.Count.EqualTo(2));

		_Now = _Now.AddSeconds(11);
		ExceptionHandler.Handle(error);
		Assert.That(_Shown, Has.Count.EqualTo(3));
		Assert.That(_Logged, Has.Count.EqualTo(4));
	}


	/// <summary>ExceptionOccurred reports repeats and can suppress the dialog and choose the action.</summary>
	[Test]
	public void ExceptionOccurred_SuppressesDialog()
	{
		List<ExceptionOccurredEventArgs> raised = new();
		EventHandler<ExceptionOccurredEventArgs> h = (s, e) =>
		{
			raised.Add(e);
			e.ShowDialog = false;
			e.Action = ExceptionAction.EXIT;
		};
		ExceptionHandler.ExceptionOccurred += h;
		try
		{
			Assert.That(ExceptionHandler.Handle(_Thrown("x"), "c"), Is.EqualTo(ExceptionAction.EXIT));
		}
		finally { ExceptionHandler.ExceptionOccurred -= h; }

		Assert.That(_Shown, Is.Empty);
		Assert.That(raised.Single().Context, Is.EqualTo("c"));
		Assert.That(raised.Single().Repeated, Is.False);
		Assert.That(raised.Single().CanContinue, Is.True);
	}


	/// <summary>A failing dialog does not throw; the default action is used.</summary>
	[Test]
	public void Handle_DialogFails_UsesDefault()
	{
		ExceptionHandler._ShowWindow = (ex, ctx, owner, c) => throw new InvalidOperationException("dialog failed");

		Assert.That(ExceptionHandler.Handle(_Thrown("x")), Is.EqualTo(ExceptionAction.CONTINUE));
		Assert.That(_Logged.Select(m => m.Exception.Message), Does.Contain("dialog failed"));
	}


	/// <summary>After Install, an error reported on the UI thread is shown, and Exit ends the application.</summary>
	[Test]
	public void Install_ReportedError_ShownAndExits()
	{
		using Control c = new();
		c.CreateControl();
		SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
		ExceptionHandler.Install();
		ExceptionHandler.ExitCode = 3;
		_Choice = ExceptionAction.EXIT;
		try
		{
			ErrorLog.Report(_Thrown("reported"), "task");
		}
		finally { ExceptionHandler.ExitCode = 1; }

		Assert.That(_Shown.Single().Context, Is.EqualTo("task"));
		Assert.That(_Logged, Has.Count.EqualTo(1));
		Assert.That(_Exits, Is.EqualTo(new[] { 3 }));
	}


	/// <summary>The details contain the context, the exception and the runtime.</summary>
	[Test]
	public void GetDetails_ContainsInformation()
	{
		string details = ExceptionHandler.GetDetails(_Thrown("detail message"), "my context");

		Assert.That(details, Does.Contain("Context: my context"));
		Assert.That(details, Does.Contain("System.InvalidOperationException: detail message"));
		Assert.That(details, Does.Contain("Runtime: "));
		Assert.That(details, Does.Contain(nameof(_Thrown)));
	}


	/// <summary>Invalid repeat intervals throw.</summary>
	[Test]
	public void RepeatInterval_Negative_Throws()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => ExceptionHandler.RepeatInterval = TimeSpan.FromSeconds(-1));
	}


	/// <summary>The dialog shows Continue as default button and the hint if the application can continue, no Report button
	///          without a handler, and the caption of the application.</summary>
	[Test]
	public void Window_CanContinue()
	{
		ExceptionHandler.Caption = "MyApp";
		using _ExceptionWindow w = ExceptionHandler._CreateWindow(_Thrown("visible message"), "ctx", null, true);

		Assert.That(w.Text, Is.EqualTo("MyApp"));
		Assert.That(w._ButtonContinue, Is.Not.Null);
		Assert.That(w.AcceptButton, Is.SameAs(w._ButtonContinue));
		Assert.That(w.CancelButton, Is.SameAs(w._ButtonContinue));
		Assert.That(w._ButtonContinue!.DialogResult, Is.EqualTo(DialogResult.OK));
		Assert.That(w._ButtonExit.DialogResult, Is.EqualTo(DialogResult.Abort));
		Assert.That(w._ButtonReport, Is.Null);
		Assert.That(w._MessageText, Does.Contain("visible message"));
		Assert.That(w._MessageText, Does.Contain(ExceptionHandlerTexts.Hint));
		Assert.That(w._DetailsContent, Does.Contain("Context: ctx"));
	}


	/// <summary>All buttons lie inside the window, the right ones right of the left ones, in the order Exit, Continue.</summary>
	[Test]
	public void Window_ButtonsVisible()
	{
		ExceptionHandler.ReportRequested += _Report;
		try
		{
			using _ExceptionWindow w = ExceptionHandler._CreateWindow(_Thrown("x"), null, null, true);
			w.CreateControl();
			w.PerformLayout();

			foreach(Button i in new Button[] { w._ButtonDetails, w._ButtonCopy, w._ButtonReport!, w._ButtonExit, w._ButtonContinue! })
			{
				Assert.That(i.Left, Is.GreaterThanOrEqualTo(0), i.Text);
				Assert.That(i.Right, Is.LessThanOrEqualTo(w.ClientSize.Width), i.Text);
			}
			Assert.That(w._ButtonReport!.Left, Is.GreaterThan(w._ButtonCopy.Right));
			Assert.That(w._ButtonExit.Left, Is.GreaterThan(w._ButtonReport.Right));
			Assert.That(w._ButtonContinue!.Left, Is.GreaterThan(w._ButtonExit.Right));
		}
		finally { ExceptionHandler.ReportRequested -= _Report; }
	}


	/// <summary>The dialog shows only Exit if the application cannot continue.</summary>
	[Test]
	public void Window_CannotContinue()
	{
		using _ExceptionWindow w = ExceptionHandler._CreateWindow(_Thrown("x"), null, null, false);

		Assert.That(w._ButtonContinue, Is.Null);
		Assert.That(w.AcceptButton, Is.SameAs(w._ButtonExit));
		Assert.That(w._MessageText, Does.Contain(ExceptionHandlerTexts.Fatal));
		Assert.That(w._MessageText, Does.Not.Contain(ExceptionHandlerTexts.Hint));
	}


	/// <summary>The Report button appears with a handler and raises ReportRequested with the details.</summary>
	[Test]
	public void Window_Report()
	{
		List<ExceptionReportEventArgs> raised = new();
		EventHandler<ExceptionReportEventArgs> h = (s, e) => raised.Add(e);
		ExceptionHandler.ReportRequested += h;
		try
		{
			Exception error = _Thrown("x");
			using _ExceptionWindow w = ExceptionHandler._CreateWindow(error, "ctx", null, true);
			Assert.That(w._ButtonReport, Is.Not.Null);

			_Click(w._ButtonReport!);

			Assert.That(raised.Single().Exception, Is.SameAs(error));
			Assert.That(raised.Single().Context, Is.EqualTo("ctx"));
			Assert.That(raised.Single().Details, Is.EqualTo(w._DetailsContent));
			Assert.That(raised.Single().Owner, Is.SameAs(w));
		}
		finally { ExceptionHandler.ReportRequested -= h; }
	}


	/// <summary>The Details button shows and hides the details and changes the height.</summary>
	[Test]
	public void Window_Details()
	{
		using _ExceptionWindow w = ExceptionHandler._CreateWindow(_Thrown("x"), null, null, true);
		int collapsed = w.ClientSize.Height;
		Assert.That(w._DetailsShown, Is.False);

		_Click(w._ButtonDetails);
		Assert.That(w._DetailsShown, Is.True);
		Assert.That(w.ClientSize.Height, Is.GreaterThan(collapsed));

		_Click(w._ButtonDetails);
		Assert.That(w._DetailsShown, Is.False);
		Assert.That(w.ClientSize.Height, Is.EqualTo(collapsed));
	}


	/// <summary>The dialog shows the note below the message and the option as an unchecked check box.</summary>
	[Test]
	public void Window_NoteAndOption()
	{
		ExceptionOccurredEventArgs args = new(_Thrown("x"), null, true, false) { Note = "Caused by the plug-in Foo.", Option = "Disable Foo" };
		using _ExceptionWindow w = ExceptionHandler._CreateWindow(args.Exception, null, null, true, args);

		Assert.That(w._MessageText, Does.Contain("Caused by the plug-in Foo."));
		Assert.That(w._OptionBox, Is.Not.Null);
		Assert.That(w._OptionBox!.Text, Is.EqualTo("Disable Foo"));
		Assert.That(w._OptionChecked, Is.False);

		w._OptionBox.Checked = true;
		Assert.That(w._OptionChecked, Is.True);
	}


	/// <summary>Without an option the dialog has no check box.</summary>
	[Test]
	public void Window_NoOption()
	{
		using _ExceptionWindow w = ExceptionHandler._CreateWindow(_Thrown("x"), null, null, true);

		Assert.That(w._OptionBox, Is.Null);
		Assert.That(w._OptionChecked, Is.False);
	}


	/// <summary>DialogClosed is raised after the dialog with the event arguments of ExceptionOccurred; it is not raised if the dialog is
	///          suppressed.</summary>
	[Test]
	public void DialogClosed_RaisedWithArguments()
	{
		ExceptionOccurredEventArgs? occurred = null;
		List<ExceptionOccurredEventArgs> closed = [];
		void onOccurred(object? sender, ExceptionOccurredEventArgs e) { occurred = e; e.Option = "Option"; }
		void onClosed(object? sender, ExceptionOccurredEventArgs e) { closed.Add(e); }

		ExceptionHandler.ExceptionOccurred += onOccurred;
		ExceptionHandler.DialogClosed += onClosed;
		try
		{
			ExceptionHandler.Handle(_Thrown("first"));
			Assert.That(closed, Has.Count.EqualTo(1));
			Assert.That(closed[0], Is.SameAs(occurred));
			Assert.That(closed[0].Option, Is.EqualTo("Option"));

			ExceptionHandler.Handle(_Thrown("first"));
			Assert.That(closed, Has.Count.EqualTo(1), "repeated exception, no dialog");
		}
		finally
		{
			ExceptionHandler.ExceptionOccurred -= onOccurred;
			ExceptionHandler.DialogClosed -= onClosed;
		}
	}
}
