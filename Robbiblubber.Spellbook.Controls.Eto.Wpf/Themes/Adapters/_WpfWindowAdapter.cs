namespace Robbiblubber.Spellbook.Controls.Themes;

using System.Runtime.InteropServices;

using Eto.Drawing;
using Eto.Forms;

using Wpf = System.Windows;
using WpfControls = System.Windows.Controls;
using WpfInterop = System.Windows.Interop;



/// <summary>This class applies a theme to windows on WPF.</summary>
/// <remarks>Besides the back colors of the window and its tool bar, the adapter sets the title bar like the Windows Forms library: dark themes get a dark
///          title bar, and on Windows 11 custom themes also color the title bar. It replaces the adapter of the core library for
///          <see cref="Window"/> when the application runs on WPF.</remarks>
[ThemeAdapter(typeof(Window))]
internal sealed class _WpfWindowAdapter: ThemeAdapter<Window>, IThemeAdapter
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>First Windows build that supports caption colors (Windows 11).</summary>
	private const int _CAPTION_COLOR_BUILD = 22000;

	/// <summary>Desktop window manager attribute: dark title bar (Windows 10 2004 and later).</summary>
	private const int _DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

	/// <summary>Desktop window manager attribute: dark title bar (Windows 10 1809 to 1909).</summary>
	private const int _DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;

	/// <summary>Desktop window manager attribute: caption color (Windows 11).</summary>
	private const int _DWMWA_CAPTION_COLOR = 35;

	/// <summary>Desktop window manager attribute: caption text color (Windows 11).</summary>
	private const int _DWMWA_TEXT_COLOR = 36;

	/// <summary>Desktop window manager color value: default color.</summary>
	private const int _DWMWA_COLOR_DEFAULT = unchecked((int) 0xFFFFFFFF);



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets an attribute of a window for the desktop window manager.</summary>
	/// <param name="hWnd">Window handle.</param>
	/// <param name="attribute">Attribute.</param>
	/// <param name="value">Value.</param>
	/// <param name="size">Size of the value.</param>
	/// <returns>Returns zero on success, otherwise an error code.</returns>
	[DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")]
	private static extern int _DwmSetWindowAttribute(IntPtr hWnd, int attribute, ref int value, int size);


	/// <summary>Converts a color to a native color value.</summary>
	/// <param name="color">Color.</param>
	/// <returns>Returns the color as 0x00BBGGRR.</returns>
	private static int _ToColorRef(Color color)
	{
		return (color.Rb | (color.Gb << 8) | (color.Bb << 16));
	}


	/// <summary>Sets the title bar attributes of a window.</summary>
	/// <param name="handle">Window handle.</param>
	/// <param name="dark">Determines if the title bar is dark.</param>
	/// <param name="caption">Caption color, <see cref="_DWMWA_COLOR_DEFAULT"/> for the default.</param>
	/// <param name="text">Caption text color, <see cref="_DWMWA_COLOR_DEFAULT"/> for the default.</param>
	private static void _SetTitleBar(IntPtr handle, bool dark, int caption, int text)
	{
		if(handle == IntPtr.Zero) { return; }

		try
		{
			int value = (dark ? 1 : 0);
			if(_DwmSetWindowAttribute(handle, _DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int)) != 0)
			{
				_DwmSetWindowAttribute(handle, _DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref value, sizeof(int));
			}

			if(Environment.OSVersion.Version.Build >= _CAPTION_COLOR_BUILD)
			{
				_DwmSetWindowAttribute(handle, _DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
				_DwmSetWindowAttribute(handle, _DWMWA_TEXT_COLOR, ref text, sizeof(int));
			}
		}
		catch(Exception) {}
	}


	/// <summary>Sets the title bar of a window for a theme.</summary>
	/// <param name="window">Window.</param>
	/// <param name="theme">Theme.</param>
	private static void _SetTitleBar(Wpf.Window window, Theme theme)
	{
		int caption = (theme.IsBuiltIn ? _DWMWA_COLOR_DEFAULT : _ToColorRef(theme[ThemeColor.BACK]));
		int text = (theme.IsBuiltIn ? _DWMWA_COLOR_DEFAULT : _ToColorRef(theme[ThemeColor.TEXT]));
		_SetTitleBar(new WpfInterop.WindowInteropHelper(window).Handle, theme.IsDark, caption, text);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemeAdapter                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	/// <remarks>The title bar is set as soon as the window has a handle.</remarks>
	protected override void _Apply(Window control, Theme theme, ThemeAdapterState state)
	{
		_ApplyColors(control, state, ThemeColor.BACK, null);
		if(control.ToolBar?.ControlObject is WpfControls.ToolBar toolBar)
		{
			_WpfProperties._Set(state, toolBar, WpfControls.Control.BackgroundProperty, _WpfProperties._Brush(theme[ThemeColor.MENU_BAR_BACK]));
			_WpfProperties._Set(state, toolBar, WpfControls.Control.ForegroundProperty, _WpfProperties._Brush(theme[ThemeColor.TEXT]));
		}
		if(control.ControlObject is not Wpf.Window window) { return; }

		EventHandler initialized = (m, n) => { if(state.Theme is Theme current) { _SetTitleBar(window, current); } };
		state.Subscribe("title-bar-handle", () => window.SourceInitialized += initialized, () => window.SourceInitialized -= initialized);

		_SetTitleBar(window, theme);
		state.OnRestore("title-bar", () => _SetTitleBar(new WpfInterop.WindowInteropHelper(window).Handle, Theme.SYSTEM.IsDark, _DWMWA_COLOR_DEFAULT, _DWMWA_COLOR_DEFAULT));
	}
}
