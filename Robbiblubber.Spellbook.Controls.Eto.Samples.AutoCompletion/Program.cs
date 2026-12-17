namespace Robbiblubber.Spellbook.Controls.Samples.AutoCompletion;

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
	///                    or <c>system</c>) selects the theme.</param>
	[STAThread]
	private static void Main(string[] args)
	{
		Application app = new(Platform.Detect);

		ExceptionHandler.Caption = "Auto Completion Sample";
		ExceptionHandler.Install();

		int index = Array.IndexOf(args, "--theme");
		if((index >= 0) && (index < (args.Length - 1)) && (ThemeManager.Find(args[index + 1]) is Theme theme)) { ThemeManager.Theme = theme; }

		app.Run(new MainWindow());
	}
}
