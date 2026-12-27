namespace Robbiblubber.Spellbook.Controls.UnitTests;

using Eto;
using Eto.Forms;

using NUnit.Framework;



/// <summary>This class initializes the Eto platform for the tests.</summary>
/// <remarks><para>Colors of the system theme, bitmaps and controls need a platform. The tests use the platform of the operating
///          system (WPF on Windows, GTK elsewhere); on Linux, GTK needs a display, for example Xvfb.</para>
///          <para>The application is created on the thread that runs the tests, without a message loop, so the tests can use the
///          platform directly. NUnit runs the tests of this assembly on one thread, because none of them is parallelizable;
///          on Windows this is an STA thread, which WPF needs (see the attribute of the assembly). <see cref="Run(Action)"/>
///          checks the thread.</para></remarks>
[SetUpFixture]
public class TestPlatform
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Application.</summary>
	private static Application? _Application = null;

	/// <summary>Identifier of the thread of the application.</summary>
	private static int _ThreadId = 0;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs an action that uses the platform.</summary>
	/// <param name="action">Action.</param>
	/// <exception cref="InvalidOperationException">Thrown when the platform has not been initialized or the test runs on another
	///                                              thread.</exception>
	public static void Run(Action action)
	{
		if(_Application is null) { throw new InvalidOperationException("The platform has not been initialized."); }
		if(Environment.CurrentManagedThreadId != _ThreadId) { throw new InvalidOperationException("Tests that use the platform must run on the thread of the application."); }

		action();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Initializes the platform.</summary>
	[OneTimeSetUp]
	public void SetUp()
	{
		_Application ??= new Application(Platform.Detect);
		_ThreadId = Environment.CurrentManagedThreadId;
	}


	/// <summary>Releases the platform.</summary>
	[OneTimeTearDown]
	public void TearDown()
	{
		_Application?.Dispose();
		_Application = null;
	}
}
