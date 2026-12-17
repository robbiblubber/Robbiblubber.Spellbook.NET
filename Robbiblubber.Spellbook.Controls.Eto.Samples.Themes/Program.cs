namespace Robbiblubber.Spellbook.Controls.Samples.Themes;

using Eto;
using Eto.Forms;



/// <summary>This class implements the program entry point.</summary>
internal static class Program
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs the sample.</summary>
	/// <param name="args">Command line arguments: <c>--theme</c> followed by a theme identifier (<c>light</c>, <c>dark</c>,
	///                    <c>auto</c>, <c>system</c> or <c>green</c>) selects the initial theme;
	///                    <c>--rtl</c> lays out the application from right to left.</param>
	[STAThread]
	private static void Main(string[] args)
	{
		Application app = new(Platform.Detect);

		ExceptionHandler.Caption = "Themes Sample";
		ExceptionHandler.ReportRequested += (_, e) => ThemedMessageBox.Show(e.Owner!, e.Details, "Report Error");
		ExceptionHandler.Install();

		int index = Array.IndexOf(args, "--theme");
		string? theme = (((index >= 0) && (index < (args.Length - 1))) ? args[index + 1] : null);
		if(args.Contains("--rtl")) { TextDirection.Default = TextFlow.RIGHT_TO_LEFT; }

		app.Run(new MainWindow(theme));
	}
}
