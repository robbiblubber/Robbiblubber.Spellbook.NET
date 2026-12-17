namespace Robbiblubber.Spellbook.Controls.Themes;

using System.Diagnostics;

using Eto;
using Eto.Drawing;
using Eto.Forms;
using Microsoft.Win32;



/// <summary>This class determines if the operating system uses a dark mode.</summary>
/// <remarks><para>The class asks the operating system directly: the registry on Windows, the global <c>AppleInterfaceStyle</c> default
///          on macOS and the GNOME interface settings (<c>color-scheme</c>, <c>gtk-theme</c>) or the <c>GTK_THEME</c> variable on
///          Linux. If none of them is available, the brightness of the system colors of the Eto platform decides.</para>
///          <para>The result is used by <see cref="Theme.AUTO"/>.</para></remarks>
internal static class _SystemThemeDetector
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs a command and returns its output.</summary>
	/// <param name="fileName">Program.</param>
	/// <param name="arguments">Arguments.</param>
	/// <returns>Returns the trimmed standard output, or NULL if the command could not be run or failed.</returns>
	private static string? _Run(string fileName, params string[] arguments)
	{
		try
		{
			ProcessStartInfo info = new(fileName) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
			foreach(string i in arguments) { info.ArgumentList.Add(i); }

			using Process? process = Process.Start(info);
			if(process is null) { return null; }

			string rval = process.StandardOutput.ReadToEnd();
			if(!process.WaitForExit(2000) || (process.ExitCode != 0)) { return null; }
			return rval.Trim();
		}
		catch(Exception) { return null; }
	}


	/// <summary>Determines the dark mode on Windows.</summary>
	/// <returns>Returns TRUE for dark mode, FALSE for light mode and NULL if the setting is not available.</returns>
	private static bool? _IsDarkWindows()
	{
		if(!OperatingSystem.IsWindows()) { return null; }

		try
		{
			using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
			if(key?.GetValue("AppsUseLightTheme") is int light) { return (light == 0); }
		}
		catch(Exception) {}
		return null;
	}


	/// <summary>Determines the dark mode on macOS.</summary>
	/// <returns>Returns TRUE for dark mode, FALSE for light mode and NULL if the setting is not available.</returns>
	private static bool? _IsDarkMac()
	{
		if(!OperatingSystem.IsMacOS()) { return null; }

		string? style = _Run("defaults", "read", "-g", "AppleInterfaceStyle");
		return string.Equals(style, "Dark", StringComparison.OrdinalIgnoreCase);
	}


	/// <summary>Determines the dark mode on Linux.</summary>
	/// <returns>Returns TRUE for dark mode, FALSE for light mode and NULL if the setting is not available.</returns>
	private static bool? _IsDarkLinux()
	{
		if(!OperatingSystem.IsLinux() && !OperatingSystem.IsFreeBSD()) { return null; }

		string? gtkTheme = Environment.GetEnvironmentVariable("GTK_THEME");
		if(!string.IsNullOrWhiteSpace(gtkTheme)) { return gtkTheme.Contains("dark", StringComparison.OrdinalIgnoreCase); }

		string? scheme = _Run("gsettings", "get", "org.gnome.desktop.interface", "color-scheme");
		if(scheme is not null)
		{
			if(scheme.Contains("dark", StringComparison.OrdinalIgnoreCase)) { return true; }
			if(scheme.Contains("light", StringComparison.OrdinalIgnoreCase)) { return false; }
		}

		string? theme = _Run("gsettings", "get", "org.gnome.desktop.interface", "gtk-theme");
		if(theme is not null) { return theme.Contains("dark", StringComparison.OrdinalIgnoreCase); }
		return null;
	}


	/// <summary>Determines the dark mode from the system colors of the Eto platform.</summary>
	/// <returns>Returns TRUE for dark mode, FALSE for light mode and NULL if no Eto platform has been initialized.</returns>
	private static bool? _IsDarkPlatform()
	{
		if(Platform.Instance is null) { return null; }

		try
		{
			return (SystemColors.ControlBackground.ToHSL().L < 0.5f);
		}
		catch(Exception) { return null; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Determines if the operating system uses a dark mode.</summary>
	/// <returns>Returns TRUE if the operating system uses a dark mode, otherwise FALSE.</returns>
	internal static bool _IsDarkMode()
	{
		return (_IsDarkWindows() ?? _IsDarkMac() ?? _IsDarkLinux() ?? _IsDarkPlatform() ?? false);
	}
}
