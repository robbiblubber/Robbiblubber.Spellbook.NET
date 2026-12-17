namespace Robbiblubber.Spellbook.Controls.Samples.Docking;

using Eto;
using Eto.Forms;

using System.IO;



/// <summary>This class implements the program entry point.</summary>
internal static class Program
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs the sample.</summary>
	/// <param name="args">Command line arguments: <c>--theme</c> followed by a theme identifier selects the initial theme;
	///                    <c>--rtl</c> lays out the application from right to left; files are opened as documents.</param>
	[STAThread]
	private static void Main(string[] args)
	{
		Application app = new(Platform.Detect);

		int index = Array.IndexOf(args, "--theme");
		string? theme = (((index >= 0) && (index < (args.Length - 1))) ? args[index + 1] : null);
		if(args.Contains("--rtl")) { TextDirection.Default = TextFlow.RIGHT_TO_LEFT; }

		MainWindow window = new(theme);
		for(int i = 0; i < args.Length; i++)
		{
			if(args[i] == "--theme")
			{
				i++;
			}
			else if(File.Exists(args[i])) { window.OpenFile(args[i]); }
		}

		app.Run(window);
	}
}
