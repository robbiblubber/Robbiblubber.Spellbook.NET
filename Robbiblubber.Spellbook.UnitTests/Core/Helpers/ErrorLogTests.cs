namespace Robbiblubber.Spellbook.UnitTests.Core.Helpers;

using NUnit.Framework;



/// <summary>This class tests <see cref="ErrorLog"/> and <see cref="FileErrorLog"/>.</summary>
[TestFixture][NonParallelizable]
public class ErrorLogTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test classes                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class collects the errors written to it.</summary>
	public sealed class ListLog: IErrorLog
	{
		/// <summary>Gets the errors.</summary>
		public List<(Exception Exception, string? Context)> Entries { get; } = new();

		/// <summary>Writes an error.</summary>
		/// <param name="exception">Exception.</param>
		/// <param name="context">Context.</param>
		public void Write(Exception exception, string? context = null) { Entries.Add((exception, context)); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Temporary directory.</summary>
	private string _Directory = null!;

	/// <summary>Log set before the test.</summary>
	private IErrorLog? _Previous;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// setup                                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the temporary directory.</summary>
	[SetUp]
	public void SetUp()
	{
		_Directory = Path.Combine(Path.GetTempPath(), "spellbook-errorlog-" + Guid.NewGuid().ToString("N"));
		_Previous = ErrorLog.Current;
	}


	/// <summary>Deletes the temporary directory and restores the log.</summary>
	[TearDown]
	public void TearDown()
	{
		ErrorLog.Current = _Previous;
		if(Directory.Exists(_Directory)) { Directory.Delete(_Directory, true); }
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
			throw new InvalidOperationException(message, new FormatException("inner"));
		}
		catch(Exception ex) { return ex; }
	}


	/// <summary>Creates a log with a fixed clock.</summary>
	/// <param name="now">Time.</param>
	/// <param name="maxFileSize">Maximum size of a file.</param>
	/// <returns>Returns the log.</returns>
	private FileErrorLog _NewLog(DateTime now, long maxFileSize = 1048576)
	{
		return new FileErrorLog(_Directory, "test", 14, maxFileSize) { _Clock = () => now };
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// tests                                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>An entry is written to the file of the day with time, context, exception, inner exception and stack trace.</summary>
	[Test]
	public void FileErrorLog_WritesEntry()
	{
		FileErrorLog log = _NewLog(new DateTime(2026, 12, 9, 14, 30, 5, 123));
		log.Write(_Thrown("Boom"), "unit test");

		string path = Path.Combine(_Directory, "test-2026-12-09.log");
		Assert.That(log.CurrentFile, Is.EqualTo(path));
		Assert.That(File.Exists(path), Is.True);

		string text = File.ReadAllText(path);
		Assert.That(text, Does.StartWith("2026-12-09 14:30:05.123 ["));
		Assert.That(text, Does.Contain("] unit test"));
		Assert.That(text, Does.Contain("System.InvalidOperationException: Boom"));
		Assert.That(text, Does.Contain("System.FormatException: inner"));
		Assert.That(text, Does.Contain(nameof(_Thrown)));
	}


	/// <summary>Entries are appended.</summary>
	[Test]
	public void FileErrorLog_AppendsEntries()
	{
		FileErrorLog log = _NewLog(new DateTime(2026, 12, 9));
		log.Write(_Thrown("first"));
		log.Write(_Thrown("second"));

		string text = File.ReadAllText(log.CurrentFile);
		Assert.That(text, Does.Contain("first"));
		Assert.That(text, Does.Contain("second"));
		Assert.That(text.IndexOf("first"), Is.LessThan(text.IndexOf("second")));
	}


	/// <summary>Files older than the retention are deleted with the first entry; younger files and other files are kept.</summary>
	[Test]
	public void FileErrorLog_DeletesOldFiles()
	{
		Directory.CreateDirectory(_Directory);
		string old = Path.Combine(_Directory, "test-2026-11-24.log");
		string kept = Path.Combine(_Directory, "test-2026-11-25.log");
		string other = Path.Combine(_Directory, "other-2026-01-01.log");
		string odd = Path.Combine(_Directory, "test-notadate.log");
		foreach(string i in new[] { old, kept, other, odd }) { File.WriteAllText(i, "x"); }

		_NewLog(new DateTime(2026, 12, 9)).Write(_Thrown("x"));

		Assert.That(File.Exists(old), Is.False);
		Assert.That(File.Exists(kept), Is.True);
		Assert.That(File.Exists(other), Is.True);
		Assert.That(File.Exists(odd), Is.True);
	}


	/// <summary>A file stops growing at the maximum size; the last line says so.</summary>
	[Test]
	public void FileErrorLog_StopsAtMaxSize()
	{
		FileErrorLog log = _NewLog(new DateTime(2026, 12, 9), 2048);
		for(int i = 0; i < 50; i++) { log.Write(_Thrown("entry " + i)); }

		FileInfo file = new(log.CurrentFile);
		string text = File.ReadAllText(file.FullName);
		Assert.That(file.Length, Is.LessThan(2048 + 200));
		Assert.That(text.Split("maximum size").Length - 1, Is.EqualTo(1));
		Assert.That(text, Does.Not.Contain("entry 49"));
	}


	/// <summary>Errors while writing are ignored.</summary>
	[Test]
	public void FileErrorLog_IgnoresErrors()
	{
		File.WriteAllText(_Directory, "a file where the directory should be");
		try
		{
			FileErrorLog log = _NewLog(new DateTime(2026, 12, 9));
			Assert.DoesNotThrow(() => log.Write(_Thrown("x")));
		}
		finally { File.Delete(_Directory); }
	}


	/// <summary>Invalid arguments throw.</summary>
	[Test]
	public void FileErrorLog_InvalidArguments()
	{
		Assert.Throws<ArgumentException>(() => new FileErrorLog(" ", "x"));
		Assert.Throws<ArgumentException>(() => new FileErrorLog(_Directory, ""));
		Assert.Throws<ArgumentException>(() => new FileErrorLog(_Directory, "a/b"));
		Assert.Throws<ArgumentOutOfRangeException>(() => new FileErrorLog(_Directory, "x", 0));
		Assert.Throws<ArgumentOutOfRangeException>(() => new FileErrorLog(_Directory, "x", 14, 100));
	}


	/// <summary>Without a log, writing does nothing.</summary>
	[Test]
	public void ErrorLog_WithoutLog_DoesNothing()
	{
		ErrorLog.Current = null;
		Assert.DoesNotThrow(() => ErrorLog.Write(_Thrown("x")));
		Assert.DoesNotThrow(() => ErrorLog.Report(_Thrown("x")));
	}


	/// <summary>Report writes the error and raises Reported; an exception of a handler is written and does not reach the caller or
	///          the other handlers.</summary>
	[Test]
	public void ErrorLog_Report_WritesAndRaisesEvent()
	{
		ListLog log = new();
		ErrorLog.Current = log;
		Exception error = _Thrown("reported");
		List<ErrorReportedEventArgs> raised = new();

		EventHandler<ErrorReportedEventArgs> failing = (s, e) => throw new InvalidOperationException("handler failed");
		EventHandler<ErrorReportedEventArgs> recording = (s, e) => raised.Add(e);
		ErrorLog.Reported += failing;
		ErrorLog.Reported += recording;
		try
		{
			ErrorLog.Report(error, "ctx");
		}
		finally
		{
			ErrorLog.Reported -= failing;
			ErrorLog.Reported -= recording;
		}

		Assert.That(raised, Has.Count.EqualTo(1));
		Assert.That(raised[0].Exception, Is.SameAs(error));
		Assert.That(raised[0].Context, Is.EqualTo("ctx"));
		Assert.That(log.Entries, Has.Count.EqualTo(2));
		Assert.That(log.Entries[0].Exception, Is.SameAs(error));
		Assert.That(log.Entries[1].Exception.Message, Is.EqualTo("handler failed"));
	}


	/// <summary>Write only writes; Reported is not raised.</summary>
	[Test]
	public void ErrorLog_Write_DoesNotRaiseEvent()
	{
		ListLog log = new();
		ErrorLog.Current = log;
		int n = 0;
		EventHandler<ErrorReportedEventArgs> h = (s, e) => n++;
		ErrorLog.Reported += h;
		try
		{
			ErrorLog.Write(_Thrown("x"), "ctx");
		}
		finally { ErrorLog.Reported -= h; }

		Assert.That(n, Is.EqualTo(0));
		Assert.That(log.Entries.Single().Context, Is.EqualTo("ctx"));
	}
}
