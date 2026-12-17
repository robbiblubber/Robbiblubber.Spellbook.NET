namespace Robbiblubber.Spellbook.Controls.Samples.Controls;

using Eto;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the program entry point.</summary>
internal static class Program
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs the sample.</summary>
	/// <param name="args">Command line arguments: <c>--theme</c> followed by a theme identifier (<c>light</c>, <c>dark</c>, <c>auto</c>
	///                    or <c>system</c>) selects the theme,
	///                    <c>--page</c> followed by a page index selects the page that is shown first, <c>--rtl</c> lays out the
	///                    application from right to left.</param>
	[STAThread]
	private static void Main(string[] args)
	{
		Application app = new(Platform.Detect);

		ExceptionHandler.Caption = "Controls Sample";
		ExceptionHandler.Install();

		int index = Array.IndexOf(args, "--theme");
		if((index >= 0) && (index < (args.Length - 1)) && (ThemeManager.Find(args[index + 1]) is Theme theme)) { ThemeManager.Theme = theme; }

		if(args.Contains("--rtl")) { TextDirection.Default = TextFlow.RIGHT_TO_LEFT; }

		index = Array.IndexOf(args, "--page");
		int page = 0;
		if((index >= 0) && (index < (args.Length - 1))) { int.TryParse(args[index + 1], out page); }

		app.Run(new MainWindow(page));
	}
}
