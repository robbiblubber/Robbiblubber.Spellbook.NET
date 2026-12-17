namespace Robbiblubber.Spellbook.Controls.Themes;

using Eto.Drawing;



/// <summary>This class provides the palettes of the built-in themes.</summary>
/// <remarks>The arrays are indexed by <see cref="ThemeColor"/>. The light and dark palettes are the same as in the Windows Forms
///          library.</remarks>
internal static class _ThemePalettes
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static members                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Palette of the light theme.</summary>
	internal static readonly Color[] _Light = new Color[]
	{
		_Rgb(0xF3F3F3),
		_Rgb(0x1A1A1A),
		_Rgb(0x6E6E6E),
		_Rgb(0x5D5D5D),
		_Rgb(0xFFFFFF),
		_Rgb(0x1A1A1A),
		_Rgb(0xA0A0A0),
		_Rgb(0x707070),
		_Rgb(0x0067C0),
		_Rgb(0xF3F3F3),
		_Rgb(0x1A1A1A),
		_Rgb(0xFBFBFB),
		_Rgb(0x1A1A1A),
		_Rgb(0xD0D0D0),
		_Rgb(0xF5F5F5),
		_Rgb(0xEBEBEB),
		_Rgb(0x0067C0),
		_Rgb(0xFFFFFF),
		_Rgb(0x1975C5),
		_Rgb(0x3183CA),
		_Rgb(0xCCE4F7),
		_Rgb(0x1A1A1A),
		_Rgb(0xE5E5E5),
		_Rgb(0x1A1A1A),
		_Rgb(0xE8E8E8),
		_Rgb(0xF5F5F5),
		_Rgb(0xA0A0A0),
		_Rgb(0xD0D0D0),
		_Rgb(0xE6E6E6),
		_Rgb(0xA0A0A0),
		_Rgb(0xFFFFFF),
		_Rgb(0x1A1A1A),
		_Rgb(0xA0A0A0),
		_Rgb(0xF3F3F3),
		_Rgb(0x1A1A1A),
		_Rgb(0xE0E0E0),
		_Rgb(0xF3F3F3),
		_Rgb(0xF9F9F9),
		_Rgb(0x1A1A1A),
		_Rgb(0xE0EEF9),
		_Rgb(0x1A1A1A),
		_Rgb(0xCCCCCC),
		_Rgb(0xD0D0D0),
		_Rgb(0xF3F3F3),
		_Rgb(0x1A1A1A),
		_Rgb(0x0067C0),
		_Rgb(0xC42B1C),
		_Rgb(0x9D5D00),
		_Rgb(0x0F7B0F)
	};

	/// <summary>Palette of the dark theme.</summary>
	internal static readonly Color[] _Dark = new Color[]
	{
		_Rgb(0x202020),
		_Rgb(0xF0F0F0),
		_Rgb(0x9A9A9A),
		_Rgb(0xC8C8C8),
		_Rgb(0x2B2B2B),
		_Rgb(0xF0F0F0),
		_Rgb(0x5A5A5A),
		_Rgb(0x808080),
		_Rgb(0x4CC2FF),
		_Rgb(0x202020),
		_Rgb(0xD0D0D0),
		_Rgb(0x2D2D2D),
		_Rgb(0xF0F0F0),
		_Rgb(0x454545),
		_Rgb(0x323232),
		_Rgb(0x3A3A3A),
		_Rgb(0x4CC2FF),
		_Rgb(0x000000),
		_Rgb(0x47B1E8),
		_Rgb(0x42A1D2),
		_Rgb(0x094771),
		_Rgb(0xFFFFFF),
		_Rgb(0x3A3A3A),
		_Rgb(0xF0F0F0),
		_Rgb(0x3C3C3C),
		_Rgb(0x252525),
		_Rgb(0x6E6E6E),
		_Rgb(0x3A3A3A),
		_Rgb(0x2B2B2B),
		_Rgb(0x5A5A5A),
		_Rgb(0x252526),
		_Rgb(0xF0F0F0),
		_Rgb(0x454545),
		_Rgb(0x2B2B2B),
		_Rgb(0xF0F0F0),
		_Rgb(0x3A3A3A),
		_Rgb(0x202020),
		_Rgb(0x2B2B2B),
		_Rgb(0xF0F0F0),
		_Rgb(0x3D3D3D),
		_Rgb(0xFFFFFF),
		_Rgb(0x454545),
		_Rgb(0x454545),
		_Rgb(0x202020),
		_Rgb(0xF0F0F0),
		_Rgb(0x4CC2FF),
		_Rgb(0xFF99A4),
		_Rgb(0xFCE100),
		_Rgb(0x6CCB5F)
	};



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates an opaque color from an RGB value.</summary>
	/// <param name="rgb">RGB value, for example <c>0x1A1A1A</c>.</param>
	/// <returns>Returns the color.</returns>
	private static Color _Rgb(int rgb)
	{
		return Color.FromRgb(rgb);
	}


	/// <summary>Gets the control color of the system.</summary>
	/// <returns>Returns the color.</returns>
	/// <remarks>On GTK, the control color of Eto is transparent, because GTK widgets have no background of their own; the window
	///          background is used instead.</remarks>
	private static Color _GetControl()
	{
		Color rval = SystemColors.Control;

		if(rval.A < 0.5f) { rval = SystemColors.WindowBackground; }
		if(rval.A < 0.5f) { rval = SystemColors.ControlBackground; }

		return rval;
	}


	/// <summary>Mixes two colors.</summary>
	/// <param name="a">First color.</param>
	/// <param name="b">Second color.</param>
	/// <param name="weight">Weight of the first color, from 0 to 1.</param>
	/// <returns>Returns the mixed color.</returns>
	private static Color _Mix(Color a, Color b, float weight)
	{
		return new Color((a.R * weight) + (b.R * (1f - weight)), (a.G * weight) + (b.G * (1f - weight)), (a.B * weight) + (b.B * (1f - weight)));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets a color of the system theme.</summary>
	/// <param name="index">Color index.</param>
	/// <returns>Returns the color.</returns>
	/// <remarks>System colors are resolved when they are used, so the palette follows changes of the system colors. Eto provides
	///          fewer system colors than Windows; the missing ones are mixed from the text and the control color.</remarks>
	internal static Color _GetSystem(int index)
	{
		return index switch
		{
			0 => _GetControl(),
			1 => SystemColors.ControlText,
			2 => SystemColors.DisabledText,
			3 => SystemColors.ControlText,
			4 => SystemColors.ControlBackground,
			5 => SystemColors.ControlText,
			6 => _Mix(SystemColors.ControlText, _GetControl(), 0.35f),
			7 => _Mix(SystemColors.ControlText, _GetControl(), 0.55f),
			8 => SystemColors.Highlight,
			9 => _GetControl(),
			10 => SystemColors.ControlText,
			11 => _GetControl(),
			12 => SystemColors.ControlText,
			13 => _Mix(SystemColors.ControlText, _GetControl(), 0.35f),
			14 => _Mix(SystemColors.ControlText, _GetControl(), 0.08f),
			15 => _GetControl(),
			16 => SystemColors.Highlight,
			17 => SystemColors.HighlightText,
			18 => SystemColors.Highlight,
			19 => SystemColors.Highlight,
			20 => SystemColors.Highlight,
			21 => SystemColors.HighlightText,
			22 => _GetControl(),
			23 => SystemColors.ControlText,
			24 => _GetControl(),
			25 => _GetControl(),
			26 => SystemColors.DisabledText,
			27 => _Mix(SystemColors.ControlText, _GetControl(), 0.35f),
			28 => _GetControl(),
			29 => _Mix(SystemColors.ControlText, _GetControl(), 0.55f),
			30 => SystemColors.ControlBackground,
			31 => SystemColors.ControlText,
			32 => _Mix(SystemColors.ControlText, _GetControl(), 0.35f),
			33 => _GetControl(),
			34 => SystemColors.ControlText,
			35 => _Mix(SystemColors.ControlText, _GetControl(), 0.35f),
			36 => _GetControl(),
			37 => SystemColors.ControlBackground,
			38 => SystemColors.ControlText,
			39 => SystemColors.Highlight,
			40 => SystemColors.HighlightText,
			41 => _Mix(SystemColors.ControlText, _GetControl(), 0.35f),
			42 => _Mix(SystemColors.ControlText, _GetControl(), 0.35f),
			43 => _GetControl(),
			44 => SystemColors.ControlText,
			45 => SystemColors.LinkText,
			46 => Color.FromRgb(0xC42B1C),
			47 => Color.FromRgb(0x9D5D00),
			48 => Color.FromRgb(0x0F7B0F),
			_ => throw new ArgumentOutOfRangeException(nameof(index))
		};
	}
}
