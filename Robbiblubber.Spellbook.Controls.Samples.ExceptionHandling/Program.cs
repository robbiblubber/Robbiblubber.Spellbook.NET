namespace Robbiblubber.Spellbook.Controls.Samples.ExceptionHandling;

using System.Runtime.Versioning;

using Robbiblubber.Spellbook;
using Robbiblubber.Spellbook.Controls;



/// <summary>This class provides the application entry point.</summary>
[SupportedOSPlatform("windows")]
public static class Program
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the directory of the error log of the sample.</summary>
	public static string LogDirectory
	{
		get { return Path.Combine(Path.GetTempPath(), "spellbook-samples", "log"); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs the application.</summary>
	[STAThread]
	public static void Main()
	{
		ErrorLog.Current = new FileErrorLog(LogDirectory, "exceptionhandling");
		ExceptionHandler.Caption = "Exception Handling Sample";
		ExceptionHandler.Install();

		ApplicationConfiguration.Initialize();
		Application.Run(new MainWindow());
	}
}
