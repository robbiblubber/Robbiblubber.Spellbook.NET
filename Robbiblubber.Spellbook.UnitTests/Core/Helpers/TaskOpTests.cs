namespace Robbiblubber.Spellbook.UnitTests.Core.Helpers;

using NUnit.Framework;



/// <summary>This class tests <see cref="TaskOp"/>.</summary>
[TestFixture][NonParallelizable]
public class TaskOpTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Reported errors.</summary>
	private readonly List<ErrorReportedEventArgs> _Reported = new();

	/// <summary>Log set before the test.</summary>
	private IErrorLog? _Previous;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// setup                                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Subscribes to the reported errors.</summary>
	[SetUp]
	public void SetUp()
	{
		_Previous = ErrorLog.Current;
		ErrorLog.Current = null;
		_Reported.Clear();
		ErrorLog.Reported += _ErrorLog_Reported;
	}


	/// <summary>Unsubscribes.</summary>
	[TearDown]
	public void TearDown()
	{
		ErrorLog.Reported -= _ErrorLog_Reported;
		ErrorLog.Current = _Previous;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Waits until an error has been reported or a second has passed.</summary>
	private void _Wait()
	{
		SpinWait.SpinUntil(() => { lock(_Reported) { return (_Reported.Count > 0); } }, 1000);
	}


	/// <summary>Handles the Reported event of the error log.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _ErrorLog_Reported(object? sender, ErrorReportedEventArgs e)
	{
		lock(_Reported) { _Reported.Add(e); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// tests                                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>The error of a task that fails later is reported with the context.</summary>
	[Test]
	public void Forget_FailingTask_Reports()
	{
		TaskCompletionSource source = new();
		source.Task.Forget("work");
		Assert.That(_Reported, Is.Empty);

		InvalidOperationException error = new("failed");
		source.SetException(error);
		_Wait();

		Assert.That(_Reported, Has.Count.EqualTo(1));
		Assert.That(_Reported[0].Exception, Is.SameAs(error));
		Assert.That(_Reported[0].Context, Is.EqualTo("work"));
	}


	/// <summary>The error of a task that has failed already is reported right away.</summary>
	[Test]
	public void Forget_FailedTask_ReportsImmediately()
	{
		Task.FromException(new FormatException("x")).Forget();

		Assert.That(_Reported, Has.Count.EqualTo(1));
		Assert.That(_Reported[0].Exception, Is.TypeOf<FormatException>());
	}


	/// <summary>Several errors are reported as one <see cref="AggregateException"/>.</summary>
	[Test]
	public void Forget_SeveralErrors_ReportsAggregate()
	{
		TaskCompletionSource source = new();
		source.SetException(new Exception[] { new FormatException("a"), new InvalidOperationException("b") });
		source.Task.Forget();

		Assert.That(_Reported.Single().Exception, Is.TypeOf<AggregateException>());
	}


	/// <summary>Successful and cancelled tasks are not reported.</summary>
	[Test]
	public void Forget_SuccessAndCancellation_NotReported()
	{
		Task.CompletedTask.Forget();
		Task.FromCanceled(new CancellationToken(true)).Forget();
		Task.FromException(new OperationCanceledException()).Forget();
		Task.FromException(new TaskCanceledException()).Forget();
		Task.Run(async () => await Task.Delay(10)).Forget();
		Thread.Sleep(200);

		Assert.That(_Reported, Is.Empty);
	}


	/// <summary>Value tasks are reported like tasks.</summary>
	[Test]
	public void Forget_ValueTask_Reports()
	{
		new ValueTask().Forget();
		new ValueTask<int>(5).Forget();
		Assert.That(_Reported, Is.Empty);

		new ValueTask(Task.FromException(new FormatException("vt"))).Forget("v");
		new ValueTask<int>(Task.FromException<int>(new FormatException("vt2"))).Forget("v2");

		Assert.That(_Reported.Select(m => m.Context), Is.EqualTo(new[] { "v", "v2" }));
	}
}
