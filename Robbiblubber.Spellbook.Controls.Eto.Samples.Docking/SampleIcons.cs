namespace Robbiblubber.Spellbook.Controls.Samples.Docking;

using Eto.Drawing;

using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>This class provides the icons of the docking sample.</summary>
/// <remarks><para>The icons are embedded resources. Each icon has a frame for twice the size (<c>name@2x.png</c>); the folder and the
///          database icon have their own dark variants (<c>name_dark.png</c>), the other icons are lightened automatically for dark
///          themes.</para>
///          <para>The window icon <c>app.ico</c> contains the sizes 16, 24, 32, 48 and 256 pixels.</para></remarks>
internal static class SampleIcons
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Loads an icon.</summary>
	/// <param name="name">File name of the icon.</param>
	/// <returns>Returns the icon.</returns>
	private static Icon _Load(string name)
	{
		return (Icon) ThemeImages.Load(typeof(SampleIcons).Assembly, "Icons." + name);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static members                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Document icon: colored, with a dark outline that is lightened for dark themes.</summary>
	public static readonly Icon DOCUMENT = _Load("document.png");

	/// <summary>Folder icon: colored, with a dark variant.</summary>
	public static readonly Icon FOLDER = _Load("folder.png");

	/// <summary>New document icon: single-colored, inverted for dark themes.</summary>
	public static readonly Icon NEW = _Load("new.png");

	/// <summary>Output icon: single-colored, inverted for dark themes.</summary>
	public static readonly Icon OUTPUT = _Load("output.png");

	/// <summary>Database icon: colored, with a dark variant.</summary>
	public static readonly Icon DATABASE = _Load("database.png");

	/// <summary>Window icon of the application: an icon file with several sizes, with a dark variant (<c>app_dark.ico</c>).</summary>
	public static readonly Icon APP = ThemeImages.LoadIcon(typeof(SampleIcons).Assembly, "Icons.app.ico");
}
